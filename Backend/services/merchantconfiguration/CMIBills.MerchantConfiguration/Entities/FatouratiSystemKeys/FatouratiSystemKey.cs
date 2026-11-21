using System;
using JetBrains.Annotations;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;
using CMIBills.MerchantConfiguration.FatouratiSystemKeys;

namespace CMIBills.MerchantConfiguration.FatouratiSystemKeys
{
    public abstract class FatouratiSystemKeyBase : FullAuditedAggregateRoot<Guid>, IMultiTenant
    {
        public virtual Guid? TenantId { get; set; }

        [NotNull]
        public virtual string AquereurID { get; set; }

        [NotNull]
        public virtual string TypeCanal { get; set; }

        [NotNull]
        public virtual string ModeID { get; set; }

        public virtual string? Label { get; set; }

        [NotNull]
        public virtual string EncryptedSecretKey { get; set; }

        public virtual bool IsActive { get; set; }

        protected FatouratiSystemKeyBase()
        {

        }

        public FatouratiSystemKeyBase(
            Guid id,
            string aquereurID,
            string typeCanal,
            string modeID,
            string encryptedSecretKey,
            bool isActive,
            string? label = null)
        {
            Id = id;

            Check.NotNullOrWhiteSpace(aquereurID, nameof(aquereurID));
            Check.Length(aquereurID, nameof(aquereurID), FatouratiSystemKeyConsts.AquereurIDMaxLength, 0);
            Check.NotNullOrWhiteSpace(typeCanal, nameof(typeCanal));
            Check.Length(typeCanal, nameof(typeCanal), FatouratiSystemKeyConsts.TypeCanalMaxLength, 0);
            Check.NotNullOrWhiteSpace(modeID, nameof(modeID));
            Check.Length(modeID, nameof(modeID), FatouratiSystemKeyConsts.ModeIDMaxLength, 0);
            Check.NotNullOrWhiteSpace(encryptedSecretKey, nameof(encryptedSecretKey));
            Check.Length(encryptedSecretKey, nameof(encryptedSecretKey), FatouratiSystemKeyConsts.EncryptedSecretKeyMaxLength, 0);
            if (label != null)
            {
                Check.Length(label, nameof(label), FatouratiSystemKeyConsts.LabelMaxLength, 0);
            }

            AquereurID = aquereurID;
            TypeCanal = typeCanal;
            ModeID = modeID;
            EncryptedSecretKey = encryptedSecretKey;
            IsActive = isActive;
            Label = label;
        }
    }
}
