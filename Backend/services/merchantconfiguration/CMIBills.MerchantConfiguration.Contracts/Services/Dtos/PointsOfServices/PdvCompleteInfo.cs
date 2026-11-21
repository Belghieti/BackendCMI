using CMIBills.MerchantConfiguration.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static CMIBills.MerchantConfiguration.Permissions.MerchantConfigurationPermissions;

namespace CMIBills.MerchantConfiguration.Services.Dtos.PointsOfServices
{
    public class PdvCompleteInfo
    {
        // PDV Information
        public Guid PdvId { get; set; }
        public Guid? TenantId { get; set; }
        public Guid PdvTypeId { get; set; }
        public string OperatingHours { get; set; }
        public string Timezone { get; set; }
        public decimal MaxDailyLimit { get; set; }
        public decimal MaxMonthlyLimit { get; set; }
        public decimal CurrentDailyVolume { get; set; }
        public decimal CurrentMonthlyVolume { get; set; }
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public int GeofenceRadius { get; set; }
        public string MaintenanceSchedule { get; set; }
        public DateTime LastMaintenanceDate { get; set; }
        public DateTime NextMaintenanceDate { get; set; }
        public Guid? ParentActorId { get; set; }

        public string? BillGroupId { get; set; }
        public ReceiptPrintMode PrintMode { get; set; }
        public string? PrintReceiptTypes { get; set; }

        /// <summary>
        /// The acquirer-issued code this point of service accepts SoftPOS under, null when it does
        /// not accept SoftPOS. Its PRESENCE is the marker - there is no separate capability flag.
        /// </summary>
        public string? SoftPosMerchantCode { get; set; }
        

        // Actor Information
        public Guid ActorId { get; set; }
        public string ActorName { get; set; }
        public string ActorCode { get; set; }
        public string ActorDescription { get; set; }
        public bool ActorIsActive { get; set; }

        // Actor Type Information  
        public Guid ActorTypeId { get; set; }
        public string ActorTypeCode { get; set; }
        public string ActorTypeLabel { get; set; }
        public string ActorTypeDescription { get; set; }
        public bool ActorTypeIsActive { get; set; }
    }
}
