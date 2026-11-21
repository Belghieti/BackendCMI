using Volo.Abp.Application.Dtos;
using System;

namespace CMIBills.POSAuthentication.Terminals
{
    public abstract class GetTerminalsInputBase : PagedAndSortedResultRequestDto
    {
        public string? FilterText { get; set; }

        public Guid? ActorId { get; set; }
        public Guid? PdvId { get; set; }
        public Guid? TerminalBrandId { get; set; }
        public Guid? TerminalModelId { get; set; }
        public Guid? TerminalOsId { get; set; }
        public Guid? TerminalTypeId { get; set; }
        public Guid? TerminalCapacityId { get; set; }
        public Guid? TerminalStatusId { get; set; }
        public string? SerialNumber { get; set; }
        public string? MacAddress { get; set; }
        public string? IpAddress { get; set; }
        public DateTime? InstallationDateMin { get; set; }
        public DateTime? InstallationDateMax { get; set; }
        public DateTime? LastActivityMin { get; set; }
        public DateTime? LastActivityMax { get; set; }
        public int? BatteryLevelMin { get; set; }
        public int? BatteryLevelMax { get; set; }
        public int? SignalStrengthMin { get; set; }
        public int? SignalStrengthMax { get; set; }
        public double? TemperatureMin { get; set; }
        public double? TemperatureMax { get; set; }
        public long? UptimeMin { get; set; }
        public long? UptimeMax { get; set; }
        public DateTime? LastRebootTimeMin { get; set; }
        public DateTime? LastRebootTimeMax { get; set; }
        public string? ConfigurationHash { get; set; }
        public string? Imprint { get; set; }
        public string? PublicKey { get; set; }
        public Guid? ParentActorId { get; set; }

        public GetTerminalsInputBase()
        {

        }
    }
}