using System;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;
using Volo.Abp.Domain.Entities;

namespace CMIBills.POSAuthentication.AuthChallenges
{
    public abstract class AuthChallengeUpdateDtoBase : IHasConcurrencyStamp
    {
        public Guid TerminalId { get; set; }
        [Required]
        [StringLength(AuthChallengeConsts.ChallengeTypeMaxLength)]
        public string ChallengeType { get; set; } = null!;
        [Required]
        public string ChallengeData { get; set; } = null!;
        [Required]
        public string ResponseData { get; set; } = null!;
        [Required]
        [StringLength(AuthChallengeConsts.StatusMaxLength)]
        public string Status { get; set; } = null!;
        [Required]
        public DateTime ExpiresAt { get; set; }

        public string ConcurrencyStamp { get; set; } = null!;
    }
}