using System;

namespace CMIBills.MerchantConfiguration.MenuLines
{
    public abstract class MenuLineExcelDtoBase
    {
        public string Name { get; set; } = null!;
        public string Code { get; set; } = null!;
        public string DisplayName { get; set; } = null!;
        public string? Icon { get; set; }
        public int Order { get; set; }
        public string? Route { get; set; }
        public string? PermissionName { get; set; }
        public bool IsActive { get; set; }
        public bool IsGroup { get; set; }
        public int? ParentId { get; set; }
    }
}