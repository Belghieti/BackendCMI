using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.POSAuthentication.Services.Dtos.Notification
{
    public class CreateUserNotificationSettingsDto
    {
        public string UserId { get; set; }
        public string NtfyUri { get; set; }
        public bool IsActive { get; set; } = true;
    }
}
