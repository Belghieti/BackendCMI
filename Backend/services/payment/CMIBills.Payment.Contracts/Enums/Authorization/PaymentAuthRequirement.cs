using System;

namespace CMIBills.Payment.Enums.Authorization
{
    /// <summary>
    /// Authentication required to perform a payment operation for a given (actor / PDV × payment mode).
    /// Stored (nullable) on <c>ActorPaymentMode</c>; a null value means "not configured" and the
    /// enforcer falls back to the legacy clientType rules (ConditionalAuthorizationOptions).
    /// </summary>
    [Flags]
    public enum PaymentAuthRequirement
    {
        /// <summary>No authentication required for this (PDV × mode).</summary>
        None = 0,

        /// <summary>A valid operator (user) identity is required.</summary>
        User = 1,

        /// <summary>A valid terminal (TPE) session is required.</summary>
        Terminal = 2,

        /// <summary>Both operator and terminal identities are required (dual auth).</summary>
        Both = User | Terminal
    }
}
