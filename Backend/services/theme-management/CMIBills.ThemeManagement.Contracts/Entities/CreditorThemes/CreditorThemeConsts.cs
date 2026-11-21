namespace CMIBills.ThemeManagement.CreditorThemes;

/// <summary>
/// Constantes pour l'entité CreditorTheme
/// </summary>
public static class CreditorThemeConsts
{
    // Constantes pour CreditorTheme
    public const int CreditorIdMaxLength = 50;
    public const int CreditorNameMaxLength = 200;
    public const int CreditorShortNameMaxLength = 50;
    public const int LogoUrlMaxLength = 500;
    public const int VersionMaxLength = 20;

    // Constantes pour BrandColors
    public const int ColorMaxLength = 7; // Format: #RRGGBB
    public const string ColorRegexPattern = "^#[0-9A-Fa-f]{6}$";

    // Constantes pour Typography
    public const int FontFamilyMaxLength = 100;
    public const int FontSizeMinValue = 6;
    public const int FontSizeMaxValue = 48;
    public const int FontWeightMinValue = 100;
    public const int FontWeightMaxValue = 900;
    public const double LineHeightMinValue = 0.8;
    public const double LineHeightMaxValue = 2.0;

    // Constantes pour UiElements
    public const int RadiusMinValue = 0;
    public const int RadiusMaxValue = 50;
    public const int BorderWidthMinValue = 0;
    public const int BorderWidthMaxValue = 10;
    public const int ShadowElevationMaxLength = 100;
    public const int AnimationDurationMinValue = 100;
    public const int AnimationDurationMaxValue = 2000;

    // Constantes pour DisplayPreferences
    public const int LogoPositionMaxLength = 20;
    public const int LogoSizeMaxLength = 10;
    public const int ThemeModeMaxLength = 10;
    public const int PaymentButtonStyleMaxLength = 20;

    // F-60: server-side allow-lists for the free-text theme fields (stored XSS / CSS-injection defense).
    // Colors are already #RRGGBB-validated and every size/weight is a numeric range; these patterns reject
    // the angle-bracket / declaration-breaking characters an attacker needs. Paired with frontend encoding.
    public const string FontFamilyRegexPattern = "^[A-Za-z0-9 ,'\"\\-]+$";   // e.g. "Inter, sans-serif"
    public const string CssShadowRegexPattern = "^[A-Za-z0-9 .,()%#\\-]+$";  // e.g. "0 4px 6px -1px rgba(0, 0, 0, 0.1)"
    public const string EnumTokenRegexPattern = "^[A-Za-z0-9_-]+$";          // e.g. "top_center", "filled", "light"
    public const string SafeTextRegexPattern = "^[^<>]+$";                    // display text, no angle brackets

    // Valeurs par défaut
    public static class DefaultValues
    {
        // BrandColors
        public const string PrimaryColor = "#1E40AF";
        public const string SecondaryColor = "#3B82F6";
        public const string AccentColor = "#EF4444";
        public const string BackgroundColor = "#FFFFFF";
        public const string SurfaceColor = "#F9FAFB";
        public const string TextColor = "#1F2937";
        public const string TextSecondaryColor = "#6B7280";
        public const string BorderColor = "#E5E7EB";
        public const string SuccessColor = "#10B981";
        public const string WarningColor = "#F59E0B";
        public const string ErrorColor = "#EF4444";
        public const string InfoColor = "#3B82F6";

        // Typography
        public const string FontFamilyPrimary = "Inter, sans-serif";
        public const string FontFamilySecondary = "Roboto, sans-serif";
        public const int FontSizeTitle = 24;
        public const int FontSizeSubtitle = 18;
        public const int FontSizeBody = 14;
        public const int FontSizeCaption = 12;
        public const int FontWeightBold = 600;
        public const int FontWeightMedium = 500;
        public const int FontWeightRegular = 400;
        public const double LineHeightTitle = 1.2;
        public const double LineHeightBody = 1.5;

        // UiElements
        public const int ButtonRadius = 8;
        public const int CardRadius = 12;
        public const int BorderWidth = 1;
        public const string ShadowElevation = "0 4px 6px -1px rgba(0, 0, 0, 0.1)";
        public const int AnimationDuration = 300;
        public const string FocusRingColor = "#3B82F6";

        // DisplayPreferences
        public const bool ShowLogoOnScreen = true;
        public const bool ShowLogoOnTicket = true;
        public const string LogoPosition = "top_center";
        public const string LogoSize = "medium";
        public const string ThemeMode = "light";
        public const bool CompactLayout = false;
        public const bool ShowCreditorName = true;
        public const bool ShowAmountHighlight = true;
        public const bool EnableAnimations = true;
        public const string PaymentButtonStyle = "filled";

        // Metadata
        public const string DefaultVersion = "1.0.0";
        public const bool DefaultIsActive = true;
    }
}
