using CMIBills.MerchantConfiguration.PointsOfServices;
using System;
using CMIBills.MerchantConfiguration.Enums;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;

namespace CMIBills.MerchantConfiguration.Services.Dtos.PointsOfServices
{
    public class PointsOfServiceWithActorUpdateDto 
    {
        public string Name { get; set; }
        public string Code { get; set; }
        public string Description { get; set; }
        public bool IsActive { get; set; }


        public Guid ActorId { get; set; }
        public Guid PdvTypeId { get; set; }
        public string OperatingHours { get; set; } = null!;
        public string Timezone { get; set; } = null!;
        public decimal MaxDailyLimit { get; set; }
        public decimal MaxMonthlyLimit { get; set; }
        public decimal CurrentDailyVolume { get; set; }
        public decimal CurrentMonthlyVolume { get; set; }
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public int GeofenceRadius { get; set; }
        public string MaintenanceSchedule { get; set; } = null!;
        public DateTime LastMaintenanceDate { get; set; }
        public DateTime NextMaintenanceDate { get; set; }
        public Guid ParentActorId { get; set; }
        public string? BillGroupId { get; set; }

        // Receipt-print behaviour for this PDV. Read-and-shipped to the terminal but previously
        // settable only by SQL - now writable through the back office's WithActor path.
        public ReceiptPrintMode PrintMode { get; set; } = ReceiptPrintMode.SystemCaisse;

        public string? PrintReceiptTypes { get; set; }

        // Per-PDV session-token lifetime overrides. Consumed by UserAccessTreeCalculator into the
        // session token the auth-server issues; null means "inherit the default". Had no write path
        // and were settable only by SQL.
        public int? AccessTokenTtlMinutes { get; set; }
        public int? RefreshTokenTtlMinutes { get; set; }

        // The SoftPOS merchant code under which this PDV's phones transact. Its presence marks the
        // PDV SoftPOS-capable. Was on the entity + gRPC but had no write path.
        public string? SoftPosMerchantCode { get; set; }
        public string ConcurrencyStamp { get; set; } = null!;
    }
}
