using System;
using System.Collections.Generic;
using System.Linq;

namespace CMIBills.MerchantConfiguration.MenuLines
{
    /// <summary>
    /// The valid payment-mode codes a <c>MenuLine.PaymentModeCode</c> may reference.
    /// These MUST match the <c>PaymentModes.Code</c> values used by the Payment service and by
    /// <c>vw_terminal_configuration2</c> (TPE_PUSH / EXTRACTIVE / DECLARATIVE). A NULL PaymentModeCode
    /// means the line is not mode-gated. Any non-null value that is not in <see cref="All"/> is invalid.
    /// </summary>
    public static class MenuLinePaymentModeCodes
    {
        public const string TpePush = "TPE_PUSH";
        public const string Extractive = "EXTRACTIVE";
        public const string Declarative = "DECLARATIVE";

        public static readonly IReadOnlyList<string> All = new[]
        {
            TpePush,
            Extractive,
            Declarative
        };

        public const int MaxLength = 32;

        /// <summary>
        /// True when the code is NULL/empty (not mode-gated) or one of the known mode codes.
        /// Comparison is ordinal and case-sensitive to match the stored PaymentModes.Code values.
        /// </summary>
        public static bool IsValid(string? code)
        {
            return string.IsNullOrWhiteSpace(code) || All.Contains(code);
        }
    }
}
