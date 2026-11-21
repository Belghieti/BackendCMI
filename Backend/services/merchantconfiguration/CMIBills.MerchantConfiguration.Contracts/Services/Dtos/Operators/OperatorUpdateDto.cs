using System;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;
using Volo.Abp.Domain.Entities;

namespace CMIBills.MerchantConfiguration.Operators
{
    public abstract class OperatorUpdateDtoBase : IHasConcurrencyStamp
    {
        public Guid ActorId { get; set; }
        [Required]
        [StringLength(OperatorConsts.ContactEmailMaxLength)]
        public string ContactEmail { get; set; } = null!;
        [Required]
        [StringLength(OperatorConsts.ContactPhoneMaxLength)]
        public string ContactPhone { get; set; } = null!;
        public Guid OperatorTypeId { get; set; }
        [Required]
        [StringLength(OperatorConsts.GovernmentLicenseMaxLength)]
        public string GovernmentLicense { get; set; } = null!;
        [Required]
        [StringLength(OperatorConsts.RegulatoryBodyMaxLength)]
        public string RegulatoryBody { get; set; } = null!;
        [Required]
        [StringLength(OperatorConsts.OperatingLicenseMaxLength)]
        public string OperatingLicense { get; set; } = null!;
        [Required]
        public DateTime LicenseExpiryDate { get; set; }
        [Required]
        [StringLength(OperatorConsts.CompanySizeMaxLength)]
        public string CompanySize { get; set; } = null!;
        [Required]
        [StringLength(OperatorConsts.IndustryMaxLength)]
        public string Industry { get; set; } = null!;
        [Required]
        [StringLength(OperatorConsts.WebsiteMaxLength)]
        public string Website { get; set; } = null!;
        [Required]
        public int EmployeeCount { get; set; }
        public Guid ParentCompanyId { get; set; }

        public string ConcurrencyStamp { get; set; } = null!;
    }
}