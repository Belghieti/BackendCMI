using CMIBills.MerchantConfiguration.Enums;
using System;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;

namespace CMIBills.MerchantConfiguration.Forms
{
    public abstract class FormCreateDtoBase
    {
        [Required]
        public string Name { get; set; } = null!;
        [Required]
        public string Code { get; set; } = null!;
        public string? Title { get; set; }
        public string? Description { get; set; }
        public Guid? BillId { get; set; }
        public FormType? FormType { get; set; }
        public int Version { get; set; }
        public bool IsActive { get; set; } = true;
        public Layout? Layout { get; set; }
        public string? SubmitButtonText { get; set; }
        public string? CancelButtonText { get; set; }
        public bool ShowProgressBar { get; set; } = false;
        public string? SubmissionLimit { get; set; }
    }
}