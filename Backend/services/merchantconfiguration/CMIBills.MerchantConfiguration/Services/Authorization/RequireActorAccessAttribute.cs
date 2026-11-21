using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CMIBills.Authentication.POS.Extensions;
using CMIBills.MerchantConfiguration.Bills;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Http;
using Volo.Abp.Security.Claims;
using Volo.Abp.Users;

namespace CMIBills.MerchantConfiguration.Services.Authorization
{
    /// <summary>How a TERMINAL-session caller is scoped relative to the target actor.</summary>
    public enum TerminalCallerRule
    {
        /// <summary>The target actor must equal the caller's own terminal (config endpoints: a terminal reads only ITS config).</summary>
        SelfOnly = 0,

        /// <summary>The target actor must lie within the caller terminal's own chain — its terminal, its PDV, or its
        /// operator (data-by-actor endpoints: a terminal may query bills for itself or its ancestors, never a sibling).</summary>
        WithinChain = 1,

        /// <summary>
        /// MULTI-MERCHANT (E8/S8.3). <see cref="WithinChain"/> PLUS one step DOWN: the target may also be
        /// a merchant standing on the caller's box. A box authenticates and its merchants transact, so a
        /// catalogue read is legitimately made by the box FOR a hosted terminal — a shape
        /// <see cref="WithinChain"/> refuses, because a host's ancestry chain does not contain the rows
        /// hosted on it.
        ///
        /// <para>
        /// A separate enum member on purpose, mirroring the Payment service. Widening
        /// <see cref="WithinChain"/> itself would silently widen every endpoint that uses it; this value
        /// widens only the endpoints that opt in. The hosted set is resolved PER REQUEST from the parent
        /// link, never from the token, so detaching a merchant takes effect on the very next call.
        /// </para>
        /// </summary>
        WithinChainOrHosted = 2,

        /// <summary>
        /// The target is a BILL, and the question is entitlement, not ancestry: is this bill one the
        /// caller terminal's own catalogue contains?
        ///
        /// <para>
        /// The other three rules all ask "is the target actor in my chain?". That question has no answer
        /// for a bill. A bill belongs to a BILLER, and a biller is attached to an operator through the
        /// OPERATOR_BILLER relation, not the actor hierarchy — so a bill's actor is never in a terminal's
        /// Terminal/PDV/Operator chain, and <see cref="SelfOnly"/> compares a terminal's actor id against
        /// a biller's, which cannot match for any terminal, any bill, ever. That is not a strict rule; it
        /// is a closed door, and it is what /declarative/forms/bills/{billId} was behind between
        /// 2026-09-11 and this change.
        /// </para>
        ///
        /// <para>
        /// So this rule asks the catalogue instead, through the same
        /// <c>BillsAppService.GetBillsByActorCoreAsync</c> walk the terminal used to obtain the bill in the
        /// first place. Deliberately the same call and not a second implementation of the rule: a form is
        /// readable exactly when the bill is one the catalogue just handed this terminal, by construction,
        /// with nothing to drift.
        /// </para>
        /// </summary>
        WithinCatalogue = 3
    }

    /// <summary>
    /// Actor-scoped access gate for endpoints whose target is a specific ACTOR (Terminal, PDV, or Operator)
    /// identified by an action argument (default <c>terminalId</c>). Answers "may this caller act on THIS actor?"
    /// It is deliberately an <see cref="IAsyncActionFilter"/> (not an authorization handler): it runs AFTER
    /// model binding, so the bound target id is available; and it runs only for real HTTP requests, so the
    /// in-process/gRPC callers of the same app-service methods are unaffected.
    ///
    /// Resolution order:
    ///   1. SUPER-ADMIN (role admin / AdminCMI / superadmin) — unrestricted bypass (mirrors ActorContextService).
    ///   2. CMI read-across role (cmiuser) — allowed on safe GET reads only.
    ///   3. TERMINAL session (has a <c>terminal_id</c> claim) — scoped per <see cref="TerminalRule"/>:
    ///        SelfOnly    → target == caller terminal;
    ///        WithinChain → target ∈ { caller terminal, its PDV, its operator }.
    ///   4. BACKOFFICE user (no terminal session, holds actor anchors) — the target actor's ancestry chain
    ///        (self + PDV + operator, via <see cref="IActorAccessResolver"/>) must intersect the caller's
    ///        assigned anchors (user_operators / user_pdvs / user_terminals). Anchor model: the JWT never
    ///        enumerates descendants; membership is resolved at check time against locally-owned data.
    ///
    /// A caller that is none of the above (no session, no anchors) is denied (403).
    /// </summary>
    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = false, Inherited = true)]
    public sealed class RequireActorAccessAttribute : Attribute, IAsyncActionFilter
    {
        // Role classification and MANAGEMENT-anchor reading live in CallerActorClaims — the single source of
        // truth shared with the list-scoping IAccessibleActorScopeResolver so the per-item gate and the
        // list scope never drift apart.

        /// <summary>
        /// Name of the action argument (and route value) carrying the target ACTOR id. Defaults to
        /// <c>terminalId</c> (config endpoints); set to <c>entityId</c> / <c>operatorId</c> / <c>actorId</c>
        /// for the bills/PDV-by-actor endpoints. The resolver probes the actor's type, so no type hint is needed.
        /// </summary>
        public string ActorIdArgument { get; set; } = "terminalId";

        /// <summary>
        /// When set, the action argument named by <see cref="ActorIdArgument"/> is a complex input DTO and
        /// this is the name of its Guid property carrying the target actor id (e.g.
        /// <c>CreateAsync(input)</c> → <c>ActorIdArgument = "input", ActorIdProperty = "ActorId"</c>).
        /// Leave null for direct-actor-id endpoints.
        ///
        /// <para>
        /// PORTED from the Payment service's copy of this attribute, which has had it since the scoped-auth
        /// work. Adding it here rather than writing six in-method checks: every CREATE that needs scoping
        /// takes its actor id as a DTO property, and without this the attribute cannot express that. Purely
        /// ADDITIVE — null by default, so every existing usage behaves exactly as before.
        /// </para>
        /// </summary>
        public string? ActorIdProperty { get; set; }

        /// <summary>How a terminal-session caller is scoped. SelfOnly for config; WithinChain for data-by-actor.</summary>
        public TerminalCallerRule TerminalRule { get; set; } = TerminalCallerRule.SelfOnly;

        /// <summary>
        /// Page size for the <see cref="TerminalCallerRule.WithinCatalogue"/> probe. The same ceiling
        /// BillersAppService uses when it materialises a terminal's catalogue, so the gate sees exactly
        /// what the catalogue read sees and a bill cannot be entitled on one path and invisible on the other.
        /// </summary>
        private const int CatalogueProbeSize = 1000;

        /// <summary>
        /// When set (≠ None), the target is a backoffice ENTITY whose PK the route carries in
        /// <see cref="EntityIdArgument"/> — the filter loads it and resolves its actor id (Bill → Biller → ActorId)
        /// before scoping. Leave None for the direct-actor-id endpoints (which use <see cref="ActorIdArgument"/>).
        /// </summary>
        public ActorEntityKind EntityKind { get; set; } = ActorEntityKind.None;

        /// <summary>Action argument holding the backoffice entity's PK when <see cref="EntityKind"/> is set. Default <c>id</c>.</summary>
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

            // Resolve the TARGET actor id — either directly from the id argument (direct-actor endpoints),
            // or by loading the entity whose PK the route carries (backoffice CRUD: {id} is the entity's own
            // key, not an actor id). If neither resolves, there's nothing actor-scoped to enforce — let the
            // endpoint's own [Authorize]/permission checks (and its own 404) stand.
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
                if (TerminalRule == TerminalCallerRule.WithinCatalogue)
                {
                    // The bill id, not the biller actor the resolver produced: entitlement is asked of the
                    // catalogue, and the catalogue is keyed by bill.
                    if (!TryGetGuidArg(context, EntityIdArgument, out var catalogueBillId))
                    {
                        await next().ConfigureAwait(false);
                        return;
                    }

                    var bills = await services.GetRequiredService<IBillsAppService>()
                        .GetBillsByActorCoreAsync(
                            callerTerminalId,
                            "TERMINAL",
                            new PagedAndSortedResultRequestDto { MaxResultCount = CatalogueProbeSize, SkipCount = 0 })
                        .ConfigureAwait(false);

                    if (bills?.Items == null || bills.Items.All(b => b.Id != catalogueBillId))
                    {
                        Deny(context, logger,
                            $"Terminal {callerTerminalId} attempted to read bill {catalogueBillId}, which is not in its catalogue.");
                        return;
                    }
                }
                else if (TerminalRule == TerminalCallerRule.SelfOnly)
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
                    if (raw is string str && Guid.TryParse(str, out var parsed)) { value = parsed; return true; }
                }
            }

            return false;
        }

        private static void Deny(ActionExecutingContext context, ILogger logger, string reason)
        {
            // Full context server-side (audit/forensics); the client gets a single non-leaky 403.
            // Short-circuit by SETTING the result (not throwing): an exception thrown from an action filter
            // maps to 403 for object-returning actions but leaks as 500 for IActionResult-returning ones —
            // a 403 ObjectResult is uniform regardless of return type and keeps ABP's error envelope.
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
