using System.Collections.Generic;
using Volo.Abp.Domain.Values;
using CMIBills.ThemeManagement.CreditorThemes;

namespace CMIBills.ThemeManagement.ValueObjects;

/// <summary>
/// Value Object pour les éléments UI
/// </summary>
public class UiElements : ValueObject
{
    public int ButtonRadius { get; private set; }
    public int CardRadius { get; private set; }
    public int BorderWidth { get; private set; }
    public string ShadowElevation { get; private set; } = string.Empty;
    public int AnimationDuration { get; private set; }
    public string FocusRingColor { get; private set; } = string.Empty;

    private UiElements()
    {
        // Constructeur privé pour EF Core
    }

    public UiElements(
        int? buttonRadius = null,
        int? cardRadius = null,
        int? borderWidth = null,
        string? shadowElevation = null,
        int? animationDuration = null,
        string? focusRingColor = null)
    {
        ButtonRadius = buttonRadius ?? CreditorThemeConsts.DefaultValues.ButtonRadius;
        CardRadius = cardRadius ?? CreditorThemeConsts.DefaultValues.CardRadius;
        BorderWidth = borderWidth ?? CreditorThemeConsts.DefaultValues.BorderWidth;
        ShadowElevation = shadowElevation ?? CreditorThemeConsts.DefaultValues.ShadowElevation;
        AnimationDuration = animationDuration ?? CreditorThemeConsts.DefaultValues.AnimationDuration;
        FocusRingColor = focusRingColor ?? CreditorThemeConsts.DefaultValues.FocusRingColor;
    }

    protected override IEnumerable<object> GetAtomicValues()
    {
        yield return ButtonRadius;
        yield return CardRadius;
        yield return BorderWidth;
        yield return ShadowElevation;
        yield return AnimationDuration;
        yield return FocusRingColor;
    }
}
