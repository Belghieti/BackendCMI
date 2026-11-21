using CMIBills.MerchantConfiguration.Enums;
using Volo.Abp.Application.Dtos;
using System;

namespace CMIBills.MerchantConfiguration.FormLines
{
    public abstract class GetFormLinesInputBase : PagedAndSortedResultRequestDto
    {
        public string? FilterText { get; set; }

        public string? Label { get; set; }
        public string? Name { get; set; }
        public FieldType? FieldType { get; set; }
        public bool? IsRequired { get; set; }
        public string? Placeholder { get; set; }
        public int? OrderMin { get; set; }
        public int? OrderMax { get; set; }
        public string? DefaultValue { get; set; }
        public string? HelpText { get; set; }
        public bool? IsVisible { get; set; }
        public bool? IsActive { get; set; }
        public string? Icon { get; set; }
        public bool? IsReadOnly { get; set; }
        public int? MaxLengthMin { get; set; }
        public int? MaxLengthMax { get; set; }
        public int? MinLengthMin { get; set; }
        public int? MinLengthMax { get; set; }
        public decimal? MaxValueMin { get; set; }
        public decimal? MaxValueMax { get; set; }
        public decimal? MinValueMin { get; set; }
        public decimal? MinValueMax { get; set; }
        public decimal? StepMin { get; set; }
        public decimal? StepMax { get; set; }
        public string? Regex { get; set; }
        public string? OptionsJson { get; set; }
        public string? OptionsUrl { get; set; }
        public StorageType? StorageType { get; set; }
        public string? SystemKey { get; set; }
        public bool? IsInfoToShow { get; set; }

        public GetFormLinesInputBase()
        {

        }
    }
}