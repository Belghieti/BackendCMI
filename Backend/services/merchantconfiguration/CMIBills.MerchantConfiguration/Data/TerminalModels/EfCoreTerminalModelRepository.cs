using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Dynamic.Core;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;
using CMIBills.MerchantConfiguration.Data;

namespace CMIBills.MerchantConfiguration.TerminalModels
{
    public abstract class EfCoreTerminalModelRepositoryBase : EfCoreRepository<MerchantConfigurationDbContext, TerminalModel, Guid>
    {
        public EfCoreTerminalModelRepositoryBase(IDbContextProvider<MerchantConfigurationDbContext> dbContextProvider)
            : base(dbContextProvider)
        {

        }

        public virtual async Task<List<TerminalModel>> GetListAsync(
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
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter((await GetQueryableAsync()), filterText, terminalBrandId, modelName, modelNumber, releaseDateMin, releaseDateMax, endOfLifeDateMin, endOfLifeDateMax, dimensions, weightMin, weightMax, displaySize, displayType, keypadType, connectivityOptions, powerConsumptionMin, powerConsumptionMax, operatingTemperature, storageTemperature, humidity, certifications, isActive);
            query = query.OrderBy(string.IsNullOrWhiteSpace(sorting) ? TerminalModelConsts.GetDefaultSorting(false) : sorting);
            return await query.PageBy(skipCount, maxResultCount).ToListAsync(cancellationToken);
        }

        public virtual async Task<long> GetCountAsync(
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
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter((await GetDbSetAsync()), filterText, terminalBrandId, modelName, modelNumber, releaseDateMin, releaseDateMax, endOfLifeDateMin, endOfLifeDateMax, dimensions, weightMin, weightMax, displaySize, displayType, keypadType, connectivityOptions, powerConsumptionMin, powerConsumptionMax, operatingTemperature, storageTemperature, humidity, certifications, isActive);
            return await query.LongCountAsync(GetCancellationToken(cancellationToken));
        }

        protected virtual IQueryable<TerminalModel> ApplyFilter(
            IQueryable<TerminalModel> query,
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
            bool? isActive = null)
        {
            return query
                    .WhereIf(!string.IsNullOrWhiteSpace(filterText), e => e.ModelName!.Contains(filterText!) || e.ModelNumber!.Contains(filterText!) || e.Dimensions!.Contains(filterText!) || e.DisplaySize!.Contains(filterText!) || e.DisplayType!.Contains(filterText!) || e.KeypadType!.Contains(filterText!) || e.ConnectivityOptions!.Contains(filterText!) || e.OperatingTemperature!.Contains(filterText!) || e.StorageTemperature!.Contains(filterText!) || e.Humidity!.Contains(filterText!) || e.Certifications!.Contains(filterText!))
                    .WhereIf(terminalBrandId.HasValue, e => e.TerminalBrandId == terminalBrandId)
                    .WhereIf(!string.IsNullOrWhiteSpace(modelName), e => e.ModelName.Contains(modelName))
                    .WhereIf(!string.IsNullOrWhiteSpace(modelNumber), e => e.ModelNumber.Contains(modelNumber))
                    .WhereIf(releaseDateMin.HasValue, e => e.ReleaseDate >= releaseDateMin!.Value)
                    .WhereIf(releaseDateMax.HasValue, e => e.ReleaseDate <= releaseDateMax!.Value)
                    .WhereIf(endOfLifeDateMin.HasValue, e => e.EndOfLifeDate >= endOfLifeDateMin!.Value)
                    .WhereIf(endOfLifeDateMax.HasValue, e => e.EndOfLifeDate <= endOfLifeDateMax!.Value)
                    .WhereIf(!string.IsNullOrWhiteSpace(dimensions), e => e.Dimensions.Contains(dimensions))
                    .WhereIf(weightMin.HasValue, e => e.Weight >= weightMin!.Value)
                    .WhereIf(weightMax.HasValue, e => e.Weight <= weightMax!.Value)
                    .WhereIf(!string.IsNullOrWhiteSpace(displaySize), e => e.DisplaySize.Contains(displaySize))
                    .WhereIf(!string.IsNullOrWhiteSpace(displayType), e => e.DisplayType.Contains(displayType))
                    .WhereIf(!string.IsNullOrWhiteSpace(keypadType), e => e.KeypadType.Contains(keypadType))
                    .WhereIf(!string.IsNullOrWhiteSpace(connectivityOptions), e => e.ConnectivityOptions.Contains(connectivityOptions))
                    .WhereIf(powerConsumptionMin.HasValue, e => e.PowerConsumption >= powerConsumptionMin!.Value)
                    .WhereIf(powerConsumptionMax.HasValue, e => e.PowerConsumption <= powerConsumptionMax!.Value)
                    .WhereIf(!string.IsNullOrWhiteSpace(operatingTemperature), e => e.OperatingTemperature.Contains(operatingTemperature))
                    .WhereIf(!string.IsNullOrWhiteSpace(storageTemperature), e => e.StorageTemperature.Contains(storageTemperature))
                    .WhereIf(!string.IsNullOrWhiteSpace(humidity), e => e.Humidity.Contains(humidity))
                    .WhereIf(!string.IsNullOrWhiteSpace(certifications), e => e.Certifications.Contains(certifications))
                    .WhereIf(isActive.HasValue, e => e.IsActive == isActive);
        }
    }
}