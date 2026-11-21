using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using JetBrains.Annotations;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;

namespace CMIBills.POSAuthentication.Terminals
{
    public abstract class TerminalManagerBase : DomainService
    {
        protected ITerminalRepository _terminalRepository;

        public TerminalManagerBase(ITerminalRepository terminalRepository)
        {
            _terminalRepository = terminalRepository;
        }

        public virtual async Task<Terminal> CreateAsync(
        Guid actorId, Guid pdvId, Guid terminalBrandId, Guid terminalModelId, Guid terminalOsId, Guid terminalTypeId, Guid terminalCapacityId, Guid terminalStatusId, string serialNumber, DateTime installationDate, DateTime lastActivity, int batteryLevel, int signalStrength, double temperature, long uptime, DateTime lastRebootTime, string configurationHash, string imprint, string publicKey, Guid parentActorId, string? macAddress = null, string? ipAddress = null)
        {
            Check.NotNullOrWhiteSpace(serialNumber, nameof(serialNumber));
            Check.Length(serialNumber, nameof(serialNumber), TerminalConsts.SerialNumberMaxLength);
            Check.NotNull(installationDate, nameof(installationDate));
            Check.NotNull(lastActivity, nameof(lastActivity));
            Check.NotNull(lastRebootTime, nameof(lastRebootTime));
            Check.NotNullOrWhiteSpace(configurationHash, nameof(configurationHash));
            Check.Length(configurationHash, nameof(configurationHash), TerminalConsts.ConfigurationHashMaxLength);
            Check.NotNullOrWhiteSpace(imprint, nameof(imprint));
            Check.NotNullOrWhiteSpace(publicKey, nameof(publicKey));
            Check.Length(macAddress, nameof(macAddress), TerminalConsts.MacAddressMaxLength);
            Check.Length(ipAddress, nameof(ipAddress), TerminalConsts.IpAddressMaxLength);

            var terminal = new Terminal(
             GuidGenerator.Create(),
             actorId, pdvId, terminalBrandId, terminalModelId, terminalOsId, terminalTypeId, terminalCapacityId, terminalStatusId, serialNumber, installationDate, lastActivity, batteryLevel, signalStrength, temperature, uptime, lastRebootTime, configurationHash, imprint, publicKey, parentActorId, macAddress, ipAddress
             );

            return await _terminalRepository.InsertAsync(terminal);
        }

        public virtual async Task<Terminal> UpdateAsync(
            Guid id,
            Guid actorId, Guid pdvId, Guid terminalBrandId, Guid terminalModelId, Guid terminalOsId, Guid terminalTypeId, Guid terminalCapacityId, Guid terminalStatusId, string serialNumber, DateTime installationDate, DateTime lastActivity, int batteryLevel, int signalStrength, double temperature, long uptime, DateTime lastRebootTime, string configurationHash, string imprint, string publicKey, Guid parentActorId, string? macAddress = null, string? ipAddress = null
        )
        {
            Check.NotNullOrWhiteSpace(serialNumber, nameof(serialNumber));
            Check.Length(serialNumber, nameof(serialNumber), TerminalConsts.SerialNumberMaxLength);
            Check.NotNull(installationDate, nameof(installationDate));
            Check.NotNull(lastActivity, nameof(lastActivity));
            Check.NotNull(lastRebootTime, nameof(lastRebootTime));
            Check.NotNullOrWhiteSpace(configurationHash, nameof(configurationHash));
            Check.Length(configurationHash, nameof(configurationHash), TerminalConsts.ConfigurationHashMaxLength);
            Check.NotNullOrWhiteSpace(imprint, nameof(imprint));
            Check.NotNullOrWhiteSpace(publicKey, nameof(publicKey));
            Check.Length(macAddress, nameof(macAddress), TerminalConsts.MacAddressMaxLength);
            Check.Length(ipAddress, nameof(ipAddress), TerminalConsts.IpAddressMaxLength);

            var terminal = await _terminalRepository.GetAsync(id);

            terminal.ActorId = actorId;
            terminal.PdvId = pdvId;
            terminal.TerminalBrandId = terminalBrandId;
            terminal.TerminalModelId = terminalModelId;
            terminal.TerminalOsId = terminalOsId;
            terminal.TerminalTypeId = terminalTypeId;
            terminal.TerminalCapacityId = terminalCapacityId;
            terminal.TerminalStatusId = terminalStatusId;
            terminal.SerialNumber = serialNumber;
            terminal.InstallationDate = installationDate;
            terminal.LastActivity = lastActivity;
            terminal.BatteryLevel = batteryLevel;
            terminal.SignalStrength = signalStrength;
            terminal.Temperature = temperature;
            terminal.Uptime = uptime;
            terminal.LastRebootTime = lastRebootTime;
            terminal.ConfigurationHash = configurationHash;
            terminal.Imprint = imprint;
            terminal.PublicKey = publicKey;
            terminal.ParentActorId = parentActorId;
            terminal.MacAddress = macAddress;
            terminal.IpAddress = ipAddress;

            return await _terminalRepository.UpdateAsync(terminal);
        }

    }
}