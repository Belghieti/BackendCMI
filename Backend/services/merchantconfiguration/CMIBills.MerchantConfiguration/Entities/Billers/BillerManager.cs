using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using JetBrains.Annotations;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;
using Volo.Abp.Data;

namespace CMIBills.MerchantConfiguration.Billers
{
    public abstract class BillerManagerBase : DomainService
    {
        protected IBillerRepository _billerRepository;

        public BillerManagerBase(IBillerRepository billerRepository)
        {
            _billerRepository = billerRepository;
        }

        public virtual async Task<Biller> CreateAsync(
        Guid actorId, string businessType, string vatNumber, string bankAccountNumber, string bankName, string iban, string swift, decimal creditLimit, int paymentTerms, DateTime contractStartDate, DateTime contractEndDate, decimal commissionRate, string riskLevel, string kycStatus, string fatouratiId, Guid? parentActorId)
        {
            Check.NotNullOrWhiteSpace(businessType, nameof(businessType));
            Check.Length(businessType, nameof(businessType), BillerConsts.BusinessTypeMaxLength);
            Check.NotNullOrWhiteSpace(vatNumber, nameof(vatNumber));
            Check.Length(vatNumber, nameof(vatNumber), BillerConsts.VatNumberMaxLength);
            Check.NotNullOrWhiteSpace(bankAccountNumber, nameof(bankAccountNumber));
            Check.Length(bankAccountNumber, nameof(bankAccountNumber), BillerConsts.BankAccountNumberMaxLength);
            Check.NotNullOrWhiteSpace(bankName, nameof(bankName));
            Check.Length(bankName, nameof(bankName), BillerConsts.BankNameMaxLength);
            Check.NotNullOrWhiteSpace(iban, nameof(iban));
            Check.Length(iban, nameof(iban), BillerConsts.IbanMaxLength);
            Check.NotNullOrWhiteSpace(swift, nameof(swift));
            Check.Length(swift, nameof(swift), BillerConsts.SwiftMaxLength);
            Check.NotNull(contractStartDate, nameof(contractStartDate));
            Check.NotNull(contractEndDate, nameof(contractEndDate));
            Check.NotNullOrWhiteSpace(riskLevel, nameof(riskLevel));
            Check.Length(riskLevel, nameof(riskLevel), BillerConsts.RiskLevelMaxLength);
            Check.NotNullOrWhiteSpace(kycStatus, nameof(kycStatus));
            Check.Length(kycStatus, nameof(kycStatus), BillerConsts.KycStatusMaxLength);
            Check.NotNullOrWhiteSpace(fatouratiId, nameof(fatouratiId));
            Check.Length(fatouratiId, nameof(fatouratiId), BillerConsts.FatouratiIdMaxLength);

            var biller = new Biller(
             actorId,
             actorId, businessType, vatNumber, bankAccountNumber, bankName, iban, swift, creditLimit, paymentTerms, contractStartDate, contractEndDate, commissionRate, riskLevel, kycStatus, fatouratiId, parentActorId
             );

            return await _billerRepository.InsertAsync(biller);
        }

        public virtual async Task<Biller> UpdateAsync(
            Guid id,
            Guid actorId, string businessType, string vatNumber, string bankAccountNumber, string bankName, string iban, string swift, decimal creditLimit, int paymentTerms, DateTime contractStartDate, DateTime contractEndDate, decimal commissionRate, string riskLevel, string kycStatus, string fatouratiId, Guid? parentActorId, [CanBeNull] string? concurrencyStamp = null
        )
        {
            Check.NotNullOrWhiteSpace(businessType, nameof(businessType));
            Check.Length(businessType, nameof(businessType), BillerConsts.BusinessTypeMaxLength);
            Check.NotNullOrWhiteSpace(vatNumber, nameof(vatNumber));
            Check.Length(vatNumber, nameof(vatNumber), BillerConsts.VatNumberMaxLength);
            Check.NotNullOrWhiteSpace(bankAccountNumber, nameof(bankAccountNumber));
            Check.Length(bankAccountNumber, nameof(bankAccountNumber), BillerConsts.BankAccountNumberMaxLength);
            Check.NotNullOrWhiteSpace(bankName, nameof(bankName));
            Check.Length(bankName, nameof(bankName), BillerConsts.BankNameMaxLength);
            Check.NotNullOrWhiteSpace(iban, nameof(iban));
            Check.Length(iban, nameof(iban), BillerConsts.IbanMaxLength);
            Check.NotNullOrWhiteSpace(swift, nameof(swift));
            Check.Length(swift, nameof(swift), BillerConsts.SwiftMaxLength);
            Check.NotNull(contractStartDate, nameof(contractStartDate));
            Check.NotNull(contractEndDate, nameof(contractEndDate));
            Check.NotNullOrWhiteSpace(riskLevel, nameof(riskLevel));
            Check.Length(riskLevel, nameof(riskLevel), BillerConsts.RiskLevelMaxLength);
            Check.NotNullOrWhiteSpace(kycStatus, nameof(kycStatus));
            Check.Length(kycStatus, nameof(kycStatus), BillerConsts.KycStatusMaxLength);
            Check.NotNullOrWhiteSpace(fatouratiId, nameof(fatouratiId));
            Check.Length(fatouratiId, nameof(fatouratiId), BillerConsts.FatouratiIdMaxLength);

            var biller = await _billerRepository.GetAsync(id);

            biller.ActorId = actorId;
            biller.BusinessType = businessType;
            biller.VatNumber = vatNumber;
            biller.BankAccountNumber = bankAccountNumber;
            biller.BankName = bankName;
            biller.Iban = iban;
            biller.Swift = swift;
            biller.CreditLimit = creditLimit;
            biller.PaymentTerms = paymentTerms;
            biller.ContractStartDate = contractStartDate;
            biller.ContractEndDate = contractEndDate;
            biller.CommissionRate = commissionRate;
            biller.RiskLevel = riskLevel;
            biller.KycStatus = kycStatus;
            biller.FatouratiId = fatouratiId;
            biller.ParentActorId = parentActorId;

            biller.SetConcurrencyStampIfNotNull(concurrencyStamp);
            return await _billerRepository.UpdateAsync(biller);
        }

    }
}