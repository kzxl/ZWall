using System.Windows.Media;
using Xunit;
using ZWall.Services;
using Color = System.Windows.Media.Color;

namespace ZWall.Tests;

public class ThemeTokenServiceTests
{
    private static readonly Color MidGray = Color.FromRgb(0x77, 0x77, 0x77);

    [Fact]
    public void ContrastRatio_BlackOnWhite_Is21InBothDirections()
    {
        Assert.Equal(21.0, ThemeTokenService.ContrastRatio(Colors.Black, Colors.White), 3);
        Assert.Equal(21.0, ThemeTokenService.ContrastRatio(Colors.White, Colors.Black), 3);
    }

    [Fact]
    public void EnsureContrastOnSurfaces_KeepsColorThatAlreadyPasses()
    {
        Assert.Equal(Colors.White, ThemeTokenService.EnsureContrastOnSurfaces(Colors.White, Colors.Red, 4.6, Colors.Black));
    }

    [Fact]
    public void EnsureContrastOnSurfaces_AdjustsColorUntilEverySurfacePasses()
    {
        var card = Color.FromRgb(0x20, 0x20, 0x20);
        var result = ThemeTokenService.EnsureContrastOnSurfaces(Color.FromRgb(0x40, 0x40, 0x40), Colors.White, 4.6, Colors.Black, card);

        Assert.NotEqual(Colors.White, result);
        Assert.True(ThemeTokenService.ContrastRatio(result, Colors.Black) >= 4.6);
        Assert.True(ThemeTokenService.ContrastRatio(result, card) >= 4.6);
    }

    [Fact]
    public void EnsureContrastOnSurfaces_ReturnsTargetWhenNothingPasses()
    {
        Assert.Equal(Colors.White, ThemeTokenService.EnsureContrastOnSurfaces(MidGray, Colors.White, 4.6, MidGray));
    }

    [Theory]
    [InlineData(null, "obsidian_dark")]
    [InlineData("unknown", "obsidian_dark")]
    [InlineData("Clean_Light", "clean_light")]
    public void NormalizeTheme_FallsBackToDark(string? theme, string expected)
    {
        Assert.Equal(expected, ThemeTokenService.NormalizeTheme(theme));
    }
}
