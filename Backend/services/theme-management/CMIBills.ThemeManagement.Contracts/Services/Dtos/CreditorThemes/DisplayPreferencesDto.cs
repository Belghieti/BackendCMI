using System.ComponentModel.DataAnnotations;

namespace CMIBills.ThemeManagement.CreditorThemes;

/// <summary>
/// DTO pour les préférences d'affichage
/// </summary>
public class DisplayPreferencesDto
{
    [Required]
    public bool ShowLogoOnScreen { get; set; } = CreditorThemeConsts.DefaultValues.ShowLogoOnScreen;

    [Required]
    public bool ShowLogoOnTicket { get; set; } = CreditorThemeConsts.DefaultValues.ShowLogoOnTicket;

    [Required]
    [StringLength(CreditorThemeConsts.LogoPositionMaxLength)]
    [RegularExpression(CreditorThemeConsts.EnumTokenRegexPattern)]
    public string LogoPosition { get; set; } = CreditorThemeConsts.DefaultValues.LogoPosition;

    [Required]
    [StringLength(CreditorThemeConsts.LogoSizeMaxLength)]
    [RegularExpression(CreditorThemeConsts.EnumTokenRegexPattern)]
    public string LogoSize { get; set; } = CreditorThemeConsts.DefaultValues.LogoSize;

    [Required]
    [StringLength(CreditorThemeConsts.ThemeModeMaxLength)]
    [RegularExpression(CreditorThemeConsts.EnumTokenRegexPattern)]
    public string ThemeMode { get; set; } = CreditorThemeConsts.DefaultValues.ThemeMode;

    [Required]
    public bool CompactLayout { get; set; } = CreditorThemeConsts.DefaultValues.CompactLayout;

    [Required]
    public bool ShowCreditorName { get; set; } = CreditorThemeConsts.DefaultValues.ShowCreditorName;

    [Required]
    public bool ShowAmountHighlight { get; set; } = CreditorThemeConsts.DefaultValues.ShowAmountHighlight;

    [Required]
    public bool EnableAnimations { get; set; } = CreditorThemeConsts.DefaultValues.EnableAnimations;

    [Required]
    [StringLength(CreditorThemeConsts.PaymentButtonStyleMaxLength)]
    [RegularExpression(CreditorThemeConsts.EnumTokenRegexPattern)]
    public string PaymentButtonStyle { get; set; } = CreditorThemeConsts.DefaultValues.PaymentButtonStyle;
}

/// <summary>
/// DTO pour créer des préférences d'affichage
/// </summary>
public class CreateDisplayPreferencesDto : DisplayPreferencesDto
{
}

/// <summary>
/// DTO pour mettre à jour des préférences d'affichage
/// </summary>
public class UpdateDisplayPreferencesDto : DisplayPreferencesDto
{
}
