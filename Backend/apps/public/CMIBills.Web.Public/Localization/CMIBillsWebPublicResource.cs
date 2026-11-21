using Localization.Resources.AbpUi;
using Volo.Abp.Localization;
using Volo.Abp.Validation.Localization;

namespace CMIBills.Web.Public.Localization;

[LocalizationResourceName("CMIBillsWebPublic")]
[InheritResource(
    typeof(AbpValidationResource),
    typeof(AbpUiResource)
    )]
public class CMIBillsWebPublicResource
{
    
}