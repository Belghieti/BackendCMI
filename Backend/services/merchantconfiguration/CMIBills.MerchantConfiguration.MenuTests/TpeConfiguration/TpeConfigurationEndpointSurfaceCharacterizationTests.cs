// ---------------------------------------------------------------------------------------------------
// CHARACTERIZATION TESTS — S0.4 / the HTTP surface of the TPE configuration endpoints.
//
// These tests describe behaviour that ALREADY EXISTS on this branch and are expected to be GREEN.
// A failure means either (a) a REAL REGRESSION, or (b) a DELIBERATE change that must be reviewed and
// deliberately re-baselined here. Do NOT "fix" production to turn one of these green.
//
// Covers B01 (route + [POSAuthorize] + [RequireActorAccess] defaults + return type),
// B02 (RequireActorAccess resolution order and its 403 branches),
// B03 (the backoffice cache-eviction endpoint returns { invalidated: <id> }).
// ---------------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Security.Claims;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using CMIBills.Authentication.POS.Authentication;
using CMIBills.Authentication.POS.Authorization;
using CMIBills.MerchantConfiguration.Controllers;
using CMIBills.MerchantConfiguration.Services.Authorization;
using CMIBills.MerchantConfiguration.Services.Dtos.TerminalConfigurations;
using CMIBills.MerchantConfiguration.TpeConfiguration;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Shouldly;
using Volo.Abp.Http;
using Volo.Abp.Security.Claims;
using Volo.Abp.Users;
using Xunit;

namespace CMIBills.MerchantConfiguration.MenuTests
{
    public class TpeConfigurationEndpointSurfaceCharacterizationTests
    {
        private static readonly Guid TargetTerminal = TpeFixtures.TerminalId;
        private static readonly Guid OtherTerminal = Guid.Parse("5b1f8888-8888-8888-8888-888888888888");

        // =========================================================================================
        // B01 — the read endpoint's route, auth scheme and actor scoping.
        // =========================================================================================

        [Fact]
        public void Characterization_ControllerRoutePrefix_IsApiMerchantconfigurationSlash()
        {
            var route = typeof(TerminalConfigurationController)
                .GetCustomAttribute<RouteAttribute>()
                .ShouldNotBeNull();

            route.Template.ShouldBe("api/merchantconfiguration/");
        }

        [Fact]
        public void Characterization_GetTpeConfiguration_IsASingleGetActionReturningTpeConfigurationDtoUnwrapped()
        {
            var actions = typeof(TerminalConfigurationController)
                .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Where(m => m.GetCustomAttributes<HttpGetAttribute>().Any(a =>
                    a.Template == "{terminalId}/tpe-configuration"))
                .ToList();

            actions.Count.ShouldBe(1);

            var action = actions[0];
            action.Name.ShouldBe(nameof(TerminalConfigurationController.GetConfiguration));

            // Returned directly — no ABP result wrapper, no IActionResult.
            action.ReturnType.ShouldBe(typeof(Task<TpeConfigurationDto>));

            var parameters = action.GetParameters();
            parameters.Length.ShouldBe(1);
            parameters[0].Name.ShouldBe("terminalId");
            parameters[0].ParameterType.ShouldBe(typeof(Guid));
        }

        [Fact]
        public void Characterization_GetTpeConfiguration_IsPosSessionAuthenticatedAndTerminalSelfScoped()
        {
            var action = typeof(TerminalConfigurationController)
                .GetMethod(nameof(TerminalConfigurationController.GetConfiguration))
                .ShouldNotBeNull();

            var posAuthorize = action.GetCustomAttribute<POSAuthorizeAttribute>().ShouldNotBeNull();
            posAuthorize.AuthenticationSchemes.ShouldBe("POSAuth");
            posAuthorize.ShouldBeAssignableTo<AuthorizeAttribute>();
            posAuthorize.Policy.ShouldBeNull();
            posAuthorize.Roles.ShouldBeNull();

            var requireActor = action.GetCustomAttribute<RequireActorAccessAttribute>().ShouldNotBeNull();
            requireActor.ActorIdArgument.ShouldBe("terminalId");
            requireActor.TerminalRule.ShouldBe(TerminalCallerRule.SelfOnly);
            requireActor.EntityKind.ShouldBe(ActorEntityKind.None);
            requireActor.EntityIdArgument.ShouldBe("id");
        }

        [Fact]
        public void Characterization_RequireActorAccess_DefaultsAreTerminalIdSelfOnlyNone()
        {
            var defaults = new RequireActorAccessAttribute();

            defaults.ActorIdArgument.ShouldBe("terminalId");
            defaults.TerminalRule.ShouldBe(TerminalCallerRule.SelfOnly);
            defaults.EntityKind.ShouldBe(ActorEntityKind.None);
            defaults.EntityIdArgument.ShouldBe("id");
            ((int)TerminalCallerRule.SelfOnly).ShouldBe(0);
        }

        [Fact]
        public async Task Characterization_GetConfiguration_DelegatesStraightToTheAppService()
        {
            var appService = Substitute.For<ITerminalConfigurationAppService>();
            var expected = new TpeConfigurationDto { Status = "success" };
            appService.GetTpeConfigurationAsync(TargetTerminal).Returns(_ => Task.FromResult(expected));

            var controller = new TerminalConfigurationController(appService);

            var result = await controller.GetConfiguration(TargetTerminal);

            ReferenceEquals(result, expected).ShouldBeTrue();
            await appService.Received(1).GetTpeConfigurationAsync(TargetTerminal);
        }

        // =========================================================================================
        // B03 — the backoffice cache-eviction endpoint.
        // =========================================================================================

        [Fact]
        public void Characterization_InvalidateConfigCache_IsBearerAuthenticated_NotPosAuthenticated()
        {
            var action = typeof(TerminalConfigurationController)
                .GetMethod(nameof(TerminalConfigurationController.InvalidateConfigCache))
                .ShouldNotBeNull();

            var authorize = action.GetCustomAttribute<AuthorizeAttribute>().ShouldNotBeNull();
            authorize.ShouldNotBeOfType<POSAuthorizeAttribute>();
            authorize.AuthenticationSchemes.ShouldBeNull();   // default scheme, i.e. Bearer
            authorize.Policy.ShouldBeNull();

            action.GetCustomAttribute<IgnoreAntiforgeryTokenAttribute>().ShouldNotBeNull();
            action.GetCustomAttribute<RequireActorAccessAttribute>().ShouldNotBeNull();

            var post = action.GetCustomAttribute<HttpPostAttribute>().ShouldNotBeNull();
            post.Template.ShouldBe("{terminalId}/invalidate-config-cache");
        }

        [Fact]
        public async Task Characterization_InvalidateConfigCache_Returns200WithInvalidatedIdAndPerformsNoConfigRead()
        {
            var appService = Substitute.For<ITerminalConfigurationAppService>();
            var controller = new TerminalConfigurationController(appService);

            var result = await controller.InvalidateConfigCache(TargetTerminal);

            var ok = result.ShouldBeOfType<OkObjectResult>();
            ok.StatusCode.ShouldBe(200);

            var payload = ok.Value.ShouldNotBeNull();
            var property = payload.GetType().GetProperty("invalidated").ShouldNotBeNull();
            property.GetValue(payload).ShouldBe(TargetTerminal);

            JsonSerializer.Serialize(payload, payload.GetType())
                .ShouldBe($"{{\"invalidated\":\"{TargetTerminal}\"}}");

            await appService.Received(1).InvalidateConfigCacheAsync(TargetTerminal);
            await appService.DidNotReceive().GetTpeConfigurationAsync(Arg.Any<Guid>());
        }

        // =========================================================================================
        // B02 — RequireActorAccess resolution order.
        // =========================================================================================

        [Fact]
        public async Task Characterization_RequireActorAccess_SuperAdminRoleBypassesEveryScopeCheck()
        {
            foreach (var role in new[] { "admin", "AdminCMI", "superadmin", "ADMIN" })
            {
                var probe = new FilterProbe(roles: new[] { role });

                // Target a terminal that is NOT the caller's, on a mutating verb — still allowed.
                await probe.RunAsync(OtherTerminal, httpMethod: "POST");

                probe.NextCalled.ShouldBeTrue($"role '{role}' should bypass");
                probe.Context.Result.ShouldBeNull();
                probe.Resolver.ReceivedCalls().ShouldBeEmpty();
            }
        }

        [Fact]
        public async Task Characterization_RequireActorAccess_CmiUserMayReadAnyActorOnGet()
        {
            var probe = new FilterProbe(roles: new[] { "cmiuser" });

            await probe.RunAsync(OtherTerminal, httpMethod: "GET");

            probe.NextCalled.ShouldBeTrue();
            probe.Context.Result.ShouldBeNull();
            probe.Resolver.ReceivedCalls().ShouldBeEmpty();
        }

        [Fact]
        public async Task Characterization_RequireActorAccess_CmiUserReadAcrossDoesNotApplyToNonGetVerbs()
        {
            // POST + cmiuser + no terminal session + no anchors -> denied.
            var probe = new FilterProbe(roles: new[] { "cmiuser" });

            await probe.RunAsync(OtherTerminal, httpMethod: "POST");

            probe.NextCalled.ShouldBeFalse();
            AssertForbidden(probe.Context);
        }

        [Fact]
        public async Task Characterization_RequireActorAccess_TerminalSessionMayReadItsOwnConfiguration()
        {
            var probe = new FilterProbe(callerTerminalId: TargetTerminal);

            await probe.RunAsync(TargetTerminal);

            probe.NextCalled.ShouldBeTrue();
            probe.Context.Result.ShouldBeNull();

            // SelfOnly never needs the ancestry chain.
            await probe.Resolver.DidNotReceive().ResolveAncestryChainAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task Characterization_RequireActorAccess_TerminalSessionIsDeniedAnotherTerminalsConfiguration()
        {
            var probe = new FilterProbe(callerTerminalId: TargetTerminal);

            await probe.RunAsync(OtherTerminal);

            probe.NextCalled.ShouldBeFalse();
            AssertForbidden(probe.Context);
        }

        [Fact]
        public async Task Characterization_RequireActorAccess_CallerWithNoSessionAndNoAnchorsIsDenied()
        {
            var probe = new FilterProbe();

            await probe.RunAsync(TargetTerminal);

            probe.NextCalled.ShouldBeFalse();
            AssertForbidden(probe.Context);

            // Denied before the ancestry chain is even resolved.
            await probe.Resolver.DidNotReceive().ResolveAncestryChainAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task Characterization_RequireActorAccess_BackofficeAnchorIntersectingTheTargetChainIsAllowed()
        {
            var probe = new FilterProbe(
                assignedActorType: "pdv",
                pdvAnchors: new[] { TpeFixtures.PdvActorId });

            probe.Resolver.ResolveAncestryChainAsync(TargetTerminal, Arg.Any<CancellationToken>())
                .Returns((IReadOnlyCollection<Guid>)new[]
                {
                    TargetTerminal, TpeFixtures.PdvActorId, TpeFixtures.OperatorActorId
                });

            await probe.RunAsync(TargetTerminal);

            probe.NextCalled.ShouldBeTrue();
            probe.Context.Result.ShouldBeNull();
        }

        [Fact]
        public async Task Characterization_RequireActorAccess_BackofficeAnchorOutsideTheTargetChainIsDenied()
        {
            var strangerPdv = Guid.Parse("5b1f7777-7777-7777-7777-777777777777");
            var probe = new FilterProbe(
                assignedActorType: "pdv",
                pdvAnchors: new[] { strangerPdv });

            probe.Resolver.ResolveAncestryChainAsync(TargetTerminal, Arg.Any<CancellationToken>())
                .Returns((IReadOnlyCollection<Guid>)new[]
                {
                    TargetTerminal, TpeFixtures.PdvActorId, TpeFixtures.OperatorActorId
                });

            await probe.RunAsync(TargetTerminal);

            probe.NextCalled.ShouldBeFalse();
            AssertForbidden(probe.Context);
        }

        [Fact]
        public async Task Characterization_RequireActorAccess_UnparseableRouteValueSkipsTheActorCheckEntirely()
        {
            var probe = new FilterProbe();

            await probe.RunAsync(targetActorId: null, rawRouteValue: "not-a-guid");

            // No actor id to scope against -> the filter simply calls next(); the endpoint's own
            // [Authorize] / model binding is left to decide.
            probe.NextCalled.ShouldBeTrue();
            probe.Context.Result.ShouldBeNull();
            probe.Resolver.ReceivedCalls().ShouldBeEmpty();
        }

        private static void AssertForbidden(ActionExecutingContext context)
        {
            var result = context.Result.ShouldBeOfType<ObjectResult>();
            result.StatusCode.ShouldBe(StatusCodes.Status403Forbidden);
            result.StatusCode.ShouldBe(403);

            var body = result.Value.ShouldBeOfType<RemoteServiceErrorResponse>();
            body.Error.ShouldNotBeNull();
            body.Error.Message.ShouldBe("You are not authorized to access this actor.");

            // The 403 body is deliberately non-leaky: no actor ids, no reason detail.
            body.Error.Details.ShouldBeNull();
            body.Error.Code.ShouldBeNull();
        }

        /// <summary>
        /// Minimal MVC action-filter harness: builds an <see cref="ActionExecutingContext"/> with the
        /// services <see cref="RequireActorAccessAttribute"/> resolves from
        /// <c>HttpContext.RequestServices</c>, then runs the filter and records whether next() was called.
        /// </summary>
        private sealed class FilterProbe
        {
            public ICurrentUser CurrentUser { get; }
            public IActorAccessResolver Resolver { get; }
            public ActionExecutingContext Context { get; private set; } = null!;
            public bool NextCalled { get; private set; }

            private readonly ClaimsPrincipal _principal;

            public FilterProbe(
                string[]? roles = null,
                Guid? callerTerminalId = null,
                string? assignedActorType = null,
                Guid[]? operatorAnchors = null,
                Guid[]? pdvAnchors = null,
                Guid[]? terminalAnchors = null)
            {
                CurrentUser = Substitute.For<ICurrentUser>();
                CurrentUser.Roles.Returns(roles ?? Array.Empty<string>());

                SetClaim(CallerActorClaims.AssignedActorTypeClaim, assignedActorType);
                SetClaim(CallerActorClaims.OperatorsClaim, Csv(operatorAnchors));
                SetClaim(CallerActorClaims.PdvsClaim, Csv(pdvAnchors));
                SetClaim(CallerActorClaims.TerminalsClaim, Csv(terminalAnchors));

                var claims = new List<Claim>();
                if (callerTerminalId.HasValue)
                {
                    claims.Add(new Claim(POSClaimTypes.TerminalId, callerTerminalId.Value.ToString()));
                }

                _principal = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestScheme"));
                Resolver = Substitute.For<IActorAccessResolver>();
            }

            private void SetClaim(string claimType, string? value)
            {
                CurrentUser.FindClaim(claimType)
                    .Returns(value == null ? null : new Claim(claimType, value));
            }

            private static string? Csv(Guid[]? ids)
                => ids == null || ids.Length == 0 ? null : string.Join(",", ids);

            public async Task RunAsync(Guid? targetActorId, string httpMethod = "GET", string? rawRouteValue = null)
            {
                var principalAccessor = Substitute.For<ICurrentPrincipalAccessor>();
                principalAccessor.Principal.Returns(_principal);

                var services = new ServiceCollection();
                services.AddLogging();
                services.AddSingleton(CurrentUser);
                services.AddSingleton(principalAccessor);
                services.AddSingleton(Resolver);

                var httpContext = new DefaultHttpContext
                {
                    RequestServices = services.BuildServiceProvider()
                };
                httpContext.Request.Method = httpMethod;

                var routeData = new RouteData();
                var actionArguments = new Dictionary<string, object?>();

                if (targetActorId.HasValue)
                {
                    routeData.Values["terminalId"] = targetActorId.Value.ToString();
                    actionArguments["terminalId"] = targetActorId.Value;
                }
                else if (rawRouteValue != null)
                {
                    routeData.Values["terminalId"] = rawRouteValue;
                    actionArguments["terminalId"] = rawRouteValue;
                }

                var actionContext = new ActionContext(httpContext, routeData, new ActionDescriptor());
                var controller = new object();

                Context = new ActionExecutingContext(
                    actionContext,
                    new List<IFilterMetadata>(),
                    actionArguments,
                    controller);

                var attribute = new RequireActorAccessAttribute();

                await attribute.OnActionExecutionAsync(Context, () =>
                {
                    NextCalled = true;
                    return Task.FromResult(new ActionExecutedContext(
                        actionContext, new List<IFilterMetadata>(), controller));
                });
            }
        }
    }
}
