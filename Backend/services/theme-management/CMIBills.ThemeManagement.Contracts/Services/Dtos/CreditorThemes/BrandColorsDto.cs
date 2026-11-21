using System.ComponentModel.DataAnnotations;

namespace CMIBills.ThemeManagement.CreditorThemes;

/// <summary>
/// DTO pour les couleurs de la marque
/// </summary>
public class BrandColorsDto
{
    [Required]
    [StringLength(CreditorThemeConsts.ColorMaxLength, MinimumLength = CreditorThemeConsts.ColorMaxLength)]
    [RegularExpression(CreditorThemeConsts.ColorRegexPattern)]
    public string PrimaryColor { get; set; } = CreditorThemeConsts.DefaultValues.PrimaryColor;

    [Required]
    [StringLength(CreditorThemeConsts.ColorMaxLength, MinimumLength = CreditorThemeConsts.ColorMaxLength)]
    [RegularExpression(CreditorThemeConsts.ColorRegexPattern)]
    public string SecondaryColor { get; set; } = CreditorThemeConsts.DefaultValues.SecondaryColor;

    [Required]
    [StringLength(CreditorThemeConsts.ColorMaxLength, MinimumLength = CreditorThemeConsts.ColorMaxLength)]
    [RegularExpression(CreditorThemeConsts.ColorRegexPattern)]
    public string AccentColor { get; set; } = CreditorThemeConsts.DefaultValues.AccentColor;

    [Required]
    [StringLength(CreditorThemeConsts.ColorMaxLength, MinimumLength = CreditorThemeConsts.ColorMaxLength)]
    [RegularExpression(CreditorThemeConsts.ColorRegexPattern)]
    public string BackgroundColor { get; set; } = CreditorThemeConsts.DefaultValues.BackgroundColor;

    [Required]
    [StringLength(CreditorThemeConsts.ColorMaxLength, MinimumLength = CreditorThemeConsts.ColorMaxLength)]
    [RegularExpression(CreditorThemeConsts.ColorRegexPattern)]
    public string SurfaceColor { get; set; } = CreditorThemeConsts.DefaultValues.SurfaceColor;

    [Required]
    [StringLength(CreditorThemeConsts.ColorMaxLength, MinimumLength = CreditorThemeConsts.ColorMaxLength)]
    [RegularExpression(CreditorThemeConsts.ColorRegexPattern)]
    public string TextColor { get; set; } = CreditorThemeConsts.DefaultValues.TextColor;

    [Required]
    [StringLength(CreditorThemeConsts.ColorMaxLength, MinimumLength = CreditorThemeConsts.ColorMaxLength)]
    [RegularExpression(CreditorThemeConsts.ColorRegexPattern)]
    public string TextSecondaryColor { get; set; } = CreditorThemeConsts.DefaultValues.TextSecondaryColor;

    [Required]
    [StringLength(CreditorThemeConsts.ColorMaxLength, MinimumLength = CreditorThemeConsts.ColorMaxLength)]
    [RegularExpression(CreditorThemeConsts.ColorRegexPattern)]
    public string BorderColor { get; set; } = CreditorThemeConsts.DefaultValues.BorderColor;

    [Required]
    [StringLength(CreditorThemeConsts.ColorMaxLength, MinimumLength = CreditorThemeConsts.ColorMaxLength)]
    [RegularExpression(CreditorThemeConsts.ColorRegexPattern)]
    public string SuccessColor { get; set; } = CreditorThemeConsts.DefaultValues.SuccessColor;

    [Required]
    [StringLength(CreditorThemeConsts.ColorMaxLength, MinimumLength = CreditorThemeConsts.ColorMaxLength)]
    [RegularExpression(CreditorThemeConsts.ColorRegexPattern)]
    public string WarningColor { get; set; } = CreditorThemeConsts.DefaultValues.WarningColor;

    [Required]
    [StringLength(CreditorThemeConsts.ColorMaxLength, MinimumLength = CreditorThemeConsts.ColorMaxLength)]
    [RegularExpression(CreditorThemeConsts.ColorRegexPattern)]
    public string ErrorColor { get; set; } = CreditorThemeConsts.DefaultValues.ErrorColor;

    [Required]
    [StringLength(CreditorThemeConsts.ColorMaxLength, MinimumLength = CreditorThemeConsts.ColorMaxLength)]
    [RegularExpression(CreditorThemeConsts.ColorRegexPattern)]
    public string InfoColor { get; set; } = CreditorThemeConsts.DefaultValues.InfoColor;
}

/// <summary>
/// DTO pour créer des couleurs de marque
/// </summary>
public class CreateBrandColorsDto : BrandColorsDto
{
}

/// <summary>
/// DTO pour mettre à jour des couleurs de marque
/// </summary>
public class UpdateBrandColorsDto : BrandColorsDto
{
}
