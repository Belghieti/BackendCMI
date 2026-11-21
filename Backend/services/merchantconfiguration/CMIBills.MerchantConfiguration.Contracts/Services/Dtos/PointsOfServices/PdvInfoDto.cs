using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.MerchantConfiguration.Services.Dtos.PointsOfServices
{
    public class PdvInfoDto
    {
        public string Id { get; set; }
        public string TenantId { get; set; }

        // Actor Information
        public string ActorId { get; set; }
        public string ActorName { get; set; }
        public string ActorCode { get; set; }
        public string ActorDescription { get; set; }
        public bool ActorIsActive { get; set; }

        // Actor Type Information  
        public string ActorTypeId { get; set; }
        public string ActorTypeCode { get; set; }
        public string ActorTypeLabel { get; set; }
        public string ActorTypeDescription { get; set; }
        public bool ActorTypeIsActive { get; set; }

        // PDV Information
        public string PdvTypeId { get; set; }
        public string OperatingHours { get; set; }
        public string Timezone { get; set; }
        public double MaxDailyLimit { get; set; }
        public double MaxMonthlyLimit { get; set; }
        public double CurrentDailyVolume { get; set; }
        public double CurrentMonthlyVolume { get; set; }
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public int GeofenceRadius { get; set; }
        public string MaintenanceSchedule { get; set; }
        public DateTime LastMaintenanceDate { get; set; }
        public DateTime NextMaintenanceDate { get; set; }
        public string ParentActorId { get; set; }


        // new fields 

        public string BillGroupId { get; set; }
        public int PrintMode { get; set; }
        public string PrintReceiptTypes { get; set; }

        /// <summary>
        /// The acquirer-issued code this point of service accepts SoftPOS under, null when it does
        /// not accept SoftPOS. Its PRESENCE is the marker - there is no separate capability flag.
        /// </summary>
        public string? SoftPosMerchantCode { get; set; }
    }
}
