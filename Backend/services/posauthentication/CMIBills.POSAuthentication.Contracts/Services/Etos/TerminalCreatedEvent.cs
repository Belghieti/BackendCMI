using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.POSAuthentication.Services.Etos
{
    public class TerminalCreatedEvent
    {
        public Guid TerminalId { get; set; }
        public Guid ActorId { get; set; }
        public string SerialNumber { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
