using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;

namespace CMIBills.Web.Public.Pages;

public class IndexModel : CMIBillsPublicPageModel
{
    public void OnGet()
    {

    }

    public async Task OnPostLoginAsync()
    {
        await HttpContext.ChallengeAsync("oidc");
    }
}
