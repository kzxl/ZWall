using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Windows.Media.Imaging;
using Xunit;
using ZWall.Common;

namespace ZWall.Tests;

public class ImagePathToBitmapConverterTests : IDisposable
{
    private readonly string _tempImagePath;

    public ImagePathToBitmapConverterTests()
    {
        _tempImagePath = Path.Combine(Path.GetTempPath(), $"zwall_conv_{Guid.NewGuid():N}.png");
        using var bmp = new Bitmap(400, 200);
        bmp.Save(_tempImagePath, ImageFormat.Png);
    }

    [Fact]
    public void Convert_MissingPath_ReturnsNull()
    {
        var converter = new ImagePathToBitmapConverter();

        Assert.Null(converter.Convert(null, typeof(BitmapImage), null, CultureInfo.InvariantCulture));
        Assert.Null(converter.Convert("Z:\\nonexistent\\missing.png", typeof(BitmapImage), null, CultureInfo.InvariantCulture));
    }

    [Theory]
    [InlineData("200", 200)]
    [InlineData("10", 64)]
    [InlineData("9999", 1920)]
    [InlineData(null, 360)]
    public void Convert_ValidImage_DecodesAtClampedPixelWidthAndFreezes(string? param, int expectedWidth)
    {
        var converter = new ImagePathToBitmapConverter();

        var result = converter.Convert(_tempImagePath, typeof(BitmapImage), param, CultureInfo.InvariantCulture);

        var bitmap = Assert.IsType<BitmapImage>(result);
        Assert.Equal(expectedWidth, bitmap.DecodePixelWidth);
        Assert.True(bitmap.IsFrozen);
    }

    public void Dispose()
    {
        try
        {
            if (File.Exists(_tempImagePath))
            {
                File.Delete(_tempImagePath);
            }
        }
        catch { }
    }
}
