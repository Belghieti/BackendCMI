using System;
using System.Linq;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;
using JetBrains.Annotations;

using Volo.Abp;

namespace CMIBills.POSAuthentication.Terminals
{
    public abstract class TerminalBase : FullAuditedAggregateRoot<Guid>, IMultiTenant
    {
        public virtual Guid? TenantId { get; set; }

        public virtual Guid ActorId { get; set; }

        // MULTI-MERCHANT (S2.2 / ADR-004): nullable. A Host - the physical box that several merchants
        // share - has no merchant of its own, and null is how it says so. Every other row keeps a
        // non-null PdvId and is therefore Standalone or Hosted; see Terminal.Role.
        //
        // This is the ONE property in this Suite-generated base that the multi-merchant work had to
        // widen: the role is derived from PdvId + ParentTerminalId, so it cannot live in the Extended
        // partial. .suite/entities/Terminals.json has been updated to IsNullable = true so that a
        // regeneration reproduces this signature instead of silently reverting it, and
        // TerminalRoleTests.SuiteRegenerationGuard_PdvId_IsStillNullable fails loudly if it does.
        public virtual Guid? PdvId { get; set; }

        public virtual Guid TerminalBrandId { get; set; }

        public virtual Guid TerminalModelId { get; set; }

        public virtual Guid TerminalOsId { get; set; }

        public virtual Guid TerminalTypeId { get; set; }

        public virtual Guid TerminalCapacityId { get; set; }

        public virtual Guid TerminalStatusId { get; set; }

        [NotNull]
        public virtual string SerialNumber { get; set; }

        [CanBeNull]
        public virtual string? MacAddress { get; set; }

        [CanBeNull]
        public virtual string? IpAddress { get; set; }

        public virtual DateTime InstallationDate { get; set; }

        public virtual DateTime LastActivity { get; set; }

        public virtual int BatteryLevel { get; set; }

        public virtual int SignalStrength { get; set; }

        public virtual double Temperature { get; set; }

        public virtual long Uptime { get; set; }

        public virtual DateTime LastRebootTime { get; set; }

        [NotNull]
        public virtual string ConfigurationHash { get; set; }

        [NotNull]
        public virtual string Imprint { get; set; }

        [NotNull]
        public virtual string PublicKey { get; set; }

        public virtual Guid ParentActorId { get; set; }

        protected TerminalBase()
        {

        }

        public TerminalBase(Guid id, Guid actorId, Guid pdvId, Guid terminalBrandId, Guid terminalModelId, Guid terminalOsId, Guid terminalTypeId, Guid terminalCapacityId, Guid terminalStatusId, string serialNumber, DateTime installationDate, DateTime lastActivity, int batteryLevel, int signalStrength, double temperature, long uptime, DateTime lastRebootTime, string configurationHash, string imprint, string publicKey, Guid parentActorId, string? macAddress = null, string? ipAddress = null)
        {

            Id = id;
            Check.NotNull(serialNumber, nameof(serialNumber));
            Check.Length(serialNumber, nameof(serialNumber), TerminalConsts.SerialNumberMaxLength, 0);
            Check.NotNull(configurationHash, nameof(configurationHash));
            Check.Length(configurationHash, nameof(configurationHash), TerminalConsts.ConfigurationHashMaxLength, 0);
            Check.NotNull(imprint, nameof(imprint));
            Check.NotNull(publicKey, nameof(publicKey));
            Check.Length(macAddress, nameof(macAddress), TerminalConsts.MacAddressMaxLength, 0);
            Check.Length(ipAddress, nameof(ipAddress), TerminalConsts.IpAddressMaxLength, 0);
            ActorId = actorId;
            PdvId = pdvId;
            TerminalBrandId = terminalBrandId;
            TerminalModelId = terminalModelId;
            TerminalOsId = terminalOsId;
            TerminalTypeId = terminalTypeId;
            TerminalCapacityId = terminalCapacityId;
            TerminalStatusId = terminalStatusId;
            SerialNumber = serialNumber;
            InstallationDate = installationDate;
            LastActivity = lastActivity;
            BatteryLevel = batteryLevel;
            SignalStrength = signalStrength;
            Temperature = temperature;
            Uptime = uptime;
            LastRebootTime = lastRebootTime;
            ConfigurationHash = configurationHash;
            Imprint = imprint;
            PublicKey = publicKey;
            ParentActorId = parentActorId;
            MacAddress = macAddress;
            IpAddress = ipAddress;
        }

    }
}