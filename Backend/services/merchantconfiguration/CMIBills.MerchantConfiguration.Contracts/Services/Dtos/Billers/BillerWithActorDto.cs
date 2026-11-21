using CMIBills.MerchantConfiguration.Actors;
using CMIBills.MerchantConfiguration.Billers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.MerchantConfiguration.Services.Dtos.Billers
{
    public class BillerWithActorDto: BillerDto
    {
        public ActorDto Actor { get; set; }
    }
}
