using System;
using System.Linq;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;
using JetBrains.Annotations;
using Volo.Abp.Domain.Entities;

using Volo.Abp;

namespace CMIBills.MerchantConfiguration.TerminalModels
{
    public abstract class TerminalModelBase : AuditedEntity<Guid>, IMultiTenant, IHasConcurrencyStamp
    {
        public virtual Guid? TenantId { get; set; }

        public virtual Guid TerminalBrandId { get; set; }

        [NotNull]
        public virtual string ModelName { get; set; }

        [NotNull]
        public virtual string ModelNumber { get; set; }

        public virtual DateTime ReleaseDate { get; set; }

        public virtual DateTime EndOfLifeDate { get; set; }

        [NotNull]
        public virtual string Dimensions { get; set; }

        public virtual double Weight { get; set; }

        [NotNull]
        public virtual string DisplaySize { get; set; }

        [NotNull]
        public virtual string DisplayType { get; set; }

        [NotNull]
        public virtual string KeypadType { get; set; }

        [NotNull]
        public virtual string ConnectivityOptions { get; set; }

        public virtual double PowerConsumption { get; set; }

        [NotNull]
        public virtual string OperatingTemperature { get; set; }

        [NotNull]
        public virtual string StorageTemperature { get; set; }

        [NotNull]
        public virtual string Humidity { get; set; }

        [NotNull]
        public virtual string Certifications { get; set; }

        public virtual bool IsActive { get; set; }

        public string ConcurrencyStamp { get; set; }

        protected TerminalModelBase()
        {

        }

        public TerminalModelBase(Guid id, Guid terminalBrandId, string modelName, string modelNumber, DateTime releaseDate, DateTime endOfLifeDate, string dimensions, double weight, string displaySize, string displayType, string keypadType, string connectivityOptions, double powerConsumption, string operatingTemperature, string storageTemperature, string humidity, string certifications, bool isActive)
        {
            ConcurrencyStamp = Guid.NewGuid().ToString("N");
            Id = id;
            Check.NotNull(modelName, nameof(modelName));
            Check.Length(modelName, nameof(modelName), TerminalModelConsts.ModelNameMaxLength, 0);
            Check.NotNull(modelNumber, nameof(modelNumber));
            Check.Length(modelNumber, nameof(modelNumber), TerminalModelConsts.ModelNumberMaxLength, 0);
            Check.NotNull(dimensions, nameof(dimensions));
            Check.Length(dimensions, nameof(dimensions), TerminalModelConsts.DimensionsMaxLength, 0);
            Check.NotNull(displaySize, nameof(displaySize));
            Check.Length(displaySize, nameof(displaySize), TerminalModelConsts.DisplaySizeMaxLength, 0);
            Check.NotNull(displayType, nameof(displayType));
            Check.Length(displayType, nameof(displayType), TerminalModelConsts.DisplayTypeMaxLength, 0);
            Check.NotNull(keypadType, nameof(keypadType));
            Check.Length(keypadType, nameof(keypadType), TerminalModelConsts.KeypadTypeMaxLength, 0);
            Check.NotNull(connectivityOptions, nameof(connectivityOptions));
            Check.NotNull(operatingTemperature, nameof(operatingTemperature));
            Check.Length(operatingTemperature, nameof(operatingTemperature), TerminalModelConsts.OperatingTemperatureMaxLength, 0);
            Check.NotNull(storageTemperature, nameof(storageTemperature));
            Check.Length(storageTemperature, nameof(storageTemperature), TerminalModelConsts.StorageTemperatureMaxLength, 0);
            Check.NotNull(humidity, nameof(humidity));
            Check.Length(humidity, nameof(humidity), TerminalModelConsts.HumidityMaxLength, 0);
            Check.NotNull(certifications, nameof(certifications));
            TerminalBrandId = terminalBrandId;
            ModelName = modelName;
            ModelNumber = modelNumber;
            ReleaseDate = releaseDate;
            EndOfLifeDate = endOfLifeDate;
            Dimensions = dimensions;
            Weight = weight;
            DisplaySize = displaySize;
            DisplayType = displayType;
            KeypadType = keypadType;
            ConnectivityOptions = connectivityOptions;
            PowerConsumption = powerConsumption;
            OperatingTemperature = operatingTemperature;
            StorageTemperature = storageTemperature;
            Humidity = humidity;
            Certifications = certifications;
            IsActive = isActive;
        }

    }
}