using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.MerchantConfiguration.Enums
{
    [Flags]
    public enum PaymentFlowType
    {
        None = 0,
        Push = 1,
        Declarative = 2,
        Extractive = 4
    }
}
