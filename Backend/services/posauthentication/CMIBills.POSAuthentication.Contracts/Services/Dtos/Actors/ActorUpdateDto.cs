using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Volo.Abp.Domain.Entities;

namespace CMIBills.POSAuthentication.Services.Dtos.Actors
{
    public class ActorUpdateDto : IHasConcurrencyStamp
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public string Code { get; set; }
        public string Description { get; set; }
        public bool IsActive { get; set; }
        public Guid ActorTypeId { get; set; }
        public string ConcurrencyStamp { get; set; } = null!;
    }
}
