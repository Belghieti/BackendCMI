using Volo.Abp.Application.Dtos;
using System;

namespace CMIBills.MerchantConfiguration.TerminalModels
{
    public abstract class GetTerminalModelsInputBase : PagedAndSortedResultRequestDto
    {
        public string? FilterText { get; set; }

        public Guid? TerminalBrandId { get; set; }
        public string? ModelName { get; set; }
        public string? ModelNumber { get; set; }
        public DateTime? ReleaseDateMin { get; set; }
        public DateTime? ReleaseDateMax { get; set; }
        public DateTime? EndOfLifeDateMin { get; set; }
        public DateTime? EndOfLifeDateMax { get; set; }
        public string? Dimensions { get; set; }
        public double? WeightMin { get; set; }
        public double? WeightMax { get; set; }
        public string? DisplaySize { get; set; }
        public string? DisplayType { get; set; }
        public string? KeypadType { get; set; }
        public string? ConnectivityOptions { get; set; }
        public double? PowerConsumptionMin { get; set; }
        public double? PowerConsumptionMax { get; set; }
        public string? OperatingTemperature { get; set; }
        public string? StorageTemperature { get; set; }
        public string? Humidity { get; set; }
        public string? Certifications { get; set; }
        public bool? IsActive { get; set; }

        public GetTerminalModelsInputBase()
        {

        }
    }
}