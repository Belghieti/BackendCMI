using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace POSAuthClient.Models
{
    public class POSAuthenticationServiceOptions
    {
        public const string ConfigPath = "RemoteServices:POSAuthenticationService";

        public string BaseUrl { get; set; } = string.Empty;

        // 👇 add the relative endpoint path pattern
        public string ValidateSessionPath { get; set; } =
            "/api/posauthentication/terminals/{terminalId}/validate-session";
    }
}
