using System.Threading.Tasks;

namespace CMIBills.MerchantConfiguration.Services.Authorization
{
    /// <summary>
    /// App-layer gate enforcing the data-driven (PDV × mode) authentication requirement on the
    /// MerchantConfiguration TPE consultation endpoints (extractive billers/bills/forms, declarative
    /// billers-with-bills/forms). MerchantConfiguration does not own the ActorPaymentModes table; it
    /// reads the resolved per-mode requirement from <c>vw_terminal_configuration2</c>
    /// (<c>PaymentModeDto.AuthRequirement</c>), which already implements the Terminal→PDV→Operator
    /// nearest-wins hierarchy. The DECISION is the shared POSAuthClient <c>AuthRequirementEvaluator</c> —
    /// the very same rule Payment's AuthRequirementEnforcer applies — so the two services cannot diverge:
    ///   • TERMINAL leg — clientType baseline from <c>ConditionalAuthorizationOptions</c> (both required in
    ///     every shipped rule): a credential-less call is a hard 401, not a permissive pass-through.
    ///   • USER leg — data-driven: required when the mode's AuthRequirement carries the User flag, and
    ///     ALSO when nothing is configured (<c>null ≡ Both</c>) — an unconfigured row is never more
    ///     permissive than one explicitly set to User/Both.
    /// Throws a non-leaky <c>AuthRequirementNotSatisfied</c> business exception (mapped to HTTP 401).
    /// </summary>
    public interface IConditionalAuthEnforcer
    {
        Task EnsureSatisfiedAsync(string modeCode);
    }
}
