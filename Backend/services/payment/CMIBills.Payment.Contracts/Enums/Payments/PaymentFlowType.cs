using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.Payment.Enums.Payments
{
    [Flags]
    public enum PaymentFlowType
    {
        None = 0,
        Push = 1,
        Declarative = 2,
        Extractive = 4
    }

    //None  0
    //Push  1
    //Declarative 2
    //Extractive 4
    //Push | Declarative 3
    //Push | Extractive 5
    //Declarative | Extractive 6
    //All(Push | Declarative | Extractive) 7
}
