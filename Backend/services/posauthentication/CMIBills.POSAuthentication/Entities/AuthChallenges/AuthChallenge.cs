using System;
using System.Linq;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;
using JetBrains.Annotations;
using Volo.Abp.Domain.Entities;

using Volo.Abp;

namespace CMIBills.POSAuthentication.AuthChallenges
{
    public abstract class AuthChallengeBase : FullAuditedEntity<Guid>, IMultiTenant, IHasConcurrencyStamp
    {
        public virtual Guid? TenantId { get; set; }

        public virtual Guid TerminalId { get; set; }

        [NotNull]
        public virtual string ChallengeType { get; set; }

        [NotNull]
        public virtual string ChallengeData { get; set; }

        [NotNull]
        public virtual string ResponseData { get; set; }

        [NotNull]
        public virtual string Status { get; set; }

        public virtual DateTime ExpiresAt { get; set; }

        public string ConcurrencyStamp { get; set; }

        protected AuthChallengeBase()
        {

        }

        public AuthChallengeBase(Guid id, Guid terminalId, string challengeType, string challengeData, string responseData, string status, DateTime expiresAt)
        {
            ConcurrencyStamp = Guid.NewGuid().ToString("N");
            Id = id;
            Check.NotNull(challengeType, nameof(challengeType));
            Check.Length(challengeType, nameof(challengeType), AuthChallengeConsts.ChallengeTypeMaxLength, 0);
            Check.NotNull(challengeData, nameof(challengeData));
            Check.NotNull(responseData, nameof(responseData));
            Check.NotNull(status, nameof(status));
            Check.Length(status, nameof(status), AuthChallengeConsts.StatusMaxLength, 0);
            TerminalId = terminalId;
            ChallengeType = challengeType;
            ChallengeData = challengeData;
            ResponseData = responseData;
            Status = status;
            ExpiresAt = expiresAt;
        }

    }
}