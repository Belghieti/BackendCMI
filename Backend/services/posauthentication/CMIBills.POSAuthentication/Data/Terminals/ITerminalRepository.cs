using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace CMIBills.POSAuthentication.Terminals
{
    public partial interface ITerminalRepository : IRepository<Terminal, Guid>
    {
        Task<List<Terminal>> GetListAsync(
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
            CancellationToken cancellationToken = default
        );

        Task<long> GetCountAsync(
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
            CancellationToken cancellationToken = default);
    }
}