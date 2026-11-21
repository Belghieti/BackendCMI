using System.ComponentModel.DataAnnotations;

namespace CMIBills.MerchantConfiguration.Operators
{
    public class OperatorCreateDto : OperatorCreateDtoBase
    {
        //Write your custom code here...

        [Required]
        [StringLength(OperatorConsts.MerchantCodeMaxLength)]
        public string MerchantCode { get; set; } = null!;
    }
}