using CMIBills.MerchantConfiguration.Enums;
using System;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;

namespace CMIBills.MerchantConfiguration.FormLines
{
    public abstract class FormLineUpdateDtoBase
    {
        public Guid FormId { get; set; }
        [Required]
        public string Label { get; set; } = null!;
        [Required]
        public string Name { get; set; } = null!;
        public FieldType FieldType { get; set; }
        public bool IsRequired { get; set; }
        public string? Placeholder { get; set; }
        public int Order { get; set; }
        public string? DefaultValue { get; set; }
        public string? HelpText { get; set; }
        public bool IsVisible { get; set; }
        public bool IsActive { get; set; }
        public string? Icon { get; set; }
        public bool IsReadOnly { get; set; }
        public int MaxLength { get; set; }
        public int MinLength { get; set; }
        public decimal MaxValue { get; set; }
        public decimal MinValue { get; set; }
        public decimal Step { get; set; }
        public string? Regex { get; set; }
        public string? OptionsJson { get; set; }
        public string? OptionsUrl { get; set; }
        public StorageType StorageType { get; set; }
        public string? SystemKey { get; set; }
        public bool IsInfoToShow { get; set; }

    }
}