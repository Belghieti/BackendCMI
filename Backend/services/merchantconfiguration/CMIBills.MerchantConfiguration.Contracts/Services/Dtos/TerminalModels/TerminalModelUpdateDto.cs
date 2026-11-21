using System;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;
using Volo.Abp.Domain.Entities;

namespace CMIBills.MerchantConfiguration.TerminalModels
{
    public abstract class TerminalModelUpdateDtoBase : IHasConcurrencyStamp
    {
        public Guid TerminalBrandId { get; set; }
        [Required]
        [StringLength(TerminalModelConsts.ModelNameMaxLength)]
        public string ModelName { get; set; } = null!;
        [Required]
        [StringLength(TerminalModelConsts.ModelNumberMaxLength)]
        public string ModelNumber { get; set; } = null!;
        [Required]
        public DateTime ReleaseDate { get; set; }
        [Required]
        public DateTime EndOfLifeDate { get; set; }
        [Required]
        [StringLength(TerminalModelConsts.DimensionsMaxLength)]
        public string Dimensions { get; set; } = null!;
        [Required]
        public double Weight { get; set; }
        [Required]
        [StringLength(TerminalModelConsts.DisplaySizeMaxLength)]
        public string DisplaySize { get; set; } = null!;
        [Required]
        [StringLength(TerminalModelConsts.DisplayTypeMaxLength)]
        public string DisplayType { get; set; } = null!;
        [Required]
        [StringLength(TerminalModelConsts.KeypadTypeMaxLength)]
        public string KeypadType { get; set; } = null!;
        [Required]
        public string ConnectivityOptions { get; set; } = null!;
        [Required]
        public double PowerConsumption { get; set; }
        [Required]
        [StringLength(TerminalModelConsts.OperatingTemperatureMaxLength)]
        public string OperatingTemperature { get; set; } = null!;
        [Required]
        [StringLength(TerminalModelConsts.StorageTemperatureMaxLength)]
        public string StorageTemperature { get; set; } = null!;
        [Required]
        [StringLength(TerminalModelConsts.HumidityMaxLength)]
        public string Humidity { get; set; } = null!;
        [Required]
        public string Certifications { get; set; } = null!;
        [Required]
        public bool IsActive { get; set; }

        public string ConcurrencyStamp { get; set; } = null!;
    }
}