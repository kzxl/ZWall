using System.Windows.Media;
using Application = System.Windows.Application;
using Brushes = System.Windows.Media.Brushes;
using Color = System.Windows.Media.Color;
using ColorConverter = System.Windows.Media.ColorConverter;

namespace ZWall.Services;

/// <summary>
/// Owns the two ZWall palettes: writes the base Palette.* brushes used by the control styles,
/// then derives the Brush* tokens with WCAG AA text contrast.
/// </summary>
public static class ThemeTokenService
{
    public const string DarkTheme = "obsidian_dark";
    public const string LightTheme = "clean_light";

    private static readonly IReadOnlyDictionary<string, string> DarkPalette = new Dictionary<string, string>
    {
        ["BgPrimary"] = "#11131F", ["BgCard"] = "#181A28", ["BgInput"] = "#1D2034", ["BgHover"] = "#262A44",
        ["BgActive"] = "#32385C", ["BgDisabled"] = "#151824",
        ["BorderDefault"] = "#2E344E", ["BorderSubtle"] = "#23273C", ["BorderFocus"] = "#818CF8",
        ["PrimaryAccent"] = "#818CF8", ["PrimaryAccentDark"] = "#6366F1", ["SecondaryAccent"] = "#A78BFA",
        ["TextPrimary"] = "#F1F5F9", ["TextSecondary"] = "#94A3B8", ["TextMuted"] = "#64748B",
        ["SuccessAccent"] = "#A6E3A1", ["WarningAccent"] = "#F9E2AF", ["DangerAccent"] = "#F38BA8", ["InfoAccent"] = "#89DCEB",
        ["SelectionBackground"] = "#1E3A8A", ["SelectionForeground"] = "#FFFFFF",
        ["ScrollThumb"] = "#334155", ["ScrollThumbHover"] = "#64748B"
    };

    private static readonly IReadOnlyDictionary<string, string> LightPalette = new Dictionary<string, string>
    {
        ["BgPrimary"] = "#F8F9FC", ["BgCard"] = "#FFFFFF", ["BgInput"] = "#F1F3F9", ["BgHover"] = "#E8EDF8",
        ["BgActive"] = "#D9E2F5", ["BgDisabled"] = "#E2E8F0",
        ["BorderDefault"] = "#DCE1EE", ["BorderSubtle"] = "#EAEFF8", ["BorderFocus"] = "#4F46E5",
        ["PrimaryAccent"] = "#4F46E5", ["PrimaryAccentDark"] = "#4338CA", ["SecondaryAccent"] = "#7C3AED",
        ["TextPrimary"] = "#0F172A", ["TextSecondary"] = "#475569", ["TextMuted"] = "#94A3B8",
        ["SuccessAccent"] = "#16A34A", ["WarningAccent"] = "#D97706", ["DangerAccent"] = "#DC2626", ["InfoAccent"] = "#0284C7",
        ["SelectionBackground"] = "#DBEAFE", ["SelectionForeground"] = "#1E3A8A",
        ["ScrollThumb"] = "#CBD5E1", ["ScrollThumbHover"] = "#94A3B8"
    };

    public static bool IsDark { get; private set; } = true;

    public static string CurrentTheme => IsDark ? DarkTheme : LightTheme;

    public static string NormalizeTheme(string? theme)
    {
        return string.Equals(theme, LightTheme, StringComparison.OrdinalIgnoreCase)
            ? LightTheme
            : DarkTheme;
    }

    /// <summary>Applies a theme by name and returns the normalized name that was applied.</summary>
    public static string Apply(Application app, string? theme)
    {
        var normalized = NormalizeTheme(theme);
        IsDark = normalized == DarkTheme;

        foreach (var (key, hex) in IsDark ? DarkPalette : LightPalette)
        {
            SetBrush(app, $"Palette.{key}", (Color)ColorConverter.ConvertFromString(hex));
        }
        app.Resources["Palette.ScrollTrack"] = Brushes.Transparent;

        Sync(app);
        return normalized;
    }

    private static void Sync(Application app)
    {
        // Neutrals
        bool isDark = IsDark;
        Color bgPrimary = GetPaletteColor(app, "BgPrimary", isDark ? Colors.Black : Colors.White);
        Color bgCard = GetPaletteColor(app, "BgCard", bgPrimary);
        Color bgActive = GetPaletteColor(app, "BgActive", bgCard);
        Color bgInput = GetPaletteColor(app, "BgInput", bgCard);
        Color bgHover = GetPaletteColor(app, "BgHover", bgActive);
        Color bgMedia = Blend(isDark ? Colors.Black : Colors.SlateGray, bgPrimary, isDark ? 0.28 : 0.08);
        Color textPrimary = GetPaletteColor(app, "TextPrimary", isDark ? Colors.White : Colors.Black);
        Color textSecondary = GetPaletteColor(app, "TextSecondary", textPrimary);
        Color rawTextMuted = GetPaletteColor(app, "TextMuted", textSecondary);
        Color borderDefault = GetPaletteColor(app, "BorderDefault", bgHover);
        Color borderSubtle = GetPaletteColor(app, "BorderSubtle", borderDefault);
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
        Color rawAccent = GetPaletteColor(app, "PrimaryAccent", textPrimary);
        Color accent = EnsureContrastOnSurfaces(rawAccent, contrastTarget, 4.6, bgCard, bgActive);
        Color accentDark = GetPaletteColor(app, "PrimaryAccentDark", accent);
        Color secondaryAccent = GetPaletteColor(app, "SecondaryAccent", accent);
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
        SetSemanticTokens(app, "Success", GetPaletteColor(app, "SuccessAccent", accent), bgCard, contrastTarget);
        SetSemanticTokens(app, "Info", GetPaletteColor(app, "InfoAccent", rawAccent), bgCard, contrastTarget);
        SetSemanticTokens(app, "Warning", GetPaletteColor(app, "WarningAccent", accent), bgCard, contrastTarget);
        SetSemanticTokens(app, "Danger", GetPaletteColor(app, "DangerAccent", accent), bgCard, contrastTarget);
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

    private static Color GetPaletteColor(Application app, string key, Color fallback)
    {
        return app.TryFindResource($"Palette.{key}") switch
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
