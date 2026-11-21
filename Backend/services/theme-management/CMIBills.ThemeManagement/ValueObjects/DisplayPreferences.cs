using System.Collections.Generic;
using Volo.Abp.Domain.Values;
using CMIBills.ThemeManagement.CreditorThemes;

namespace CMIBills.ThemeManagement.ValueObjects;

/// <summary>
/// Value Object pour les préférences d'affichage
/// </summary>
public class DisplayPreferences : ValueObject
{
    public bool ShowLogoOnScreen { get; private set; }
    public bool ShowLogoOnTicket { get; private set; }
    public string LogoPosition { get; private set; } = string.Empty;
    public string LogoSize { get; private set; } = string.Empty;
    public string ThemeMode { get; private set; } = string.Empty;
    public bool CompactLayout { get; private set; }
    public bool ShowCreditorName { get; private set; }
    public bool ShowAmountHighlight { get; private set; }
    public bool EnableAnimations { get; private set; }
    public string PaymentButtonStyle { get; private set; } = string.Empty;

    private DisplayPreferences()
    {
        // Constructeur privé pour EF Core
    }

    public DisplayPreferences(
        bool? showLogoOnScreen = null,
        bool? showLogoOnTicket = null,
        string? logoPosition = null,
        string? logoSize = null,
        string? themeMode = null,
        bool? compactLayout = null,
        bool? showCreditorName = null,
        bool? showAmountHighlight = null,
        bool? enableAnimations = null,
        string? paymentButtonStyle = null)
    {
        ShowLogoOnScreen = showLogoOnScreen ?? CreditorThemeConsts.DefaultValues.ShowLogoOnScreen;
        ShowLogoOnTicket = showLogoOnTicket ?? CreditorThemeConsts.DefaultValues.ShowLogoOnTicket;
        LogoPosition = logoPosition ?? CreditorThemeConsts.DefaultValues.LogoPosition;
        LogoSize = logoSize ?? CreditorThemeConsts.DefaultValues.LogoSize;
        ThemeMode = themeMode ?? CreditorThemeConsts.DefaultValues.ThemeMode;
        CompactLayout = compactLayout ?? CreditorThemeConsts.DefaultValues.CompactLayout;
        ShowCreditorName = showCreditorName ?? CreditorThemeConsts.DefaultValues.ShowCreditorName;
        ShowAmountHighlight = showAmountHighlight ?? CreditorThemeConsts.DefaultValues.ShowAmountHighlight;
        EnableAnimations = enableAnimations ?? CreditorThemeConsts.DefaultValues.EnableAnimations;
        PaymentButtonStyle = paymentButtonStyle ?? CreditorThemeConsts.DefaultValues.PaymentButtonStyle;
    }

    protected override IEnumerable<object> GetAtomicValues()
    {
        yield return ShowLogoOnScreen;
        yield return ShowLogoOnTicket;
        yield return LogoPosition;
        yield return LogoSize;
        yield return ThemeMode;
        yield return CompactLayout;
        yield return ShowCreditorName;
        yield return ShowAmountHighlight;
        yield return EnableAnimations;
        yield return PaymentButtonStyle;
    }
}
