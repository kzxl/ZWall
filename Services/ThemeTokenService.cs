using System.Windows.Media;
using Application = System.Windows.Application;
using Color = System.Windows.Media.Color;

namespace ZWall.Services;

/// <summary>Maps the active ZeroUI skin to ZWall brushes with WCAG AA text contrast.</summary>
public static class ThemeTokenService
{
    public static string NormalizeTheme(string? theme)
    {
        return string.Equals(theme, "clean_light", StringComparison.OrdinalIgnoreCase)
            ? "clean_light"
            : "obsidian_dark";
    }

    public static void Sync(Application app)
    {
        // Neutrals
        bool isDark = ZeroUI.Wpf.Theme.ZeroThemeEngine.IsDark;
        Color bgPrimary = GetZeroColor(app, "ZeroUI.BgPrimary", isDark ? Colors.Black : Colors.White);
        Color bgCard = GetZeroColor(app, "ZeroUI.BgCard", bgPrimary);
        Color bgActive = GetZeroColor(app, "ZeroUI.BgActive", bgCard);
        Color bgInput = GetZeroColor(app, "ZeroUI.BgInput", bgCard);
        Color bgHover = GetZeroColor(app, "ZeroUI.BgHover", bgActive);
        Color bgMedia = Blend(isDark ? Colors.Black : Colors.SlateGray, bgPrimary, isDark ? 0.28 : 0.08);
        Color textPrimary = GetZeroColor(app, "ZeroUI.TextPrimary", isDark ? Colors.White : Colors.Black);
        Color textSecondary = GetZeroColor(app, "ZeroUI.TextSecondary", textPrimary);
        Color rawTextMuted = GetZeroColor(app, "ZeroUI.TextMuted", textSecondary);
        Color borderDefault = GetZeroColor(app, "ZeroUI.BorderDefault", bgHover);
        Color borderSubtle = GetZeroColor(app, "ZeroUI.BorderSubtle", borderDefault);
        Color borderStrong = Blend(textSecondary, borderDefault, 0.35);

        SetBrush(app, "BrushBgDark", bgPrimary);
        SetBrush(app, "BrushBgCard", bgCard);
        SetBrush(app, "BrushBgCardElevated", bgActive);
        SetBrush(app, "BrushBgInput", bgInput);
        SetBrush(app, "BrushBgHover", bgHover);
        SetBrush(app, "BrushBgMedia", bgMedia);
        SetBrush(app, "BrushBorderDefault", borderDefault);
        SetBrush(app, "BrushBorderSubtle", borderSubtle);
        SetBrush(app, "BrushBorderStrong", borderStrong);

        // Text with guaranteed WCAG AA contrast across card, input, primary, and active surfaces
        Color contrastTarget = isDark ? Colors.White : textPrimary;
        Color textMuted = EnsureContrastOnSurfaces(rawTextMuted, contrastTarget, 4.6, bgCard, bgInput, bgPrimary, bgActive);
        SetBrush(app, "BrushTextPrimary", textPrimary);
        SetBrush(app, "BrushTextSecondary", EnsureContrastOnSurfaces(textSecondary, contrastTarget, 4.6, bgCard, bgActive));
        SetBrush(app, "BrushTextMuted", textMuted);

        // Accents
        Color rawAccent = GetZeroColor(app, "ZeroUI.PrimaryAccent", textPrimary);
        Color accent = EnsureContrastOnSurfaces(rawAccent, contrastTarget, 4.6, bgCard, bgActive);
        Color accentDark = GetZeroColor(app, "ZeroUI.PrimaryAccentDark", accent);
        Color secondaryAccent = GetZeroColor(app, "ZeroUI.SecondaryAccent", accent);
        SetBrush(app, "BrushPrimaryAccent", accent);
        SetBrush(app, "BrushPrimaryAccentDark", accentDark);
        SetBrush(app, "BrushSecondaryAccent", secondaryAccent);

        // Flat primary button tokens
        if (isDark)
        {
            SetBrush(app, "BrushPrimaryFill", Blend(rawAccent, bgCard, 0.22));
            SetBrush(app, "BrushPrimaryFillHover", Blend(rawAccent, bgCard, 0.32));
            SetBrush(app, "BrushPrimaryBorder", accent);
            SetBrush(app, "BrushTextOnPrimary", textPrimary);
        }
        else
        {
            SetBrush(app, "BrushPrimaryFill", rawAccent);
            SetBrush(app, "BrushPrimaryFillHover", accentDark);
            SetBrush(app, "BrushPrimaryBorder", rawAccent);
            SetBrush(app, "BrushTextOnPrimary", PickContrastText(rawAccent, textPrimary));
        }

        // Semantic triplets with WCAG AA contrast on both card and tinted background
        SetSemanticTokens(app, "Success", GetZeroColor(app, "ZeroUI.SuccessAccent", accent), bgCard, contrastTarget);
        SetSemanticTokens(app, "Info", GetZeroColor(app, "ZeroUI.InfoAccent", rawAccent), bgCard, contrastTarget);
        SetSemanticTokens(app, "Warning", GetZeroColor(app, "ZeroUI.WarningAccent", accent), bgCard, contrastTarget);
        SetSemanticTokens(app, "Danger", GetZeroColor(app, "ZeroUI.DangerAccent", accent), bgCard, contrastTarget);
    }

    private static void SetSemanticTokens(Application app, string state, Color stateColor, Color bgCard, Color contrastTarget)
    {
        Color bg = Blend(stateColor, bgCard, 0.14);
        Color fg = EnsureContrastOnSurfaces(stateColor, contrastTarget, 4.6, bgCard, bg);
        SetBrush(app, $"Brush{state}Accent", fg);
        SetBrush(app, $"Brush{state}Fg", fg);
        SetBrush(app, $"Brush{state}Bg", bg);
        SetBrush(app, $"Brush{state}Border", Color.FromArgb(72, stateColor.R, stateColor.G, stateColor.B));
    }

    internal static Color EnsureContrastOnSurfaces(Color foreground, Color toward, double minRatio, params Color[] backgrounds)
    {
        if (backgrounds.All(bg => ContrastRatio(foreground, bg) >= minRatio))
        {
            return foreground;
        }

        for (int step = 1; step <= 20; step++)
        {
            Color candidate = Blend(toward, foreground, step / 20.0);
            if (backgrounds.All(bg => ContrastRatio(candidate, bg) >= minRatio))
            {
                return candidate;
            }
        }

        return toward;
    }

    private static Color GetZeroColor(Application app, string key, Color fallback)
    {
        return app.TryFindResource(key) switch
        {
            SolidColorBrush brush => brush.Color,
            Color color => color,
            _ => fallback
        };
    }

    private static void SetBrush(Application app, string key, Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        app.Resources[key] = brush;
    }

    internal static Color Blend(Color foreground, Color background, double amount)
    {
        byte Mix(byte fg, byte bg) => (byte)Math.Round(bg + (fg - bg) * amount);
        return Color.FromArgb(255, Mix(foreground.R, background.R), Mix(foreground.G, background.G), Mix(foreground.B, background.B));
    }

    internal static Color PickContrastText(Color background, Color textPrimary)
    {
        double whiteContrast = ContrastRatio(Colors.White, background);
        if (whiteContrast >= 4.5) return Colors.White;

        double textContrast = ContrastRatio(textPrimary, background);
        return textContrast >= whiteContrast ? textPrimary : Colors.White;
    }

    internal static double ContrastRatio(Color a, Color b)
    {
        double la = RelativeLuminance(a);
        double lb = RelativeLuminance(b);
        return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05);
    }

    private static double RelativeLuminance(Color c)
    {
        static double Channel(byte v)
        {
            double s = v / 255.0;
            return s <= 0.03928 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
        }
        return 0.2126 * Channel(c.R) + 0.7152 * Channel(c.G) + 0.0722 * Channel(c.B);
    }
}
