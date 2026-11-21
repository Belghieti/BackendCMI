using System;
using System.Collections.Generic;

namespace CMIBills.MerchantConfiguration.Tests.Accessibility;

/// <summary>
/// Configuration des tests d'accessibilité pour le service Merchant Configuration
/// Définit les paramètres et configurations spécifiques aux tests d'accessibilité
/// </summary>
public static class AccessibilityTestConfiguration
{
    /// <summary>
    /// Configuration des tests d'accessibilité de base
    /// </summary>
    public static class BasicAccessibility
    {
        public const int MaxAccessibilityIssues = 0;
        public const int MaxColorContrastIssues = 0;
        public const int MaxKeyboardNavigationIssues = 0;
        public const int MaxScreenReaderIssues = 0;
        public const int MaxFocusManagementIssues = 0;

        public static readonly string[] AccessibilityComponents = {
            "Navigation",
            "Forms",
            "Buttons",
            "Links",
            "Tables",
            "Images",
            "Videos",
            "Audio",
            "Animations"
        };

        public static readonly string[] AccessibilityTypes = {
            "NavigationAccessibility",
            "FormAccessibility",
            "ButtonAccessibility",
            "LinkAccessibility",
            "TableAccessibility",
            "ImageAccessibility",
            "VideoAccessibility",
            "AudioAccessibility",
            "AnimationAccessibility"
        };

        public static readonly string[] AccessibilityValidationTypes = {
            "NavigationValidation",
            "FormValidation",
            "ButtonValidation",
            "LinkValidation",
            "TableValidation",
            "ImageValidation",
            "VideoValidation",
            "AudioValidation",
            "AnimationValidation"
        };

        public const int MaxAccessibilityValidationTimeMinutes = 10;
        public const int MaxColorContrastValidationTimeMinutes = 2;
        public const int MaxKeyboardNavigationValidationTimeMinutes = 5;
        public const int MaxScreenReaderValidationTimeMinutes = 3;
        public const int MaxFocusManagementValidationTimeMinutes = 2;
    }

    /// <summary>
    /// Configuration des tests d'accessibilité de navigation
    /// </summary>
    public static class NavigationAccessibility
    {
        public const int MaxNavigationAccessibilityIssues = 0;
        public const int MaxNavigationKeyboardIssues = 0;
        public const int MaxNavigationScreenReaderIssues = 0;
        public const int MaxNavigationFocusIssues = 0;
        public const int MaxNavigationTabOrderIssues = 0;

        public static readonly string[] NavigationTypes = {
            "MainNavigation",
            "SecondaryNavigation",
            "BreadcrumbNavigation",
            "PaginationNavigation",
            "TabNavigation",
            "MenuNavigation",
            "CustomNavigation"
        };

        public static readonly string[] NavigationComponents = {
            "NavigationMenu",
            "NavigationLinks",
            "NavigationButtons",
            "NavigationDropdowns",
            "NavigationTabs",
            "NavigationBreadcrumbs",
            "NavigationPagination",
            "CustomNavigation"
        };

        public static readonly string[] NavigationValidationTypes = {
            "MainNavigationValidation",
            "SecondaryNavigationValidation",
            "BreadcrumbNavigationValidation",
            "PaginationNavigationValidation",
            "TabNavigationValidation",
            "MenuNavigationValidation",
            "CustomNavigationValidation"
        };

        public static readonly string[] NavigationKeyboardShortcuts = {
            "Tab",
            "Shift+Tab",
            "Enter",
            "Space",
            "ArrowKeys",
            "Escape",
            "Home",
            "End"
        };

        public const int MaxNavigationValidationTimeMinutes = 15;
        public const int MaxNavigationKeyboardValidationTimeMinutes = 10;
        public const int MaxNavigationScreenReaderValidationTimeMinutes = 8;
        public const int MaxNavigationFocusValidationTimeMinutes = 5;
        public const int MaxNavigationTabOrderValidationTimeMinutes = 7;
    }

    /// <summary>
    /// Configuration des tests d'accessibilité de formulaires
    /// </summary>
    public static class FormAccessibility
    {
        public const int MaxFormAccessibilityIssues = 0;
        public const int MaxFormLabelIssues = 0;
        public const int MaxFormValidationIssues = 0;
        public const int MaxFormErrorIssues = 0;
        public const int MaxFormKeyboardIssues = 0;

        public static readonly string[] FormTypes = {
            "LoginForm",
            "RegistrationForm",
            "ContactForm",
            "SearchForm",
            "FilterForm",
            "CustomForm"
        };

        public static readonly string[] FormComponents = {
            "FormFields",
            "FormLabels",
            "FormButtons",
            "FormValidation",
            "FormErrors",
            "FormHelp",
            "FormCustom"
        };

        public static readonly string[] FormValidationTypes = {
            "LoginFormValidation",
            "RegistrationFormValidation",
            "ContactFormValidation",
            "SearchFormValidation",
            "FilterFormValidation",
            "CustomFormValidation"
        };

        public static readonly string[] FormAccessibilityAttributes = {
            "aria-label",
            "aria-labelledby",
            "aria-describedby",
            "aria-required",
            "aria-invalid",
            "aria-expanded",
            "aria-controls",
            "aria-haspopup"
        };

        public const int MaxFormValidationTimeMinutes = 20;
        public const int MaxFormLabelValidationTimeMinutes = 10;
        public const int MaxFormValidationValidationTimeMinutes = 15;
        public const int MaxFormErrorValidationTimeMinutes = 12;
        public const int MaxFormKeyboardValidationTimeMinutes = 8;
    }

    /// <summary>
    /// Configuration des tests d'accessibilité de boutons
    /// </summary>
    public static class ButtonAccessibility
    {
        public const int MaxButtonAccessibilityIssues = 0;
        public const int MaxButtonLabelIssues = 0;
        public const int MaxButtonKeyboardIssues = 0;
        public const int MaxButtonFocusIssues = 0;
        public const int MaxButtonScreenReaderIssues = 0;

        public static readonly string[] ButtonTypes = {
            "PrimaryButton",
            "SecondaryButton",
            "ActionButton",
            "CancelButton",
            "SubmitButton",
            "CustomButton"
        };

        public static readonly string[] ButtonComponents = {
            "ButtonText",
            "ButtonIcon",
            "ButtonTooltip",
            "ButtonState",
            "ButtonCustom"
        };

        public static readonly string[] ButtonValidationTypes = {
            "PrimaryButtonValidation",
            "SecondaryButtonValidation",
            "ActionButtonValidation",
            "CancelButtonValidation",
            "SubmitButtonValidation",
            "CustomButtonValidation"
        };

        public static readonly string[] ButtonAccessibilityAttributes = {
            "aria-label",
            "aria-labelledby",
            "aria-describedby",
            "aria-expanded",
            "aria-controls",
            "aria-haspopup",
            "aria-pressed",
            "aria-current"
        };

        public const int MaxButtonValidationTimeMinutes = 12;
        public const int MaxButtonLabelValidationTimeMinutes = 5;
        public const int MaxButtonKeyboardValidationTimeMinutes = 6;
        public const int MaxButtonFocusValidationTimeMinutes = 4;
        public const int MaxButtonScreenReaderValidationTimeMinutes = 7;
    }

    /// <summary>
    /// Configuration des tests d'accessibilité de liens
    /// </summary>
    public static class LinkAccessibility
    {
        public const int MaxLinkAccessibilityIssues = 0;
        public const int MaxLinkLabelIssues = 0;
        public const int MaxLinkKeyboardIssues = 0;
        public const int MaxLinkFocusIssues = 0;
        public const int MaxLinkScreenReaderIssues = 0;

        public static readonly string[] LinkTypes = {
            "NavigationLink",
            "ActionLink",
            "ExternalLink",
            "InternalLink",
            "CustomLink"
        };

        public static readonly string[] LinkComponents = {
            "LinkText",
            "LinkIcon",
            "LinkTooltip",
            "LinkState",
            "LinkCustom"
        };

        public static readonly string[] LinkValidationTypes = {
            "NavigationLinkValidation",
            "ActionLinkValidation",
            "ExternalLinkValidation",
            "InternalLinkValidation",
            "CustomLinkValidation"
        };

        public static readonly string[] LinkAccessibilityAttributes = {
            "aria-label",
            "aria-labelledby",
            "aria-describedby",
            "aria-expanded",
            "aria-controls",
            "aria-haspopup",
            "aria-current",
            "aria-selected"
        };

        public const int MaxLinkValidationTimeMinutes = 10;
        public const int MaxLinkLabelValidationTimeMinutes = 4;
        public const int MaxLinkKeyboardValidationTimeMinutes = 5;
        public const int MaxLinkFocusValidationTimeMinutes = 3;
        public const int MaxLinkScreenReaderValidationTimeMinutes = 6;
    }

    /// <summary>
    /// Configuration des tests d'accessibilité de tableaux
    /// </summary>
    public static class TableAccessibility
    {
        public const int MaxTableAccessibilityIssues = 0;
        public const int MaxTableHeaderIssues = 0;
        public const int MaxTableCaptionIssues = 0;
        public const int MaxTableKeyboardIssues = 0;
        public const int MaxTableScreenReaderIssues = 0;

        public static readonly string[] TableTypes = {
            "DataTable",
            "LayoutTable",
            "SummaryTable",
            "CustomTable"
        };

        public static readonly string[] TableComponents = {
            "TableCaption",
            "TableHeaders",
            "TableRows",
            "TableCells",
            "TableCustom"
        };

        public static readonly string[] TableValidationTypes = {
            "DataTableValidation",
            "LayoutTableValidation",
            "SummaryTableValidation",
            "CustomTableValidation"
        };

        public static readonly string[] TableAccessibilityAttributes = {
            "aria-label",
            "aria-labelledby",
            "aria-describedby",
            "aria-expanded",
            "aria-controls",
            "aria-haspopup",
            "aria-current",
            "aria-selected"
        };

        public const int MaxTableValidationTimeMinutes = 18;
        public const int MaxTableHeaderValidationTimeMinutes = 8;
        public const int MaxTableCaptionValidationTimeMinutes = 6;
        public const int MaxTableKeyboardValidationTimeMinutes = 10;
        public const int MaxTableScreenReaderValidationTimeMinutes = 12;
    }

    /// <summary>
    /// Configuration des tests d'accessibilité d'images
    /// </summary>
    public static class ImageAccessibility
    {
        public const int MaxImageAccessibilityIssues = 0;
        public const int MaxImageAltTextIssues = 0;
        public const int MaxImageCaptionIssues = 0;
        public const int MaxImageKeyboardIssues = 0;
        public const int MaxImageScreenReaderIssues = 0;

        public static readonly string[] ImageTypes = {
            "DecorativeImage",
            "InformativeImage",
            "FunctionalImage",
            "CustomImage"
        };

        public static readonly string[] ImageComponents = {
            "ImageAltText",
            "ImageCaption",
            "ImageTitle",
            "ImageCustom"
        };

        public static readonly string[] ImageValidationTypes = {
            "DecorativeImageValidation",
            "InformativeImageValidation",
            "FunctionalImageValidation",
            "CustomImageValidation"
        };

        public static readonly string[] ImageAccessibilityAttributes = {
            "alt",
            "title",
            "aria-label",
            "aria-labelledby",
            "aria-describedby",
            "aria-hidden",
            "aria-expanded",
            "aria-controls"
        };

        public const int MaxImageValidationTimeMinutes = 14;
        public const int MaxImageAltTextValidationTimeMinutes = 6;
        public const int MaxImageCaptionValidationTimeMinutes = 5;
        public const int MaxImageKeyboardValidationTimeMinutes = 7;
        public const int MaxImageScreenReaderValidationTimeMinutes = 8;
    }

    /// <summary>
    /// Configuration des tests d'accessibilité de vidéos
    /// </summary>
    public static class VideoAccessibility
    {
        public const int MaxVideoAccessibilityIssues = 0;
        public const int MaxVideoCaptionIssues = 0;
        public const int MaxVideoTranscriptIssues = 0;
        public const int MaxVideoKeyboardIssues = 0;
        public const int MaxVideoScreenReaderIssues = 0;

        public static readonly string[] VideoTypes = {
            "EducationalVideo",
            "PromotionalVideo",
            "InstructionalVideo",
            "CustomVideo"
        };

        public static readonly string[] VideoComponents = {
            "VideoCaption",
            "VideoTranscript",
            "VideoControls",
            "VideoCustom"
        };

        public static readonly string[] VideoValidationTypes = {
            "EducationalVideoValidation",
            "PromotionalVideoValidation",
            "InstructionalVideoValidation",
            "CustomVideoValidation"
        };

        public static readonly string[] VideoAccessibilityAttributes = {
            "aria-label",
            "aria-labelledby",
            "aria-describedby",
            "aria-expanded",
            "aria-controls",
            "aria-haspopup",
            "aria-current",
            "aria-selected"
        };

        public const int MaxVideoValidationTimeMinutes = 22;
        public const int MaxVideoCaptionValidationTimeMinutes = 10;
        public const int MaxVideoTranscriptValidationTimeMinutes = 12;
        public const int MaxVideoKeyboardValidationTimeMinutes = 8;
        public const int MaxVideoScreenReaderValidationTimeMinutes = 15;
    }

    /// <summary>
    /// Configuration des tests d'accessibilité d'audio
    /// </summary>
    public static class AudioAccessibility
    {
        public const int MaxAudioAccessibilityIssues = 0;
        public const int MaxAudioTranscriptIssues = 0;
        public const int MaxAudioKeyboardIssues = 0;
        public const int MaxAudioScreenReaderIssues = 0;
        public const int MaxAudioControlIssues = 0;

        public static readonly string[] AudioTypes = {
            "EducationalAudio",
            "PromotionalAudio",
            "InstructionalAudio",
            "CustomAudio"
        };

        public static readonly string[] AudioComponents = {
            "AudioTranscript",
            "AudioControls",
            "AudioCustom"
        };

        public static readonly string[] AudioValidationTypes = {
            "EducationalAudioValidation",
            "PromotionalAudioValidation",
            "InstructionalAudioValidation",
            "CustomAudioValidation"
        };

        public static readonly string[] AudioAccessibilityAttributes = {
            "aria-label",
            "aria-labelledby",
            "aria-describedby",
            "aria-expanded",
            "aria-controls",
            "aria-haspopup",
            "aria-current",
            "aria-selected"
        };

        public const int MaxAudioValidationTimeMinutes = 20;
        public const int MaxAudioTranscriptValidationTimeMinutes = 10;
        public const int MaxAudioKeyboardValidationTimeMinutes = 8;
        public const int MaxAudioScreenReaderValidationTimeMinutes = 12;
        public const int MaxAudioControlValidationTimeMinutes = 6;
    }

    /// <summary>
    /// Configuration des tests d'accessibilité d'animations
    /// </summary>
    public static class AnimationAccessibility
    {
        public const int MaxAnimationAccessibilityIssues = 0;
        public const int MaxAnimationMotionIssues = 0;
        public const int MaxAnimationKeyboardIssues = 0;
        public const int MaxAnimationScreenReaderIssues = 0;
        public const int MaxAnimationFocusIssues = 0;

        public static readonly string[] AnimationTypes = {
            "LoadingAnimation",
            "TransitionAnimation",
            "InteractiveAnimation",
            "CustomAnimation"
        };

        public static readonly string[] AnimationComponents = {
            "AnimationControls",
            "AnimationCustom"
        };

        public static readonly string[] AnimationValidationTypes = {
            "LoadingAnimationValidation",
            "TransitionAnimationValidation",
            "InteractiveAnimationValidation",
            "CustomAnimationValidation"
        };

        public static readonly string[] AnimationAccessibilityAttributes = {
            "aria-label",
            "aria-labelledby",
            "aria-describedby",
            "aria-expanded",
            "aria-controls",
            "aria-haspopup",
            "aria-current",
            "aria-selected"
        };

        public const int MaxAnimationValidationTimeMinutes = 16;
        public const int MaxAnimationMotionValidationTimeMinutes = 8;
        public const int MaxAnimationKeyboardValidationTimeMinutes = 6;
        public const int MaxAnimationScreenReaderValidationTimeMinutes = 10;
        public const int MaxAnimationFocusValidationTimeMinutes = 4;
    }

    /// <summary>
    /// Configuration des tests d'accessibilité de contraste de couleurs
    /// </summary>
    public static class ColorContrastAccessibility
    {
        public const double MinColorContrastRatio = 4.5;
        public const double MinLargeTextContrastRatio = 3.0;
        public const double MinUIComponentContrastRatio = 3.0;
        public const double MinGraphicalObjectContrastRatio = 3.0;
        public const double MinCustomContrastRatio = 4.5;

        public static readonly string[] ColorContrastTypes = {
            "NormalText",
            "LargeText",
            "UIComponent",
            "GraphicalObject",
            "Custom"
        };

        public static readonly string[] ColorContrastCategories = {
            "Text",
            "Background",
            "Border",
            "Focus",
            "Custom"
        };

        public static readonly string[] ColorContrastContexts = {
            "UserInterface",
            "DataDisplay",
            "Reports",
            "Forms",
            "Tables",
            "Custom"
        };

        public static readonly string[] ColorContrastValidationTypes = {
            "NormalTextValidation",
            "LargeTextValidation",
            "UIComponentValidation",
            "GraphicalObjectValidation",
            "CustomValidation"
        };

        public const int MaxColorContrastValidationTimeMinutes = 8;
        public const int MaxNormalTextContrastValidationTimeMinutes = 3;
        public const int MaxLargeTextContrastValidationTimeMinutes = 2;
        public const int MaxUIComponentContrastValidationTimeMinutes = 3;
        public const int MaxGraphicalObjectContrastValidationTimeMinutes = 2;
    }

    /// <summary>
    /// Configuration des tests d'accessibilité de navigation au clavier
    /// </summary>
    public static class KeyboardNavigationAccessibility
    {
        public const int MaxKeyboardNavigationIssues = 0;
        public const int MaxTabOrderIssues = 0;
        public const int MaxKeyboardShortcutIssues = 0;
        public const int MaxKeyboardFocusIssues = 0;
        public const int MaxKeyboardAccessibilityIssues = 0;

        public static readonly string[] KeyboardNavigationTypes = {
            "TabNavigation",
            "ArrowKeyNavigation",
            "EnterKeyNavigation",
            "SpaceKeyNavigation",
            "EscapeKeyNavigation",
            "CustomKeyNavigation"
        };

        public static readonly string[] KeyboardNavigationComponents = {
            "NavigationMenu",
            "FormFields",
            "Buttons",
            "Links",
            "Tables",
            "Custom"
        };

        public static readonly string[] KeyboardNavigationContexts = {
            "UserInterface",
            "DataDisplay",
            "Reports",
            "Forms",
            "Tables",
            "Custom"
        };

        public static readonly string[] KeyboardNavigationValidationTypes = {
            "TabNavigationValidation",
            "ArrowKeyNavigationValidation",
            "EnterKeyNavigationValidation",
            "SpaceKeyNavigationValidation",
            "EscapeKeyNavigationValidation",
            "CustomKeyNavigationValidation"
        };

        public const int MaxKeyboardNavigationValidationTimeMinutes = 12;
        public const int MaxTabOrderValidationTimeMinutes = 6;
        public const int MaxKeyboardShortcutValidationTimeMinutes = 8;
        public const int MaxKeyboardFocusValidationTimeMinutes = 4;
        public const int MaxKeyboardAccessibilityValidationTimeMinutes = 10;
    }

    /// <summary>
    /// Configuration des tests d'accessibilité de lecteur d'écran
    /// </summary>
    public static class ScreenReaderAccessibility
    {
        public const int MaxScreenReaderIssues = 0;
        public const int MaxScreenReaderLabelIssues = 0;
        public const int MaxScreenReaderDescriptionIssues = 0;
        public const int MaxScreenReaderNavigationIssues = 0;
        public const int MaxScreenReaderCustomIssues = 0;

        public static readonly string[] ScreenReaderTypes = {
            "NVDA",
            "JAWS",
            "VoiceOver",
            "TalkBack",
            "Custom"
        };

        public static readonly string[] ScreenReaderComponents = {
            "NavigationMenu",
            "FormFields",
            "Buttons",
            "Links",
            "Tables",
            "Custom"
        };

        public static readonly string[] ScreenReaderContexts = {
            "UserInterface",
            "DataDisplay",
            "Reports",
            "Forms",
            "Tables",
            "Custom"
        };

        public static readonly string[] ScreenReaderValidationTypes = {
            "NVDAValidation",
            "JAWSValidation",
            "VoiceOverValidation",
            "TalkBackValidation",
            "CustomValidation"
        };

        public const int MaxScreenReaderValidationTimeMinutes = 15;
        public const int MaxScreenReaderLabelValidationTimeMinutes = 8;
        public const int MaxScreenReaderDescriptionValidationTimeMinutes = 10;
        public const int MaxScreenReaderNavigationValidationTimeMinutes = 12;
        public const int MaxScreenReaderCustomValidationTimeMinutes = 13;
    }

    /// <summary>
    /// Configuration des tests d'accessibilité de gestion du focus
    /// </summary>
    public static class FocusManagementAccessibility
    {
        public const int MaxFocusManagementIssues = 0;
        public const int MaxFocusOrderIssues = 0;
        public const int MaxFocusVisibilityIssues = 0;
        public const int MaxFocusTrappingIssues = 0;
        public const int MaxFocusCustomIssues = 0;

        public static readonly string[] FocusManagementTypes = {
            "FocusOrder",
            "FocusVisibility",
            "FocusTrapping",
            "FocusCustom"
        };

        public static readonly string[] FocusManagementComponents = {
            "NavigationMenu",
            "FormFields",
            "Buttons",
            "Links",
            "Tables",
            "Custom"
        };

        public static readonly string[] FocusManagementContexts = {
            "UserInterface",
            "DataDisplay",
            "Reports",
            "Forms",
            "Tables",
            "Custom"
        };

        public static readonly string[] FocusManagementValidationTypes = {
            "FocusOrderValidation",
            "FocusVisibilityValidation",
            "FocusTrappingValidation",
            "FocusCustomValidation"
        };

        public const int MaxFocusManagementValidationTimeMinutes = 10;
        public const int MaxFocusOrderValidationTimeMinutes = 5;
        public const int MaxFocusVisibilityValidationTimeMinutes = 3;
        public const int MaxFocusTrappingValidationTimeMinutes = 4;
        public const int MaxFocusCustomValidationTimeMinutes = 6;
    }
}
