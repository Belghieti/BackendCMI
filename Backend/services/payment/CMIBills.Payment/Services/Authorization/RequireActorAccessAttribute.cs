using System;
using System.Linq;
using System.Threading.Tasks;
using CMIBills.Authentication.POS.Extensions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Volo.Abp.Http;
using Volo.Abp.Security.Claims;
using Volo.Abp.Users;

namespace CMIBills.Payment.Services.Authorization
{
    /// <summary>How a TERMINAL-session caller is scoped relative to the target actor.</summary>
    public enum TerminalCallerRule
    {
        /// <summary>The target actor must equal the caller's own terminal (a terminal reads only ITS config).</summary>
        SelfOnly = 0,

        /// <summary>The target actor must lie within the caller terminal's own chain — its terminal, its PDV, or its
        /// operator (a terminal may query data for itself or its ancestors, never a sibling).</summary>
        WithinChain = 1,

        /// <summary>
        /// MULTI-MERCHANT (E6/S6.4). <see cref="WithinChain"/>, plus one step DOWN: the target may also be
        /// a terminal HOSTED ON the caller — caller-is-parent-of-target.
        ///
        /// <para>
        /// This exists because on a multi-merchant box the token names the BOX and the data belongs to the
        /// merchants standing on it, which are neither the caller nor its ancestors. It is a separate value
        /// rather than a widening of <see cref="WithinChain"/> so that the two existing rules keep their
        /// exact meaning: an endpoint only becomes reachable across the parent link by asking for it.
        /// </para>
        ///
        /// <para>
        /// It grants one level and no more. A hosted row cannot itself be a host — a Host has no PDV and a
        /// Hosted row has one — so there is no chain to walk and nothing recursive to bound.
        /// </para>
        /// </summary>
        WithinChainOrHosted = 2
    }

    /// <summary>
    /// Actor-scoped access gate for endpoints whose target is a specific ACTOR (Terminal, PDV, or Operator).
    /// Answers "may this caller act on THIS actor?" Ported from MerchantConfiguration; identical semantics.
    /// It is deliberately an <see cref="IAsyncActionFilter"/> (not an authorization handler): it runs AFTER
    /// model binding, so the bound target id is available; and it runs only for real HTTP requests, so the
    /// in-process/gRPC callers of the same app-service methods are unaffected (RESOLUTION path stays open).
    ///
    /// Resolution order:
    ///   1. SUPER-ADMIN (role admin / AdminCMI / superadmin) — unrestricted bypass.
    ///   2. CMI read-across role (cmiuser) — allowed on safe GET reads only.
    ///   3. TERMINAL session (has a <c>terminal_id</c> claim) — scoped per <see cref="TerminalRule"/>.
    ///   4. BACKOFFICE user (no terminal session, holds actor anchors) — the target actor's ancestry chain
    ///        must intersect the caller's assigned anchors.
    ///
    /// A caller that is none of the above (no session, no anchors) is denied (403).
    /// </summary>
    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = false, Inherited = true)]
    public sealed class RequireActorAccessAttribute : Attribute, IAsyncActionFilter
    {
        /// <summary>
        /// Name of the action argument (and route value) carrying the target ACTOR id. Defaults to
        /// <c>actorId</c>. For a bare-actor-id endpoint the argument is a Guid; combine with
        /// <see cref="ActorIdProperty"/> to instead read the actor id from a property of an input DTO argument.
        /// </summary>
        public string ActorIdArgument { get; set; } = "actorId";

        /// <summary>
        /// When set, the action argument named by <see cref="ActorIdArgument"/> is a complex input DTO and this
        /// is the name of its Guid property carrying the target actor id (e.g. CreateAsync(input) →
        /// ActorIdArgument = "input", ActorIdProperty = "ActorId"). Leave null for direct-actor-id endpoints.
        /// </summary>
        public string? ActorIdProperty { get; set; }

        /// <summary>How a terminal-session caller is scoped. SelfOnly for config; WithinChain for data-by-actor.</summary>
        public TerminalCallerRule TerminalRule { get; set; } = TerminalCallerRule.SelfOnly;

        /// <summary>
        /// When set (≠ None), the target is an ENTITY whose PK the route carries in
        /// <see cref="EntityIdArgument"/> — the filter loads it and resolves its actor id before scoping.
        /// Leave None for the direct-actor-id endpoints (which use <see cref="ActorIdArgument"/>).
        /// </summary>
        public ActorEntityKind EntityKind { get; set; } = ActorEntityKind.None;

        /// <summary>Action argument holding the entity's PK when <see cref="EntityKind"/> is set. Default <c>id</c>.</summary>
        public string EntityIdArgument { get; set; } = "id";

        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var services = context.HttpContext.RequestServices;
            var logger = services.GetRequiredService<ILogger<RequireActorAccessAttribute>>();
            var currentUser = services.GetRequiredService<ICurrentUser>();

            // (1) Super-admin — full access, no scoping.
            if (CallerActorClaims.IsSuperAdmin(currentUser))
            {
                await next().ConfigureAwait(false);
                return;
            }

            // (2) CMI read-across role on a safe (GET) read — allowed across the whole tree.
            if (HttpMethods.IsGet(context.HttpContext.Request.Method) && CallerActorClaims.IsReadAcross(currentUser))
            {
                await next().ConfigureAwait(false);
                return;
            }

            var resolver = services.GetRequiredService<IActorAccessResolver>();

            // Resolve the TARGET actor id — from the entity PK (EntityKind), the input DTO property
            // (ActorIdProperty), or directly from the id argument. If none resolves, there is nothing
            // actor-scoped to enforce — let the endpoint's own [Authorize]/permission checks stand.
            Guid targetActorId;
            if (EntityKind != ActorEntityKind.None)
            {
                if (!TryGetGuidArg(context, EntityIdArgument, out var entityId))
                {
                    await next().ConfigureAwait(false);
                    return;
                }

                var resolvedActorId = await resolver.ResolveEntityActorIdAsync(EntityKind, entityId).ConfigureAwait(false);
                if (resolvedActorId == null)
                {
                    // Entity not found — not an access decision; let the endpoint return its own 404.
                    await next().ConfigureAwait(false);
                    return;
                }

                targetActorId = resolvedActorId.Value;
            }
            else if (ActorIdProperty != null)
            {
                if (!TryGetGuidFromArgProperty(context, ActorIdArgument, ActorIdProperty, out targetActorId))
                {
                    await next().ConfigureAwait(false);
                    return;
                }
            }
            else if (!TryGetGuidArg(context, ActorIdArgument, out targetActorId))
            {
                await next().ConfigureAwait(false);
                return;
            }

            var principal = services.GetRequiredService<ICurrentPrincipalAccessor>().Principal;

            // (3) Terminal session.
            var callerTerminalRaw = principal?.GetTerminalId();
            if (!string.IsNullOrEmpty(callerTerminalRaw) && Guid.TryParse(callerTerminalRaw, out var callerTerminalId))
            {
                if (TerminalRule == TerminalCallerRule.SelfOnly)
                {
                    if (callerTerminalId != targetActorId)
                    {
                        Deny(context, logger,
                            $"Terminal {callerTerminalId} attempted to access actor {targetActorId} — a terminal may only act on itself.");
                        return;
                    }
                }
                else // WithinChain (+ optionally one step down): the caller's own Operator/PDV/Terminal chain.
                {
                    var callerChain = await resolver.ResolveAncestryChainAsync(callerTerminalId).ConfigureAwait(false);
                    if (!callerChain.Contains(targetActorId))
                    {
                        // WithinChainOrHosted only: the target may also be a merchant standing on this box.
                        // Resolved here and now, never from the token — no token ever names a hosted
                        // terminal, so detaching one takes effect on the very next request.
                        var hostedByCaller = TerminalRule == TerminalCallerRule.WithinChainOrHosted
                            && (await resolver.ResolveHostedTerminalIdsAsync(callerTerminalId).ConfigureAwait(false))
                                .Contains(targetActorId);

                        if (!hostedByCaller)
                        {
                            Deny(context, logger,
                                $"Terminal {callerTerminalId} attempted to access actor {targetActorId} outside its own Operator/PDV/Terminal chain.");
                            return;
                        }
                    }
                }

                await next().ConfigureAwait(false);
                return;
            }

            // (4) Backoffice user -> target actor's ancestry must intersect the caller's MANAGEMENT anchors
            // (their assigned level only — scoping is "your subtree and below", never upward).
            var anchors = CallerActorClaims.ReadManagementAnchorIds(currentUser);
            if (anchors.Count == 0)
            {
                Deny(context, logger,
                    $"Caller has no terminal session and no actor assignment; cannot access actor {targetActorId}.");
                return;
            }

            var targetChain = await resolver.ResolveAncestryChainAsync(targetActorId).ConfigureAwait(false);
            if (!targetChain.Any(anchors.Contains))
            {
                Deny(context, logger,
                    $"User is not assigned to the Operator/PDV/Terminal chain of actor {targetActorId}.");
                return;
            }

            await next().ConfigureAwait(false);
        }

        private static bool TryGetGuidArg(ActionExecutingContext context, string argName, out Guid value)
        {
            // Prefer the model-bound argument (already a Guid); fall back to the raw route value.
            if (context.ActionArguments.TryGetValue(argName, out var arg))
            {
                if (arg is Guid g) { value = g; return true; }
                if (arg is string s && Guid.TryParse(s, out var parsed)) { value = parsed; return true; }
            }

            if (context.RouteData.Values.TryGetValue(argName, out var routeVal)
                && routeVal is string rs && Guid.TryParse(rs, out var routeParsed))
            {
                value = routeParsed;
                return true;
            }

            value = Guid.Empty;
            return false;
        }

        // Reads the target actor id from a property of a complex input DTO argument (Create/Update DTOs carry
        // ActorId directly). Used only when ActorIdProperty is set; direct-actor endpoints use TryGetGuidArg.
        private static bool TryGetGuidFromArgProperty(ActionExecutingContext context, string argName, string propName, out Guid value)
        {
            value = Guid.Empty;
            if (context.ActionArguments.TryGetValue(argName, out var arg) && arg != null)
            {
                var prop = arg.GetType().GetProperty(propName);
                if (prop != null)
                {
                    var raw = prop.GetValue(arg);
                    if (raw is Guid g) { value = g; return true; }
                    if (raw is string s && Guid.TryParse(s, out var parsed)) { value = parsed; return true; }
                }
            }

            return false;
        }

        private static void Deny(ActionExecutingContext context, ILogger logger, string reason)
        {
            // Full context server-side (audit/forensics); the client gets a single non-leaky 403.
            // Short-circuit by SETTING the result (not throwing): a 403 ObjectResult is uniform regardless of
            // return type and keeps ABP's error envelope.
            logger.LogWarning("RequireActorAccess DENIED: {Reason}", reason);
            context.Result = new ObjectResult(
                new RemoteServiceErrorResponse(
                    new RemoteServiceErrorInfo("You are not authorized to access this actor.")))
            {
                StatusCode = StatusCodes.Status403Forbidden
            };
        }
    }
}
