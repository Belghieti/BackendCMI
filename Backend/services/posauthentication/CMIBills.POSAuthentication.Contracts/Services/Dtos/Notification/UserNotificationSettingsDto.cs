using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.POSAuthentication.Services.Dtos.Notification
{
    public class UserNotificationSettingsDto
    {
        public string Id { get; set; }
        public string UserId { get; set; }
        public string NtfyUri { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreationTime { get; set; }
        public string CreatorId { get; set; }
        public DateTime? LastModificationTime { get; set; }
        public string LastModifierId { get; set; }
    }
}
