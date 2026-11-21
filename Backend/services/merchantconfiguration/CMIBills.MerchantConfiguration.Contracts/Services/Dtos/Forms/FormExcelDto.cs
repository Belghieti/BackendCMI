using CMIBills.MerchantConfiguration.Enums;
using System;

namespace CMIBills.MerchantConfiguration.Forms
{
    public abstract class FormExcelDtoBase
    {
        public string Name { get; set; } = null!;
        public string Code { get; set; } = null!;
        public string? Title { get; set; }
        public string? Description { get; set; }
        public Guid? BillId { get; set; }
        public FormType? FormType { get; set; }
        public int Version { get; set; }
        public bool IsActive { get; set; }
        public Layout? Layout { get; set; }
        public string? SubmitButtonText { get; set; }
        public string? CancelButtonText { get; set; }
        public bool ShowProgressBar { get; set; }
        public string? SubmissionLimit { get; set; }
    }
}