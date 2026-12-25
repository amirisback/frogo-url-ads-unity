#if UNITY_5_3_OR_NEWER
using Frogobox.UrlAds.Model;
using UnityEngine;

namespace Frogobox.UrlAds.UI
{
    /// <summary>
    /// Platform color palette tokens matching <c>urlads_colors.xml</c> from frogo-url-ads-android.
    /// </summary>
    public static class AffiliateCardColors
    {
        public static readonly Color BackdropCanvas = Hex(0xFF0B0D12);
        public static readonly Color TabletDimScrim = Hex(0xCC07090D);
        public static readonly Color PillSurface = Hex(0xCC111318);
        public static readonly Color PillBorder = Hex(0x33FFFFFF);
        public static readonly Color CloseSurface = Hex(0xE6111318);
        public static readonly Color CloseBorder = Hex(0x4DFFFFFF);
        public static readonly Color OnDarkPrimary = Hex(0xFFFFFFFF);
        public static readonly Color OnDarkSecondary = Hex(0xB8FFFFFF);
        public static readonly Color CtaDockSurface = Hex(0xEB111318);
        public static readonly Color CtaButtonBg = Hex(0xFFFFFFFF);
        public static readonly Color CtaButtonText = Hex(0xFF0B0D12);
        public static readonly Color ErrorSurface = Hex(0xFF181B22);
        public static readonly Color CardSurface = Hex(0xE611141B);
        public static readonly Color CardBorder = Hex(0x2EFFFFFF);

        public struct PlatformPalette
        {
            public Color AccentColor;
            public Color AccentEndColor;
            public Color BadgeBgColor;
            public Color CtaTextColor;
            public Color HeroStartColor;
            public Color HeroEndColor;
        }

        public static PlatformPalette Resolve(AffiliatePlatform platform)
        {
            switch (platform)
            {
                case AffiliatePlatform.Shopee:
                    return Make(0xFFEE4D2D, 0xFFFF7337, 0x33EE4D2D, 0xFFFFFFFF, 0xFF24100D, 0xFF5A1D12);
                case AffiliatePlatform.TikTok:
                case AffiliatePlatform.TikTokProduct:
                case AffiliatePlatform.TikTokAccount:
                    return Make(0xFFFE2C55, 0xFFFF5C7C, 0x33FE2C55, 0xFFFFFFFF, 0xFF111520, 0xFF3B1525);
                case AffiliatePlatform.Tokopedia:
                case AffiliatePlatform.TokopediaStore:
                    return Make(0xFF02852F, 0xFF00AA5B, 0x3300AA5B, 0xFFFFFFFF, 0xFF07190F, 0xFF0F4527);
                case AffiliatePlatform.PlayStore:
                    return Make(0xFF01875F, 0xFF00B27A, 0x3301875F, 0xFFFFFFFF, 0xFF081C15, 0xFF124534);
                case AffiliatePlatform.YouTube:
                    return Make(0xFFFF0033, 0xFFFF3B5C, 0x38FF0033, 0xFFFFFFFF, 0xFF1C080C, 0xFF4A101B);
                case AffiliatePlatform.Instagram:
                    return Make(0xFFE1306C, 0xFFF77737, 0x38E1306C, 0xFFFFFFFF, 0xFF1A0B1E, 0xFF4A153B);
                case AffiliatePlatform.X:
                    return Make(0xFFFFFFFF, 0xFFE5E9F0, 0x28FFFFFF, 0xFF0B0D12, 0xFF090B0E, 0xFF1D222B);
                case AffiliatePlatform.LynkId:
                    return Make(0xFF059669, 0xFF34D399, 0x3810B981, 0xFFFFFFFF, 0xFF071A15, 0xFF103F31);
                default:
                    return Make(0xFFFFFFFF, 0xFFE2E8F0, 0x1FFFFFFF, 0xFF0B0D12, 0xFF151B26, 0xFF293548);
            }
        }

        private static PlatformPalette Make(uint accent, uint accentEnd, uint badge, uint ctaText, uint heroStart, uint heroEnd)
        {
            return new PlatformPalette
            {
                AccentColor = Hex(accent),
                AccentEndColor = Hex(accentEnd),
                BadgeBgColor = Hex(badge),
                CtaTextColor = Hex(ctaText),
                HeroStartColor = Hex(heroStart),
                HeroEndColor = Hex(heroEnd)
            };
        }

        private static Color Hex(uint argb)
        {
            float a = ((argb >> 24) & 0xFF) / 255f;
            float r = ((argb >> 16) & 0xFF) / 255f;
            float g = ((argb >> 8) & 0xFF) / 255f;
            float b = (argb & 0xFF) / 255f;
            return new Color(r, g, b, a);
        }
    }
}
#endif
