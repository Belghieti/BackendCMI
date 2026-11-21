using System;
using System.Linq;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;
using JetBrains.Annotations;

using Volo.Abp;

namespace CMIBills.MerchantConfiguration.Billers
{
    public abstract class BillerBase : FullAuditedAggregateRoot<Guid>, IMultiTenant
    {
        public virtual Guid? TenantId { get; set; }

        public virtual Guid ActorId { get; set; }

        [NotNull]
        public virtual string BusinessType { get; set; }

        [NotNull]
        public virtual string VatNumber { get; set; }

        [NotNull]
        public virtual string BankAccountNumber { get; set; }

        [NotNull]
        public virtual string BankName { get; set; }

        [NotNull]
        public virtual string Iban { get; set; }

        [NotNull]
        public virtual string Swift { get; set; }

        public virtual decimal CreditLimit { get; set; }

        public virtual int PaymentTerms { get; set; }

        public virtual DateTime ContractStartDate { get; set; }

        public virtual DateTime ContractEndDate { get; set; }

        public virtual decimal CommissionRate { get; set; }

        [NotNull]
        public virtual string RiskLevel { get; set; }

        [NotNull]
        public virtual string KycStatus { get; set; }

        [NotNull]
        public virtual string FatouratiId { get; set; }

        public virtual Guid? ParentActorId { get; set; }

        protected BillerBase()
        {

        }

        public BillerBase(Guid id, Guid actorId, string businessType, string vatNumber, string bankAccountNumber, string bankName, string iban, string swift, decimal creditLimit, int paymentTerms, DateTime contractStartDate, DateTime contractEndDate, decimal commissionRate, string riskLevel, string kycStatus, string fatouratiId, Guid? parentActorId)
        {

            Id = id;
            Check.NotNull(businessType, nameof(businessType));
            Check.Length(businessType, nameof(businessType), BillerConsts.BusinessTypeMaxLength, 0);
            Check.NotNull(vatNumber, nameof(vatNumber));
            Check.Length(vatNumber, nameof(vatNumber), BillerConsts.VatNumberMaxLength, 0);
            Check.NotNull(bankAccountNumber, nameof(bankAccountNumber));
            Check.Length(bankAccountNumber, nameof(bankAccountNumber), BillerConsts.BankAccountNumberMaxLength, 0);
            Check.NotNull(bankName, nameof(bankName));
            Check.Length(bankName, nameof(bankName), BillerConsts.BankNameMaxLength, 0);
            Check.NotNull(iban, nameof(iban));
            Check.Length(iban, nameof(iban), BillerConsts.IbanMaxLength, 0);
            Check.NotNull(swift, nameof(swift));
            Check.Length(swift, nameof(swift), BillerConsts.SwiftMaxLength, 0);
            Check.NotNull(riskLevel, nameof(riskLevel));
            Check.Length(riskLevel, nameof(riskLevel), BillerConsts.RiskLevelMaxLength, 0);
            Check.NotNull(kycStatus, nameof(kycStatus));
            Check.Length(kycStatus, nameof(kycStatus), BillerConsts.KycStatusMaxLength, 0);
            Check.NotNull(fatouratiId, nameof(fatouratiId));
            Check.Length(fatouratiId, nameof(fatouratiId), BillerConsts.FatouratiIdMaxLength, 0);
            ActorId = actorId;
            BusinessType = businessType;
            VatNumber = vatNumber;
            BankAccountNumber = bankAccountNumber;
            BankName = bankName;
            Iban = iban;
            Swift = swift;
            CreditLimit = creditLimit;
            PaymentTerms = paymentTerms;
            ContractStartDate = contractStartDate;
            ContractEndDate = contractEndDate;
            CommissionRate = commissionRate;
            RiskLevel = riskLevel;
            KycStatus = kycStatus;
            FatouratiId = fatouratiId;
            ParentActorId = parentActorId;
        }

    }
}