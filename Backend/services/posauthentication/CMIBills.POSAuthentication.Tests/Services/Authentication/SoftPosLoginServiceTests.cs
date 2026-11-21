using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using CMIBills.POSAuthentication.Authentication;
using CMIBills.POSAuthentication.Terminals;
using CMIBills.POSAuthentication.Tests.TestSupport;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NSubstitute;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Caching;
using Volo.Abp.Timing;
using Xunit;

namespace CMIBills.POSAuthentication.Tests.Services.Authentication
{
    /// <summary>
    /// Characterization tests for the SoftPOS login flow as it exists TODAY.
    ///
    /// The flow is RESOLVE-BY-DEVICE-CODE + MATCH only:
    ///   * <see cref="SoftPosLoginService.LoginAsync"/> looks the terminal up with the predicate
    ///     <c>t =&gt; t.SerialNumber == input.SerialNumber</c>. The device code IS the lookup key, so it
    ///     both identifies and authenticates. <c>TerminalCode</c> on the request is unused.
    ///   * Because the lookup is BY device code, "no such terminal" and "wrong device code" are the
    ///     SAME branch and both surface <see cref="SoftPosLoginErrorCodes.DeviceMismatch"/>. There is
    ///     no longer a TerminalNotFound branch, and no NotActivated branch — a terminal with no
    ///     provisioned device code is simply unreachable by any non-empty presented code.
    ///   * The login path NEVER persists anything (no anonymous binding).
    ///   * Failures are counted toward a per-DEVICE-CODE lockout; the lockout gate itself throws
    ///     OUTSIDE the try, so being locked out does not extend the lockout.
    ///
    /// The MerchantConfigService collaborator is a concrete gRPC facade with no substitutable seam,
    /// so it is supplied as null here. That is deliberate and it exercises a real production path:
    /// the Actor-status check and the PDV-code lookup are both wrapped in catch-all handlers that
    /// fail OPEN, so an unavailable MerchantConfiguration cannot brick SoftPOS login.
    /// </summary>
    public class SoftPosLoginServiceTests
    {
        private readonly ITerminalRepository _terminals = Substitute.For<ITerminalRepository>();
        private readonly ISessionTokenService _sessionTokens = Substitute.For<ISessionTokenService>();
        private readonly IClock _clock = Substitute.For<IClock>();
        private readonly IDistributedCache<SoftPosLoginLockoutState> _lockout =
            Substitute.For<IDistributedCache<SoftPosLoginLockoutState>>();

        /// <summary>
        /// D5. The source address the service sees. Every test runs "from" this one address unless it
        /// says otherwise, which is what makes the aggregate counter observable at all.
        /// </summary>
        private const string ClientIp = "203.0.113.7";

        private readonly IHttpContextAccessor _httpContextAccessor = Substitute.For<IHttpContextAccessor>();

        /// <summary>D5. What the service actually logged, so the burst event can be asserted on.</summary>
        private readonly RecordingLogger _logs = new();

        private SoftPosLoginService _sut;
        private readonly DateTime _now = new DateTime(2026, 3, 4, 10, 30, 0, DateTimeKind.Utc);

        private Dictionary<string, string>? _capturedClaims;
        private Guid _capturedTerminalId;
        private int _capturedExpirationHours;
        private SessionTokenInfo? _issuedSession;

        /// <summary>
        /// EVERY lockout write, in order. D5 made a single failure write TWO counters (the device code's
        /// and the origin's), so a single-value capture can no longer say which one a test is looking at.
        /// </summary>
        private readonly List<LockoutWrite> _lockoutWrites = new();

        public SoftPosLoginServiceTests()
        {
            _clock.Now.Returns(_now);

            GivenClientAddress(ClientIp);

            _lockout
                .When(c => c.SetAsync(
                    Arg.Any<string>(), Arg.Any<SoftPosLoginLockoutState>(), Arg.Any<DistributedCacheEntryOptions>(),
                    Arg.Any<bool?>(), Arg.Any<bool>(), Arg.Any<CancellationToken>()))
                .Do(ci => _lockoutWrites.Add(new LockoutWrite(
                    ci.ArgAt<string>(0),
                    ci.ArgAt<SoftPosLoginLockoutState>(1),
                    ci.ArgAt<DistributedCacheEntryOptions>(2))));

            _sessionTokens
                .GenerateSessionTokenAsync(Arg.Any<Guid>(), Arg.Any<int>(), Arg.Any<Dictionary<string, string>>())
                .Returns(ci =>
                {
                    _capturedTerminalId = ci.Arg<Guid>();
                    _capturedExpirationHours = ci.Arg<int>();
                    _capturedClaims = ci.Arg<Dictionary<string, string>>();
                    _issuedSession = new SessionTokenInfo
                    {
                        Id = Guid.NewGuid(),
                        Token = "jwt-token",
                        TerminalId = _capturedTerminalId,
                        ExpiresAt = _now.AddHours(_capturedExpirationHours)
                    };
                    return Task.FromResult(_issuedSession);
                });

            _sut = BuildSut(enforceOriginLockout: false);
        }

        /// <summary>
        /// D5. Builds the service under one lockout configuration.
        ///
        /// The default is report-only, matching the shipped default: the aggregate counter is keyed on
        /// RemoteIpAddress, which behind the current gateway ingress is the SAME address for every
        /// external caller, so refusing on it would be a fleet-wide denial of service rather than a
        /// brute-force control. Tests that want the refusal ask for it explicitly.
        /// </summary>
        private SoftPosLoginService BuildSut(bool enforceOriginLockout)
            => new(
                _terminals, _sessionTokens, _clock, _lockout,
                null!,
                _httpContextAccessor,
                new RecordingLogger<SoftPosLoginService>(_logs),
                Options.Create(new SoftPosLoginLockoutOptions
                {
                    EnforceOriginLockout = enforceOriginLockout
                }));

        /// <summary>Points the service's origin lookup at one source address.</summary>
        private void GivenClientAddress(string? ip)
        {
            if (ip == null)
            {
                _httpContextAccessor.HttpContext.Returns((HttpContext?)null);
                return;
            }

            var httpContext = new DefaultHttpContext();
            httpContext.Connection.RemoteIpAddress = IPAddress.Parse(ip);
            _httpContextAccessor.HttpContext.Returns(httpContext);
        }

        /// <summary>
        /// Backs the lockout cache with a REAL per-key dictionary. The default substitute answers null
        /// to every GetAsync, which is fine for a single call but cannot express the thing D5 is about:
        /// that distinct guesses land on distinct keys while sharing one aggregate key.
        /// </summary>
        private Dictionary<string, SoftPosLoginLockoutState> GivenLockoutStore()
        {
            var store = new Dictionary<string, SoftPosLoginLockoutState>();

            _lockout.GetAsync(Arg.Any<string>(), Arg.Any<bool?>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                    .Returns(ci => store.TryGetValue(ci.ArgAt<string>(0), out var state) ? state : null);

            _lockout.When(c => c.SetAsync(
                        Arg.Any<string>(), Arg.Any<SoftPosLoginLockoutState>(), Arg.Any<DistributedCacheEntryOptions>(),
                        Arg.Any<bool?>(), Arg.Any<bool>(), Arg.Any<CancellationToken>()))
                    .Do(ci => store[ci.ArgAt<string>(0)] = ci.ArgAt<SoftPosLoginLockoutState>(1));

            _lockout.When(c => c.RemoveAsync(
                        Arg.Any<string>(), Arg.Any<bool?>(), Arg.Any<bool>(), Arg.Any<CancellationToken>()))
                    .Do(ci => store.Remove(ci.ArgAt<string>(0)));

            return store;
        }

        private static Terminal MakeTerminal(string externalId, string serialNumber, bool isSoftPos)
        {
            var terminal = new Terminal(
                id: Guid.NewGuid(), actorId: Guid.NewGuid(), pdvId: Guid.NewGuid(),
                terminalBrandId: Guid.NewGuid(), terminalModelId: Guid.NewGuid(), terminalOsId: Guid.NewGuid(),
                terminalTypeId: Guid.NewGuid(), terminalCapacityId: Guid.NewGuid(), terminalStatusId: Guid.NewGuid(),
                serialNumber: serialNumber, installationDate: DateTime.UtcNow, lastActivity: DateTime.UtcNow,
                batteryLevel: 100, signalStrength: 100, temperature: 25.0, uptime: 0, lastRebootTime: DateTime.UtcNow,
                configurationHash: "hash", imprint: string.Empty, publicKey: string.Empty,
                parentActorId: Guid.NewGuid(), externalTerminalId: externalId);
            terminal.IsSoftPos = isSoftPos;
            return terminal;
        }

        /// <summary>
        /// Stubs the repository so that it HONOURS the predicate the service passes. The old stub
        /// returned the terminal for Arg.Any&lt;Expression&gt;, which made every lookup succeed and hid
        /// the fact that resolution happens by SerialNumber. Compiling the expression is what turns
        /// these into real tests of the match.
        /// </summary>
        private void SetupStoredTerminal(Terminal? terminal)
        {
            _terminals
                .FindAsync(Arg.Any<Expression<Func<Terminal, bool>>>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns<Terminal?>(callInfo =>
                {
                    if (terminal is null)
                    {
                        return null;
                    }

                    var predicate = callInfo.Arg<Expression<Func<Terminal, bool>>>().Compile();
                    return predicate(terminal) ? terminal : null;
                });
        }

        private static SoftPosLoginRequestDto Request(string? code = "REF-1", string sn = "ANDROID-1")
            => new() { TerminalCode = code, SerialNumber = sn };

        private async Task AssertNeverPersists()
        {
            await _terminals.DidNotReceive().UpdateAsync(Arg.Any<Terminal>(), Arg.Any<bool>(), Arg.Any<CancellationToken>());
            await _terminals.DidNotReceive().InsertAsync(Arg.Any<Terminal>(), Arg.Any<bool>(), Arg.Any<CancellationToken>());
        }

        /// <summary>
        /// The DEVICE-CODE lockout write, or null if none happened. Told apart from the origin write by
        /// the key prefix rather than by call order, so a change to the order cannot silently make a
        /// test assert about the wrong counter.
        /// </summary>
        private LockoutWrite? CaptureLockoutWrite()
            => _lockoutWrites.LastOrDefault(w => !w.Key.StartsWith(OriginKeyPrefix, StringComparison.Ordinal));

        /// <summary>D5. The ORIGIN (aggregate) lockout write, or null if none happened.</summary>
        private LockoutWrite? CaptureOriginLockoutWrite()
            => _lockoutWrites.LastOrDefault(w => w.Key.StartsWith(OriginKeyPrefix, StringComparison.Ordinal));

        private const string OriginKeyPrefix = "softpos-login-failures:origin:";

        private sealed record LockoutWrite(string Key, SoftPosLoginLockoutState State, DistributedCacheEntryOptions Options);

        [Fact]
        public async Task MatchingDeviceCode_IssuesSoftPosToken_AndNeverPersists()
        {
            var terminal = MakeTerminal("REF-1", serialNumber: "ANDROID-1", isSoftPos: true);
            SetupStoredTerminal(terminal);

            var result = await _sut.LoginAsync(Request(sn: "ANDROID-1"));

            result.Success.ShouldBeTrue();

            // Every asserted value is produced by production from the terminal entity / its own consts.
            result.Id.ShouldBe(terminal.Id);
            result.SessionToken.ShouldBe(_issuedSession!.Token);
            result.SessionId.ShouldBe(_issuedSession.Id);
            result.ExpiresAt.ShouldBe(_issuedSession.ExpiresAt);
            result.TrustLevel.ShouldBe(AuthenticationConsts.TrustLevelHigh);
            result.NextAction.ShouldBe("READY_FOR_OPERATIONS");
            result.AuthenticatedAt.ShouldBe(_now);
            result.Permissions.ShouldBeEmpty();

            // The device logs in knowing only its device code; the service tells it what it is referenced to.
            result.TerminalCode.ShouldBe(terminal.ExternalTerminalId);

            // PDV code is best-effort over gRPC: with MerchantConfig unavailable it degrades to null
            // instead of failing the login.
            result.PdvCode.ShouldBeNull();

            // The session is minted for the RESOLVED terminal, not for anything the caller supplied.
            _capturedTerminalId.ShouldBe(terminal.Id);
            _capturedExpirationHours.ShouldBe(AuthenticationConsts.DefaultSessionExpirationHours);
            _capturedClaims.ShouldNotBeNull();
            _capturedClaims!.ShouldContainKeyAndValue(ClientTypeConsts.ClaimName, ClientTypeConsts.SoftPos);

            await AssertNeverPersists();

            // Success clears the failed-attempt counter, and never adds to it.
            await _lockout.Received(1).RemoveAsync(Arg.Any<string>(), Arg.Any<bool?>(), Arg.Any<bool>(), Arg.Any<CancellationToken>());
            CaptureLockoutWrite().ShouldBeNull();
        }

        [Fact]
        public async Task LoginIsResolvedByDeviceCodeOnly_TerminalCodeIsIgnored()
        {
            var terminal = MakeTerminal("REF-1", serialNumber: "ANDROID-1", isSoftPos: true);
            SetupStoredTerminal(terminal);

            // A wildly wrong (or absent) TerminalCode changes nothing: the device code is the sole key.
            var withWrongCode = await _sut.LoginAsync(Request(code: "NOT-THE-RIGHT-CODE", sn: "ANDROID-1"));
            var withNoCode = await _sut.LoginAsync(Request(code: null, sn: "ANDROID-1"));

            withWrongCode.Success.ShouldBeTrue();
            withWrongCode.TerminalCode.ShouldBe(terminal.ExternalTerminalId);
            withNoCode.Success.ShouldBeTrue();
            withNoCode.TerminalCode.ShouldBe(terminal.ExternalTerminalId);
        }

        [Fact]
        public async Task UnknownDeviceCode_Denies_AsDeviceMismatch()
        {
            // No terminal at all carries this device code.
            SetupStoredTerminal(null);

            var ex = await Should.ThrowAsync<BusinessException>(_sut.LoginAsync(Request()));

            // NOTE: this used to assert SoftPosLoginErrorCodes.TerminalNotFound. That branch no longer
            // exists — since resolution is BY device code, an unknown code is indistinguishable from a
            // wrong one, which is what makes the endpoint a non-oracle.
            ex.Code.ShouldBe(SoftPosLoginErrorCodes.DeviceMismatch);
            await AssertNeverPersists();
            await _sessionTokens.DidNotReceive()
                .GenerateSessionTokenAsync(Arg.Any<Guid>(), Arg.Any<int>(), Arg.Any<Dictionary<string, string>>());
        }

        [Fact]
        public async Task DeviceMismatch_Denies_AndNeverPersists()
        {
            // A terminal exists, but the presented device code is not the provisioned one.
            var terminal = MakeTerminal("REF-1", serialNumber: "ANDROID-1", isSoftPos: true);
            SetupStoredTerminal(terminal);

            var ex = await Should.ThrowAsync<BusinessException>(_sut.LoginAsync(Request(sn: "ANDROID-2")));

            // Indistinguishable from the unknown-code case: same code, so no enumeration signal.
            ex.Code.ShouldBe(SoftPosLoginErrorCodes.DeviceMismatch);
            await AssertNeverPersists();
            await _sessionTokens.DidNotReceive()
                .GenerateSessionTokenAsync(Arg.Any<Guid>(), Arg.Any<int>(), Arg.Any<Dictionary<string, string>>());
        }

        [Fact]
        public async Task TerminalWithNoProvisionedDeviceCode_IsUnreachable_AndIsNeverBound()
        {
            // Replaces the old NotActivated test: that branch is gone. A terminal whose SerialNumber was
            // never provisioned simply cannot be matched by any presented code, so it is denied — and
            // critically it is NOT bound to the caller's device.
            var terminal = MakeTerminal("REF-1", serialNumber: string.Empty, isSoftPos: true);
            SetupStoredTerminal(terminal);

            var ex = await Should.ThrowAsync<BusinessException>(_sut.LoginAsync(Request(sn: "ANDROID-1")));

            ex.Code.ShouldBe(SoftPosLoginErrorCodes.DeviceMismatch);
            terminal.SerialNumber.ShouldBe(string.Empty);
            await AssertNeverPersists();
            await _sessionTokens.DidNotReceive()
                .GenerateSessionTokenAsync(Arg.Any<Guid>(), Arg.Any<int>(), Arg.Any<Dictionary<string, string>>());
        }

        [Fact]
        public async Task EmptyDeviceCode_IsRejectedBeforeAnyLookupOrLockoutWrite()
        {
            var terminal = MakeTerminal("REF-1", serialNumber: string.Empty, isSoftPos: true);
            SetupStoredTerminal(terminal);

            // Check.NotNullOrWhiteSpace guards the entry point, so an empty code can never match the
            // empty SerialNumber of an unprovisioned terminal.
            var ex = await Should.ThrowAsync<ArgumentException>(_sut.LoginAsync(Request(sn: "   ")));
            ex.ParamName.ShouldBe("SerialNumber");

            await _terminals.DidNotReceive()
                .FindAsync(Arg.Any<Expression<Func<Terminal, bool>>>(), Arg.Any<bool>(), Arg.Any<CancellationToken>());
            CaptureLockoutWrite().ShouldBeNull();
            await AssertNeverPersists();
        }

        [Fact]
        public async Task NonSoftPosTerminal_Denies_EvenWhenTheDeviceCodeMatches()
        {
            var terminal = MakeTerminal("REF-1", serialNumber: "SN-PHYS", isSoftPos: false);
            SetupStoredTerminal(terminal);

            var ex = await Should.ThrowAsync<BusinessException>(_sut.LoginAsync(Request(sn: "SN-PHYS")));

            ex.Code.ShouldBe(SoftPosLoginErrorCodes.NotSoftPos);
            await AssertNeverPersists();
            await _sessionTokens.DidNotReceive()
                .GenerateSessionTokenAsync(Arg.Any<Guid>(), Arg.Any<int>(), Arg.Any<Dictionary<string, string>>());

            // A hardware serial guessed against this endpoint still burns a lockout slot.
            CaptureLockoutWrite()!.State.FailedAttempts.ShouldBe(1);
        }

        [Fact]
        public async Task FailedAttempt_IncrementsLockoutCounter_KeyedByDeviceCode()
        {
            var terminal = MakeTerminal("REF-1", serialNumber: "ANDROID-1", isSoftPos: true);
            SetupStoredTerminal(terminal);

            await Should.ThrowAsync<BusinessException>(_sut.LoginAsync(Request(code: "REF-1", sn: "WRONG")));

            var write = CaptureLockoutWrite();
            write.ShouldNotBeNull();

            // Counter starts at 1 (the cache had no prior state).
            write!.State.FailedAttempts.ShouldBe(1);

            // The throttle is keyed by the presented DEVICE CODE, not by the terminal reference — so a
            // guesser cannot spread attempts across terminal codes, and cannot lock out a terminal it
            // does not know the device code of.
            write.Key.ShouldEndWith("WRONG");
            write.Key.ShouldNotContain("REF-1");

            // And the counter is a sliding window, not permanent.
            write.Options.AbsoluteExpirationRelativeToNow.ShouldBe(SoftPosLoginService.LockoutWindow);
        }

        [Fact]
        public async Task FailedAttempt_BuildsOnTheExistingCounter()
        {
            // A FRESH state per read, not one shared instance: since D5 a single failure reads and
            // writes TWO keys, and handing both the same object would have them incrementing each
            // other's count.
            _lockout.GetAsync(Arg.Any<string>(), Arg.Any<bool?>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(_ => new SoftPosLoginLockoutState { FailedAttempts = SoftPosLoginService.MaxFailedAttempts - 1 });
            SetupStoredTerminal(null);

            await Should.ThrowAsync<BusinessException>(_sut.LoginAsync(Request(sn: "GUESS")));

            // One more failure takes it to the threshold, which is what closes the gate on the next call.
            CaptureLockoutWrite()!.State.FailedAttempts.ShouldBe(SoftPosLoginService.MaxFailedAttempts);
        }

        [Fact]
        public async Task WhenLockedOut_DeniesImmediately_WithoutTouchingTerminal_OrExtendingTheLockout()
        {
            _lockout.GetAsync(Arg.Any<string>(), Arg.Any<bool?>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(new SoftPosLoginLockoutState { FailedAttempts = SoftPosLoginService.MaxFailedAttempts });

            var ex = await Should.ThrowAsync<BusinessException>(_sut.LoginAsync(Request()));
            ex.Code.ShouldBe(SoftPosLoginErrorCodes.LockedOut);

            // Locked out => never even looks the terminal up.
            await _terminals.DidNotReceive()
                .FindAsync(Arg.Any<Expression<Func<Terminal, bool>>>(), Arg.Any<bool>(), Arg.Any<CancellationToken>());

            // The gate throws OUTSIDE the try that registers failures, so hammering a locked device code
            // does not push the expiry out — the lockout still drains after LockoutWindow.
            CaptureLockoutWrite().ShouldBeNull();
        }

        // ===================================================================================== D5
        //
        // The per-device-code counter throttles the one thing an attacker would never do. Lookup is
        // match-only, so retrying the SAME wrong code cannot ever start working, and every NEW guess
        // gets a key - and a budget - of its own. What was missing was any limit on the walk itself.

        /// <summary>
        /// THE defect, demonstrated rather than described. Twelve DISTINCT guesses from one address:
        /// every one of them leaves its own device counter sitting at 1 (so the per-code lockout has
        /// stopped nothing at all), while the aggregate counter is the only thing in the system that
        /// has noticed twelve failures happened.
        /// </summary>
        [Fact]
        public async Task DistinctGuesses_EachGetTheirOwnDeviceBudget_ButShareOneOriginBudget()
        {
            var store = GivenLockoutStore();
            SetupStoredTerminal(null);

            const int guesses = 12;
            for (var i = 0; i < guesses; i++)
            {
                await Should.ThrowAsync<BusinessException>(_sut.LoginAsync(Request(sn: $"GUESS-{i}")));
            }

            var deviceCounters = store
                .Where(e => !e.Key.StartsWith(OriginKeyPrefix, StringComparison.Ordinal))
                .ToList();

            // One key per guess, and not one of them ever reaches the 5-attempt threshold.
            deviceCounters.Count.ShouldBe(guesses);
            deviceCounters.ShouldAllBe(e => e.Value.FailedAttempts == 1);
            deviceCounters.ShouldAllBe(e => e.Value.FailedAttempts < SoftPosLoginService.MaxFailedAttempts);

            // The aggregate counter saw every single one of them.
            var originCounters = store
                .Where(e => e.Key.StartsWith(OriginKeyPrefix, StringComparison.Ordinal))
                .ToList();

            originCounters.ShouldHaveSingleItem().Value.FailedAttempts.ShouldBe(guesses);
            originCounters.Single().Key.ShouldEndWith(ClientIp);
        }

        /// <summary>
        /// D5, THE SAFETY PROPERTY. A burst at the aggregate limit is REPORTED, and under the shipped
        /// default it does NOT refuse the login.
        ///
        /// This is the difference between a brute-force control and an outage. The counter is keyed on
        /// RemoteIpAddress; POSAuthentication configures no forwarded-headers middleware and WebGateway
        /// is the sole ingress with a catch-all route, so that address is the GATEWAY's for every
        /// external caller and the "per-origin" bucket is really one global bucket. Refusing on it
        /// would mean any anonymous caller could post fifty bad bodies to this anonymous endpoint and
        /// lock every SoftPOS terminal in the fleet out for fifteen minutes at a time - strictly worse
        /// than the code-space walk the counter exists to catch.
        ///
        /// So the default is: count it, shout about it, do not act on it.
        /// </summary>
        [Fact]
        public async Task ABurstAtTheOriginLimit_IsReported_ButDoesNotRefuseTheLogin_ByDefault()
        {
            var store = GivenLockoutStore();
            store[OriginKeyPrefix + ClientIp] =
                new SoftPosLoginLockoutState { FailedAttempts = SoftPosLoginService.MaxFailedAttemptsPerOrigin };

            var terminal = MakeTerminal("REF-1", serialNumber: "ANDROID-1", isSoftPos: true);
            SetupStoredTerminal(terminal);

            // A legitimate terminal behind the same gateway address as the guesser. It still logs in.
            var result = await _sut.LoginAsync(Request(sn: "ANDROID-1"));

            result.Success.ShouldBeTrue();
            result.SessionToken.ShouldNotBeNullOrWhiteSpace();

            // ...and the burst was not swallowed: it is on the record under a stable, alertable token.
            _logs.Warnings.ShouldContain(w => w.Message.Contains(SoftPosLoginService.OriginBurstEvent));
            _logs.Warnings.ShouldContain(w => w.Message.Contains("OFF"));
        }

        /// <summary>
        /// The same burst, for a caller that is NOT a known terminal, still gets the ordinary
        /// device-mismatch answer rather than a lockout - i.e. the aggregate counter has not quietly
        /// become the thing that decides the outcome.
        /// </summary>
        [Fact]
        public async Task ABurstAtTheOriginLimit_StillAnswersDeviceMismatch_NotLockedOut_ByDefault()
        {
            var store = GivenLockoutStore();
            store[OriginKeyPrefix + ClientIp] =
                new SoftPosLoginLockoutState { FailedAttempts = SoftPosLoginService.MaxFailedAttemptsPerOrigin };

            SetupStoredTerminal(null);

            var ex = await Should.ThrowAsync<BusinessException>(_sut.LoginAsync(Request(sn: "NEVER-SEEN-BEFORE")));

            ex.Code.ShouldBe(SoftPosLoginErrorCodes.DeviceMismatch);

            // The lookup ran, because nothing gated ahead of it.
            await _terminals.Received()
                .FindAsync(Arg.Any<Expression<Func<Terminal, bool>>>(), Arg.Any<bool>(), Arg.Any<CancellationToken>());
        }

        /// <summary>
        /// And where the deployment has declared the origin partition real - forwarded headers wired up
        /// with an explicit proxy list - the aggregate counter DOES gate, before the terminal table is
        /// touched at all. Same shape as the per-device gate, so a locked origin reveals nothing about
        /// any terminal either.
        ///
        /// This test is what the option buys: enforcement is one setting away, and it is covered.
        /// </summary>
        [Fact]
        public async Task WithEnforcementEnabled_WalkingTheCodeSpace_IsStoppedAtTheOriginLimit()
        {
            _sut = BuildSut(enforceOriginLockout: true);

            var store = GivenLockoutStore();
            store[OriginKeyPrefix + ClientIp] =
                new SoftPosLoginLockoutState { FailedAttempts = SoftPosLoginService.MaxFailedAttemptsPerOrigin };

            SetupStoredTerminal(null);

            // A device code never presented before: its own counter is empty, so ONLY the aggregate
            // limit can refuse this.
            var ex = await Should.ThrowAsync<BusinessException>(_sut.LoginAsync(Request(sn: "NEVER-SEEN-BEFORE")));

            ex.Code.ShouldBe(SoftPosLoginErrorCodes.LockedOut);

            await _terminals.DidNotReceive()
                .FindAsync(Arg.Any<Expression<Func<Terminal, bool>>>(), Arg.Any<bool>(), Arg.Any<CancellationToken>());

            // Refused OUTSIDE the failure-counting try, so hammering a locked origin does not push its
            // expiry out either.
            _lockoutWrites.ShouldBeEmpty();
        }

        /// <summary>
        /// The shipped default is report-only. Pinned as its own test because this single boolean is
        /// what separates "we can see the walk" from "anyone can turn this endpoint into a fleet-wide
        /// outage", and a careless default flip should break a test rather than a country.
        /// </summary>
        [Fact]
        public void OriginLockoutEnforcement_IsOffByDefault()
        {
            new SoftPosLoginLockoutOptions().EnforceOriginLockout.ShouldBeFalse();
        }

        /// <summary>
        /// One failure feeds BOTH counters, and they are separate keys: the device budget cannot be
        /// spent by the origin's traffic and vice versa.
        /// </summary>
        [Fact]
        public async Task EveryFailure_CountsAgainstTheDeviceCodeAndTheOrigin()
        {
            SetupStoredTerminal(null);

            await Should.ThrowAsync<BusinessException>(_sut.LoginAsync(Request(sn: "WRONG")));

            var device = CaptureLockoutWrite().ShouldNotBeNull();
            var origin = CaptureOriginLockoutWrite().ShouldNotBeNull();

            device.Key.ShouldEndWith("WRONG");
            device.State.FailedAttempts.ShouldBe(1);

            origin.Key.ShouldEndWith(ClientIp);
            origin.State.FailedAttempts.ShouldBe(1);

            // Different keys, so neither counter can be starved or reset by the other.
            origin.Key.ShouldNotBe(device.Key);
            origin.Key.ShouldNotContain("WRONG");

            // Same window as the device counter, and on the FIRST failure it is the full window.
            origin.Options.AbsoluteExpirationRelativeToNow.ShouldBe(SoftPosLoginService.LockoutWindow);
        }

        /// <summary>
        /// The window is anchored at the FIRST failure, so it drains on schedule no matter how many
        /// failures arrive inside it.
        ///
        /// This used to re-arm AbsoluteExpirationRelativeToNow on every write, which made the lockout a
        /// SLIDING window that never expired while failures kept coming: one bad request every
        /// fourteen minutes held a counter open indefinitely. On the per-device counter that let anyone
        /// who knows a real device code keep that terminal locked out at will - a targeted denial of
        /// service for the price of one request every quarter of an hour.
        /// </summary>
        [Fact]
        public async Task TheLockoutWindow_IsAnchoredAtTheFirstFailure_AndIsNotPushedOutByLaterOnes()
        {
            GivenLockoutStore();
            SetupStoredTerminal(null);

            await Should.ThrowAsync<BusinessException>(_sut.LoginAsync(Request(sn: "WRONG")));

            CaptureLockoutWrite().ShouldNotBeNull()
                .Options.AbsoluteExpirationRelativeToNow.ShouldBe(SoftPosLoginService.LockoutWindow);

            // Ten minutes into the fifteen-minute window, another failure arrives.
            _clock.Now.Returns(_now.AddMinutes(10));

            await Should.ThrowAsync<BusinessException>(_sut.LoginAsync(Request(sn: "WRONG")));

            var second = CaptureLockoutWrite().ShouldNotBeNull();

            // It counts...
            second.State.FailedAttempts.ShouldBe(2);

            // ...but it buys no extra time: five minutes left of the original window, not a fresh fifteen.
            second.Options.AbsoluteExpirationRelativeToNow.ShouldBe(TimeSpan.FromMinutes(5));
        }

        /// <summary>
        /// Once the window has actually served out, a later failure opens a fresh one rather than
        /// inheriting a negative remainder (which would be an immediately-expiring, and therefore
        /// useless, counter).
        /// </summary>
        [Fact]
        public async Task AFailureAfterTheWindowHasElapsed_StartsAFreshWindow()
        {
            GivenLockoutStore();
            SetupStoredTerminal(null);

            await Should.ThrowAsync<BusinessException>(_sut.LoginAsync(Request(sn: "WRONG")));

            _clock.Now.Returns(_now.Add(SoftPosLoginService.LockoutWindow).AddMinutes(1));

            await Should.ThrowAsync<BusinessException>(_sut.LoginAsync(Request(sn: "WRONG")));

            var second = CaptureLockoutWrite().ShouldNotBeNull();

            second.State.FailedAttempts.ShouldBe(1);
            second.Options.AbsoluteExpirationRelativeToNow.ShouldBe(SoftPosLoginService.LockoutWindow);
        }

        /// <summary>
        /// A success clears the DEVICE counter and deliberately leaves the ORIGIN counter alone.
        /// Clearing it would hand an attacker who holds one valid device code an unlimited budget:
        /// log in, reset the aggregate, resume walking. The origin window drains on its own instead.
        /// </summary>
        [Fact]
        public async Task ASuccessfulLogin_ClearsTheDeviceCounter_ButNotTheOriginCounter()
        {
            var store = GivenLockoutStore();
            var terminal = MakeTerminal("REF-1", serialNumber: "ANDROID-1", isSoftPos: true);
            SetupStoredTerminal(terminal);

            // Some failures have already accumulated - a few against this very device, more against
            // the address as a whole.
            const string deviceKey = "softpos-login-failures:ANDROID-1";
            store[deviceKey] = new SoftPosLoginLockoutState { FailedAttempts = 3 };
            store[OriginKeyPrefix + ClientIp] = new SoftPosLoginLockoutState { FailedAttempts = 7 };

            var result = await _sut.LoginAsync(Request(sn: "ANDROID-1"));

            result.Success.ShouldBeTrue();
            store.Keys.ShouldNotContain(deviceKey);
            store[OriginKeyPrefix + ClientIp].FailedAttempts.ShouldBe(7);
        }

        /// <summary>
        /// No HTTP context - the shape an in-process or test caller has - still counts, into the
        /// documented shared bucket. It must never silently stop counting.
        /// </summary>
        [Fact]
        public async Task WithNoHttpContext_FailuresStillCountAgainstTheSharedUnknownOrigin()
        {
            GivenClientAddress(null);
            SetupStoredTerminal(null);

            await Should.ThrowAsync<BusinessException>(_sut.LoginAsync(Request(sn: "WRONG")));

            CaptureOriginLockoutWrite().ShouldNotBeNull()
                .Key.ShouldEndWith(SoftPosLoginService.UnknownOrigin);
        }

        /// <summary>
        /// The aggregate limit is deliberately looser than the per-device one: five is "you are
        /// guessing at this device", the origin limit is "something at this address is walking the
        /// space". Making them equal would lock a NAT'd site out on five ordinary failures.
        /// </summary>
        [Fact]
        public void TheOriginLimit_IsLooserThanThePerDeviceLimit()
        {
            SoftPosLoginService.MaxFailedAttemptsPerOrigin
                .ShouldBeGreaterThan(SoftPosLoginService.MaxFailedAttempts);
        }
    }
}
