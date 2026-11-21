using Microsoft.AspNetCore.Authorization;
using System;
using CMIBills.Authentication.POS.Authentication;

namespace CMIBills.Authentication.POS.Authorization
{
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public class POSAuthorizeAttribute : AuthorizeAttribute
    {
        public POSAuthorizeAttribute() : base()
        {
            AuthenticationSchemes = POSAuthenticationOptions.DefaultScheme;
        }
    }
}
