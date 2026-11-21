using System;
using System.Collections.Generic;
using System.Linq;
using Volo.Abp.Users;

namespace CMIBills.Payment.Services.Authorization
{
    /// <summary>
    /// Single source of truth for reading a caller's actor-scoping claims: role classification
    /// (super-admin / read-across) and MANAGEMENT-anchor extraction. Both the per-actor gate
    /// (<see cref="RequireActorAccessAttribute"/>) and the list-scoping resolver
    /// (<see cref="IAccessibleActorScopeResolver"/>) delegate here so the two stay in lock-step —
    /// the anchor model (JWT carries anchors only, descendants resolved at check-time) is defined once.
    /// Ported verbatim from MerchantConfiguration so Payment scoping matches the shipped MC semantics.
    /// </summary>
    public static class CallerActorClaims
    {
        /// <summary>Super-admin role names — kept in sync with ActorContextService.IsSuperAdmin (shared-authorization).</summary>
        public static readonly string[] SuperAdminRoles = { "admin", "AdminCMI", "superadmin" };

        /// <summary>
        /// CMI back-office "read-across" roles: may READ across the whole tree (no actor scope) but not mutate.
        /// Only <c>cmiuser</c> today. AdminOperateur is deliberately NOT here — it is a normal operator-scoped role.
        /// </summary>
        public static readonly string[] ReadAcrossRoles = { "cmiuser" };

        // JWT anchor claims (CSV of actor GUIDs). Same names the SoftPOS picker reads.
        public const string OperatorsClaim = "user_operators";
        public const string PdvsClaim = "user_pdvs";
        public const string TerminalsClaim = "user_terminals";
        public const string AssignedActorTypeClaim = "assigned_actor_type";

        public static bool IsSuperAdmin(ICurrentUser currentUser)
        {
            var roles = currentUser.Roles ?? Array.Empty<string>();
            return roles.Any(r => SuperAdminRoles.Contains(r, StringComparer.OrdinalIgnoreCase));
        }

        public static bool IsReadAcross(ICurrentUser currentUser)
        {
            var roles = currentUser.Roles ?? Array.Empty<string>();
            return roles.Any(r => ReadAcrossRoles.Contains(r, StringComparer.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Management anchors = the caller's assignment at their OWN level only (from <c>assigned_actor_type</c>),
        /// NOT the up-walked ancestor union. Keeps scoping to "your subtree and below": a PDV-assigned user
        /// manages their PDV + its terminals, but NOT the operator above them (the operator is present in the
        /// up-walked user_operators claim purely so the picker/context can resolve it — it is not a mandate to
        /// act on the parent). Unknown/unscoped assigned type falls back to the full union (backward-compatible).
        /// </summary>
        public static List<Guid> ReadManagementAnchorIds(ICurrentUser currentUser)
        {
            var assignedType = (currentUser.FindClaimValue(AssignedActorTypeClaim) ?? string.Empty).Trim().ToLowerInvariant();
            var levelClaim = assignedType switch
            {
                "operator" => OperatorsClaim,
                "pdv" => PdvsClaim,
                "terminal" => TerminalsClaim,
                _ => null
            };

            var claimTypes = levelClaim != null
                ? new[] { levelClaim }
                : new[] { OperatorsClaim, PdvsClaim, TerminalsClaim };

            var anchors = new List<Guid>();
            foreach (var claimType in claimTypes)
            {
                var csv = currentUser.FindClaimValue(claimType);
                if (string.IsNullOrWhiteSpace(csv))
                {
                    continue;
                }

                anchors.AddRange(csv
                    .Split(',')
                    .Select(x => x.Trim())
                    .Where(x => Guid.TryParse(x, out _))
                    .Select(Guid.Parse));
            }

            return anchors;
        }
    }
}
