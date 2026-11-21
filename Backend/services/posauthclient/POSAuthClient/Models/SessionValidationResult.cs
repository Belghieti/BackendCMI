using System;
using System.Collections.Generic;

namespace CMIBills.Authentication.POS.Models
{
    public class SessionValidationResult
    {
        public bool Success { get; set; }
        public string SessionToken { get; set; }
        public DateTime? ExpiresAt { get; set; }
        public List<string> Permissions { get; set; } = new();
        public string ErrorCode { get; set; }
        public string ErrorMessage { get; set; }
        public string TrustLevel { get; set; }
        public DateTime? AuthenticatedAt { get; set; }
        public string SessionId { get; set; }
        public Dictionary<string, string> SessionData { get; set; } = new();
        public string NextAction { get; set; }
    }
}
