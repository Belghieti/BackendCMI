using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.POSAuthentication.Services.Etos
{
    public class TerminalDeletedEvent
    {
        public Guid TerminalId { get; set; }
        public Guid ActorId { get; set; }
        public bool ShouldDeleteActor { get; set; }
        public DateTime DeletedAt { get; set; } = DateTime.UtcNow;
    }
}
