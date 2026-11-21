using System;
using System.Collections.Generic;
using System.Linq;
using Volo.Abp.Users;

namespace CMIBills.POSAuthentication.Services.Authorization
{
    /// <summary>
    /// MULTI-MERCHANT (S3.6). How this service reads a back-office caller's actor scope out of the
    /// token: the super-admin and read-across role names, and the MANAGEMENT anchors.
    ///
    /// <para>
    /// <b>Deliberately a copy, and why.</b> The identical rules live in
    /// <c>CMIBills.MerchantConfiguration.Services.Authorization.CallerActorClaims</c> and in
    /// <c>ActorContextService</c> in the <c>B3G.CMIBills.Shared.Authorization</c> package.
    /// POSAuthentication references <c>B3G.CMIBills.Shared</c> but NOT
    /// <c>B3G.CMIBills.Shared.Authorization</c>, and the Nexus feed is unreachable from the build
    /// environment, so the package cannot be added here. What is shared regardless is the thing that
    /// actually has to agree across services: the <b>claim names</b> and the anchor model. Those are
    /// a wire contract minted by IdentityService, not an implementation detail — the constants below
    /// are their names, and drifting from them would break the token, not just this file. If the
    /// package is ever referenced here, delete this class and use <c>IActorContextService</c>.
    /// </para>
    ///
    /// <para>
    /// <b>Anchor model.</b> The JWT never enumerates descendants: it carries the caller's assignment
    /// anchors, and membership is resolved at check time against locally-owned rows (here, the
    /// Terminals table via <see cref="TerminalActorChain"/>).
    /// </para>
    /// </summary>
    public static class CallerActorClaims
    {
        /// <summary>Roles with unrestricted access. Kept in sync with ActorContextService.IsSuperAdmin.</summary>
        public static readonly string[] SuperAdminRoles = { "admin", "AdminCMI", "superadmin" };

        /// <summary>
        /// CMI back-office roles that may READ across the whole tree but not mutate it. Only
        /// <c>cmiuser</c> today, exactly as in MerchantConfiguration.
        /// </summary>
        public static readonly string[] ReadAcrossRoles = { "cmiuser" };

        // JWT anchor claims (CSV of actor GUIDs) - the same names ActorClaimTypes declares.
        public const string OperatorsClaim = "user_operators";
        public const string PdvsClaim = "user_pdvs";
        public const string TerminalsClaim = "user_terminals";
        public const string AssignedActorTypeClaim = "assigned_actor_type";

        public static bool IsSuperAdmin(ICurrentUser currentUser)
        {
            var roles = currentUser?.Roles ?? Array.Empty<string>();
            return roles.Any(r => SuperAdminRoles.Contains(r, StringComparer.OrdinalIgnoreCase));
        }

        public static bool IsReadAcross(ICurrentUser currentUser)
        {
            var roles = currentUser?.Roles ?? Array.Empty<string>();
            return roles.Any(r => ReadAcrossRoles.Contains(r, StringComparer.OrdinalIgnoreCase));
        }

        /// <summary>
        /// The caller's anchors at their OWN assigned level (<c>assigned_actor_type</c>), not the
        /// up-walked union. Scoping is "your subtree and below": a PDV-assigned user manages their PDV
        /// and its terminals but not the operator above them — the operator id is present in
        /// <c>user_operators</c> so the picker can resolve it, which is not a mandate to act on it.
        /// An unknown or absent assigned type falls back to the union of all three, which is what a
        /// token minted before the claim existed carries.
        /// </summary>
        public static List<Guid> ReadManagementAnchorIds(ICurrentUser currentUser)
        {
            var assignedType = (currentUser?.FindClaimValue(AssignedActorTypeClaim) ?? string.Empty)
                .Trim()
                .ToLowerInvariant();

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
                var csv = currentUser?.FindClaimValue(claimType);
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
