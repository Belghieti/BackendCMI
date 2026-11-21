using System;
using System.Collections.Generic;

using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Entities;

namespace CMIBills.POSAuthentication.AuthChallenges
{
    public abstract class AuthChallengeDtoBase : FullAuditedEntityDto<Guid>, IHasConcurrencyStamp
    {
        public Guid TerminalId { get; set; }
        public string ChallengeType { get; set; } = null!;
        public string ChallengeData { get; set; } = null!;
        public string ResponseData { get; set; } = null!;
        public string Status { get; set; } = null!;
        public DateTime ExpiresAt { get; set; }

        public string ConcurrencyStamp { get; set; } = null!;

    }
}