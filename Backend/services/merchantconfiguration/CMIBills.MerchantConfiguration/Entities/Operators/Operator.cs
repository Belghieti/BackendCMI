using System;
using System.Linq;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;
using JetBrains.Annotations;

using Volo.Abp;

namespace CMIBills.MerchantConfiguration.Operators
{
    public abstract class OperatorBase : FullAuditedAggregateRoot<Guid>, IMultiTenant
    {
        public virtual Guid? TenantId { get; set; }

        public virtual Guid ActorId { get; set; }

        [NotNull]
        public virtual string ContactEmail { get; set; }

        [NotNull]
        public virtual string ContactPhone { get; set; }

        public virtual Guid OperatorTypeId { get; set; }

        [NotNull]
        public virtual string GovernmentLicense { get; set; }

        [NotNull]
        public virtual string RegulatoryBody { get; set; }

        [NotNull]
        public virtual string OperatingLicense { get; set; }

        public virtual DateTime LicenseExpiryDate { get; set; }

        [NotNull]
        public virtual string CompanySize { get; set; }

        [NotNull]
        public virtual string Industry { get; set; }

        [NotNull]
        public virtual string Website { get; set; }

        public virtual int EmployeeCount { get; set; }

        public virtual Guid? ParentCompanyId { get; set; }

        protected OperatorBase()
        {

        }

        public OperatorBase(Guid id, Guid actorId, string contactEmail, string contactPhone, Guid operatorTypeId, string governmentLicense, string regulatoryBody, string operatingLicense, DateTime licenseExpiryDate, string companySize, string industry, string website, int employeeCount, Guid? parentCompanyId)
        {

            Id = id;
            Check.NotNull(contactEmail, nameof(contactEmail));
            Check.Length(contactEmail, nameof(contactEmail), OperatorConsts.ContactEmailMaxLength, 0);
            Check.NotNull(contactPhone, nameof(contactPhone));
            Check.Length(contactPhone, nameof(contactPhone), OperatorConsts.ContactPhoneMaxLength, 0);
            Check.NotNull(governmentLicense, nameof(governmentLicense));
            Check.Length(governmentLicense, nameof(governmentLicense), OperatorConsts.GovernmentLicenseMaxLength, 0);
            Check.NotNull(regulatoryBody, nameof(regulatoryBody));
            Check.Length(regulatoryBody, nameof(regulatoryBody), OperatorConsts.RegulatoryBodyMaxLength, 0);
            Check.NotNull(operatingLicense, nameof(operatingLicense));
            Check.Length(operatingLicense, nameof(operatingLicense), OperatorConsts.OperatingLicenseMaxLength, 0);
            Check.NotNull(companySize, nameof(companySize));
            Check.Length(companySize, nameof(companySize), OperatorConsts.CompanySizeMaxLength, 0);
            Check.NotNull(industry, nameof(industry));
            Check.Length(industry, nameof(industry), OperatorConsts.IndustryMaxLength, 0);
            Check.NotNull(website, nameof(website));
            Check.Length(website, nameof(website), OperatorConsts.WebsiteMaxLength, 0);
            ActorId = actorId;
            ContactEmail = contactEmail;
            ContactPhone = contactPhone;
            OperatorTypeId = operatorTypeId;
            GovernmentLicense = governmentLicense;
            RegulatoryBody = regulatoryBody;
            OperatingLicense = operatingLicense;
            LicenseExpiryDate = licenseExpiryDate;
            CompanySize = companySize;
            Industry = industry;
            Website = website;
            EmployeeCount = employeeCount;
            ParentCompanyId = parentCompanyId;
        }

    }
}