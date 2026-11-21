using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Dynamic.Core;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;
using CMIBills.POSAuthentication.Data;

namespace CMIBills.POSAuthentication.Terminals
{
    public abstract class EfCoreTerminalRepositoryBase : EfCoreRepository<POSAuthenticationDbContext, Terminal, Guid>
    {
        public EfCoreTerminalRepositoryBase(IDbContextProvider<POSAuthenticationDbContext> dbContextProvider)
            : base(dbContextProvider)
        {

        }

        public virtual async Task<List<Terminal>> GetListAsync(
            string? filterText = null,
            Guid? actorId = null,
            Guid? pdvId = null,
            Guid? terminalBrandId = null,
            Guid? terminalModelId = null,
            Guid? terminalOsId = null,
            Guid? terminalTypeId = null,
            Guid? terminalCapacityId = null,
            Guid? terminalStatusId = null,
            string? serialNumber = null,
            string? macAddress = null,
            string? ipAddress = null,
            DateTime? installationDateMin = null,
            DateTime? installationDateMax = null,
            DateTime? lastActivityMin = null,
            DateTime? lastActivityMax = null,
            int? batteryLevelMin = null,
            int? batteryLevelMax = null,
            int? signalStrengthMin = null,
            int? signalStrengthMax = null,
            double? temperatureMin = null,
            double? temperatureMax = null,
            long? uptimeMin = null,
            long? uptimeMax = null,
            DateTime? lastRebootTimeMin = null,
            DateTime? lastRebootTimeMax = null,
            string? configurationHash = null,
            string? imprint = null,
            string? publicKey = null,
            Guid? parentActorId = null,
            string? sorting = null,
            int maxResultCount = int.MaxValue,
            int skipCount = 0,
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter((await GetQueryableAsync()), filterText, actorId, pdvId, terminalBrandId, terminalModelId, terminalOsId, terminalTypeId, terminalCapacityId, terminalStatusId, serialNumber, macAddress, ipAddress, installationDateMin, installationDateMax, lastActivityMin, lastActivityMax, batteryLevelMin, batteryLevelMax, signalStrengthMin, signalStrengthMax, temperatureMin, temperatureMax, uptimeMin, uptimeMax, lastRebootTimeMin, lastRebootTimeMax, configurationHash, imprint, publicKey, parentActorId);
            query = query.OrderBy(CMIBills.POSAuthentication.Security.SortingSanitizer.Sanitize(sorting, TerminalConsts.GetDefaultSorting(false))); // F-22
            return await query.PageBy(skipCount, maxResultCount).ToListAsync(cancellationToken);
        }

        public virtual async Task<long> GetCountAsync(
            string? filterText = null,
            Guid? actorId = null,
            Guid? pdvId = null,
            Guid? terminalBrandId = null,
            Guid? terminalModelId = null,
            Guid? terminalOsId = null,
            Guid? terminalTypeId = null,
            Guid? terminalCapacityId = null,
            Guid? terminalStatusId = null,
            string? serialNumber = null,
            string? macAddress = null,
            string? ipAddress = null,
            DateTime? installationDateMin = null,
            DateTime? installationDateMax = null,
            DateTime? lastActivityMin = null,
            DateTime? lastActivityMax = null,
            int? batteryLevelMin = null,
            int? batteryLevelMax = null,
            int? signalStrengthMin = null,
            int? signalStrengthMax = null,
            double? temperatureMin = null,
            double? temperatureMax = null,
            long? uptimeMin = null,
            long? uptimeMax = null,
            DateTime? lastRebootTimeMin = null,
            DateTime? lastRebootTimeMax = null,
            string? configurationHash = null,
            string? imprint = null,
            string? publicKey = null,
            Guid? parentActorId = null,
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter((await GetDbSetAsync()), filterText, actorId, pdvId, terminalBrandId, terminalModelId, terminalOsId, terminalTypeId, terminalCapacityId, terminalStatusId, serialNumber, macAddress, ipAddress, installationDateMin, installationDateMax, lastActivityMin, lastActivityMax, batteryLevelMin, batteryLevelMax, signalStrengthMin, signalStrengthMax, temperatureMin, temperatureMax, uptimeMin, uptimeMax, lastRebootTimeMin, lastRebootTimeMax, configurationHash, imprint, publicKey, parentActorId);
            return await query.LongCountAsync(GetCancellationToken(cancellationToken));
        }

        protected virtual IQueryable<Terminal> ApplyFilter(
            IQueryable<Terminal> query,
            string? filterText = null,
            Guid? actorId = null,
            Guid? pdvId = null,
            Guid? terminalBrandId = null,
            Guid? terminalModelId = null,
            Guid? terminalOsId = null,
            Guid? terminalTypeId = null,
            Guid? terminalCapacityId = null,
            Guid? terminalStatusId = null,
            string? serialNumber = null,
            string? macAddress = null,
            string? ipAddress = null,
            DateTime? installationDateMin = null,
            DateTime? installationDateMax = null,
            DateTime? lastActivityMin = null,
            DateTime? lastActivityMax = null,
            int? batteryLevelMin = null,
            int? batteryLevelMax = null,
            int? signalStrengthMin = null,
            int? signalStrengthMax = null,
            double? temperatureMin = null,
            double? temperatureMax = null,
            long? uptimeMin = null,
            long? uptimeMax = null,
            DateTime? lastRebootTimeMin = null,
            DateTime? lastRebootTimeMax = null,
            string? configurationHash = null,
            string? imprint = null,
            string? publicKey = null,
            Guid? parentActorId = null)
        {
            return query
                    .WhereIf(!string.IsNullOrWhiteSpace(filterText), e => e.SerialNumber!.Contains(filterText!) || e.MacAddress!.Contains(filterText!) || e.IpAddress!.Contains(filterText!) || e.ConfigurationHash!.Contains(filterText!) || e.Imprint!.Contains(filterText!) || e.PublicKey!.Contains(filterText!))
                    .WhereIf(actorId.HasValue, e => e.ActorId == actorId)
                    .WhereIf(pdvId.HasValue, e => e.PdvId == pdvId)
                    .WhereIf(terminalBrandId.HasValue, e => e.TerminalBrandId == terminalBrandId)
                    .WhereIf(terminalModelId.HasValue, e => e.TerminalModelId == terminalModelId)
                    .WhereIf(terminalOsId.HasValue, e => e.TerminalOsId == terminalOsId)
                    .WhereIf(terminalTypeId.HasValue, e => e.TerminalTypeId == terminalTypeId)
                    .WhereIf(terminalCapacityId.HasValue, e => e.TerminalCapacityId == terminalCapacityId)
                    .WhereIf(terminalStatusId.HasValue, e => e.TerminalStatusId == terminalStatusId)
                    .WhereIf(!string.IsNullOrWhiteSpace(serialNumber), e => e.SerialNumber.Contains(serialNumber))
                    .WhereIf(!string.IsNullOrWhiteSpace(macAddress), e => e.MacAddress.Contains(macAddress))
                    .WhereIf(!string.IsNullOrWhiteSpace(ipAddress), e => e.IpAddress.Contains(ipAddress))
                    .WhereIf(installationDateMin.HasValue, e => e.InstallationDate >= installationDateMin!.Value)
                    .WhereIf(installationDateMax.HasValue, e => e.InstallationDate <= installationDateMax!.Value)
                    .WhereIf(lastActivityMin.HasValue, e => e.LastActivity >= lastActivityMin!.Value)
                    .WhereIf(lastActivityMax.HasValue, e => e.LastActivity <= lastActivityMax!.Value)
                    .WhereIf(batteryLevelMin.HasValue, e => e.BatteryLevel >= batteryLevelMin!.Value)
                    .WhereIf(batteryLevelMax.HasValue, e => e.BatteryLevel <= batteryLevelMax!.Value)
                    .WhereIf(signalStrengthMin.HasValue, e => e.SignalStrength >= signalStrengthMin!.Value)
                    .WhereIf(signalStrengthMax.HasValue, e => e.SignalStrength <= signalStrengthMax!.Value)
                    .WhereIf(temperatureMin.HasValue, e => e.Temperature >= temperatureMin!.Value)
                    .WhereIf(temperatureMax.HasValue, e => e.Temperature <= temperatureMax!.Value)
                    .WhereIf(uptimeMin.HasValue, e => e.Uptime >= uptimeMin!.Value)
                    .WhereIf(uptimeMax.HasValue, e => e.Uptime <= uptimeMax!.Value)
                    .WhereIf(lastRebootTimeMin.HasValue, e => e.LastRebootTime >= lastRebootTimeMin!.Value)
                    .WhereIf(lastRebootTimeMax.HasValue, e => e.LastRebootTime <= lastRebootTimeMax!.Value)
                    .WhereIf(!string.IsNullOrWhiteSpace(configurationHash), e => e.ConfigurationHash.Contains(configurationHash))
                    .WhereIf(!string.IsNullOrWhiteSpace(imprint), e => e.Imprint.Contains(imprint))
                    .WhereIf(!string.IsNullOrWhiteSpace(publicKey), e => e.PublicKey.Contains(publicKey))
                    .WhereIf(parentActorId.HasValue, e => e.ParentActorId == parentActorId);
        }
    }
}