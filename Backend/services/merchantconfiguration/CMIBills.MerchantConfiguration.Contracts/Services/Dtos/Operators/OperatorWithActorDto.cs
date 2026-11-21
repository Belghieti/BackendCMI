using CMIBills.MerchantConfiguration.Actors;
using CMIBills.MerchantConfiguration.Operators;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.MerchantConfiguration.Services.Dtos.Operators
{
    public class OperatorWithActorDto : OperatorDto
    {
        public ActorDto Actor { get; set; }
    }
}
