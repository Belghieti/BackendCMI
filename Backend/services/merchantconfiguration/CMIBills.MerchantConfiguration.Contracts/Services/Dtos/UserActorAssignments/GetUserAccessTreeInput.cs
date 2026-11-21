using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.MerchantConfiguration.Services.Dtos.UserActorAssignments
{
    public class GetUserAccessTreeInput
    {
        public Guid UserId { get; set; }
        public bool IncludeInactive { get; set; } = false;
    }
}
