using System.Collections.Generic;
using Volo.Abp.Domain.Values;
using CMIBills.ThemeManagement.CreditorThemes;

namespace CMIBills.ThemeManagement.ValueObjects;

/// <summary>
/// Value Object pour les couleurs de la marque
/// </summary>
public class BrandColors : ValueObject
{
    public string PrimaryColor { get; private set; } = string.Empty;
    public string SecondaryColor { get; private set; } = string.Empty;
    public string AccentColor { get; private set; } = string.Empty;
    public string BackgroundColor { get; private set; } = string.Empty;
    public string SurfaceColor { get; private set; } = string.Empty;
    public string TextColor { get; private set; } = string.Empty;
    public string TextSecondaryColor { get; private set; } = string.Empty;
    public string BorderColor { get; private set; } = string.Empty;
    public string SuccessColor { get; private set; } = string.Empty;
    public string WarningColor { get; private set; } = string.Empty;
    public string ErrorColor { get; private set; } = string.Empty;
    public string InfoColor { get; private set; } = string.Empty;

    private BrandColors()
    {
        // Constructeur privé pour EF Core
    }

    public BrandColors(
        string? primaryColor = null,
        string? secondaryColor = null,
        string? accentColor = null,
        string? backgroundColor = null,
        string? surfaceColor = null,
        string? textColor = null,
        string? textSecondaryColor = null,
        string? borderColor = null,
        string? successColor = null,
        string? warningColor = null,
        string? errorColor = null,
        string? infoColor = null)
    {
        PrimaryColor = primaryColor ?? CreditorThemeConsts.DefaultValues.PrimaryColor;
        SecondaryColor = secondaryColor ?? CreditorThemeConsts.DefaultValues.SecondaryColor;
        AccentColor = accentColor ?? CreditorThemeConsts.DefaultValues.AccentColor;
        BackgroundColor = backgroundColor ?? CreditorThemeConsts.DefaultValues.BackgroundColor;
        SurfaceColor = surfaceColor ?? CreditorThemeConsts.DefaultValues.SurfaceColor;
        TextColor = textColor ?? CreditorThemeConsts.DefaultValues.TextColor;
        TextSecondaryColor = textSecondaryColor ?? CreditorThemeConsts.DefaultValues.TextSecondaryColor;
        BorderColor = borderColor ?? CreditorThemeConsts.DefaultValues.BorderColor;
        SuccessColor = successColor ?? CreditorThemeConsts.DefaultValues.SuccessColor;
        WarningColor = warningColor ?? CreditorThemeConsts.DefaultValues.WarningColor;
        ErrorColor = errorColor ?? CreditorThemeConsts.DefaultValues.ErrorColor;
        InfoColor = infoColor ?? CreditorThemeConsts.DefaultValues.InfoColor;
    }

    protected override IEnumerable<object> GetAtomicValues()
    {
        yield return PrimaryColor;
        yield return SecondaryColor;
        yield return AccentColor;
        yield return BackgroundColor;
        yield return SurfaceColor;
        yield return TextColor;
        yield return TextSecondaryColor;
        yield return BorderColor;
        yield return SuccessColor;
        yield return WarningColor;
        yield return ErrorColor;
        yield return InfoColor;
    }
}
