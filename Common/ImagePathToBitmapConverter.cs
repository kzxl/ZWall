using System.Globalization;
using System.IO;
using System.Windows.Data;
using System.Windows.Media.Imaging;

namespace ZWall.Common;

public class ImagePathToBitmapConverter : IValueConverter
{
    private const int DefaultTargetWidth = 360;
    private const int MinTargetWidth = 64;
    private const int MaxTargetWidth = 1920;

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is string path && !string.IsNullOrWhiteSpace(path) && File.Exists(path))
        {
            try
            {
                int targetWidth = ResolveTargetWidth(parameter, culture);
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.DecodePixelWidth = targetWidth;
                bitmap.UriSource = new Uri(path, UriKind.Absolute);
                bitmap.EndInit();
                bitmap.Freeze();
                return bitmap;
            }
            catch
            {
                return null;
            }
        }
        return null;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }

    private static int ResolveTargetWidth(object? parameter, CultureInfo? culture)
    {
        if (!TryReadPositiveInt(parameter, culture, out int requested))
        {
            return DefaultTargetWidth;
        }

        return Math.Clamp(requested, MinTargetWidth, MaxTargetWidth);
    }

    private static bool TryReadPositiveInt(object? parameter, CultureInfo? culture, out int value)
    {
        switch (parameter)
        {
            case int number when number > 0:
                value = number;
                return true;
            case long number when number > 0 && number <= int.MaxValue:
                value = (int)number;
                return true;
            case short number when number > 0:
                value = number;
                return true;
            case ushort number when number > 0:
                value = number;
                return true;
            case byte number when number > 0:
                value = number;
                return true;
            case sbyte number when number > 0:
                value = number;
                return true;
            case uint number when number > 0 && number <= int.MaxValue:
                value = (int)number;
                return true;
            case string text when TryParsePositive(text, culture, out value):
                return true;
            default:
                value = 0;
                return false;
        }
    }

    private static bool TryParsePositive(string text, CultureInfo? culture, out int value)
    {
        if (int.TryParse(text, NumberStyles.Integer, culture ?? CultureInfo.InvariantCulture, out value) && value > 0)
        {
            return true;
        }

        if (!ReferenceEquals(culture, CultureInfo.InvariantCulture)
            && int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value)
            && value > 0)
        {
            return true;
        }

        value = 0;
        return false;
    }
}
