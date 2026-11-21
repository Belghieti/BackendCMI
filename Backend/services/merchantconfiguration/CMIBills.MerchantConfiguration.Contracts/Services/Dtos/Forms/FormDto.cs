using CMIBills.MerchantConfiguration.Enums;
using System;
using System.Collections.Generic;
using CMIBills.MerchantConfiguration.FormLines;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Entities;

namespace CMIBills.MerchantConfiguration.Forms
{
    public abstract class FormDtoBase : FullAuditedEntityDto<Guid>, IHasConcurrencyStamp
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

        public string ConcurrencyStamp { get; set; } = null!;

        public List<FormLineDto> FormLines { get; set; } = new();
    }
}