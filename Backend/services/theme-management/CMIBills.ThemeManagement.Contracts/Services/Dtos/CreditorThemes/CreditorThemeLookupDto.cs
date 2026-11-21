using Volo.Abp.Application.Dtos;

namespace CMIBills.ThemeManagement.CreditorThemes;

/// <summary>
/// DTO simplifié pour les lookups de thèmes
/// </summary>
public class CreditorThemeLookupDto : EntityDto<string>
{
    public string CreditorId { get; set; } = string.Empty;
    public string CreditorName { get; set; } = string.Empty;
    public string CreditorShortName { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}
