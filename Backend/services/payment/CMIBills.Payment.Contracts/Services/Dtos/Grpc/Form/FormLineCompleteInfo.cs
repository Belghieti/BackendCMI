using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.Payment.Services.Dtos.Grpc.Form
{
    public class FormLineCompleteInfo
    {
        public int Id { get; set; }
        public Guid FormId { get; set; }
        public string Label { get; set; }
        public string Name { get; set; }
        public int FieldType { get; set; }
        public bool IsRequired { get; set; }
        public string Placeholder { get; set; }
        public int Order { get; set; }
        public string DefaultValue { get; set; }
        public string HelpText { get; set; }
        public bool IsVisible { get; set; }
        public bool IsActive { get; set; }
        public string Icon { get; set; }
        public bool IsReadOnly { get; set; }
        public int MaxLength { get; set; }
        public int MinLength { get; set; }
        public decimal MaxValue { get; set; }
        public decimal MinValue { get; set; }
        public decimal Step { get; set; }
        public string Regex { get; set; }
        public string OptionsJson { get; set; }
        public string OptionsUrl { get; set; }
        public int StorageType { get; set; }
        public string SystemKey { get; set; }
        public DateTime CreationTime { get; set; }
        public Guid? CreatorId { get; set; }
        public DateTime? LastModificationTime { get; set; }
        public Guid? LastModifierId { get; set; }
        public bool IsInfoToShow { get; set; }
    }
}
