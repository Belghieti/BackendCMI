using CMIBills.Web.Public.Localization;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;

namespace CMIBills.Web.Public.Pages;

/* Inherit your Page Model classes from this class.
 */
public abstract class CMIBillsPublicPageModel : AbpPageModel
{
    protected CMIBillsPublicPageModel()
    {
        LocalizationResourceType = typeof(CMIBillsWebPublicResource);
    }
}
