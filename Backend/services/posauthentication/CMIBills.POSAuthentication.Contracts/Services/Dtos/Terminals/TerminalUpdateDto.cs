using System;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;

namespace CMIBills.POSAuthentication.Terminals
{
    public abstract class TerminalUpdateDtoBase
    {
        public Guid ActorId { get; set; }
        public Guid PdvId { get; set; }
        public Guid TerminalBrandId { get; set; }
        public Guid TerminalModelId { get; set; }
        public Guid TerminalOsId { get; set; }
        public Guid TerminalTypeId { get; set; }
        public Guid TerminalCapacityId { get; set; }
        public Guid TerminalStatusId { get; set; }
        [Required]
        [StringLength(TerminalConsts.SerialNumberMaxLength)]
        public string SerialNumber { get; set; } = null!;
        [StringLength(TerminalConsts.MacAddressMaxLength)]
        public string? MacAddress { get; set; }
        [StringLength(TerminalConsts.IpAddressMaxLength)]
        public string? IpAddress { get; set; }
        [Required]
        public DateTime InstallationDate { get; set; }
        [Required]
        public DateTime LastActivity { get; set; }
        [Required]
        public int BatteryLevel { get; set; }
        [Required]
        public int SignalStrength { get; set; }
        [Required]
        public double Temperature { get; set; }
        [Required]
        public long Uptime { get; set; }
        [Required]
        public DateTime LastRebootTime { get; set; }
        [Required]
        [StringLength(TerminalConsts.ConfigurationHashMaxLength)]
        public string ConfigurationHash { get; set; } = null!;
        [Required]
        public string Imprint { get; set; } = null!;
        [Required]
        public string PublicKey { get; set; } = null!;
        public Guid ParentActorId { get; set; }

    }
}