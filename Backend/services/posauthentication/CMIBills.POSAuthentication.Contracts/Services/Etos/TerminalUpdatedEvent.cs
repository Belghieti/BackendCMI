using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.POSAuthentication.Services.Etos
{
    public class TerminalUpdatedEvent
    {
        public Guid TerminalId { get; set; }
        public Guid ActorId { get; set; }
        public string SerialNumber { get; set; }
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}
