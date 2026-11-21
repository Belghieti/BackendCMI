using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using JetBrains.Annotations;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;
using Volo.Abp.Data;

namespace CMIBills.MerchantConfiguration.TerminalBrands
{
    public abstract class TerminalBrandManagerBase : DomainService
    {
        protected ITerminalBrandRepository _terminalBrandRepository;

        public TerminalBrandManagerBase(ITerminalBrandRepository terminalBrandRepository)
        {
            _terminalBrandRepository = terminalBrandRepository;
        }

        public virtual async Task<TerminalBrand> CreateAsync(
        string name, string manufacturer, string country, string website, string supportEmail, string supportPhone, bool isActive, string certificationLevel, int warrantyPeriod)
        {
            Check.NotNullOrWhiteSpace(name, nameof(name));
            Check.Length(name, nameof(name), TerminalBrandConsts.NameMaxLength);
            Check.NotNullOrWhiteSpace(manufacturer, nameof(manufacturer));
            Check.Length(manufacturer, nameof(manufacturer), TerminalBrandConsts.ManufacturerMaxLength);
            Check.NotNullOrWhiteSpace(country, nameof(country));
            Check.Length(country, nameof(country), TerminalBrandConsts.CountryMaxLength);
            Check.NotNullOrWhiteSpace(website, nameof(website));
            Check.Length(website, nameof(website), TerminalBrandConsts.WebsiteMaxLength);
            Check.NotNullOrWhiteSpace(supportEmail, nameof(supportEmail));
            Check.Length(supportEmail, nameof(supportEmail), TerminalBrandConsts.SupportEmailMaxLength);
            Check.NotNullOrWhiteSpace(supportPhone, nameof(supportPhone));
            Check.Length(supportPhone, nameof(supportPhone), TerminalBrandConsts.SupportPhoneMaxLength);
            Check.NotNullOrWhiteSpace(certificationLevel, nameof(certificationLevel));
            Check.Length(certificationLevel, nameof(certificationLevel), TerminalBrandConsts.CertificationLevelMaxLength);

            var terminalBrand = new TerminalBrand(
             GuidGenerator.Create(),
             name, manufacturer, country, website, supportEmail, supportPhone, isActive, certificationLevel, warrantyPeriod
             );

            return await _terminalBrandRepository.InsertAsync(terminalBrand);
        }

        public virtual async Task<TerminalBrand> UpdateAsync(
            Guid id,
            string name, string manufacturer, string country, string website, string supportEmail, string supportPhone, bool isActive, string certificationLevel, int warrantyPeriod, [CanBeNull] string? concurrencyStamp = null
        )
        {
            Check.NotNullOrWhiteSpace(name, nameof(name));
            Check.Length(name, nameof(name), TerminalBrandConsts.NameMaxLength);
            Check.NotNullOrWhiteSpace(manufacturer, nameof(manufacturer));
            Check.Length(manufacturer, nameof(manufacturer), TerminalBrandConsts.ManufacturerMaxLength);
            Check.NotNullOrWhiteSpace(country, nameof(country));
            Check.Length(country, nameof(country), TerminalBrandConsts.CountryMaxLength);
            Check.NotNullOrWhiteSpace(website, nameof(website));
            Check.Length(website, nameof(website), TerminalBrandConsts.WebsiteMaxLength);
            Check.NotNullOrWhiteSpace(supportEmail, nameof(supportEmail));
            Check.Length(supportEmail, nameof(supportEmail), TerminalBrandConsts.SupportEmailMaxLength);
            Check.NotNullOrWhiteSpace(supportPhone, nameof(supportPhone));
            Check.Length(supportPhone, nameof(supportPhone), TerminalBrandConsts.SupportPhoneMaxLength);
            Check.NotNullOrWhiteSpace(certificationLevel, nameof(certificationLevel));
            Check.Length(certificationLevel, nameof(certificationLevel), TerminalBrandConsts.CertificationLevelMaxLength);

            var terminalBrand = await _terminalBrandRepository.GetAsync(id);

            terminalBrand.Name = name;
            terminalBrand.Manufacturer = manufacturer;
            terminalBrand.Country = country;
            terminalBrand.Website = website;
            terminalBrand.SupportEmail = supportEmail;
            terminalBrand.SupportPhone = supportPhone;
            terminalBrand.IsActive = isActive;
            terminalBrand.CertificationLevel = certificationLevel;
            terminalBrand.WarrantyPeriod = warrantyPeriod;

            terminalBrand.SetConcurrencyStampIfNotNull(concurrencyStamp);
            return await _terminalBrandRepository.UpdateAsync(terminalBrand);
        }

    }
}