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

namespace CMIBills.MerchantConfiguration.TerminalBrands
{
    public abstract class TerminalBrandBase : AuditedEntity<Guid>, IMultiTenant, IHasConcurrencyStamp
    {
        public virtual Guid? TenantId { get; set; }

        [NotNull]
        public virtual string Name { get; set; }

        [NotNull]
        public virtual string Manufacturer { get; set; }

        [NotNull]
        public virtual string Country { get; set; }

        [NotNull]
        public virtual string Website { get; set; }

        [NotNull]
        public virtual string SupportEmail { get; set; }

        [NotNull]
        public virtual string SupportPhone { get; set; }

        public virtual bool IsActive { get; set; }

        [NotNull]
        public virtual string CertificationLevel { get; set; }

        public virtual int WarrantyPeriod { get; set; }

        public string ConcurrencyStamp { get; set; }

        protected TerminalBrandBase()
        {

        }

        public TerminalBrandBase(Guid id, string name, string manufacturer, string country, string website, string supportEmail, string supportPhone, bool isActive, string certificationLevel, int warrantyPeriod)
        {
            ConcurrencyStamp = Guid.NewGuid().ToString("N");
            Id = id;
            Check.NotNull(name, nameof(name));
            Check.Length(name, nameof(name), TerminalBrandConsts.NameMaxLength, 0);
            Check.NotNull(manufacturer, nameof(manufacturer));
            Check.Length(manufacturer, nameof(manufacturer), TerminalBrandConsts.ManufacturerMaxLength, 0);
            Check.NotNull(country, nameof(country));
            Check.Length(country, nameof(country), TerminalBrandConsts.CountryMaxLength, 0);
            Check.NotNull(website, nameof(website));
            Check.Length(website, nameof(website), TerminalBrandConsts.WebsiteMaxLength, 0);
            Check.NotNull(supportEmail, nameof(supportEmail));
            Check.Length(supportEmail, nameof(supportEmail), TerminalBrandConsts.SupportEmailMaxLength, 0);
            Check.NotNull(supportPhone, nameof(supportPhone));
            Check.Length(supportPhone, nameof(supportPhone), TerminalBrandConsts.SupportPhoneMaxLength, 0);
            Check.NotNull(certificationLevel, nameof(certificationLevel));
            Check.Length(certificationLevel, nameof(certificationLevel), TerminalBrandConsts.CertificationLevelMaxLength, 0);
            Name = name;
            Manufacturer = manufacturer;
            Country = country;
            Website = website;
            SupportEmail = supportEmail;
            SupportPhone = supportPhone;
            IsActive = isActive;
            CertificationLevel = certificationLevel;
            WarrantyPeriod = warrantyPeriod;
        }

    }
}