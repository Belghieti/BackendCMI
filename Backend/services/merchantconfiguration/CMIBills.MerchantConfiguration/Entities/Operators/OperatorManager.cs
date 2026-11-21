using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using JetBrains.Annotations;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;
using Volo.Abp.Data;

namespace CMIBills.MerchantConfiguration.Operators
{
    public abstract class OperatorManagerBase : DomainService
    {
        protected IOperatorRepository _operatorRepository;

        public OperatorManagerBase(IOperatorRepository operatorRepository)
        {
            _operatorRepository = operatorRepository;
        }

        public virtual async Task<Operator> CreateAsync(
        Guid actorId, string contactEmail, string contactPhone, Guid operatorTypeId, string governmentLicense, string regulatoryBody, string operatingLicense, DateTime licenseExpiryDate, string companySize, string industry, string website, int employeeCount, Guid? parentCompanyId, string merchantCode)
        {
            Check.NotNullOrWhiteSpace(contactEmail, nameof(contactEmail));
            Check.Length(contactEmail, nameof(contactEmail), OperatorConsts.ContactEmailMaxLength);
            Check.NotNullOrWhiteSpace(contactPhone, nameof(contactPhone));
            Check.Length(contactPhone, nameof(contactPhone), OperatorConsts.ContactPhoneMaxLength);
            Check.NotNullOrWhiteSpace(governmentLicense, nameof(governmentLicense));
            Check.Length(governmentLicense, nameof(governmentLicense), OperatorConsts.GovernmentLicenseMaxLength);
            Check.NotNullOrWhiteSpace(regulatoryBody, nameof(regulatoryBody));
            Check.Length(regulatoryBody, nameof(regulatoryBody), OperatorConsts.RegulatoryBodyMaxLength);
            Check.NotNullOrWhiteSpace(operatingLicense, nameof(operatingLicense));
            Check.Length(operatingLicense, nameof(operatingLicense), OperatorConsts.OperatingLicenseMaxLength);
            Check.NotNull(licenseExpiryDate, nameof(licenseExpiryDate));
            Check.NotNullOrWhiteSpace(companySize, nameof(companySize));
            Check.Length(companySize, nameof(companySize), OperatorConsts.CompanySizeMaxLength);
            Check.NotNullOrWhiteSpace(industry, nameof(industry));
            Check.Length(industry, nameof(industry), OperatorConsts.IndustryMaxLength);
            Check.NotNullOrWhiteSpace(website, nameof(website));
            Check.Length(website, nameof(website), OperatorConsts.WebsiteMaxLength);

            Check.NotNullOrWhiteSpace(merchantCode, nameof(merchantCode));
            Check.Length(merchantCode, nameof(merchantCode), OperatorConsts.MerchantCodeMaxLength);

            var operatore = new Operator(
             GuidGenerator.Create(),
             actorId, contactEmail, contactPhone, operatorTypeId, governmentLicense, regulatoryBody, operatingLicense, licenseExpiryDate, companySize, industry, website, employeeCount, parentCompanyId, merchantCode
             );

            return await _operatorRepository.InsertAsync(operatore);
        }

        public virtual async Task<Operator> UpdateAsync(
            Guid id,
            Guid actorId, string contactEmail, string contactPhone, Guid operatorTypeId, string governmentLicense, string regulatoryBody, string operatingLicense, DateTime licenseExpiryDate, string companySize, string industry, string website, int employeeCount, Guid? parentCompanyId, string? merchantCode, [CanBeNull] string? concurrencyStamp = null
        )
        {
            Check.NotNullOrWhiteSpace(contactEmail, nameof(contactEmail));
            Check.Length(contactEmail, nameof(contactEmail), OperatorConsts.ContactEmailMaxLength);
            Check.NotNullOrWhiteSpace(contactPhone, nameof(contactPhone));
            Check.Length(contactPhone, nameof(contactPhone), OperatorConsts.ContactPhoneMaxLength);
            Check.NotNullOrWhiteSpace(governmentLicense, nameof(governmentLicense));
            Check.Length(governmentLicense, nameof(governmentLicense), OperatorConsts.GovernmentLicenseMaxLength);
            Check.NotNullOrWhiteSpace(regulatoryBody, nameof(regulatoryBody));
            Check.Length(regulatoryBody, nameof(regulatoryBody), OperatorConsts.RegulatoryBodyMaxLength);
            Check.NotNullOrWhiteSpace(operatingLicense, nameof(operatingLicense));
            Check.Length(operatingLicense, nameof(operatingLicense), OperatorConsts.OperatingLicenseMaxLength);
            Check.NotNull(licenseExpiryDate, nameof(licenseExpiryDate));
            Check.NotNullOrWhiteSpace(companySize, nameof(companySize));
            Check.Length(companySize, nameof(companySize), OperatorConsts.CompanySizeMaxLength);
            Check.NotNullOrWhiteSpace(industry, nameof(industry));
            Check.Length(industry, nameof(industry), OperatorConsts.IndustryMaxLength);
            Check.NotNullOrWhiteSpace(website, nameof(website));
            Check.Length(website, nameof(website), OperatorConsts.WebsiteMaxLength);
            Check.NotNullOrWhiteSpace(merchantCode, nameof(merchantCode));
            var operatore  = await _operatorRepository.GetAsync(id);

            operatore.ActorId = actorId;
            operatore.ContactEmail = contactEmail;
            operatore.ContactPhone = contactPhone;
            operatore.OperatorTypeId = operatorTypeId;
            operatore.GovernmentLicense = governmentLicense;
            operatore.RegulatoryBody = regulatoryBody;
            operatore.OperatingLicense = operatingLicense;
            operatore.LicenseExpiryDate = licenseExpiryDate;
            operatore.CompanySize = companySize;
            operatore.Industry = industry;
            operatore.Website = website;
            operatore.EmployeeCount = employeeCount;
            operatore.ParentCompanyId = parentCompanyId;
            operatore.MerchantCode = merchantCode;  

            operatore.SetConcurrencyStampIfNotNull(concurrencyStamp);
            return await _operatorRepository.UpdateAsync(operatore);
        }

    }
}