using CMIBills.MerchantConfiguration.Actors;
using CMIBills.MerchantConfiguration.PointsOfServices;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.MerchantConfiguration.Services.Dtos.PointsOfServices
{
    public class PointsOfServiceWithActorDto : PointsOfServiceDto
    {
        public ActorDto Actor { get; set; }
    }
}
