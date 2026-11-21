using CMIBills.MerchantConfiguration;
using CMIBills.POSAuthentication.Data;
using CMIBills.POSAuthentication.Grpc.InBound.Servcies;
using CMIBills.POSAuthentication.Services.Dtos.Actors;
using CMIBills.POSAuthentication.Services.Dtos.Notification;
using CMIBills.POSAuthentication.Services.Dtos.Terminals;
using CMIBills.Shared.Etos.MerchantConfigs;
using CMIBills.Shared.Etos.Notifications;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using System;
using Volo.Abp;
using Volo.Abp.Caching;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;
using Volo.Abp.EventBus;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Uow;
using static IdentityModel.OidcConstants;

namespace CMIBills.POSAuthentication.Terminals
{
    public class TerminalManager : TerminalManagerBase
    {
        public TerminalManager(ITerminalRepository terminalRepository)
            : base(terminalRepository)
        {
        }

        // New flexible CREATE method with optional parameters and default values
        public virtual async Task<Terminal> CreateFlexibleAsync(
            Guid actorId,
            string externalTerminalId,
            Guid? pdvId = null,
            Guid? terminalBrandId = null,
            Guid? terminalModelId = null,
            Guid? terminalOsId = null,
            Guid? terminalTypeId = null,
            Guid? terminalCapacityId = null,
            Guid? terminalStatusId = null,
            string serialNumber = null,
            DateTime? installationDate = null,
            DateTime? lastActivity = null,
            int? batteryLevel = null,
            int? signalStrength = null,
            double? temperature = null,
            long? uptime = null,
            DateTime? lastRebootTime = null,
            string configurationHash = null,
            string imprint = null,
            string publicKey = null,
            Guid? parentActorId = null,
            string macAddress = null,
            string ipAddress = null,
            string billGroupId = null,
            bool isSoftPos = false,
            Guid? parentTerminalId = null,
            bool asHost = false)
        {

            // MULTI-MERCHANT (S3.1). A Host is the one shape whose PdvId has to reach the database as
            // a real NULL - that IS how a box says it bills for nobody (ADR-004). Every other create
            // keeps the pre-existing coercion of a missing PDV to Guid.Empty, characterized in B04:
            // "the caller sent no PDV" is an older, different condition and must not silently start
            // provisioning boxes. Hence the explicit flag rather than reading it off a null pdvId.
            Guid? finalPdvId = asHost ? null : (pdvId ?? Guid.Empty);
            var finalTerminalBrandId = terminalBrandId ?? Guid.Empty;
            var finalTerminalModelId = terminalModelId ?? Guid.Empty;
            var finalTerminalOsId = terminalOsId ?? Guid.Empty;
            var finalTerminalTypeId = terminalTypeId ?? Guid.Empty;
            var finalTerminalCapacityId = terminalCapacityId ?? Guid.Empty;
            var finalTerminalStatusId = terminalStatusId ?? Guid.Empty;
            var finalInstallationDate = installationDate ?? DateTime.UtcNow;
            var finalLastActivity = lastActivity ?? DateTime.UtcNow;
            var finalBatteryLevel = batteryLevel ?? 0;
            var finalSignalStrength = signalStrength ?? 0;
            var finalTemperature = temperature ?? 0.0;
            var finalUptime = uptime ?? 0L;
            var finalLastRebootTime = lastRebootTime ?? DateTime.UtcNow;
            var finalConfigurationHash = configurationHash ?? string.Empty;
            var finalImprint = imprint ?? string.Empty;
            var finalPublicKey = publicKey ?? string.Empty;
            var finalParentActorId = parentActorId ?? Guid.Empty;
            var finalBillGroupId = billGroupId ?? string.Empty;

            Logger.LogInformation($"[TerminalManager.CreateFlexibleAsync] billGroupId param: '{billGroupId}', finalBillGroupId: '{finalBillGroupId}'");

            var terminal = new Terminal(
                actorId,
                actorId,
                finalPdvId ?? Guid.Empty,
                finalTerminalBrandId,
                finalTerminalModelId,
                finalTerminalOsId,
                finalTerminalTypeId,
                finalTerminalCapacityId,
                finalTerminalStatusId,
                serialNumber,
                finalInstallationDate,
                finalLastActivity,
                finalBatteryLevel,
                finalSignalStrength,
                finalTemperature,
                finalUptime,
                finalLastRebootTime,
                finalConfigurationHash,
                finalImprint,
                finalPublicKey,
                finalParentActorId,
                externalTerminalId,
                macAddress,
                ipAddress,
                finalBillGroupId
            );

            terminal.IsSoftPos = isSoftPos;

            // Written here rather than through the constructor, exactly as IsSoftPos already is: the
            // Suite-generated constructor takes a non-nullable Guid pdvId and lives inside the
            // <suite-custom-code-autogenerated> region, so widening its signature is work a
            // regeneration is free to undo. The two columns that carry the role are set on the entity
            // instead, where they are covered by TerminalRoleTests' model assertions.
            terminal.PdvId = finalPdvId;
            terminal.ParentTerminalId = parentTerminalId;

            return await _terminalRepository.InsertAsync(terminal);
        }

        // New flexible UPDATE method with optional parameters
        public virtual async Task<Terminal> UpdateFlexibleAsync(
            Guid id,
            Guid? actorId = null,
            Guid? pdvId = null,
            Guid? terminalBrandId = null,
            Guid? terminalModelId = null,
            Guid? terminalOsId = null,
            Guid? terminalTypeId = null,
            Guid? terminalCapacityId = null,
            Guid? terminalStatusId = null,
            string serialNumber = null,
            DateTime? installationDate = null,
            DateTime? lastActivity = null,
            int? batteryLevel = null,
            int? signalStrength = null,
            double? temperature = null,
            long? uptime = null,
            DateTime? lastRebootTime = null,
            string configurationHash = null,
            string imprint = null,
            string publicKey = null,
            Guid? parentActorId = null,
            string externalTerminalId = null,
            string macAddress = null,
            string ipAddress = null,
            string billGroupId = null)
        {
            var terminal = await _terminalRepository.GetAsync(id);

            // Update only provided values (non-null)
            if (actorId.HasValue)
                terminal.ActorId = actorId.Value;

            if (pdvId.HasValue)
                terminal.PdvId = pdvId.Value;

            if (terminalBrandId.HasValue)
                terminal.TerminalBrandId = terminalBrandId.Value;

            if (terminalModelId.HasValue)
                terminal.TerminalModelId = terminalModelId.Value;

            if (terminalOsId.HasValue)
                terminal.TerminalOsId = terminalOsId.Value;

            if (terminalTypeId.HasValue)
                terminal.TerminalTypeId = terminalTypeId.Value;

            if (terminalCapacityId.HasValue)
                terminal.TerminalCapacityId = terminalCapacityId.Value;

            if (terminalStatusId.HasValue)
                terminal.TerminalStatusId = terminalStatusId.Value;

            if (serialNumber != null)
                terminal.SerialNumber = serialNumber;

            if (installationDate.HasValue)
                terminal.InstallationDate = installationDate.Value;

            if (lastActivity.HasValue)
                terminal.LastActivity = lastActivity.Value;

            if (batteryLevel.HasValue)
                terminal.BatteryLevel = batteryLevel.Value;

            if (signalStrength.HasValue)
                terminal.SignalStrength = signalStrength.Value;

            if (temperature.HasValue)
                terminal.Temperature = temperature.Value;

            if (uptime.HasValue)
                terminal.Uptime = uptime.Value;

            if (lastRebootTime.HasValue)
                terminal.LastRebootTime = lastRebootTime.Value;

            if (configurationHash != null)
                terminal.ConfigurationHash = configurationHash;

            if (imprint != null)
                terminal.Imprint = imprint;

            if (publicKey != null)
                terminal.PublicKey = publicKey;

            if (parentActorId.HasValue)
                terminal.ParentActorId = parentActorId.Value;

            if (externalTerminalId != null)
                terminal.ExternalTerminalId = externalTerminalId;

            if (macAddress != null)
                terminal.MacAddress = macAddress;

            if (ipAddress != null)
                terminal.IpAddress = ipAddress;
            if (billGroupId != null)
                terminal.BillGroupId = billGroupId;

            return await _terminalRepository.UpdateAsync(terminal);
        }
    }
}