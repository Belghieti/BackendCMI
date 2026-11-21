using CMIBills.MerchantConfiguration.Enums;
using Volo.Abp.Application.Dtos;
using System;

namespace CMIBills.MerchantConfiguration.Forms
{
    public abstract class FormExcelDownloadDtoBase
    {
        public string DownloadToken { get; set; } = null!;

        public string? FilterText { get; set; }

        public string? Name { get; set; }
        public string? Code { get; set; }
        public string? Title { get; set; }
        public string? Description { get; set; }
        public Guid? BillId { get; set; }
        public FormType? FormType { get; set; }
        public int? VersionMin { get; set; }
        public int? VersionMax { get; set; }
        public bool? IsActive { get; set; }
        public Layout? Layout { get; set; }
        public string? SubmitButtonText { get; set; }
        public string? CancelButtonText { get; set; }
        public bool? ShowProgressBar { get; set; }
        public string? SubmissionLimit { get; set; }

        public FormExcelDownloadDtoBase()
        {

        }
    }
}