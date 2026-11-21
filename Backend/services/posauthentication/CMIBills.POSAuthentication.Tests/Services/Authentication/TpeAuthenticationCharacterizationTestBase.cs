// =====================================================================================================
// Shared harness for the S0.2 CHARACTERIZATION tests around TPEAuthenticationAppService
// (initiate-auth / complete-auth). Contains NO assertions of its own — see
// InitiateAuthenticationCharacterizationTests and CompleteAuthenticationCharacterizationTests.
//
// The tests built on this harness describe behaviour that EXISTS TODAY and are expected to be GREEN.
// A failure means either a real regression or a deliberate change that must be reviewed.
//
// HARNESS NOTES (each of these was established by executing the real production classes):
//
//  1. MerchantConfigService is a CONCRETE ApplicationService with non-virtual methods, so NSubstitute
//     cannot substitute it. A REAL MerchantConfigService is built over a substituted generated gRPC
//     client (which does have a protected parameterless ctor and virtual *Async methods).
//     For GetActorByIdAsync the response's Actor field MUST be non-null, otherwise the service
//     short-circuits to null (fail-open) regardless of how the IObjectMapper is stubbed.
//
//  2. ApplicationService.Logger and ApplicationService.ObjectMapper both resolve through
//     LazyServiceProvider; without it, Logger throws NullReferenceException. ObjectMapper is resolved
//     through the LazyGetService<T>(Func<IServiceProvider,object>) overload, so a naive IObjectMapper
//     substitute on the lazy provider hands back a wrong proxy — a REAL AbpLazyServiceProvider over a
//     small real ServiceProvider is used instead.
//
//  3. SessionTokenService mixes two clocks: Expires comes from IClock.Now, but the descriptor sets no
//     NotBefore/IssuedAt so the JWT handler defaults nbf/iat to the REAL wall clock. A frozen clock
//     more than DefaultSessionExpirationHours (8h) in the past makes CreateToken throw IDX12401 and
//     complete-auth then silently returns the opaque failure DTO. Hence FrozenNow is anchored at the
//     real current UTC time (truncated to whole seconds so DateTime equality assertions are exact).
// =====================================================================================================

using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using CMIBills.MerchantConfiguration;
using CMIBills.POSAuthentication.AuthChallenges;
using CMIBills.POSAuthentication.Authentication;
using CMIBills.POSAuthentication.Grpc.InBound.Servcies;
using CMIBills.POSAuthentication.Services.Dtos.Actors;
using CMIBills.POSAuthentication.Services.Dtos.Authentication;
using CMIBills.POSAuthentication.Terminals;
using CMIBills.POSAuthentication.Tests.TestSupport;
using Grpc.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using NSubstitute;
using Volo.Abp.Caching;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;
using Volo.Abp.ObjectMapping;
using Volo.Abp.Timing;

namespace CMIBills.POSAuthentication.Tests.Services.Authentication
{
    public abstract class TpeAuthenticationCharacterizationTestBase
    {
        protected const string TestSalt = "unit-test-salt";
        protected const string Serial = "SN-001";
        protected const string Mac = "AA:BB:CC:DD:EE:FF";

        /// <summary>Value stored in the Terminal.Imprint column. Deliberately NOT a real imprint:
        /// the login path recomputes and never reads this column.</summary>
        protected const string StoredImprintColumnValue = "ignored";

        /// <summary>Frozen IClock.Now, anchored at real UTC now (see harness note 3), whole seconds.</summary>
        protected static readonly DateTime FrozenNow =
            new DateTime(DateTime.UtcNow.Ticks - (DateTime.UtcNow.Ticks % TimeSpan.TicksPerSecond), DateTimeKind.Utc);

        protected readonly ITerminalRepository Terminals = Substitute.For<ITerminalRepository>();
        protected readonly IAuthChallengeRepository Challenges = Substitute.For<IAuthChallengeRepository>();
        protected readonly IClock Clock = Substitute.For<IClock>();

        protected static CryptographyService RealCrypto()
            => new CryptographyService(
                Substitute.For<ILogger<CryptographyService>>(),
                Options.Create(new HardwareImprintOptions { Version = "v1.0", Salt = TestSalt }));

        /// <summary>
        /// A real MerchantConfigService whose GetActorByIdAsync resolves to an Actor with the given
        /// IsActive, or resolves to null when <paramref name="isActive"/> is null.
        /// </summary>
        protected static MerchantConfigService MerchantConfigWithActor(bool? isActive)
        {
            var client = Substitute.For<MerchantConfigPublic.MerchantConfigPublicClient>();

            var response = new GetActorByIdResponse();
            if (isActive != null)
            {
                response.Actor = new ActorResponse();
            }

            client.GetActorByIdAsync(Arg.Any<GetActorByIdRequest>(), Arg.Any<Metadata>(), Arg.Any<DateTime?>(), Arg.Any<CancellationToken>())
                  .Returns(new AsyncUnaryCall<GetActorByIdResponse>(
                      Task.FromResult(response), Task.FromResult(new Metadata()),
                      () => Status.DefaultSuccess, () => new Metadata(), () => { }));

            var mapper = Substitute.For<IObjectMapper>();
            mapper.Map<ActorResponse, ActorDto>(Arg.Any<ActorResponse>())
                  .Returns(isActive == null ? null! : new ActorDto { IsActive = isActive.Value });

            return new MerchantConfigService(client, Substitute.For<ILogger<MerchantConfigService>>(), mapper);
        }

        /// <summary>A real MerchantConfigService whose gRPC transport is down.</summary>
        protected static MerchantConfigService MerchantConfigUnreachable()
        {
            var client = Substitute.For<MerchantConfigPublic.MerchantConfigPublicClient>();
            client.GetActorByIdAsync(Arg.Any<GetActorByIdRequest>(), Arg.Any<Metadata>(), Arg.Any<DateTime?>(), Arg.Any<CancellationToken>())
                  .Returns(_ => throw new RpcException(new Status(StatusCode.Unavailable, "merchantconfig is down")));

            return new MerchantConfigService(client, Substitute.For<ILogger<MerchantConfigService>>(), Substitute.For<IObjectMapper>());
        }

        /// <summary>
        /// Everything the SUT logged. D2's deliverable is a log line - fail-open is KEPT, and what
        /// changes is that it stops being silent - so the tests need to be able to read one.
        /// </summary>
        protected readonly RecordingLogger Logs = new();

        protected TPEAuthenticationAppService BuildSut(
            ICryptographyService crypto,
            ISessionTokenService sessionTokens,
            MerchantConfigService merchantConfig)
        {
            Clock.Now.Returns(FrozenNow);

            var services = new ServiceCollection();
            services.AddLogging(builder => builder.AddProvider(Logs));
            services.AddSingleton(Substitute.For<IObjectMapper>());
            services.AddSingleton<IGuidGenerator>(SimpleGuidGenerator.Instance);
            var lazy = new AbpLazyServiceProvider(services.BuildServiceProvider());

            var challengeManager = new AuthChallengeManager(Challenges) { LazyServiceProvider = lazy };

            var sut = new TPEAuthenticationAppService(
                Terminals,
                Challenges,
                terminalManager: null!,
                authChallengeManager: challengeManager,
                cryptographyService: crypto,
                sessionTokenService: sessionTokens,
                clock: Clock,
                softPosLoginService: Substitute.For<ISoftPosLoginService>(),
                merchantConfigService: merchantConfig);

            sut.LazyServiceProvider = lazy;

            Challenges.InsertAsync(Arg.Any<AuthChallenge>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                      .Returns(ci => Task.FromResult(ci.Arg<AuthChallenge>()));

            return sut;
        }

        protected static Terminal MakeTerminal(
            string serialNumber = Serial,
            string? macAddress = Mac,
            string publicKey = "",
            bool isSoftPos = false)
            => new Terminal(
                id: Guid.NewGuid(), actorId: Guid.NewGuid(), pdvId: Guid.NewGuid(),
                terminalBrandId: Guid.NewGuid(), terminalModelId: Guid.NewGuid(), terminalOsId: Guid.NewGuid(),
                terminalTypeId: Guid.NewGuid(), terminalCapacityId: Guid.NewGuid(), terminalStatusId: Guid.NewGuid(),
                serialNumber: serialNumber, installationDate: FrozenNow, lastActivity: FrozenNow,
                batteryLevel: 100, signalStrength: 100, temperature: 25.0, uptime: 0,
                lastRebootTime: FrozenNow, configurationHash: "hash", imprint: StoredImprintColumnValue,
                publicKey: publicKey, parentActorId: Guid.NewGuid(), externalTerminalId: "TPE-001",
                macAddress: macAddress)
            { IsSoftPos = isSoftPos };

        protected void GivenTerminal(Terminal terminal)
            => Terminals.GetAsync(terminal.Id, Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(terminal);

        protected void GivenChallenge(AuthChallenge challenge)
            => Challenges.GetAsync(challenge.Id, Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(challenge);

        protected static AuthChallenge MakeChallenge(
            Guid terminalId,
            string challengeData,
            string status = AuthChallengeStatus.Pending,
            DateTime? expiresAt = null)
            => new AuthChallenge(
                Guid.NewGuid(), terminalId, "RSA_SIGNATURE", challengeData, "NON",
                status, expiresAt ?? FrozenNow.AddMinutes(5));

        protected static string SignChallenge(RSA privateKey, string challengeData)
            => Convert.ToBase64String(privateKey.SignData(
                Encoding.UTF8.GetBytes(challengeData), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1));

        protected static SessionTokenService RealSessionTokenService(IClock clock, SessionTokenOptions options)
            => new SessionTokenService(
                Substitute.For<ILogger<SessionTokenService>>(),
                Substitute.For<IDistributedCache<SessionTokenInfo>>(),
                Substitute.For<IDistributedCache<string>>(),
                clock,
                Options.Create(options));

        /// <summary>
        /// Decrypts the 5-segment JWE the SessionTokenService issues. The decryption key is
        /// SHA256(SecretKey); ReadJwtToken alone yields ZERO claims (see CA-03).
        /// </summary>
        protected static JwtSecurityToken DecryptSessionToken(string token, SessionTokenOptions options)
        {
            var handler = new JwtSecurityTokenHandler();
            handler.ValidateToken(token, new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.SecretKey)),
                TokenDecryptionKey = new SymmetricSecurityKey(SHA256.HashData(Encoding.UTF8.GetBytes(options.SecretKey))),
                ValidateIssuer = true,
                ValidIssuer = options.Issuer,
                ValidateAudience = true,
                ValidAudience = options.Audience,
                ValidateLifetime = false
            }, out var validated);

            return (JwtSecurityToken)validated;
        }

        protected static Dictionary<string, object?> DataOf(Volo.Abp.BusinessException ex)
            => ex.Data.Keys.Cast<object>().ToDictionary(k => k.ToString()!, k => (object?)ex.Data[k]);
    }
}
