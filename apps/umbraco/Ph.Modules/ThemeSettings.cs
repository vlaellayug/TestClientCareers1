using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules
{
    /// <summary>
    /// Contains the site wide theme settings
    /// </summary>
    public sealed class ThemeSettings : PublishedContentModel
    {
        public ThemeSettings(IPublishedContent content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
        }

        #region Brand

        #region Color Scheme
        public string? PrimaryColor => this.Value<string?>("primaryColor");
        public string? SecondaryColor => this.Value<string?>("secondaryColor");
        public string? TertiaryColor => this.Value<string?>("tertiaryColor");
        #endregion

        #region Light Backgrounds
        public string? PrimaryBackground => this.Value<string?>("primaryBackground");
        public string? SecondaryBackground => this.Value<string?>("secondaryBackground");
        public string? TertiaryBackground => this.Value<string?>("tertiaryBackground");
        public string? OverlayBackground => this.Value<string?>("overlayBackground");
        public string? BrandBackground => this.Value<string?>("brandBackground");
        public string? BrandBackgroundHover => this.Value<string?>("brandBackgroundHover");
        #endregion

        #region Dark Backgrounds
        public string? DarkPrimaryBackground => this.Value<string?>("darkPrimaryBackground");
        public string? DarkSecondaryBackground => this.Value<string?>("darkSecondaryBackground");
        public string? DarkTertiaryBackground => this.Value<string?>("darkTertiaryBackground");
        public string? DarkOverlayBackground => this.Value<string?>("darkOverlayBackground");
        public string? DarkBrandBackground => this.Value<string?>("darkBrandBackground");
        public string? DarkBrandBackgroundHover => this.Value<string?>("darkBrandBackgroundHover");
        #endregion

        #endregion

        #region Fonts

        #region Font Families
        public string? BodyFont => this.Value<string?>("bodyFont");
        public string? DisplayFont => this.Value<string?>("displayFont");
        public string? MonoFont => this.Value<string?>("monoFont");
        public string? GoogleBodyFont => this.Value<string?>("googleBodyFont");
        public string? GoogleDisplayFont => this.Value<string?>("googleDisplayFont");
        public string? CustomBodyFont => this.Value<MediaWithCrops>("customBodyFont")?.Url();
        public string? CustomDisplayFont => this.Value<MediaWithCrops>("customDisplayFont")?.Url();
        #endregion

        #region Standard Font Sizes
        public decimal? XsFontSize => this.Value<decimal?>("xsFontSize");
        public decimal? SmFontSize => this.Value<decimal?>("smFontSize");
        public decimal? MdFontSize => this.Value<decimal?>("mdFontSize");
        public decimal? LgFontSize => this.Value<decimal?>("lgFontSize");
        public decimal? XlFontSize => this.Value<decimal?>("xlFontSize");
        #endregion

        #region Standard Line Heights
        public decimal XsLineHeight => this.Value<decimal?>("xsLineHeight") ?? 18;
        public decimal SmLineHeight => this.Value<decimal?>("smLineHeight") ?? 20;
        public decimal MdLineHeight => this.Value<decimal?>("mdLineHeight") ?? 24;
        public decimal LgLineHeight => this.Value<decimal?>("lgLineHeight") ?? 28;
        public decimal XlLineHeight => this.Value<decimal?>("xlLineHeight") ?? 30;
        #endregion

        #region Display Font Sizes
        public decimal? XsDisplayFontSize => this.Value<decimal?>("xsDisplayFontSize");
        public decimal? SmDisplayFontSize => this.Value<decimal?>("smDisplayFontSize");
        public decimal? MdDisplayFontSize => this.Value<decimal?>("mdDisplayFontSize");
        public decimal? LgDisplayFontSize => this.Value<decimal?>("lgDisplayFontSize");
        public decimal? XlDisplayFontSize => this.Value<decimal?>("xlDisplayFontSize");
        public decimal? TwoxlDisplayFontSize => this.Value<decimal?>("twoxlDisplayFontSize");
        #endregion

        #region Display Line Heights
        public decimal XsDisplayLineHeight => this.Value<decimal?>("xsDisplayLineHeight") ?? 32;
        public decimal SmDisplayLineHeight => this.Value<decimal?>("smDisplayLineHeight") ?? 38;
        public decimal MdDisplayLineHeight => this.Value<decimal?>("mdDisplayLineHeight") ?? 44;
        public decimal LgDisplayLineHeight => this.Value<decimal?>("lgDisplayLineHeight") ?? 60;
        public decimal XlDisplayLineHeight => this.Value<decimal?>("xlDisplayLineHeight") ?? 72;
        public decimal TwoxlDisplayLineHeight => this.Value<decimal?>("twoxlDisplayLineHeight") ?? 90;
        #endregion

        #endregion

        #region Typography

        #region Light Color Scheme
        public string? TextPrimary => this.Value<string?>("textPrimary");
        public string? TextSecondary => this.Value<string?>("textSecondary");
        public string? TextTertiary => this.Value<string?>("textTertiary");
        public string? TextDisabled => this.Value<string?>("textDisabled");
        public string? TextPrimaryOnBrand => this.Value<string?>("textPrimaryOnBrand");
        public string? TextHeadingColor => this.Value<string?>("textHeadingColor");
        #endregion

        #region Dark Color Scheme
        public string? DarkTextPrimary => this.Value<string?>("darkTextPrimary");
        public string? DarkTextSecondary => this.Value<string?>("darkTextSecondary");
        public string? DarkTextTertiary => this.Value<string?>("darkTextTertiary");
        public string? DarkTextDisabled => this.Value<string?>("darkTextDisabled");
        public string? DarkTextPrimaryOnBrand => this.Value<string?>("darkTextPrimaryOnBrand");
        public string? DarkTextHeadingColor => this.Value<string?>("darkTextHeadingColor");
        #endregion

        #region Font Weights
        public decimal FontWeightRegular => this.Value<decimal?>("fontWeightRegular") ?? 400;
        public decimal FontWeightRegularItalic => this.Value<decimal?>("fontWeightRegularItalic") ?? 400;
        public decimal FontWeightMedium => this.Value<decimal?>("fontWeightMedium") ?? 500;
        public decimal FontWeightMediumItalic => this.Value<decimal?>("fontWeightMediumItalic") ?? 500;
        public decimal FontWeightSemibold => this.Value<decimal?>("fontWeightSemibold") ?? 600;
        public decimal FontWeightSemiboldItalic => this.Value<decimal?>("fontWeightSemiboldItalic") ?? 600;
        public decimal FontWeightBold => this.Value<decimal?>("fontWeightBold") ?? 700;
        public decimal FontWeightBoldItalic => this.Value<decimal?>("fontWeightBoldItalic") ?? 700;
        #endregion

        #region Eyebrows
        public string? EyebrowColor => this.Value<string?>("eyebrowColor");
        public string? DarkEyebrowColor => this.Value<string?>("darkEyebrowColor");
        #endregion

        #region Block Headings
        public string? BlockHeadingBoldColor => this.Value<string?>("blockHeadingBoldColor");
        public string? BlockHeadingBoldColorInverted => this.Value<string?>("blockHeadingBoldColorInverted");
        #endregion

        #region Mast Headings
        public string? MastHeadingBoldColor => this.Value<string?>("mastHeadingBoldColor");
        public string? MastHeadingBoldColorInverted => this.Value<string?>("mastHeadingBoldColorInverted");
        #endregion

        #region Others
        public bool UppercaseHeadings => this.Value<bool?>("uppercaseHeadings") ?? false;
        #endregion

        #endregion

        #region Layout

        #region Container
        public decimal? ContainerMaximumWidth => this.Value<decimal?>("containerMaximumWidth");
        #endregion

        #endregion

        #region Spacing

        #region Layout Spacing
        public decimal? DefaultSpacingMultiplier => this.Value<decimal?>("defaultSpacingMultiplier");
        #endregion

        #endregion

        #region Border

        #region Radius
        public decimal? NoneBorderRadius => this.Value<decimal?>("noneBorderRadius");
        public decimal? XxsBorderRadius => this.Value<decimal?>("xxsBorderRadius");
        public decimal? XsBorderRadius => this.Value<decimal?>("xsBorderRadius");
        public decimal? SmBorderRadius => this.Value<decimal?>("smBorderRadius");
        public decimal? DefaultBorderRadius => this.Value<decimal?>("defaultBorderRadius");
        public decimal? MdBorderRadius => this.Value<decimal?>("mdBorderRadius");
        public decimal? LgBorderRadius => this.Value<decimal?>("lgBorderRadius");
        public decimal? XlBorderRadius => this.Value<decimal?>("xlBorderRadius");
        public decimal? TwoXlBorderRadius => this.Value<decimal?>("twoXlBorderRadius");
        public decimal? ThreeXlBorderRadius => this.Value<decimal?>("threeXlBorderRadius");
        public decimal? FourXlBorderRadius => this.Value<decimal?>("fourXlBorderRadius");
        public decimal? FullBorderRadius => this.Value<decimal?>("fullBorderRadius");
        public decimal? ImageBorderRadius => this.Value<decimal?>("imageBorderRadius");
        public decimal? HeroImageBorderRadius => this.Value<decimal?>("heroImageBorderRadius");
        #endregion

        #region Light Border Color
        public string? PrimaryBorder => this.Value<string?>("primaryBorder");
        public string? SecondaryBorder => this.Value<string?>("secondaryBorder");
        public string? TertiaryBorder => this.Value<string?>("tertiaryBorder");
        public string? FocusBorderColor => this.Value<string?>("focusBorderColor");
        #endregion

        #region Dark Border Color
        public string? DarkPrimaryBorder => this.Value<string?>("darkPrimaryBorder");
        public string? DarkSecondaryBorder => this.Value<string?>("darkSecondaryBorder");
        public string? DarkTertiaryBorder => this.Value<string?>("darkTertiaryBorder");
        public string? DarkFocusBorderColor => this.Value<string?>("darkFocusBorderColor");
        #endregion

        #endregion

        #region Buttons

        public string? ButtonBorderRadius => this.Value<string?>("buttonBorderRadius");
        public bool? ButtonFont => this.Value<bool?>("buttonFont");
        public bool UppercaseButtons => this.Value<bool?>("uppercaseButtons") ?? false;

        #region Primary Buttons
        public string? ButtonPrimaryBackground => this.Value<string?>("buttonPrimaryBackground");
        public string? ButtonPrimaryBackgroundHover => this.Value<string?>("buttonPrimaryBackgroundHover");
        public string? ButtonPrimaryIcon => this.Value<string?>("buttonPrimaryIcon");
        public string? ButtonPrimaryIconHover => this.Value<string?>("buttonPrimaryIconHover");
        public string? ButtonPrimaryText => this.Value<string?>("buttonPrimaryText");
        public string? ButtonPrimaryTextHover => this.Value<string?>("buttonPrimaryTextHover");
        public string? ButtonPrimaryBorder => this.Value<string?>("buttonPrimaryBorder");
        public string? ButtonPrimaryBorderHover => this.Value<string?>("buttonPrimaryBorderHover");

        /*Inverted/Dark*/
        public string? DarkButtonPrimaryBackground => this.Value<string?>("darkButtonPrimaryBackground");
        public string? DarkButtonPrimaryBackgroundHover => this.Value<string?>("darkButtonPrimaryBackgroundHover");
        public string? DarkButtonPrimaryIcon => this.Value<string?>("darkButtonPrimaryIcon");
        public string? DarkButtonPrimaryIconHover => this.Value<string?>("darkButtonPrimaryIconHover");
        public string? DarkButtonPrimaryText => this.Value<string?>("darkButtonPrimaryText");
        public string? DarkButtonPrimaryTextHover => this.Value<string?>("darkButtonPrimaryTextHover");
        public string? DarkButtonPrimaryBorder => this.Value<string?>("darkButtonPrimaryBorder");
        public string? DarkButtonPrimaryBorderHover => this.Value<string?>("darkButtonPrimaryBorderHover");
        #endregion

        #region Secondary Buttons
        public string? ButtonSecondaryBackground => this.Value<string?>("buttonSecondaryBackground");
        public string? ButtonSecondaryBackgroundHover => this.Value<string?>("buttonSecondaryBackgroundHover");
        public string? ButtonSecondaryIcon => this.Value<string?>("buttonSecondaryIcon");
        public string? ButtonSecondaryIconHover => this.Value<string?>("buttonSecondaryIconHover");
        public string? ButtonSecondaryText => this.Value<string?>("buttonSecondaryText");
        public string? ButtonSecondaryTextHover => this.Value<string?>("buttonSecondaryTextHover");
        public string? ButtonSecondaryBorder => this.Value<string?>("buttonSecondaryBorder");
        public string? ButtonSecondaryBorderHover => this.Value<string?>("buttonSecondaryBorderHover");

        /*Inverted/Dark*/
        public string? DarkButtonSecondaryBackground => this.Value<string?>("darkButtonSecondaryBackground");
        public string? DarkButtonSecondaryBackgroundHover => this.Value<string?>("darkButtonSecondaryBackgroundHover");
        public string? DarkButtonSecondaryIcon => this.Value<string?>("darkButtonSecondaryIcon");
        public string? DarkButtonSecondaryIconHover => this.Value<string?>("darkButtonSecondaryIconHover");
        public string? DarkButtonSecondaryText => this.Value<string?>("darkButtonSecondaryText");
        public string? DarkButtonSecondaryTextHover => this.Value<string?>("darkButtonSecondaryTextHover");
        public string? DarkButtonSecondaryBorder => this.Value<string?>("darkButtonSecondaryBorder");
        public string? DarkButtonSecondaryBorderHover => this.Value<string?>("darkButtonSecondaryBorderHover");
        #endregion

        #region Tertiary Buttons
        public string? ButtonTertiaryBackground => this.Value<string?>("buttonTertiaryBackground");
        public string? ButtonTertiaryBackgroundHover => this.Value<string?>("buttonTertiaryBackgroundHover");
        public string? ButtonTertiaryIcon => this.Value<string?>("buttonTertiaryIcon");
        public string? ButtonTertiaryIconHover => this.Value<string?>("buttonTertiaryIconHover");
        public string? ButtonTertiaryText => this.Value<string?>("buttonTertiaryText");
        public string? ButtonTertiaryTextHover => this.Value<string?>("buttonTertiaryTextHover");
        public string? ButtonTertiaryBorder => this.Value<string?>("buttonTertiaryBorder");
        public string? ButtonTertiaryBorderHover => this.Value<string?>("buttonTertiaryBorderHover");

        /*Inverted/Dark*/
        public string? DarkButtonTertiaryBackground => this.Value<string?>("darkButtonTertiaryBackground");
        public string? DarkButtonTertiaryBackgroundHover => this.Value<string?>("darkButtonTertiaryBackgroundHover");
        public string? DarkButtonTertiaryIcon => this.Value<string?>("darkButtonTertiaryIcon");
        public string? DarkButtonTertiaryIconHover => this.Value<string?>("darkButtonTertiaryIconHover");
        public string? DarkButtonTertiaryText => this.Value<string?>("darkButtonTertiaryText");
        public string? DarkButtonTertiaryTextHover => this.Value<string?>("darkButtonTertiaryTextHover");
        public string? DarkButtonTertiaryBorder => this.Value<string?>("darkButtonTertiaryBorder");
        public string? DarkButtonTertiaryBorderHover => this.Value<string?>("darkButtonTertiaryBorderHover");
        #endregion

        #region White Buttons
        public string? ButtonWhiteBackground => this.Value<string?>("buttonWhiteBackground");
        public string? ButtonWhiteBackgroundHover => this.Value<string?>("buttonWhiteBackgroundHover");
        public string? ButtonWhiteIcon => this.Value<string?>("buttonWhiteIcon");
        public string? ButtonWhiteIconHover => this.Value<string?>("buttonWhiteIconHover");
        public string? ButtonWhiteText => this.Value<string?>("buttonWhiteText");
        public string? ButtonWhiteTextHover => this.Value<string?>("buttonWhiteTextHover");
        public string? ButtonWhiteBorder => this.Value<string?>("buttonWhiteBorder");
        public string? ButtonWhiteBorderHover => this.Value<string?>("buttonWhiteBorderHover");

        /*Inverted/Dark*/
        public string? DarkButtonWhiteBackground => this.Value<string?>("darkButtonWhiteBackground");
        public string? DarkButtonWhiteBackgroundHover => this.Value<string?>("darkButtonWhiteBackgroundHover");
        public string? DarkButtonWhiteIcon => this.Value<string?>("darkButtonWhiteIcon");
        public string? DarkButtonWhiteIconHover => this.Value<string?>("darkButtonWhiteIconHover");
        public string? DarkButtonWhiteText => this.Value<string?>("darkButtonWhiteText");
        public string? DarkButtonWhiteTextHover => this.Value<string?>("darkButtonWhiteTextHover");
        public string? DarkButtonWhiteBorder => this.Value<string?>("darkButtonWhiteBorder");
        public string? DarkButtonWhiteBorderHover => this.Value<string?>("darkButtonWhiteBorderHover");
        #endregion

        #region Ghost Buttons
        public string? ButtonGhostBackground => this.Value<string?>("buttonGhostBackground");
        public string? ButtonGhostBackgroundHover => this.Value<string?>("buttonGhostBackgroundHover");
        public string? ButtonGhostIcon => this.Value<string?>("buttonGhostIcon");
        public string? ButtonGhostIconHover => this.Value<string?>("buttonGhostIconHover");
        public string? ButtonGhostText => this.Value<string?>("buttonGhostText");
        public string? ButtonGhostTextHover => this.Value<string?>("buttonGhostTextHover");
        public string? ButtonGhostBorder => this.Value<string?>("buttonGhostBorder");
        public string? ButtonGhostBorderHover => this.Value<string?>("buttonGhostBorderHover");

        /*Inverted/Dark*/
        public string? DarkButtonGhostBackground => this.Value<string?>("darkButtonGhostBackground");
        public string? DarkButtonGhostBackgroundHover => this.Value<string?>("darkButtonGhostBackgroundHover");
        public string? DarkButtonGhostIcon => this.Value<string?>("darkButtonGhostIcon");
        public string? DarkButtonGhostIconHover => this.Value<string?>("darkButtonGhostIconHover");
        public string? DarkButtonGhostText => this.Value<string?>("darkButtonGhostText");
        public string? DarkButtonGhostTextHover => this.Value<string?>("darkButtonGhostTextHover");
        public string? DarkButtonGhostBorder => this.Value<string?>("darkButtonGhostBorder");
        public string? DarkButtonGhostBorderHover => this.Value<string?>("darkButtonGhostBorderHover");
        #endregion

        #region Disabled Buttons
        public string? ButtonDisabledBackground => this.Value<string?>("buttonDisabledBackground");
        public string? ButtonDisabledIcon => this.Value<string?>("buttonDisabledIcon");
        public string? ButtonDisabledText => this.Value<string?>("buttonDisabledText");
        public string? ButtonDisabledBorder => this.Value<string?>("buttonDisabledBorder");

        /*Inverted/Dark*/
        public string? DarkButtonDisabledBackground => this.Value<string?>("darkButtonDisabledBackground");
        public string? DarkButtonDisabledIcon => this.Value<string?>("darkButtonDisabledIcon");
        public string? DarkButtonDisabledText => this.Value<string?>("darkButtonDisabledText");
        public string? DarkButtonDisabledBorder => this.Value<string?>("darkButtonDisabledBorder");
        #endregion

        #region Button Link (Primary)
        public string? ButtonLinkPrimaryIcon => this.Value<string?>("buttonLinkPrimaryIcon");
        public string? ButtonLinkPrimaryIconHover => this.Value<string?>("buttonLinkPrimaryIconHover");
        public string? ButtonLinkPrimaryText => this.Value<string?>("buttonLinkPrimaryText");
        public string? ButtonLinkPrimaryTextHover => this.Value<string?>("buttonLinkPrimaryTextHover");

        /*Inverted/Dark*/
        public string? DarkButtonLinkPrimaryIcon => this.Value<string?>("darkButtonLinkPrimaryIcon");
        public string? DarkButtonLinkPrimaryIconHover => this.Value<string?>("darkButtonLinkPrimaryIconHover");
        public string? DarkButtonLinkPrimaryText => this.Value<string?>("darkButtonLinkPrimaryText");
        public string? DarkButtonLinkPrimaryTextHover => this.Value<string?>("darkButtonLinkPrimaryTextHover");
        #endregion

        #region Button Link (Gray)
        public string? ButtonLinkGrayIcon => this.Value<string?>("buttonLinkGrayIcon");
        public string? ButtonLinkGrayIconHover => this.Value<string?>("buttonLinkGrayIconHover");
        public string? ButtonLinkGrayText => this.Value<string?>("buttonLinkGrayText");
        public string? ButtonLinkGrayTextHover => this.Value<string?>("buttonLinkGrayTextHover");

        /*Inverted/Dark*/
        public string? DarkButtonLinkGrayIcon => this.Value<string?>("darkButtonLinkGrayIcon");
        public string? DarkButtonLinkGrayIconHover => this.Value<string?>("darkButtonLinkGrayIconHover");
        public string? DarkButtonLinkGrayText => this.Value<string?>("darkButtonLinkGrayText");
        public string? DarkButtonLinkGrayTextHover => this.Value<string?>("darkButtonLinkGrayTextHover");
        #endregion
        #endregion

        #region Other

        #region Status
        public string? WarningStateColor => this.Value<string?>("warningStateColor");
        public string? SuccessStateColor => this.Value<string?>("successStateColor");
        public string? ErrorStateColor => this.Value<string?>("errorStateColor");
        #endregion

        #region Display Options
        public bool ShowAuthorDetails => this.Value<bool?>("showAuthorDetails") ?? true;
        public bool ShowJobsOnTeamsBlocks => this.Value<bool?>("showJobsOnTeamsBlocks") ?? true;
        public bool ShowJobsOnLocationBlocks => this.Value<bool?>("showJobsOnLocationBlocks") ?? true;
        #endregion

        #endregion

        #region Job Card

        #region General
        public decimal? JobCardRadius => this.Value<decimal?>("jobCardRadius");
        #endregion

        #region Standard
        public string? JobCardBorder => this.Value<string?>("jobCardBorder");
        public string? JobCardBorderHover => this.Value<string?>("jobCardBorderHover");
        public string? JobCardBackground => this.Value<string?>("jobCardBackground");
        public string? JobCardBackgroundHover => this.Value<string?>("jobCardBackgroundHover");
        public string? JobCardIcon => this.Value<string?>("jobCardIcon");
        public string? JobCardIconHover => this.Value<string?>("jobCardIconHover");
        public string? JobCardTitle => this.Value<string?>("jobCardTitle");
        public string? JobCardTitleHover => this.Value<string?>("jobCardTitleHover");
        public string? JobCardText => this.Value<string?>("jobCardText");
        public string? JobCardTextHover => this.Value<string?>("jobCardTextHover");
        public string? JobCardButtonBackgroundHover => this.Value<string?>("jobCardButtonBackgroundHover");
        public string? JobCardButtonIcon => this.Value<string?>("jobCardButtonIcon");
        public string? JobCardButtonIconHover => this.Value<string?>("jobCardButtonIconHover");
        #endregion

        #region Inverted/Dark
        public string? DarkJobCardBorder => this.Value<string?>("darkJobCardBorder");
        public string? DarkJobCardBorderHover => this.Value<string?>("darkJobCardBorderHover");
        public string? DarkJobCardBackground => this.Value<string?>("darkJobCardBackground");
        public string? DarkJobCardBackgroundHover => this.Value<string?>("darkJobCardBackgroundHover");
        public string? DarkJobCardIcon => this.Value<string?>("darkJobCardIcon");
        public string? DarkJobCardIconHover => this.Value<string?>("darkJobCardIconHover");
        public string? DarkJobCardTitle => this.Value<string?>("darkJobCardTitle");
        public string? DarkJobCardTitleHover => this.Value<string?>("darkJobCardTitleHover");
        public string? DarkJobCardText => this.Value<string?>("darkJobCardText");
        public string? DarkJobCardTextHover => this.Value<string?>("darkJobCardTextHover");
        public string? DarkJobCardButtonBackgroundHover => this.Value<string?>("darkJobCardButtonBackgroundHover");
        public string? DarkJobCardButtonIcon => this.Value<string?>("darkJobCardButtonIcon");
        public string? DarkJobCardButtonIconHover => this.Value<string?>("darkJobCardButtonIconHover");
        #endregion

        #endregion

        #region General

        #region Carousel
        public string? CarouselDotActiveColor => this.Value<string?>("carouselDotActiveColor");
        public string? CarouselDotInactiveColor => this.Value<string?>("carouselDotInactiveColor");
        public string? CarouselControlBorder => this.Value<string?>("carouselControlBorder");
        public string? CarouselControlIcon => this.Value<string?>("carouselControlIcon");
        #endregion

        #region Carousel (Inverted)
        public string? DarkCarouselDotActiveColor => this.Value<string?>("darkCarouselDotActiveColor");
        public string? DarkCarouselDotInactiveColor => this.Value<string?>("darkCarouselDotInactiveColor");
        public string? DarkCarouselControlBorder => this.Value<string?>("darkCarouselControlBorder");
        public string? DarkCarouselControlIcon => this.Value<string?>("darkCarouselControlIcon");
        #endregion

        #region Header
        public decimal? HeaderLogoHeight => this.Value<decimal?>("headerLogoHeight");
        public string? NavDropdownIcon => this.Value<string?>("navDropdownIcon");
        public string? HeaderIcon => this.Value<string?>("headerIcon");
        #endregion

        #region Footer
        public string? FooterBackground => this.Value<string?>("footerBackground");
        public string? FooterBackgroundSecondary => this.Value<string?>("footerBackgroundSecondary");
        public string? FooterBorder => this.Value<string?>("footerBorder");
        public string? FooterTextPrimary => this.Value<string?>("footerTextPrimary");
        public string? FooterTextSecondary => this.Value<string?>("footerTextSecondary");
        public string? FooterTextDisclaimer => this.Value<string?>("footerTextDisclaimer");
        public string? FooterLink => this.Value<string?>("footerLink");
        public string? FooterLinkHover => this.Value<string?>("footerLinkHover");
        public string? FooterSocialIcon => this.Value<string?>("footerSocialIcon");
        public string? FooterSocialIconHover => this.Value<string?>("footerSocialIconHover");
        public decimal? FooterLogoHeight => this.Value<decimal?>("footerLogoHeight");
        public decimal? FooterLogo2Height => this.Value<decimal?>("footerLogo2Height");
        public string? FooterFocusOutline => this.Value<string?>("footerFocusOutline");
        #endregion

        #region Timeline
        public string? TimelineIcon => this.Value<string?>("timelineIcon");
        public string? TimelineDateText => this.Value<string?>("timelineDateText");
        #endregion

        #region Timeline (Inverted)
        public string? DarkTimelineIcon => this.Value<string?>("darkTimelineIcon");
        public string? DarkTimelineDateText => this.Value<string?>("darkTimelineDateText");
        #endregion

        #region Facts
        public string? FactsNumber => this.Value<string?>("factsNumber");
        public string? FactsBorder => this.Value<string?>("factsBorder");
        #endregion

        #region Facts (Inverted)
        public string? FactsNumberInverted => this.Value<string?>("factsNumberInverted");
        public string? FactsBorderInverted => this.Value<string?>("factsBorderInverted");
        #endregion

        #endregion

        #region Icons

        #region General
        public string? FaqIcon => this.Value<string?>("faqIcon");
        public string? BrandIcon => this.Value<string?>("brandIcon");
        #endregion

        #region General (Inverted)
        public string? DarkFaqIcon => this.Value<string?>("darkFaqIcon");
        public string? DarkBrandIcon => this.Value<string?>("darkBrandIcon");
        #endregion

        #region Social
        public string? SocialIcon => this.Value<string?>("socialIcon");
        public string? SocialIconHover => this.Value<string?>("socialIconHover");
        #endregion

        #region Social (Inverted)
        public string? DarkSocialIcon => this.Value<string?>("darkSocialIcon");
        public string? DarkSocialIconHover => this.Value<string?>("darkSocialIconHover");
        #endregion

        #endregion

        #region Conversational Nav

        #region Trigger/Prompt Cards
        public string? ConvoNavCardBackground => this.Value<string?>("convoNavCardBackground");
        public string? ConvoNavCardBorder => this.Value<string?>("convoNavCardBorder");
        public string? ConvoNavCardOverlayFrom => this.Value<string?>("convoNavCardOverlayFrom");
        public string? ConvoNavCardOverlayVia => this.Value<string?>("convoNavCardOverlayVia");
        public string? ConvoNavCardOverlayTo => this.Value<string?>("convoNavCardOverlayTo");
        public string? ConvoNavCardText => this.Value<string?>("convoNavCardText");
        public decimal? ConvoNavCardRadius => this.Value<decimal?>("convoNavCardRadius");
        public decimal? ConvoNavCardBorderWidth => this.Value<decimal?>("convoNavCardBorderWidth");
        #endregion

        #region Trigger/Prompt Cards (Inverted)
        public string? DarkConvoNavCardBackground => this.Value<string?>("darkConvoNavCardBackground");
        public string? DarkConvoNavCardBorder => this.Value<string?>("darkConvoNavCardBorder");
        public string? DarkConvoNavCardOverlayFrom => this.Value<string?>("darkConvoNavCardOverlayFrom");
        public string? DarkConvoNavCardOverlayVia => this.Value<string?>("darkConvoNavCardOverlayVia");
        public string? DarkConvoNavCardOverlayTo => this.Value<string?>("darkConvoNavCardOverlayTo");
        public string? DarkConvoNavCardText => this.Value<string?>("darkConvoNavCardText");
        #endregion

        #region Convo Nav Bar
        public string? ConvoNavBarIcon => this.Value<string?>("convoNavBarIcon");
        public string? ConvoNavBarBorder => this.Value<string?>("convoNavBarBorder");
        public string? ConvoNavBarShadow => this.Value<string?>("convoNavBarShadow");
        #endregion

        #endregion

        #region Job Description

        #region General
        public bool StickyApplyBarDarkMode => this.Value<bool>("stickyApplyBarDarkMode");
        public bool HideStickyApplyBar => this.Value<bool>("hideStickyApplyBar", fallback: Fallback.ToDefaultValue, defaultValue: true);
        #endregion

        #region Sticky Apply Bar
        public string? StickyApplyBackground => this.Value<string?>("stickyApplyBackground");
        public string? StickyApplyText => this.Value<string?>("stickyApplyText");
        #endregion

        #region Sticky Apply Bar (Inverted)
        public string? DarkStickyApplyBackground => this.Value<string?>("darkStickyApplyBackground");
        public string? DarkStickyApplyText => this.Value<string?>("darkStickyApplyText");
        #endregion

        #region Hero
        public string? JdHeroIcon => this.Value<string?>("jdHeroIcon");
        #endregion

        #region Hero (Inverted)
        public string? DarkJdHeroIcon => this.Value<string?>("darkJdHeroIcon");
        #endregion

        #endregion

        public string? ThemePreset => this.Value<string?>("themePreset");
    }
}