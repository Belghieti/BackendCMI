using Volo.Abp.Application.Dtos;
using System;

namespace CMIBills.MerchantConfiguration.BillGroups
{
    public abstract class BillGroupExcelDownloadDtoBase
    {
        public string DownloadToken { get; set; } = null!;

        public string? FilterText { get; set; }

        public string? Code { get; set; }
        public Guid? BillId { get; set; }
        public string? BillCode { get; set; }
        public string? BillerCode { get; set; }
        public string? Name { get; set; }
        public bool? IsActive { get; set; }

        public BillGroupExcelDownloadDtoBase()
        {

        }
    }
}