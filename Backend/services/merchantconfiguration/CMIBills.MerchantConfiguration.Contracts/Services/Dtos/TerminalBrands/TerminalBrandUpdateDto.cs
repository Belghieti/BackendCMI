using System;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;
using Volo.Abp.Domain.Entities;

namespace CMIBills.MerchantConfiguration.TerminalBrands
{
    public abstract class TerminalBrandUpdateDtoBase : IHasConcurrencyStamp
    {
        [Required]
        [StringLength(TerminalBrandConsts.NameMaxLength)]
        public string Name { get; set; } = null!;
        [Required]
        [StringLength(TerminalBrandConsts.ManufacturerMaxLength)]
        public string Manufacturer { get; set; } = null!;
        [Required]
        [StringLength(TerminalBrandConsts.CountryMaxLength)]
        public string Country { get; set; } = null!;
        [Required]
        [StringLength(TerminalBrandConsts.WebsiteMaxLength)]
        public string Website { get; set; } = null!;
        [Required]
        [StringLength(TerminalBrandConsts.SupportEmailMaxLength)]
        public string SupportEmail { get; set; } = null!;
        [Required]
        [StringLength(TerminalBrandConsts.SupportPhoneMaxLength)]
        public string SupportPhone { get; set; } = null!;
        [Required]
        public bool IsActive { get; set; }
        [Required]
        [StringLength(TerminalBrandConsts.CertificationLevelMaxLength)]
        public string CertificationLevel { get; set; } = null!;
        [Required]
        public int WarrantyPeriod { get; set; }

        public string ConcurrencyStamp { get; set; } = null!;
    }
}