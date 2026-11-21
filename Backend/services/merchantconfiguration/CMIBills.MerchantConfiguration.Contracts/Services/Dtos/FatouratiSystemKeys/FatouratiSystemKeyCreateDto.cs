using System.ComponentModel.DataAnnotations;

namespace CMIBills.MerchantConfiguration.FatouratiSystemKeys
{
    public abstract class FatouratiSystemKeyCreateDtoBase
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
        /// Plain text secret key. Will be encrypted by the application service before persistence.
        /// </summary>
        [Required]
        public string SecretKey { get; set; } = null!;

        [Required]
        public bool IsActive { get; set; }
    }
}
