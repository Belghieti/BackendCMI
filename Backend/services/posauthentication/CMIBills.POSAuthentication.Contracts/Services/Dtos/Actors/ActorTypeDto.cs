using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.POSAuthentication.Services.Dtos.Actors
{
    public class ActorTypeDto
    {
        public Guid Id { get; set; }
        public string Code { get; set; } = null!;
        public string Label { get; set; } = null!;
        public string Description { get; set; } = null!;
        public bool IsActive { get; set; }

        public string ConcurrencyStamp { get; set; } = null!;
    }
}
