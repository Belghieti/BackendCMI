using Localization.Resources.AbpUi;
using Volo.Abp.Localization;
using Volo.Abp.Validation.Localization;

namespace CMIBills.Backoffice.Localization;

[LocalizationResourceName("Backoffice")]
[InheritResource(
    typeof(AbpValidationResource),
    typeof(AbpUiResource)
    )]
public class BackofficeResource
{
    
}