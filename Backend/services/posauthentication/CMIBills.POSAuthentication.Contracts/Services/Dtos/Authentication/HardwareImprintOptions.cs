using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.POSAuthentication.Services.Dtos.Authentication
{
    public class HardwareImprintOptions
    {
        public string Version { get; set; } = "v1.0";
        public string Salt { get; set; } = string.Empty;
    }
}
