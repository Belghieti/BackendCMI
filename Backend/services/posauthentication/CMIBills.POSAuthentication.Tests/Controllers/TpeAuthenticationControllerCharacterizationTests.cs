// =====================================================================================================
// CHARACTERIZATION TESTS — S0.2, the HTTP surface of enrolment and authentication
// (TPEAuthenticationController: verify-reference, initiate-auth, complete-auth).
//
// These tests describe the behaviour the production code has TODAY. They are expected to be GREEN.
// Behaviour pinned here that is deliberately surprising:
//   * verify-reference turns EVERY BusinessException into HTTP 400 with a three-field body whose
//     `message` is always the generic .NET string, because none of the enrolment failures pass one;
//   * verify-reference does NOT catch non-BusinessException failures (VR-14);
//   * none of the three actions carries [Authorize] — verify-reference is deliberately anonymous, and
//     the other two have their [Authorize] commented out with a "TEMPORAIRE" note (VR-15, CA-15);
//   * initiate-auth and complete-auth return the DTO directly, so a failed authentication is HTTP 200.
//
// A FAILURE HERE MEANS ONE OF TWO THINGS:
//   (a) a real regression at the HTTP boundary, or
//   (b) somebody deliberately changed the behaviour — review the change AND this file together.
// The [Authorize]-absence assertions in particular are a BASELINE, NOT AN ENDORSEMENT: when
// authorization is added they are expected to go red, and must be rewritten consciously.
//
// Covers spec items VR-13, VR-14, VR-15, IA-14, CA-15.
// =====================================================================================================

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using CMIBills.POSAuthentication.Authentication;
using CMIBills.POSAuthentication.Controllers;
using CMIBills.POSAuthentication.Terminals;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Shouldly;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Xunit;

namespace CMIBills.POSAuthentication.Tests.Controllers
{
    public class TpeAuthenticationControllerCharacterizationTests
    {
        private readonly ITPEAuthenticationAppService _authAppService = Substitute.For<ITPEAuthenticationAppService>();
        private readonly ITerminalRepository _terminals = Substitute.For<ITerminalRepository>();
        private readonly ITerminalsAppService _terminalsAppService = Substitute.For<ITerminalsAppService>();

        private TPEAuthenticationController BuildController()
        {
            var services = new ServiceCollection();
            services.AddLogging();

            return new TPEAuthenticationController(_authAppService, _terminals, _terminalsAppService)
            {
                LazyServiceProvider = new AbpLazyServiceProvider(services.BuildServiceProvider())
            };
        }

        private static TerminalVerificationRequestDto VerificationRequest()
            => new()
            {
                TerminalCode = "TPE-001",
                PdvCode = "PDV-1",
                Imprint = "some-imprint",
                PublicKey = "some-key"
            };

        /// <summary>Reads a property off the anonymous object the controller builds for its error body.</summary>
        private static object? Prop(object body, string name)
            => body.GetType().GetProperty(name)?.GetValue(body);

        // -----------------------------------------------------------------------------------------------
        // VR-13 — the verify-reference error contract.
        // -----------------------------------------------------------------------------------------------

        [Fact]
        public async Task Characterization_VerifyReferenceEndpoint_BusinessException_MapsToBadRequestWithErrorMessageDetails()
        {
            var failure = new BusinessException("TERMINAL_NOT_FOUND").WithData("TerminalCode", "TPE-001");
            _terminalsAppService.VerifyTerminalAsync(Arg.Any<TerminalVerificationRequestDto>()).ThrowsAsync(failure);

            var result = await BuildController().VerifyAndUpdateAsync(VerificationRequest());

            var badRequest = result.ShouldBeOfType<BadRequestObjectResult>();
            badRequest.StatusCode.ShouldBe(400);

            var body = badRequest.Value.ShouldNotBeNull();

            // Exactly three fields, named error / message / details.
            body.GetType().GetProperties().Select(p => p.Name).ShouldBe(new[] { "error", "message", "details" });

            Prop(body, "error").ShouldBe("TERMINAL_NOT_FOUND");

            // `message` is bex.Message. Every enrolment failure uses the single-argument BusinessException
            // ctor, which sets Code and leaves Message at the generic .NET default — so the client-visible
            // message carries NO information at all.
            Prop(body, "message").ShouldBe("Exception of type 'Volo.Abp.BusinessException' was thrown.");

            var details = Prop(body, "details").ShouldBeAssignableTo<IDictionary>();
            details!["TerminalCode"].ShouldBe("TPE-001");
        }

        [Fact]
        public async Task Characterization_VerifyReferenceEndpoint_BusinessExceptionWithoutCode_FallsBackToValidationError()
        {
            _terminalsAppService.VerifyTerminalAsync(Arg.Any<TerminalVerificationRequestDto>())
                                .ThrowsAsync(new BusinessException());

            var result = await BuildController().VerifyAndUpdateAsync(VerificationRequest());

            var body = result.ShouldBeOfType<BadRequestObjectResult>().Value.ShouldNotBeNull();
            Prop(body, "error").ShouldBe("VALIDATION_ERROR");
        }

        [Fact]
        public async Task Characterization_VerifyReferenceEndpoint_Success_ReturnsOkCarryingTheTerminalDto()
        {
            var dto = new TerminalDto { ExternalTerminalId = "TPE-001", PublicKey = "NEW-KEY" };
            _terminalsAppService.VerifyTerminalAsync(Arg.Any<TerminalVerificationRequestDto>()).Returns(dto);

            var result = await BuildController().VerifyAndUpdateAsync(VerificationRequest());

            var ok = result.ShouldBeOfType<OkObjectResult>();
            ok.StatusCode.ShouldBe(200);
            ok.Value.ShouldBeSameAs(dto);
        }

        // -----------------------------------------------------------------------------------------------
        // VR-14 — non-BusinessException failures are NOT caught by the action.
        // -----------------------------------------------------------------------------------------------

        [Fact]
        public async Task Characterization_VerifyReferenceEndpoint_NonBusinessException_IsNotCaught_ItPropagates()
        {
            // Only `catch (BusinessException bex)` exists on this action (unlike SoftPosLoginAsync, which
            // also has a generic catch). Anything else reaches ABP's exception filter -> HTTP 500.
            var boom = new InvalidOperationException("boom");
            _terminalsAppService.VerifyTerminalAsync(Arg.Any<TerminalVerificationRequestDto>()).ThrowsAsync(boom);

            var thrown = await Should.ThrowAsync<InvalidOperationException>(
                BuildController().VerifyAndUpdateAsync(VerificationRequest()));

            thrown.ShouldBeSameAs(boom);
        }

        // -----------------------------------------------------------------------------------------------
        // IA-14 — initiate-auth returns the DTO directly and rethrows everything unchanged.
        // -----------------------------------------------------------------------------------------------

        [Fact]
        public async Task Characterization_InitiateAuthEndpoint_ReturnsTheDtoDirectly_NotAnActionResult()
        {
            typeof(TPEAuthenticationController)
                .GetMethod(nameof(TPEAuthenticationController.InitiateAuthenticationAsync))!
                .ReturnType
                .ShouldBe(typeof(Task<AuthenticationInitiationResultDto>));

            var terminalId = Guid.NewGuid();
            var dto = new AuthenticationInitiationResultDto
            {
                ChallengeId = Guid.NewGuid(),
                ChallengeData = "data",
                ChallengeType = "RSA_SIGNATURE",
                ExpiresAt = DateTime.UtcNow
            };
            _authAppService.InitiateAuthenticationAsync(terminalId, Arg.Any<AuthenticationInitiationRequestDto>()).Returns(dto);

            var result = await BuildController().InitiateAuthenticationAsync(terminalId, new AuthenticationInitiationRequestDto
            {
                HardwareImprint = "i",
                ChallengeType = "RSA_SIGNATURE",
                PublicKey = "k",
                RequestTimestamp = DateTime.UtcNow
            });

            result.ShouldBeSameAs(dto);
        }

        [Fact]
        public async Task Characterization_InitiateAuthEndpoint_RethrowsAppServiceExceptionsUnchanged()
        {
            var terminalId = Guid.NewGuid();
            var failure = new BusinessException("INVALID_HARDWARE_IMPRINT").WithData("TerminalId", terminalId);
            _authAppService.InitiateAuthenticationAsync(terminalId, Arg.Any<AuthenticationInitiationRequestDto>()).ThrowsAsync(failure);

            var thrown = await Should.ThrowAsync<BusinessException>(BuildController().InitiateAuthenticationAsync(
                terminalId,
                new AuthenticationInitiationRequestDto
                {
                    HardwareImprint = "i",
                    ChallengeType = "RSA_SIGNATURE",
                    PublicKey = "k",
                    RequestTimestamp = DateTime.UtcNow
                }));

            // Not translated into a response body — the same instance comes back out.
            thrown.ShouldBeSameAs(failure);
            thrown.Code.ShouldBe("INVALID_HARDWARE_IMPRINT");
        }

        [Fact]
        public async Task Characterization_InitiateAuthEndpoint_RethrowsArgumentExceptionsToo()
        {
            var terminalId = Guid.NewGuid();
            var failure = new ArgumentException("Public key must be in PEM format");
            _authAppService.InitiateAuthenticationAsync(terminalId, Arg.Any<AuthenticationInitiationRequestDto>()).ThrowsAsync(failure);

            (await Should.ThrowAsync<ArgumentException>(BuildController().InitiateAuthenticationAsync(
                terminalId,
                new AuthenticationInitiationRequestDto
                {
                    HardwareImprint = "i",
                    ChallengeType = "RSA_SIGNATURE",
                    PublicKey = "k",
                    RequestTimestamp = DateTime.UtcNow
                }))).ShouldBeSameAs(failure);
        }

        // -----------------------------------------------------------------------------------------------
        // CA-15 — complete-auth returns the DTO for BOTH outcomes (so a denial is HTTP 200).
        // -----------------------------------------------------------------------------------------------

        [Fact]
        public async Task Characterization_CompleteAuthEndpoint_ReturnsTheDtoDirectly_ForSuccessAndForFailure()
        {
            typeof(TPEAuthenticationController)
                .GetMethod(nameof(TPEAuthenticationController.CompleteAuthenticationAsync))!
                .ReturnType
                .ShouldBe(typeof(Task<AuthenticationResultDto>));

            var terminalId = Guid.NewGuid();
            var controller = BuildController();
            var input = new AuthenticationCompletionRequestDto
            {
                ChallengeId = Guid.NewGuid(),
                Signature = "sig",
                ResponseTimestamp = DateTime.UtcNow
            };

            var success = new AuthenticationResultDto { Success = true, SessionToken = "t", TrustLevel = "HIGH" };
            _authAppService.CompleteAuthenticationAsync(terminalId, Arg.Any<AuthenticationCompletionRequestDto>()).Returns(success);
            (await controller.CompleteAuthenticationAsync(terminalId, input)).ShouldBeSameAs(success);

            var failure = new AuthenticationResultDto
            {
                Success = false,
                ErrorCode = "AUTHENTICATION_FAILED",
                ErrorMessage = "Authentication process failed",
                TrustLevel = "LOW"
            };
            _authAppService.CompleteAuthenticationAsync(terminalId, Arg.Any<AuthenticationCompletionRequestDto>()).Returns(failure);

            var returned = await controller.CompleteAuthenticationAsync(terminalId, input);

            // The action never converts a denial into a 4xx — the caller gets 200 + Success=false.
            returned.ShouldBeSameAs(failure);
            returned.Success.ShouldBeFalse();
            returned.ErrorCode.ShouldBe("AUTHENTICATION_FAILED");
        }

        [Fact]
        public async Task Characterization_CompleteAuthEndpoint_RethrowsIfTheAppServiceItselfThrows()
        {
            var terminalId = Guid.NewGuid();
            var boom = new InvalidOperationException("boom");
            _authAppService.CompleteAuthenticationAsync(terminalId, Arg.Any<AuthenticationCompletionRequestDto>()).ThrowsAsync(boom);

            (await Should.ThrowAsync<InvalidOperationException>(BuildController().CompleteAuthenticationAsync(
                terminalId,
                new AuthenticationCompletionRequestDto
                {
                    ChallengeId = Guid.NewGuid(),
                    Signature = "sig",
                    ResponseTimestamp = DateTime.UtcNow
                }))).ShouldBeSameAs(boom);
        }

        // -----------------------------------------------------------------------------------------------
        // VR-15 / CA-15 — the authorization and routing surface, asserted structurally.
        // BASELINE, NOT AN ENDORSEMENT.
        // -----------------------------------------------------------------------------------------------

        [Theory]
        [InlineData(nameof(TPEAuthenticationController.VerifyAndUpdateAsync))]
        [InlineData(nameof(TPEAuthenticationController.InitiateAuthenticationAsync))]
        [InlineData(nameof(TPEAuthenticationController.CompleteAuthenticationAsync))]
        public void Characterization_AuthenticationEndpoints_CarryNoAuthorizeAttribute(string actionName)
        {
            var action = typeof(TPEAuthenticationController).GetMethod(actionName)!;

            action.GetCustomAttributes<AuthorizeAttribute>(inherit: true).ShouldBeEmpty();
            action.GetCustomAttributes<AllowAnonymousAttribute>(inherit: true).ShouldBeEmpty();
        }

        [Fact]
        public void Characterization_TpeAuthenticationController_HasNoClassLevelAuthorizeAndIgnoresAntiforgery()
        {
            var controller = typeof(TPEAuthenticationController);

            controller.GetCustomAttributes<AuthorizeAttribute>(inherit: true).ShouldBeEmpty();
            controller.GetCustomAttributes<IgnoreAntiforgeryTokenAttribute>(inherit: true).ShouldNotBeEmpty();

            controller.GetCustomAttribute<RouteAttribute>()!.Template.ShouldBe("api/posauthentication/terminals");
        }

        [Theory]
        [InlineData(nameof(TPEAuthenticationController.VerifyAndUpdateAsync), "verify-reference")]
        [InlineData(nameof(TPEAuthenticationController.InitiateAuthenticationAsync), "{terminalId}/initiate-auth")]
        [InlineData(nameof(TPEAuthenticationController.CompleteAuthenticationAsync), "{terminalId}/complete-auth")]
        public void Characterization_AuthenticationEndpoints_ArePostsOnTheseExactRoutes(string actionName, string expectedRoute)
        {
            var action = typeof(TPEAuthenticationController).GetMethod(actionName)!;

            action.GetCustomAttributes<HttpPostAttribute>().ShouldNotBeEmpty();
            action.GetCustomAttribute<RouteAttribute>()!.Template.ShouldBe(expectedRoute);
        }

        [Fact]
        public void Characterization_VerifyTerminalAsync_IsMarkedRemoteServiceFalse_SoItIsOnlyReachableThroughTheController()
        {
            var method = typeof(TerminalsAppService).GetMethod(nameof(TerminalsAppService.VerifyTerminalAsync))!;

            var remoteService = method.GetCustomAttribute<RemoteServiceAttribute>();
            remoteService.ShouldNotBeNull();
            remoteService!.IsEnabled.ShouldBeFalse();

            // ...and it is deliberately left anonymous, unlike every other TerminalsAppService override.
            method.GetCustomAttributes<AuthorizeAttribute>(inherit: true).ShouldBeEmpty();
        }

        [Theory]
        [InlineData(nameof(TerminalsAppService.GetListAsync))]
        [InlineData(nameof(TerminalsAppService.GetAsync))]
        [InlineData(nameof(TerminalsAppService.CreateAsync))]
        [InlineData(nameof(TerminalsAppService.UpdateAsync))]
        [InlineData(nameof(TerminalsAppService.DeleteAsync))]
        public void Characterization_TheOtherTerminalsAppServiceOverrides_DoCarryAuthorize(string methodName)
        {
            // Contrast case for the test above: only VerifyTerminalAsync is anonymous.
            typeof(TerminalsAppService).GetMethod(methodName)!
                .GetCustomAttributes<AuthorizeAttribute>(inherit: true)
                .ShouldNotBeEmpty();
        }
    }
}
