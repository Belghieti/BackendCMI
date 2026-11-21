using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.POSAuthentication.Services.Etos
{
    public class ActorCleanupRequiredEvent
    {
        public Guid ActorId { get; set; }
        public string Reason { get; set; }
        public string OriginalException { get; set; }
        public DateTime EventTime { get; set; } = DateTime.UtcNow;
    }
}
