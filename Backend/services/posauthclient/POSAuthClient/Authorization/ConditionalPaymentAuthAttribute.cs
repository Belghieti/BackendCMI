using Microsoft.AspNetCore.Authorization;

namespace POSAuthClient.Authorization
{
    /// <summary>
    /// Marks an endpoint as data-driven conditional-payment auth. Presented credentials are validated
    /// (fail-closed) and their claims are populated, but NEITHER the user (Bearer) NOR the terminal
    /// leg is hard-required at the pipeline - the app-layer AuthRequirementEnforcer makes the real
    /// (PDV x mode) decision. The supplied permission is enforced ONLY when a user is authenticated.
    /// Mirrors <see cref="RequireDualAuthAttribute"/>'s shape.
    /// </summary>
    /// <example>
    /// [ConditionalPaymentAuth] - permissive dual auth, no permission
    /// [ConditionalPaymentAuth("Permission.Name")] - permissive dual auth + conditional permission
    /// </example>
    public class ConditionalPaymentAuthAttribute : AuthorizeAttribute
    {
        /// <summary>
        /// Initializes a new instance with the default ConditionalPaymentAuth policy (no permission).
        /// </summary>
        public ConditionalPaymentAuthAttribute() : base()
        {
            Policy = "ConditionalPaymentAuth";
        }

        /// <summary>
        /// Initializes a new instance combining permissive conditional auth with the specified permission.
        /// </summary>
        /// <param name="policy">The permission name enforced only when a user identity is authenticated.</param>
        public ConditionalPaymentAuthAttribute(string policy) : base(policy)
        {
            Policy = !string.IsNullOrEmpty(policy)
                ? $"ConditionalPaymentAuth_{policy}"
                : "ConditionalPaymentAuth";
        }
    }
}
