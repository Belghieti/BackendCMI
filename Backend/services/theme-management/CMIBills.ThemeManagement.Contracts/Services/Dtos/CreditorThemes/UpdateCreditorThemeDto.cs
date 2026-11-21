using System.ComponentModel.DataAnnotations;

namespace CMIBills.ThemeManagement.CreditorThemes;

/// <summary>
/// DTO pour mettre à jour un thème de créancier
/// </summary>
public class UpdateCreditorThemeDto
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

    // Composants de thème optionnels (mise à jour partielle)
    public UpdateBrandColorsDto? BrandColors { get; set; }
    public UpdateTypographyDto? Typography { get; set; }
    public UpdateUiElementsDto? UiElements { get; set; }
    public UpdateDisplayPreferencesDto? DisplayPreferences { get; set; }

    [Required]
    public bool IsActive { get; set; }
}
