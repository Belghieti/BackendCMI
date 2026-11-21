using System;
using System.Collections.Generic;

using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Entities;

namespace CMIBills.MerchantConfiguration.TerminalModels
{
    public abstract class TerminalModelDtoBase : AuditedEntityDto<Guid>, IHasConcurrencyStamp
    {
        public Guid TerminalBrandId { get; set; }
        public string ModelName { get; set; } = null!;
        public string ModelNumber { get; set; } = null!;
        public DateTime ReleaseDate { get; set; }
        public DateTime EndOfLifeDate { get; set; }
        public string Dimensions { get; set; } = null!;
        public double Weight { get; set; }
        public string DisplaySize { get; set; } = null!;
        public string DisplayType { get; set; } = null!;
        public string KeypadType { get; set; } = null!;
        public string ConnectivityOptions { get; set; } = null!;
        public double PowerConsumption { get; set; }
        public string OperatingTemperature { get; set; } = null!;
        public string StorageTemperature { get; set; } = null!;
        public string Humidity { get; set; } = null!;
        public string Certifications { get; set; } = null!;
        public bool IsActive { get; set; }

        public string ConcurrencyStamp { get; set; } = null!;

    }
}