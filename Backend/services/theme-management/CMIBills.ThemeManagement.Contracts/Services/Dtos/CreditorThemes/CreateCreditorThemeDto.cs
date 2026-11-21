using System.ComponentModel.DataAnnotations;

namespace CMIBills.ThemeManagement.CreditorThemes;

/// <summary>
/// DTO pour créer un nouveau thème de créancier
/// </summary>
public class CreateCreditorThemeDto
{
    [Required]
    [StringLength(CreditorThemeConsts.CreditorIdMaxLength)]
    [RegularExpression(CreditorThemeConsts.SafeTextRegexPattern)]
    public string CreditorId { get; set; } = string.Empty;

    [Required]
    [StringLength(CreditorThemeConsts.CreditorNameMaxLength)]
    [RegularExpression(CreditorThemeConsts.SafeTextRegexPattern)]
    public string CreditorName { get; set; } = string.Empty;

    [Required]
    [StringLength(CreditorThemeConsts.CreditorShortNameMaxLength)]
    [RegularExpression(CreditorThemeConsts.SafeTextRegexPattern)]
    public string CreditorShortName { get; set; } = string.Empty;

    [StringLength(CreditorThemeConsts.LogoUrlMaxLength)]
    [Url]
    public string? LogoUrl { get; set; }

    public bool IsActive { get; set; } = true;

    // Composants de thème optionnels (utilisent les valeurs par défaut si null)
    public CreateBrandColorsDto? BrandColors { get; set; }
    public CreateTypographyDto? Typography { get; set; }
    public CreateUiElementsDto? UiElements { get; set; }
    public CreateDisplayPreferencesDto? DisplayPreferences { get; set; }
}
