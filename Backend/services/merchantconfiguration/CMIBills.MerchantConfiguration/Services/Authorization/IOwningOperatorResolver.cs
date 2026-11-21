using System.Threading;
using System.Threading.Tasks;
using CMIBills.MerchantConfiguration.Grpc.InBound.Services;
using CMIBills.POSAuthentication;

namespace CMIBills.MerchantConfiguration.Services.Authorization
{
    /// <summary>
    /// Answers "which merchant is this terminal transacting as" from the terminal's own row, never from the
    /// request body — the rule ADR-006 fixed for the Payment service (Epic 1 / S1.2), applied to the catalogue.
    ///
    /// <para>
    /// The value this returns is the Fatourati <c>AquereurID</c>: the merchant Fatourati bills, AND the first
    /// element of the <c>(AquereurID, TypeCanal, ModeID)</c> triplet that selects the MAC signing secret. While
    /// it came off the query string, a terminal could make this service sign as any merchant that had a key row,
    /// and one terminal's impayés (Payment, derived) and catalogue (here, declared) could name two different
    /// merchants for the same request — which is a defect you can only see by grepping both services' logs.
    /// </para>
    ///
    /// <para>
    /// Chain: <c>terminalCode → Terminal.PdvId → PointsOfServices.ParentActorId → Actors.Code</c>. The declared
    /// code is read only to be compared and logged; whether a disagreement is refused is a per-node switch
    /// (<c>MerchantConfiguration:MultiMerchant:RejectDeprecatedOperatorCodeMismatch</c>, default false), so a
    /// deployed TPE that still sends the field is told nothing changed while the mismatches are counted.
    /// </para>
    ///
    /// <para>
    /// Call it AFTER the role and scope checks the app services already perform (<c>TerminalRoleRules.IsHost</c>
    /// for E8/S8.3, <c>[RequireActorAccess]</c> for the caller's own id): it resolves a merchant for the row
    /// those checks validated, so a box never resolves one and a terminal cannot name another's operator.
    /// </para>
    /// </summary>
    public interface IOwningOperatorResolver
    {
        /// <param name="terminal">The terminal row the caller named, already loaded and already role-checked.</param>
        /// <param name="declaredOperatorCode">The deprecated request field. Compared and logged; never transacted with.</param>
        /// <param name="flow">For the log line: which catalogue call is resolving (billers / bills / forms).</param>
        Task<string> ResolveAsync(
            GetTerminalByCodeResponse terminal,
            string? declaredOperatorCode,
            string flow,
            CancellationToken cancellationToken = default);

        /// <summary>Loads the terminal first. For callers that do not already hold the row (forms).</summary>
        Task<string> ResolveByTerminalCodeAsync(
            string terminalCode,
            string? declaredOperatorCode,
            string flow,
            CancellationToken cancellationToken = default);
    }
}
