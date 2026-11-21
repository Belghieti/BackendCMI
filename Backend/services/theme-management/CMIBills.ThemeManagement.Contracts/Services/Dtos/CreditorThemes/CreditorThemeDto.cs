using System;
using System.ComponentModel.DataAnnotations;
using Volo.Abp.Application.Dtos;

namespace CMIBills.ThemeManagement.CreditorThemes;

/// <summary>
/// DTO pour afficher un thème de créancier
/// </summary>
public class CreditorThemeDto : FullAuditedEntityDto<string>
{
    [Required]
    [StringLength(CreditorThemeConsts.CreditorIdMaxLength)]
    public string CreditorId { get; set; } = string.Empty;

    [Required]
    [StringLength(CreditorThemeConsts.CreditorNameMaxLength)]
    public string CreditorName { get; set; } = string.Empty;

    [Required]
    [StringLength(CreditorThemeConsts.CreditorShortNameMaxLength)]
    public string CreditorShortName { get; set; } = string.Empty;

    [StringLength(CreditorThemeConsts.LogoUrlMaxLength)]
    [Url]
    public string? LogoUrl { get; set; }

    // Composants de thème
    public BrandColorsDto? BrandColors { get; set; }
    public TypographyDto? Typography { get; set; }
    public UiElementsDto? UiElements { get; set; }
    public DisplayPreferencesDto? DisplayPreferences { get; set; }

    // Métadonnées
    [Required]
    public bool IsActive { get; set; }

    [Required]
    [StringLength(CreditorThemeConsts.VersionMaxLength)]
    public string Version { get; set; } = string.Empty;
}
