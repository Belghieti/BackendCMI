using System;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;
using Volo.Abp.Domain.Entities;

namespace CMIBills.MerchantConfiguration.TerminalOperatingSystems
{
    public abstract class TerminalOperatingSystemUpdateDtoBase : IHasConcurrencyStamp
    {
        [Required]
        [StringLength(TerminalOperatingSystemConsts.NameMaxLength)]
        public string Name { get; set; } = null!;
        [Required]
        [StringLength(TerminalOperatingSystemConsts.VersionMaxLength)]
        public string Version { get; set; } = null!;
        [Required]
        [StringLength(TerminalOperatingSystemConsts.VendorMaxLength)]
        public string Vendor { get; set; } = null!;
        [Required]
        public DateTime ReleaseDate { get; set; }
        [Required]
        public DateTime SupportEndDate { get; set; }
        [Required]
        [StringLength(TerminalOperatingSystemConsts.ArchitectureMaxLength)]
        public string Architecture { get; set; } = null!;
        [Required]
        public int MinimumRam { get; set; }
        [Required]
        public int MinimumStorage { get; set; }
        [Required]
        [StringLength(TerminalOperatingSystemConsts.SecurityLevelMaxLength)]
        public string SecurityLevel { get; set; } = null!;
        [Required]
        [StringLength(TerminalOperatingSystemConsts.UpdateFrequencyMaxLength)]
        public string UpdateFrequency { get; set; } = null!;
        [Required]
        public bool IsActive { get; set; }
        [Required]
        [StringLength(TerminalOperatingSystemConsts.LicenseTypeMaxLength)]
        public string LicenseType { get; set; } = null!;

        public string ConcurrencyStamp { get; set; } = null!;
    }
}