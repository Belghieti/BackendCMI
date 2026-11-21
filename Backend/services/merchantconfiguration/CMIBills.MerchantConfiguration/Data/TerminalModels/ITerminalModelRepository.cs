using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace CMIBills.MerchantConfiguration.TerminalModels
{
    public partial interface ITerminalModelRepository : IRepository<TerminalModel, Guid>
    {
        Task<List<TerminalModel>> GetListAsync(
            string? filterText = null,
            Guid? terminalBrandId = null,
            string? modelName = null,
            string? modelNumber = null,
            DateTime? releaseDateMin = null,
            DateTime? releaseDateMax = null,
            DateTime? endOfLifeDateMin = null,
            DateTime? endOfLifeDateMax = null,
            string? dimensions = null,
            double? weightMin = null,
            double? weightMax = null,
            string? displaySize = null,
            string? displayType = null,
            string? keypadType = null,
            string? connectivityOptions = null,
            double? powerConsumptionMin = null,
            double? powerConsumptionMax = null,
            string? operatingTemperature = null,
            string? storageTemperature = null,
            string? humidity = null,
            string? certifications = null,
            bool? isActive = null,
            string? sorting = null,
            int maxResultCount = int.MaxValue,
            int skipCount = 0,
            CancellationToken cancellationToken = default
        );

        Task<long> GetCountAsync(
            string? filterText = null,
            Guid? terminalBrandId = null,
            string? modelName = null,
            string? modelNumber = null,
            DateTime? releaseDateMin = null,
            DateTime? releaseDateMax = null,
            DateTime? endOfLifeDateMin = null,
            DateTime? endOfLifeDateMax = null,
            string? dimensions = null,
            double? weightMin = null,
            double? weightMax = null,
            string? displaySize = null,
            string? displayType = null,
            string? keypadType = null,
            string? connectivityOptions = null,
            double? powerConsumptionMin = null,
            double? powerConsumptionMax = null,
            string? operatingTemperature = null,
            string? storageTemperature = null,
            string? humidity = null,
            string? certifications = null,
            bool? isActive = null,
            CancellationToken cancellationToken = default);
    }
}