using System.Collections.Generic;
using Volo.Abp.Domain.Values;
using CMIBills.ThemeManagement.CreditorThemes;

namespace CMIBills.ThemeManagement.ValueObjects;

/// <summary>
/// Value Object pour la typographie
/// </summary>
public class Typography : ValueObject
{
    public string FontFamilyPrimary { get; private set; } = string.Empty;
    public string FontFamilySecondary { get; private set; } = string.Empty;
    public int FontSizeTitle { get; private set; }
    public int FontSizeSubtitle { get; private set; }
    public int FontSizeBody { get; private set; }
    public int FontSizeCaption { get; private set; }
    public int FontWeightBold { get; private set; }
    public int FontWeightMedium { get; private set; }
    public int FontWeightRegular { get; private set; }
    public double LineHeightTitle { get; private set; }
    public double LineHeightBody { get; private set; }

    private Typography()
    {
        // Constructeur privé pour EF Core
    }

    public Typography(
        string? fontFamilyPrimary = null,
        string? fontFamilySecondary = null,
        int? fontSizeTitle = null,
        int? fontSizeSubtitle = null,
        int? fontSizeBody = null,
        int? fontSizeCaption = null,
        int? fontWeightBold = null,
        int? fontWeightMedium = null,
        int? fontWeightRegular = null,
        double? lineHeightTitle = null,
        double? lineHeightBody = null)
    {
        FontFamilyPrimary = fontFamilyPrimary ?? CreditorThemeConsts.DefaultValues.FontFamilyPrimary;
        FontFamilySecondary = fontFamilySecondary ?? CreditorThemeConsts.DefaultValues.FontFamilySecondary;
        FontSizeTitle = fontSizeTitle ?? CreditorThemeConsts.DefaultValues.FontSizeTitle;
        FontSizeSubtitle = fontSizeSubtitle ?? CreditorThemeConsts.DefaultValues.FontSizeSubtitle;
        FontSizeBody = fontSizeBody ?? CreditorThemeConsts.DefaultValues.FontSizeBody;
        FontSizeCaption = fontSizeCaption ?? CreditorThemeConsts.DefaultValues.FontSizeCaption;
        FontWeightBold = fontWeightBold ?? CreditorThemeConsts.DefaultValues.FontWeightBold;
        FontWeightMedium = fontWeightMedium ?? CreditorThemeConsts.DefaultValues.FontWeightMedium;
        FontWeightRegular = fontWeightRegular ?? CreditorThemeConsts.DefaultValues.FontWeightRegular;
        LineHeightTitle = lineHeightTitle ?? CreditorThemeConsts.DefaultValues.LineHeightTitle;
        LineHeightBody = lineHeightBody ?? CreditorThemeConsts.DefaultValues.LineHeightBody;
    }

    protected override IEnumerable<object> GetAtomicValues()
    {
        yield return FontFamilyPrimary;
        yield return FontFamilySecondary;
        yield return FontSizeTitle;
        yield return FontSizeSubtitle;
        yield return FontSizeBody;
        yield return FontSizeCaption;
        yield return FontWeightBold;
        yield return FontWeightMedium;
        yield return FontWeightRegular;
        yield return LineHeightTitle;
        yield return LineHeightBody;
    }
}
