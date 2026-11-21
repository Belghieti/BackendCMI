using System;
using System.Collections.Generic;

namespace POSAuthClient.Models
{
    /// <summary>
    /// Configuration rules for conditional authorization based on client type.
    /// This enables different client types (SoftPOS, ClassicPOS, etc.) to have
    /// different authorization requirements.
    /// </summary>
    public class ConditionalAuthorizationOptions
    {
        public const string ConfigPath = "ConditionalAuthorization";

        /// <summary>
        /// Get or set whether conditional authorization is enabled.
        /// Default: true. If false, all clients require terminal auth (backward compatible).
        /// </summary>
        public bool Enabled { get; set; } = true;

        /// <summary>
        /// Dictionary of client type rules. Key is clientType claim value, value is the rule.
        /// Example: { "SoftPOS": new ClientTypeRule { RequireTerminalAuth = false, RequireUserAuth = true } }
        /// </summary>
        public Dictionary<string, ClientTypeRule> Rules { get; set; } = new();

        /// <summary>
        /// Default rule to use if clientType claim is missing or not found in Rules.
        /// Fail-safe default: require terminal auth (existing ClassicPOS behavior).
        /// </summary>
        public ClientTypeRule DefaultRule { get; set; } = new()
        {
            RequireUserAuth = true,
            RequireTerminalAuth = true,
            Description = "Default: both user and terminal auth required"
        };

        /// <summary>
        /// Whether to log authorization decisions. Default: true.
        /// </summary>
        public bool AuditLoggingEnabled { get; set; } = true;
    }

    /// <summary>
    /// Authorization rule for a specific client type.
    /// Defines what credentials are required for endpoints using [RequireDualAuth] or [POSAuthorize].
    /// </summary>
    public class ClientTypeRule
    {
        /// <summary>
        /// Whether this client type requires user (Bearer) token authentication.
        /// Default: true.
        /// </summary>
        public bool RequireUserAuth { get; set; } = true;

        /// <summary>
        /// Whether this client type requires terminal (X-Terminal-ID + X-Session-Token) authentication.
        /// Default: true. Set to false for SoftPOS which has no physical terminal.
        /// </summary>
        public bool RequireTerminalAuth { get; set; } = true;

        /// <summary>
        /// Optional description for logging purposes.
        /// </summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>
        /// Returns true if this rule can grant authorization (not requiring missing auth).
        /// If both are false, this rule grants access without auth (dangerous - avoid).
        /// </summary>
        public bool IsValid => RequireUserAuth || RequireTerminalAuth;
    }

    /// <summary>
    /// Result of authorization evaluation for a specific request.
    /// </summary>
    public class AuthorizationDecision
    {
        /// <summary>
        /// Client type from JWT claim (or null if missing).
        /// </summary>
        public string? ClientType { get; set; }

        /// <summary>
        /// Applied rule for this client type.
        /// </summary>
        public ClientTypeRule? AppliedRule { get; set; }

        /// <summary>
        /// Whether user auth is satisfied.
        /// </summary>
        public bool UserAuthSatisfied { get; set; }

        /// <summary>
        /// Whether terminal auth is satisfied.
        /// </summary>
        public bool TerminalAuthSatisfied { get; set; }

        /// <summary>
        /// Whether authorization is granted.
        /// True if all required auth types are satisfied.
        /// </summary>
        public bool IsAuthorized =>
            (AppliedRule == null || !AppliedRule.RequireUserAuth || UserAuthSatisfied) &&
            (AppliedRule == null || !AppliedRule.RequireTerminalAuth || TerminalAuthSatisfied);

        /// <summary>
        /// Reason why authorization was denied (null if authorized).
        /// </summary>
        public string? DenyReason { get; set; }

        /// <summary>
        /// Timestamp of decision.
        /// </summary>
        public DateTime DecisionTime { get; set; } = DateTime.UtcNow;
    }
}
