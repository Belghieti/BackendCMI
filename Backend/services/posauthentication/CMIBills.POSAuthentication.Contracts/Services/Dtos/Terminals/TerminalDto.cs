using System;
using System.Collections.Generic;

using Volo.Abp.Application.Dtos;

namespace CMIBills.POSAuthentication.Terminals
{
    public abstract class TerminalDtoBase : FullAuditedEntityDto<Guid>
    {
        public Guid ActorId { get; set; }
        public Guid PdvId { get; set; }
        public Guid TerminalBrandId { get; set; }
        public Guid TerminalModelId { get; set; }
        public Guid TerminalOsId { get; set; }
        public Guid TerminalTypeId { get; set; }
        public Guid TerminalCapacityId { get; set; }
        public Guid TerminalStatusId { get; set; }
        public string SerialNumber { get; set; } = null!;
        public string? MacAddress { get; set; }
        public string? IpAddress { get; set; }
        public DateTime InstallationDate { get; set; }
        public DateTime LastActivity { get; set; }
        public int BatteryLevel { get; set; }
        public int SignalStrength { get; set; }
        public double Temperature { get; set; }
        public long Uptime { get; set; }
        public DateTime LastRebootTime { get; set; }
        public string ConfigurationHash { get; set; } = null!;
        public string Imprint { get; set; } = null!;
        public string PublicKey { get; set; } = null!;
        public Guid ParentActorId { get; set; }

    }
}