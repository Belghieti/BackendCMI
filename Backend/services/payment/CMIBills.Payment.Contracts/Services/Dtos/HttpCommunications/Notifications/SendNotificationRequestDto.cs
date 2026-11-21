using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.Payment.Services.Dtos.HttpCommunications.Notifications
{
    public class SendNotificationRequestDto
    {
        public string UserId { get; set; } 
        public string Title { get; set; }
        public string Message { get; set; } 
        public int Type { get; set; } = 1;
        public bool IsDeferred { get; set; } = true;
    }
}
