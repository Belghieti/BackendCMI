using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using JetBrains.Annotations;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;
using Volo.Abp.Data;

namespace CMIBills.MerchantConfiguration.TerminalModels
{
    public abstract class TerminalModelManagerBase : DomainService
    {
        protected ITerminalModelRepository _terminalModelRepository;

        public TerminalModelManagerBase(ITerminalModelRepository terminalModelRepository)
        {
            _terminalModelRepository = terminalModelRepository;
        }

        public virtual async Task<TerminalModel> CreateAsync(
        Guid terminalBrandId, string modelName, string modelNumber, DateTime releaseDate, DateTime endOfLifeDate, string dimensions, double weight, string displaySize, string displayType, string keypadType, string connectivityOptions, double powerConsumption, string operatingTemperature, string storageTemperature, string humidity, string certifications, bool isActive)
        {
            Check.NotNullOrWhiteSpace(modelName, nameof(modelName));
            Check.Length(modelName, nameof(modelName), TerminalModelConsts.ModelNameMaxLength);
            Check.NotNullOrWhiteSpace(modelNumber, nameof(modelNumber));
            Check.Length(modelNumber, nameof(modelNumber), TerminalModelConsts.ModelNumberMaxLength);
            Check.NotNull(releaseDate, nameof(releaseDate));
            Check.NotNull(endOfLifeDate, nameof(endOfLifeDate));
            Check.NotNullOrWhiteSpace(dimensions, nameof(dimensions));
            Check.Length(dimensions, nameof(dimensions), TerminalModelConsts.DimensionsMaxLength);
            Check.NotNullOrWhiteSpace(displaySize, nameof(displaySize));
            Check.Length(displaySize, nameof(displaySize), TerminalModelConsts.DisplaySizeMaxLength);
            Check.NotNullOrWhiteSpace(displayType, nameof(displayType));
            Check.Length(displayType, nameof(displayType), TerminalModelConsts.DisplayTypeMaxLength);
            Check.NotNullOrWhiteSpace(keypadType, nameof(keypadType));
            Check.Length(keypadType, nameof(keypadType), TerminalModelConsts.KeypadTypeMaxLength);
            Check.NotNullOrWhiteSpace(connectivityOptions, nameof(connectivityOptions));
            Check.NotNullOrWhiteSpace(operatingTemperature, nameof(operatingTemperature));
            Check.Length(operatingTemperature, nameof(operatingTemperature), TerminalModelConsts.OperatingTemperatureMaxLength);
            Check.NotNullOrWhiteSpace(storageTemperature, nameof(storageTemperature));
            Check.Length(storageTemperature, nameof(storageTemperature), TerminalModelConsts.StorageTemperatureMaxLength);
            Check.NotNullOrWhiteSpace(humidity, nameof(humidity));
            Check.Length(humidity, nameof(humidity), TerminalModelConsts.HumidityMaxLength);
            Check.NotNullOrWhiteSpace(certifications, nameof(certifications));

            var terminalModel = new TerminalModel(
             GuidGenerator.Create(),
             terminalBrandId, modelName, modelNumber, releaseDate, endOfLifeDate, dimensions, weight, displaySize, displayType, keypadType, connectivityOptions, powerConsumption, operatingTemperature, storageTemperature, humidity, certifications, isActive
             );

            return await _terminalModelRepository.InsertAsync(terminalModel);
        }

        public virtual async Task<TerminalModel> UpdateAsync(
            Guid id,
            Guid terminalBrandId, string modelName, string modelNumber, DateTime releaseDate, DateTime endOfLifeDate, string dimensions, double weight, string displaySize, string displayType, string keypadType, string connectivityOptions, double powerConsumption, string operatingTemperature, string storageTemperature, string humidity, string certifications, bool isActive, [CanBeNull] string? concurrencyStamp = null
        )
        {
            Check.NotNullOrWhiteSpace(modelName, nameof(modelName));
            Check.Length(modelName, nameof(modelName), TerminalModelConsts.ModelNameMaxLength);
            Check.NotNullOrWhiteSpace(modelNumber, nameof(modelNumber));
            Check.Length(modelNumber, nameof(modelNumber), TerminalModelConsts.ModelNumberMaxLength);
            Check.NotNull(releaseDate, nameof(releaseDate));
            Check.NotNull(endOfLifeDate, nameof(endOfLifeDate));
            Check.NotNullOrWhiteSpace(dimensions, nameof(dimensions));
            Check.Length(dimensions, nameof(dimensions), TerminalModelConsts.DimensionsMaxLength);
            Check.NotNullOrWhiteSpace(displaySize, nameof(displaySize));
            Check.Length(displaySize, nameof(displaySize), TerminalModelConsts.DisplaySizeMaxLength);
            Check.NotNullOrWhiteSpace(displayType, nameof(displayType));
            Check.Length(displayType, nameof(displayType), TerminalModelConsts.DisplayTypeMaxLength);
            Check.NotNullOrWhiteSpace(keypadType, nameof(keypadType));
            Check.Length(keypadType, nameof(keypadType), TerminalModelConsts.KeypadTypeMaxLength);
            Check.NotNullOrWhiteSpace(connectivityOptions, nameof(connectivityOptions));
            Check.NotNullOrWhiteSpace(operatingTemperature, nameof(operatingTemperature));
            Check.Length(operatingTemperature, nameof(operatingTemperature), TerminalModelConsts.OperatingTemperatureMaxLength);
            Check.NotNullOrWhiteSpace(storageTemperature, nameof(storageTemperature));
            Check.Length(storageTemperature, nameof(storageTemperature), TerminalModelConsts.StorageTemperatureMaxLength);
            Check.NotNullOrWhiteSpace(humidity, nameof(humidity));
            Check.Length(humidity, nameof(humidity), TerminalModelConsts.HumidityMaxLength);
            Check.NotNullOrWhiteSpace(certifications, nameof(certifications));

            var terminalModel = await _terminalModelRepository.GetAsync(id);

            terminalModel.TerminalBrandId = terminalBrandId;
            terminalModel.ModelName = modelName;
            terminalModel.ModelNumber = modelNumber;
            terminalModel.ReleaseDate = releaseDate;
            terminalModel.EndOfLifeDate = endOfLifeDate;
            terminalModel.Dimensions = dimensions;
            terminalModel.Weight = weight;
            terminalModel.DisplaySize = displaySize;
            terminalModel.DisplayType = displayType;
            terminalModel.KeypadType = keypadType;
            terminalModel.ConnectivityOptions = connectivityOptions;
            terminalModel.PowerConsumption = powerConsumption;
            terminalModel.OperatingTemperature = operatingTemperature;
            terminalModel.StorageTemperature = storageTemperature;
            terminalModel.Humidity = humidity;
            terminalModel.Certifications = certifications;
            terminalModel.IsActive = isActive;

            terminalModel.SetConcurrencyStampIfNotNull(concurrencyStamp);
            return await _terminalModelRepository.UpdateAsync(terminalModel);
        }

    }
}