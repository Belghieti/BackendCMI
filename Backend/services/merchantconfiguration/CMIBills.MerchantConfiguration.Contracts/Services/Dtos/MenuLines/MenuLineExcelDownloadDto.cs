using Volo.Abp.Application.Dtos;
using System;

namespace CMIBills.MerchantConfiguration.MenuLines
{
    public abstract class MenuLineExcelDownloadDtoBase
    {
        public string DownloadToken { get; set; } = null!;

        public string? FilterText { get; set; }

        public string? Name { get; set; }
        public string? Code { get; set; }
        public string? DisplayName { get; set; }
        public string? Icon { get; set; }
        public int? OrderMin { get; set; }
        public int? OrderMax { get; set; }
        public string? Route { get; set; }
        public string? PermissionName { get; set; }
        public bool? IsActive { get; set; }
        public bool? IsGroup { get; set; }
        public int? ParentIdMin { get; set; }
        public int? ParentIdMax { get; set; }

        public MenuLineExcelDownloadDtoBase()
        {

        }
    }
}