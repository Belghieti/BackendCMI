using System.ComponentModel.DataAnnotations;
using Volo.Abp.Domain.Entities;

namespace CMIBills.MerchantConfiguration.FatouratiSystemKeys
{
    public abstract class FatouratiSystemKeyUpdateDtoBase : IHasConcurrencyStamp
    {
        [Required]
        [StringLength(FatouratiSystemKeyConsts.AquereurIDMaxLength)]
        public string AquereurID { get; set; } = null!;

        [Required]
        [StringLength(FatouratiSystemKeyConsts.TypeCanalMaxLength)]
        public string TypeCanal { get; set; } = null!;

        [Required]
        [StringLength(FatouratiSystemKeyConsts.ModeIDMaxLength)]
        public string ModeID { get; set; } = null!;

        [StringLength(FatouratiSystemKeyConsts.LabelMaxLength)]
        public string? Label { get; set; }

        /// <summary>
        /// Plain text secret key. If null/empty, the existing encrypted secret is preserved.
        /// </summary>
        public string? SecretKey { get; set; }

        [Required]
        public bool IsActive { get; set; }

        public string ConcurrencyStamp { get; set; } = null!;
    }
}
