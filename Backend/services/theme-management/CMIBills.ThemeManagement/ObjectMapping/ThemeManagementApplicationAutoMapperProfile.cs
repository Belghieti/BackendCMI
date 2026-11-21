using AutoMapper;
using CMIBills.ThemeManagement.Entities.CreditorThemes;
using CMIBills.ThemeManagement.ValueObjects;
using CMIBills.ThemeManagement.CreditorThemes;

namespace CMIBills.ThemeManagement.ObjectMapping;

/// <summary>
/// Profil AutoMapper pour les mappings du service ThemeManagement
/// </summary>
public class ThemeManagementApplicationAutoMapperProfile : Profile
{
    public ThemeManagementApplicationAutoMapperProfile()
    {
        // ===== Entité principale =====
        CreateMap<CreditorTheme, CreditorThemeDto>();
        CreateMap<CreditorTheme, CreditorThemeLookupDto>();

        // ===== Value Objects -> DTOs =====
        CreateMap<BrandColors, BrandColorsDto>();
        CreateMap<Typography, TypographyDto>();
        CreateMap<UiElements, UiElementsDto>();
        CreateMap<DisplayPreferences, DisplayPreferencesDto>();

        // ===== DTOs Create -> Value Objects =====
        CreateMap<CreateBrandColorsDto, BrandColors>()
            .ConstructUsing(dto => new BrandColors(
                dto.PrimaryColor,
                dto.SecondaryColor,
                dto.AccentColor,
                dto.BackgroundColor,
                dto.SurfaceColor,
                dto.TextColor,
                dto.TextSecondaryColor,
                dto.BorderColor,
                dto.SuccessColor,
                dto.WarningColor,
                dto.ErrorColor,
                dto.InfoColor
            ));

        CreateMap<CreateTypographyDto, Typography>()
            .ConstructUsing(dto => new Typography(
                dto.FontFamilyPrimary,
                dto.FontFamilySecondary,
                dto.FontSizeTitle,
                dto.FontSizeSubtitle,
                dto.FontSizeBody,
                dto.FontSizeCaption,
                dto.FontWeightBold,
                dto.FontWeightMedium,
                dto.FontWeightRegular,
                dto.LineHeightTitle,
                dto.LineHeightBody
            ));

        CreateMap<CreateUiElementsDto, UiElements>()
            .ConstructUsing(dto => new UiElements(
                dto.ButtonRadius,
                dto.CardRadius,
                dto.BorderWidth,
                dto.ShadowElevation,
                dto.AnimationDuration,
                dto.FocusRingColor
            ));

        CreateMap<CreateDisplayPreferencesDto, DisplayPreferences>()
            .ConstructUsing(dto => new DisplayPreferences(
                dto.ShowLogoOnScreen,
                dto.ShowLogoOnTicket,
                dto.LogoPosition,
                dto.LogoSize,
                dto.ThemeMode,
                dto.CompactLayout,
                dto.ShowCreditorName,
                dto.ShowAmountHighlight,
                dto.EnableAnimations,
                dto.PaymentButtonStyle
            ));

        // ===== DTOs Update -> Value Objects =====
        CreateMap<UpdateBrandColorsDto, BrandColors>()
            .ConstructUsing(dto => new BrandColors(
                dto.PrimaryColor,
                dto.SecondaryColor,
                dto.AccentColor,
                dto.BackgroundColor,
                dto.SurfaceColor,
                dto.TextColor,
                dto.TextSecondaryColor,
                dto.BorderColor,
                dto.SuccessColor,
                dto.WarningColor,
                dto.ErrorColor,
                dto.InfoColor
            ));

        CreateMap<UpdateTypographyDto, Typography>()
            .ConstructUsing(dto => new Typography(
                dto.FontFamilyPrimary,
                dto.FontFamilySecondary,
                dto.FontSizeTitle,
                dto.FontSizeSubtitle,
                dto.FontSizeBody,
                dto.FontSizeCaption,
                dto.FontWeightBold,
                dto.FontWeightMedium,
                dto.FontWeightRegular,
                dto.LineHeightTitle,
                dto.LineHeightBody
            ));

        CreateMap<UpdateUiElementsDto, UiElements>()
            .ConstructUsing(dto => new UiElements(
                dto.ButtonRadius,
                dto.CardRadius,
                dto.BorderWidth,
                dto.ShadowElevation,
                dto.AnimationDuration,
                dto.FocusRingColor
            ));

        CreateMap<UpdateDisplayPreferencesDto, DisplayPreferences>()
            .ConstructUsing(dto => new DisplayPreferences(
                dto.ShowLogoOnScreen,
                dto.ShowLogoOnTicket,
                dto.LogoPosition,
                dto.LogoSize,
                dto.ThemeMode,
                dto.CompactLayout,
                dto.ShowCreditorName,
                dto.ShowAmountHighlight,
                dto.EnableAnimations,
                dto.PaymentButtonStyle
            ));
    }
}
