using System.ComponentModel.DataAnnotations;

namespace CMIBills.ThemeManagement.CreditorThemes;

/// <summary>
/// DTO pour la typographie
/// </summary>
public class TypographyDto
{
    [Required]
    [StringLength(CreditorThemeConsts.FontFamilyMaxLength)]
    [RegularExpression(CreditorThemeConsts.FontFamilyRegexPattern)]
    public string FontFamilyPrimary { get; set; } = CreditorThemeConsts.DefaultValues.FontFamilyPrimary;

    [Required]
    [StringLength(CreditorThemeConsts.FontFamilyMaxLength)]
    [RegularExpression(CreditorThemeConsts.FontFamilyRegexPattern)]
    public string FontFamilySecondary { get; set; } = CreditorThemeConsts.DefaultValues.FontFamilySecondary;

    [Required]
    [Range(CreditorThemeConsts.FontSizeMinValue, CreditorThemeConsts.FontSizeMaxValue)]
    public int FontSizeTitle { get; set; } = CreditorThemeConsts.DefaultValues.FontSizeTitle;

    [Required]
    [Range(CreditorThemeConsts.FontSizeMinValue, CreditorThemeConsts.FontSizeMaxValue)]
    public int FontSizeSubtitle { get; set; } = CreditorThemeConsts.DefaultValues.FontSizeSubtitle;

    [Required]
    [Range(CreditorThemeConsts.FontSizeMinValue, CreditorThemeConsts.FontSizeMaxValue)]
    public int FontSizeBody { get; set; } = CreditorThemeConsts.DefaultValues.FontSizeBody;

    [Required]
    [Range(CreditorThemeConsts.FontSizeMinValue, CreditorThemeConsts.FontSizeMaxValue)]
    public int FontSizeCaption { get; set; } = CreditorThemeConsts.DefaultValues.FontSizeCaption;

    [Required]
    [Range(CreditorThemeConsts.FontWeightMinValue, CreditorThemeConsts.FontWeightMaxValue)]
    public int FontWeightBold { get; set; } = CreditorThemeConsts.DefaultValues.FontWeightBold;

    [Required]
    [Range(CreditorThemeConsts.FontWeightMinValue, CreditorThemeConsts.FontWeightMaxValue)]
    public int FontWeightMedium { get; set; } = CreditorThemeConsts.DefaultValues.FontWeightMedium;

    [Required]
    [Range(CreditorThemeConsts.FontWeightMinValue, CreditorThemeConsts.FontWeightMaxValue)]
    public int FontWeightRegular { get; set; } = CreditorThemeConsts.DefaultValues.FontWeightRegular;

    [Required]
    [Range(CreditorThemeConsts.LineHeightMinValue, CreditorThemeConsts.LineHeightMaxValue)]
    public double LineHeightTitle { get; set; } = CreditorThemeConsts.DefaultValues.LineHeightTitle;

    [Required]
    [Range(CreditorThemeConsts.LineHeightMinValue, CreditorThemeConsts.LineHeightMaxValue)]
    public double LineHeightBody { get; set; } = CreditorThemeConsts.DefaultValues.LineHeightBody;
}

/// <summary>
/// DTO pour créer une typographie
/// </summary>
public class CreateTypographyDto : TypographyDto
{
}

/// <summary>
/// DTO pour mettre à jour une typographie
/// </summary>
public class UpdateTypographyDto : TypographyDto
{
}
