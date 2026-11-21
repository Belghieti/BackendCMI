using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using Volo.Abp.Users;

namespace CMIBills.Web.Pages;

public class IndexModel : AbpPageModel
{
    public IActionResult OnGet()
    {
        // Si l'utilisateur n'est pas connecté, rediriger vers la page de connexion
        if (!CurrentUser.IsAuthenticated)
        {
            return Redirect("/Account/Login");
        }

        // Si connecté, rediriger vers le Dashboard
        return Redirect("/Dashboard");
    }

    public async Task OnPostLoginAsync()
    {
        await HttpContext.ChallengeAsync("oidc");
    }
}
