using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using CMIBills.POSAuthentication.Grpc.InBound.Servcies;
using CMIBills.POSAuthentication.Services.Dtos.MerchantConfig;
using CMIBills.POSAuthentication.Terminals;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Volo.Abp.Http;
using Volo.Abp.Users;

namespace CMIBills.POSAuthentication.Services.Authorization
{
    /// <summary>
    /// MULTI-MERCHANT (S3.6). Actor-scoped access gate for the endpoints whose route names one or
    /// more TERMINALS by internal id. Answers "may this back-office caller act on THIS box?" — the
    /// question <c>[Authorize(permission)]</c> cannot ask, because a permission says what a role may
    /// do, never whose rows it may do it to.
    ///
    /// <para>
    /// <b>Why an action filter and not a check inside the app service.</b> Two reasons, and the second
    /// is the hard one:
    /// </para>
    /// <list type="number">
    ///   <item>
    ///     An <see cref="IAsyncActionFilter"/> runs AFTER model binding, so the bound route ids are
    ///     available — an authorization handler would have to re-parse the route itself.
    ///   </item>
    ///   <item>
    ///     It runs only for real HTTP requests. The app-service methods behind these routes carry
    ///     <c>[RemoteService(false)]</c> and are ordinary in-process methods: anything that called
    ///     them from a terminal, gRPC or event-handler path carries no back-office principal and no
    ///     anchors, so a scope check inside the app service would deny it. That is the same trap the
    ///     permission check avoids by living on the controller, and this gate deliberately lives in
    ///     exactly the same place, for exactly the same reason.
    ///   </item>
    /// </list>
    ///
    /// <para>
    /// <b>Deliberately mirrors</b> <c>MerchantConfiguration.Services.Authorization.RequireActorAccessAttribute</c>
    /// — same resolution order, same anchor model, same non-leaky 403 — with two differences that are
    /// properties of this service rather than choices:
    /// </para>
    /// <list type="bullet">
    ///   <item>
    ///     <b>No terminal-session branch.</b> POSAuthentication runs a single authentication scheme,
    ///     the ABP JwtBearer, and its <c>OnMessageReceived</c> hook explicitly skips the 5-segment JWE
    ///     a POS session token is. A terminal therefore never becomes an authenticated principal here,
    ///     so it cannot reach a <c>[Authorize]</c> controller at all: the only caller shape this gate
    ///     can see is a back-office user.
    ///   </item>
    ///   <item>
    ///     <b>The target is a terminal, not an arbitrary actor.</b> Its chain is resolved from this
    ///     service's own Terminals table by <see cref="TerminalActorChain"/> — no gRPC hop on a
    ///     back-office write path.
    ///   </item>
    /// </list>
    ///
    /// <para>
    /// <b>Every named id is checked, not just the first.</b> On <c>attach</c> the route names two
    /// terminals: the box and the merchant being put on it. Gating only the box would let a user
    /// scoped to operator A take operator B's terminal and attach it to their own hardware — and
    /// attaching is not a cosmetic link: <c>ApplyHostedShapeAsync</c> strips the row's serial,
    /// imprint, SoftPOS flag and ntfy topic on the way in. Both ids are therefore in scope or the
    /// request is refused.
    /// </para>
    /// </summary>
    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = false, Inherited = true)]
    public sealed class RequireTerminalActorAccessAttribute : Attribute, IAsyncActionFilter
    {
        /// <param name="terminalIdArguments">
        /// The action arguments (and route values) carrying the target terminals' internal ids, in the
        /// order they should be checked. Defaults to a single <c>hostId</c>.
        ///
        /// <para>
        /// A name may also be a DOTTED PATH into a bound body — <c>"input.ParentTerminalId"</c> — for
        /// the endpoints whose target terminal arrives in the request body rather than in the route.
        /// Create is one: <c>CreateWithActorAsync</c> names the host it is putting a merchant on
        /// through <c>CreateTerminalWithActorDto.ParentTerminalId</c>, and gating only the route-based
        /// hosting endpoints would leave that write — the same cross-operator write — wide open.
        /// A null property (every Standalone and Host create) is "no target", not "denied".
        /// </para>
        /// </param>
        public RequireTerminalActorAccessAttribute(params string[] terminalIdArguments)
        {
            TerminalIdArguments = terminalIdArguments is { Length: > 0 }
                ? terminalIdArguments
                : new[] { "hostId" };
        }

        /// <summary>The action arguments carrying the target terminals' internal ids.</summary>
        public IReadOnlyList<string> TerminalIdArguments { get; }

        /// <summary>
        /// D4. Action arguments (dotted body paths allowed, same syntax as
        /// <see cref="TerminalIdArguments"/>) carrying a PDV ACTOR id the request writes against.
        ///
        /// <para>
        /// <b>Why a second list rather than the same one.</b> A terminal id names a row in THIS
        /// service's Terminals table, so its chain is resolved locally. A PDV id names an actor that
        /// only MerchantConfiguration knows, and the edge that matters — which operator that merchant
        /// belongs to — lives there. The two are resolved from different places and cannot share a
        /// list without the filter guessing which kind of id it is holding.
        /// </para>
        ///
        /// <para>
        /// <b>The hole this closes.</b> S3.6 gated <c>ParentTerminalId</c> on create, so a user
        /// anchored to operator A could not stand a merchant on operator B's box. It did not gate
        /// <c>PdvId</c>, so the same user holding <c>Terminals.Create</c> could still create a
        /// terminal FOR operator B's merchant — a row that bills to somebody else's PDV, created by
        /// somebody who is not scoped to it. Same horizontal-access family, same route, one field
        /// over.
        /// </para>
        /// </summary>
        public string[] PdvIdArguments { get; set; } = Array.Empty<string>();

        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var services = context.HttpContext.RequestServices;
            var logger = services.GetRequiredService<ILogger<RequireTerminalActorAccessAttribute>>();
            var currentUser = services.GetRequiredService<ICurrentUser>();

            // (1) Super-admin - unrestricted, no scoping.
            if (CallerActorClaims.IsSuperAdmin(currentUser))
            {
                await next().ConfigureAwait(false);
                return;
            }

            // (2) CMI read-across role on a safe (GET) read - allowed across the whole tree. A POST or
            // DELETE falls through to the anchor check even for cmiuser: read-across is not write-across.
            if (HttpMethods.IsGet(context.HttpContext.Request.Method) && CallerActorClaims.IsReadAcross(currentUser))
            {
                await next().ConfigureAwait(false);
                return;
            }

            var anchors = CallerActorClaims.ReadManagementAnchorIds(currentUser);
            if (anchors.Count == 0)
            {
                Deny(context, logger, "Caller holds no actor assignment; cannot act on any terminal.");
                return;
            }

            var repository = services.GetRequiredService<ITerminalRepository>();

            foreach (var argumentName in TerminalIdArguments)
            {
                if (!TryGetGuidArg(context, argumentName, out var terminalId))
                {
                    // Nothing bound under that name - there is no target to scope, so let the endpoint's
                    // own model validation answer rather than inventing a 403.
                    continue;
                }

                // Predicate overload, so the ISoftDelete data filter applies: a deleted row is not
                // "someone else's", it simply is not there.
                var terminal = await repository.FindAsync(t => t.Id == terminalId).ConfigureAwait(false);
                if (terminal == null)
                {
                    // Not an access decision. Let the app service raise its own coded not-found, which
                    // is the answer an in-scope caller would get for the same id.
                    continue;
                }

                var chain = TerminalActorChain.Of(terminal);
                if (!chain.Any(anchors.Contains))
                {
                    Deny(context, logger,
                        $"User is not assigned to the Operator/PDV/Terminal chain of terminal {terminalId} " +
                        $"(route argument '{argumentName}').");
                    return;
                }
            }

            // D4. The PDV half. Runs after the terminal half so the cheap local check answers first
            // and no gRPC call is made for a request that is already refused.
            foreach (var argumentName in PdvIdArguments)
            {
                if (!TryGetGuidArg(context, argumentName, out var pdvId) || pdvId == Guid.Empty)
                {
                    // No merchant named. That is a Host create (PdvId is null by definition) or the
                    // pre-existing "the back office sent no value" drift that TerminalActorChain
                    // already refuses to treat as an id. Nothing to scope either way.
                    continue;
                }

                // The caller's own anchor IS the merchant: a PDV-assigned user creating a terminal for
                // their own PDV. Answered without leaving the process.
                if (anchors.Contains(pdvId))
                {
                    continue;
                }

                var merchantConfig = services.GetRequiredService<MerchantConfigService>();

                PdvCompleteInfo? pdv;
                try
                {
                    pdv = await merchantConfig.GetPdvByIdAsync(pdvId).ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    // An authorization gate that cannot decide must not allow. This costs nothing in
                    // availability terms: the create it guards calls MerchantConfiguration to mint the
                    // terminal's Actor a few lines later, so a request that cannot resolve a PDV could
                    // not have succeeded anyway.
                    logger.LogWarning(ex,
                        "RequireTerminalActorAccess: could not resolve PDV {PdvId} to check the caller's " +
                        "scope; refusing.", pdvId);

                    Deny(context, logger,
                        $"The merchant named by '{argumentName}' could not be resolved, so the caller's " +
                        "scope could not be verified.");
                    return;
                }

                if (pdv == null)
                {
                    // Not an access decision, exactly as for a terminal id that names no row: a PDV
                    // that does not exist is not somebody else's, and a 403 here would tell an
                    // in-scope caller apart from an out-of-scope one on a value neither of them owns.
                    continue;
                }

                // The merchant's own chain, resolved where it lives. ParentActorId is the operator the
                // PDV hangs off - the only id that distinguishes operator A's merchants from B's.
                if (!anchors.Contains(pdv.ActorId) && !anchors.Contains(pdv.ParentActorId))
                {
                    Deny(context, logger,
                        $"User is not assigned to the Operator/PDV chain of merchant {pdvId} " +
                        $"(argument '{argumentName}').");
                    return;
                }
            }

            await next().ConfigureAwait(false);
        }

        private static bool TryGetGuidArg(ActionExecutingContext context, string argumentName, out Guid value)
        {
            value = Guid.Empty;

            // A target carried INSIDE a bound body ("input.ParentTerminalId"), not as its own route id.
            var separator = argumentName.IndexOf('.');
            if (separator > 0)
            {
                return context.ActionArguments.TryGetValue(argumentName.Substring(0, separator), out var body)
                       && TryReadGuidProperty(body, argumentName.Substring(separator + 1), out value);
            }

            // Prefer the model-bound argument (already a Guid); fall back to the raw route value.
            if (context.ActionArguments.TryGetValue(argumentName, out var arg))
            {
                if (arg is Guid g) { value = g; return true; }
                if (arg is string s && Guid.TryParse(s, out var parsed)) { value = parsed; return true; }
            }

            if (context.RouteData.Values.TryGetValue(argumentName, out var routeValue)
                && routeValue is string rs && Guid.TryParse(rs, out var routeParsed))
            {
                value = routeParsed;
                return true;
            }

            return false;
        }

        /// <summary>
        /// Walks a dotted property path on a bound body and reads a Guid off the end of it.
        /// Returns false — "there is no target here" — for a missing body, a path that does not exist
        /// on the bound type, and a null value. That last case is the ordinary one: on
        /// <c>CreateWithActorAsync</c> a null <c>ParentTerminalId</c> IS the Standalone/Host request,
        /// which this gate must leave exactly as it was.
        /// </summary>
        private static bool TryReadGuidProperty(object? body, string propertyPath, out Guid value)
        {
            value = Guid.Empty;

            var current = body;
            foreach (var segment in propertyPath.Split('.'))
            {
                if (current == null)
                {
                    return false;
                }

                var property = current.GetType()
                    .GetProperty(segment, BindingFlags.Public | BindingFlags.Instance);

                if (property == null)
                {
                    return false;
                }

                current = property.GetValue(current);
            }

            switch (current)
            {
                // A Guid? that has a value arrives here boxed as a plain Guid.
                case Guid g:
                    value = g;
                    return true;
                case string s when Guid.TryParse(s, out var parsed):
                    value = parsed;
                    return true;
                default:
                    return false;
            }
        }

        private static void Deny(ActionExecutingContext context, ILogger logger, string reason)
        {
            // Full context server-side; the client gets one non-leaky 403 that says nothing about
            // whether the terminal exists. Short-circuit by SETTING the result rather than throwing:
            // an exception from an action filter maps to 403 for object-returning actions but surfaces
            // as 500 for IActionResult-returning ones.
            logger.LogWarning("RequireTerminalActorAccess DENIED: {Reason}", reason);

            context.Result = new ObjectResult(
                new RemoteServiceErrorResponse(
                    new RemoteServiceErrorInfo("You are not authorized to access this terminal.")))
            {
                StatusCode = StatusCodes.Status403Forbidden
            };
        }
    }
}
