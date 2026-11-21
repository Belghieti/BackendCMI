using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CMIBills.POSAuthentication.Grpc.InBound.Servcies;
using CMIBills.POSAuthentication.Terminals;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.Caching;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Timing;

namespace CMIBills.POSAuthentication.Authentication
{
    /// <summary>
    /// Implements the lighter SoftPOS login flow as a strict READ + MATCH operation.
    ///
    /// SECURITY MODEL: a SoftPOS device code (the Android ANDROID_ID) is provisioned onto the terminal
    /// as its SerialNumber by an AUTHENTICATED back-office admin (see
    /// TerminalsAppService.SetSoftPosDeviceCodeAsync / creation). This anonymous login endpoint NEVER
    /// writes the SerialNumber - it only compares the presented device code against the already
    /// provisioned one. This removes the previous "bind-anything-on-first-login" hole where a guessable
    /// TerminalCode let an anonymous caller bind their own device and obtain a terminal token.
    ///
    /// A per-terminal failed-attempt lockout throttles brute forcing of the device code. All failures
    /// surface a specific code for server-side logging; the controller collapses them to a single
    /// opaque message so the endpoint is not an enumeration oracle. No device code (PII) is logged.
    /// </summary>
    public class SoftPosLoginService : ISoftPosLoginService, ITransientDependency
    {
        // ------------------------------------------------------------------- failed-attempt lockouts
        //
        // D5. There are TWO counters, and the second one is the fix.
        //
        // The per-DEVICE-CODE counter below throttles the one thing an attacker would never bother
        // doing. Lookup is match-only on SerialNumber, so retrying the SAME wrong code is pointless -
        // it cannot start matching - and every NEW guess lands on a key of its own with a fresh
        // 5-attempt budget. So the original counter caps repetition, which nobody needs, and does
        // nothing at all about walking the code space, which is the actual attack: a million distinct
        // guesses were a million untouched budgets.
        //
        // The per-ORIGIN counter is the aggregate that was missing: it is the only thing in the system
        // that sees the walk at all. It COUNTS and it ALERTS unconditionally. Whether it also REFUSES
        // is opt-in and defaults to off - see SoftPosLoginLockoutOptions.EnforceOriginLockout.
        //
        // Why it does not refuse by default. The counter is keyed on RemoteIpAddress, and that is a
        // per-attacker partition only if this service sees the real client address. It does not:
        // there is no forwarded-headers middleware in POSAuthentication and WebGateway is the sole
        // ingress with a catch-all route, so RemoteIpAddress is the GATEWAY for every external caller
        // and the "per-origin" counter is one global counter. Refusing on it would let any anonymous
        // caller lock out every SoftPOS terminal in the fleet with fifty bad request bodies.
        //
        // The earlier reasoning here - "a proxy that collapses the fleet onto one address already
        // collapses the request limiter too" - was wrong, and it is worth saying why so it is not
        // reintroduced: the request limiter is a self-healing 1-minute throttle, while this is a
        // 15-minute hard deny. Same partition, very different blast radius. Raising the threshold to
        // fifty does not fix it either; it only sets the price of the outage at fifty requests.
        //
        // The two limits are deliberately different sizes. Five is a device-level "you are guessing at
        // me"; fifty is an origin-level "something at this address is walking the space" and sits under
        // the 150 requests the existing 10/min limiter would allow in the same 15-minute window, so it
        // bites on FAILURE volume rather than on traffic.

        /// <summary>Failures tolerated for one presented device code before it is locked out.</summary>
        public const int MaxFailedAttempts = 5;

        /// <summary>
        /// D5. Failures tolerated from ONE SOURCE ADDRESS across all device codes before the burst is
        /// reported as SOFTPOS_ORIGIN_FAILURE_BURST - and, where
        /// <see cref="SoftPosLoginLockoutOptions.EnforceOriginLockout"/> is on, before logins from that
        /// address are refused.
        /// </summary>
        public const int MaxFailedAttemptsPerOrigin = 50;

        /// <summary>
        /// Stable token for the aggregate-burst security event, so an alert rule can match on it
        /// without depending on message wording.
        /// </summary>
        public const string OriginBurstEvent = "SOFTPOS_ORIGIN_FAILURE_BURST";

        public static readonly TimeSpan LockoutWindow = TimeSpan.FromMinutes(15);

        /// <summary>Origin key used when there is no HTTP context to read an address from.</summary>
        public const string UnknownOrigin = "unknown";

        private readonly ITerminalRepository _terminalRepository;
        private readonly ISessionTokenService _sessionTokenService;
        private readonly IClock _clock;
        private readonly IDistributedCache<SoftPosLoginLockoutState> _lockoutCache;
        private readonly MerchantConfigService _merchantConfigService;
        private readonly IHttpContextAccessor? _httpContextAccessor;
        private readonly ILogger<SoftPosLoginService> _logger;
        private readonly SoftPosLoginLockoutOptions _lockoutOptions;

        public SoftPosLoginService(
            ITerminalRepository terminalRepository,
            ISessionTokenService sessionTokenService,
            IClock clock,
            IDistributedCache<SoftPosLoginLockoutState> lockoutCache,
            MerchantConfigService merchantConfigService,
            IHttpContextAccessor? httpContextAccessor,
            ILogger<SoftPosLoginService> logger,
            IOptions<SoftPosLoginLockoutOptions>? lockoutOptions = null)
        {
            _terminalRepository = terminalRepository;
            _sessionTokenService = sessionTokenService;
            _clock = clock;
            _lockoutCache = lockoutCache;
            _merchantConfigService = merchantConfigService;
            _httpContextAccessor = httpContextAccessor;
            _logger = logger;
            _lockoutOptions = lockoutOptions?.Value ?? new SoftPosLoginLockoutOptions();
        }

        public async Task<AuthenticationResultDto> LoginAsync(SoftPosLoginRequestDto input)
        {
            Check.NotNull(input, nameof(input));
            // The device code (SerialNumber) is the SOLE identifier. A SoftPOS device does NOT know its
            // TerminalCode at login (that is back-office data), so TerminalCode is not required here.
            Check.NotNullOrWhiteSpace(input.SerialNumber, nameof(input.SerialNumber));

            var lockoutKey = BuildLockoutKey(input.SerialNumber);
            var originKey = BuildOriginLockoutKey(ResolveOrigin());

            // Lockout gate (checked BEFORE any work; a locked reference never reveals terminal state).
            // Both counters gate, and both gate OUTSIDE the try below, so hammering a locked device code
            // or a locked address does not extend either window.
            var lockoutState = await _lockoutCache.GetAsync(lockoutKey);
            if (lockoutState != null && lockoutState.FailedAttempts >= MaxFailedAttempts)
            {
                _logger.LogWarning("SoftPOS login locked out (too many failed attempts) for a device reference.");
                throw new BusinessException(
                    code: SoftPosLoginErrorCodes.LockedOut,
                    message: "SoftPOS login is temporarily locked due to repeated failures.");
            }

            // D5. The aggregate gate. A guesser gets a fresh per-code budget for every new code it
            // invents, so this is the only counter that sees the walk at all.
            //
            // It always reports. It refuses only where the deployment has declared that the address
            // this service sees is a real per-client value - see SoftPosLoginLockoutOptions.
            var originState = await _lockoutCache.GetAsync(originKey);
            if (originState != null && originState.FailedAttempts >= MaxFailedAttemptsPerOrigin)
            {
                _logger.LogWarning(
                    "{Event}: {FailedAttempts} failed SoftPOS logins from one origin within " +
                    "{WindowMinutes} minutes (limit {Limit}). Someone is walking the device-code space. " +
                    "Enforcement is {Enforcement}.",
                    OriginBurstEvent, originState.FailedAttempts, LockoutWindow.TotalMinutes,
                    MaxFailedAttemptsPerOrigin,
                    _lockoutOptions.EnforceOriginLockout
                        ? "ON - this login is refused"
                        : "OFF - this login proceeds to the per-device checks");

                if (_lockoutOptions.EnforceOriginLockout)
                {
                    throw new BusinessException(
                        code: SoftPosLoginErrorCodes.LockedOut,
                        message: "SoftPOS login is temporarily locked due to repeated failures.");
                }
            }

            try
            {
                // 1. Resolve BY DEVICE CODE. SerialNumber is globally unique per terminal (enforced by
                //    SetSoftPosDeviceCode), so it both identifies and authenticates the device. Fail-closed
                //    if unknown - no terminal carries this device code.
                var terminal = await _terminalRepository.FindAsync(t => t.SerialNumber == input.SerialNumber);
                if (terminal == null)
                {
                    throw new BusinessException(
                        code: SoftPosLoginErrorCodes.DeviceMismatch,
                        message: "Presented device code does not match any provisioned device.");
                }

                // 2. Must be a SoftPOS (a physical terminal may carry a hardware serial; it never logs in here).
                if (!terminal.IsSoftPos)
                {
                    throw new BusinessException(
                        code: SoftPosLoginErrorCodes.NotSoftPos,
                        message: "Terminal is not a SoftPOS terminal.");
                }

                // 2.5. The terminal's companion Actor (MerchantConfiguration) is the source of truth for
                //      "terminal enabled". Reject ONLY a definitely-resolved disabled Actor (fail-CLOSED).
                //      ANY failure to resolve it — not-found OR a gRPC/transport error — fails OPEN (login
                //      proceeds), so a MerchantConfig disruption can never brick every SoftPOS login.
                //
                //      D2: same decision, same code as the two hardware-terminal legs, and the
                //      "no such Actor" branch is no longer silent — see CompanionActorGate.
                var actorStatus = await CompanionActorGate.ResolveAsync(
                    _merchantConfigService, terminal, _logger, stage: "softpos-login");

                if (actorStatus == CompanionActorStatus.Disabled)
                {
                    throw new BusinessException(
                        code: SoftPosLoginErrorCodes.TerminalNotActive,
                        message: "Terminal is disabled and cannot log in.");
                }

                // 3. Match succeeded: issue the SAME session token the physical complete-auth issues,
                //    tagged clientType=SoftPOS.
                var session = await _sessionTokenService.GenerateSessionTokenAsync(
                    terminal.Id,
                    AuthenticationConsts.DefaultSessionExpirationHours,
                    new Dictionary<string, string>
                    {
                        { ClientTypeConsts.ClaimName, ClientTypeConsts.SoftPos }
                    });

                // Clear the failed-attempt counter on success.
                //
                // D5: the DEVICE counter only. The origin counter is deliberately left to drain on its
                // own, because clearing it here would hand an attacker who holds ONE valid device code
                // an unlimited budget: log in, reset the aggregate, resume walking, repeat. That is
                // exactly the insider case the aggregate limit exists for, so a success must not be a
                // reset button for it.
                await _lockoutCache.RemoveAsync(lockoutKey);

                // Resolve the PDV code (best-effort) so the device learns what it is referenced to.
                // A gRPC hiccup must never fail the login - the terminal code is already known.
                string? pdvCode = null;
                try
                {
                    // PdvId became nullable in S2.2: null means "this row is a Host and has no
                    // merchant". The pre-existing Guid.Empty test stays because CreateFlexibleAsync
                    // still substitutes Guid.Empty when a create request omits the PDV, so both
                    // "no merchant" spellings have to be skipped. For a terminal with a real PDV -
                    // which is every SoftPOS that can reach this line - the behaviour is unchanged.
                    if (terminal.PdvId.HasValue && terminal.PdvId.Value != Guid.Empty)
                    {
                        var pdvActor = await _merchantConfigService.GetActorByIdAsync(terminal.PdvId.Value);
                        pdvCode = pdvActor?.Code;
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "SoftPOS login: could not resolve PDV code for terminal {TerminalId}.", terminal.Id);
                }

                _logger.LogInformation("SoftPOS login success for terminal {TerminalId}, session {SessionId}",
                    terminal.Id, session.Id);

                return new AuthenticationResultDto
                {
                    Id = terminal.Id,
                    Success = true,
                    SessionToken = session.Token,
                    ExpiresAt = session.ExpiresAt,
                    Permissions = new List<string>(),
                    TrustLevel = AuthenticationConsts.TrustLevelHigh,
                    AuthenticatedAt = _clock.Now,
                    SessionId = session.Id,
                    NextAction = "READY_FOR_OPERATIONS",
                    // The device logs in with only its device code; return what it is referenced to.
                    TerminalCode = terminal.ExternalTerminalId,
                    PdvCode = pdvCode
                };
            }
            catch (BusinessException bex)
            {
                // Count the failure toward BOTH lockouts, then rethrow the specific code for
                // server-side logging. The controller maps ALL of these to one opaque client response.
                await RegisterFailedAttemptAsync(lockoutKey);
                await RegisterFailedAttemptAsync(originKey);
                _logger.LogWarning("SoftPOS login denied ({Code}) for a terminal reference.", bex.Code);
                throw;
            }
        }

        private static string BuildLockoutKey(string deviceCode) => $"softpos-login-failures:{deviceCode}";

        /// <summary>
        /// D5. The aggregate counter's key. Separate prefix so a device code can never collide with an
        /// address and spend the other's budget.
        /// </summary>
        private static string BuildOriginLockoutKey(string origin) => $"softpos-login-failures:origin:{origin}";

        /// <summary>
        /// The source address, resolved exactly as the endpoint's own rate-limiter partition does
        /// (<c>Connection.RemoteIpAddress</c>, falling back to a single shared bucket). Deliberately
        /// NOT read from <c>X-Forwarded-For</c>: that header is attacker-controlled unless the proxy
        /// chain is configured to strip and rewrite it, and an aggregate limiter keyed on a value the
        /// attacker chooses is worth nothing — they would simply vary it per request.
        /// </summary>
        private string ResolveOrigin()
            => _httpContextAccessor?.HttpContext?.Connection.RemoteIpAddress?.ToString() ?? UnknownOrigin;

        /// <summary>
        /// Counts one failure against <paramref name="lockoutKey"/> within a window anchored at the
        /// FIRST failure.
        ///
        /// The anchor matters. Re-arming AbsoluteExpirationRelativeToNow on every write made this a
        /// SLIDING window, so a counter never drained while failures kept arriving: one bad request
        /// every fourteen minutes held a lockout open indefinitely. For the per-device counter that
        /// let an attacker who knows a real device code keep that one terminal locked out for as long
        /// as they cared to; for the aggregate counter it was the difference between a burst and a
        /// permanent condition. A window that starts when it starts now expires when it expires.
        /// </summary>
        private async Task RegisterFailedAttemptAsync(string lockoutKey)
        {
            var now = _clock.Now;
            var state = await _lockoutCache.GetAsync(lockoutKey);
            var elapsed = TimeSpan.Zero;

            if (state == null)
            {
                state = new SoftPosLoginLockoutState { WindowStartedAt = now };
            }
            else if (state.WindowStartedAt == null)
            {
                // A counter written before this field existed. Adopt now as its anchor and keep the
                // count - a rolling deploy must not silently forgive failures already recorded.
                state.WindowStartedAt = now;
            }
            else
            {
                elapsed = now - state.WindowStartedAt.Value;

                if (elapsed >= LockoutWindow || elapsed < TimeSpan.Zero)
                {
                    // Window served out (or the clock moved backwards): start a fresh one.
                    state = new SoftPosLoginLockoutState { WindowStartedAt = now };
                    elapsed = TimeSpan.Zero;
                }
            }

            state.FailedAttempts++;

            await _lockoutCache.SetAsync(
                lockoutKey,
                state,
                new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = LockoutWindow - elapsed
                });
        }
    }

    /// <summary>Failed-attempt counter for the SoftPOS login lockout (cached per TerminalCode).</summary>
    public class SoftPosLoginLockoutState
    {
        public int FailedAttempts { get; set; }

        /// <summary>
        /// When the current window opened, i.e. when the first failure in it was counted. Null on
        /// counters written before this field existed; RegisterFailedAttemptAsync adopts the current
        /// time as the anchor in that case.
        /// </summary>
        public DateTime? WindowStartedAt { get; set; }
    }
}
