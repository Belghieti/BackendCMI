using System;

namespace CMIBills.POSAuthentication.Services.Dtos.Authentication
{
    /// <summary>
    /// One live session on a terminal, as the back office is allowed to see it.
    ///
    /// <para>
    /// This is a PROJECTION of <c>SessionTokenInfo</c>, and it is a projection on purpose.
    /// <c>SessionTokenInfo</c> carries <c>Token</c> — the session token itself, in clear — along with
    /// its claims, its metadata and the hardware fingerprint. Serialising that object over an HTTP
    /// read would hand every live session token of a terminal to anyone holding the terminal read
    /// permission, which is impersonation, not a listing. The fields below are named one by one so
    /// that adding a field to <c>SessionTokenInfo</c> can never widen this response by accident, and a
    /// test asserts that no property here is ever called token, secret, claim or fingerprint.
    /// </para>
    ///
    /// <para>
    /// There is deliberately no <c>UserId</c> / <c>UserName</c>, which the back-office mock-up asked
    /// for: a POS session belongs to a TERMINAL, not to a user. There is no user identity to report,
    /// and inventing one would be worse than its absence.
    /// </para>
    ///
    /// <para>
    /// Sessions live in the distributed cache, not in a table, so this is "what is live right now" —
    /// not an audit history. A session that has expired or been revoked is already gone from it.
    /// </para>
    /// </summary>
    public class TerminalSessionDto
    {
        /// <summary>Session id. Safe to show and to pass to the revoke endpoint; it is not the token.</summary>
        public Guid Id { get; set; }

        public Guid TerminalId { get; set; }

        /// <summary>Active / Expired / Revoked, as the session service reports it.</summary>
        public string Status { get; set; } = string.Empty;

        /// <summary>
        /// Standard, temporary, … — the KIND of session (maps from <c>SessionTokenInfo.TokenType</c>).
        /// Named SessionType and not TokenType on purpose: no property on this DTO may contain the
        /// word "token", so the test that forbids credential-shaped names needs no exception, and
        /// an exception is exactly where the next leak would fit.
        /// </summary>
        public string SessionType { get; set; } = string.Empty;

        public string Scope { get; set; } = string.Empty;

        /// <summary>When the session was opened.</summary>
        public DateTime OpenedAt { get; set; }

        public DateTime ExpiresAt { get; set; }

        /// <summary>Last time this session was used on a request; null if it never was.</summary>
        public DateTime? LastUsedAt { get; set; }

        public int UsageCount { get; set; }

        /// <summary>IP the session was opened from, when the login recorded one.</summary>
        public string? IpAddress { get; set; }

        public string? UserAgent { get; set; }

        /// <summary>Trust level assigned at login (low / medium / high).</summary>
        public string TrustLevel { get; set; } = string.Empty;

        public bool IsHardwareAuthenticated { get; set; }
    }
}
