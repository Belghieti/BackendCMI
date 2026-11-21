using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Volo.Abp.EventBus;

namespace CMIBills.Shared.Etos.Notifications
{
    [EventName("Notification.Settings.CreationRetryRequired")]
    public class NotificationCreationRetryEvent
    {
        public Guid ActorId { get; set; }
        public string NtfyUri { get; set; }
        public int RetryCount { get; set; }
    }
}
