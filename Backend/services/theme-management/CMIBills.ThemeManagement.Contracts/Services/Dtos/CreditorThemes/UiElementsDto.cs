using System.ComponentModel.DataAnnotations;

namespace CMIBills.ThemeManagement.CreditorThemes;

/// <summary>
/// DTO pour les éléments UI
/// </summary>
public class UiElementsDto
{
    [Required]
    [Range(CreditorThemeConsts.RadiusMinValue, CreditorThemeConsts.RadiusMaxValue)]
    public int ButtonRadius { get; set; } = CreditorThemeConsts.DefaultValues.ButtonRadius;

    [Required]
    [Range(CreditorThemeConsts.RadiusMinValue, CreditorThemeConsts.RadiusMaxValue)]
    public int CardRadius { get; set; } = CreditorThemeConsts.DefaultValues.CardRadius;

    [Required]
    [Range(CreditorThemeConsts.BorderWidthMinValue, CreditorThemeConsts.BorderWidthMaxValue)]
    public int BorderWidth { get; set; } = CreditorThemeConsts.DefaultValues.BorderWidth;

    [Required]
    [StringLength(CreditorThemeConsts.ShadowElevationMaxLength)]
    [RegularExpression(CreditorThemeConsts.CssShadowRegexPattern)]
    public string ShadowElevation { get; set; } = CreditorThemeConsts.DefaultValues.ShadowElevation;

    [Required]
    [Range(CreditorThemeConsts.AnimationDurationMinValue, CreditorThemeConsts.AnimationDurationMaxValue)]
    public int AnimationDuration { get; set; } = CreditorThemeConsts.DefaultValues.AnimationDuration;

    [Required]
    [StringLength(CreditorThemeConsts.ColorMaxLength, MinimumLength = CreditorThemeConsts.ColorMaxLength)]
    [RegularExpression(CreditorThemeConsts.ColorRegexPattern)]
    public string FocusRingColor { get; set; } = CreditorThemeConsts.DefaultValues.FocusRingColor;
}

/// <summary>
/// DTO pour créer des éléments UI
/// </summary>
public class CreateUiElementsDto : UiElementsDto
{
}

/// <summary>
/// DTO pour mettre à jour des éléments UI
/// </summary>
public class UpdateUiElementsDto : UiElementsDto
{
}
