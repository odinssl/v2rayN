using Avalonia.Data.Converters;

namespace v2rayN.Desktop.Converters;

public class DelayColorConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var delay = value?.ToString().ToInt() ?? 0;

        return delay switch
        {
            <= 0 => new SolidColorBrush(Colors.Red),
            <= 500 => new SolidColorBrush(Colors.Green),
            _ => new SolidColorBrush(Colors.IndianRed)
        };
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return null;
    }
}

public class SpeedColorConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var text = value?.ToString()?.Trim();
        if (string.IsNullOrEmpty(text))
        {
            return new SolidColorBrush(Colors.Gray);
        }

        if (text.Contains("testing", StringComparison.OrdinalIgnoreCase))
        {
            return new SolidColorBrush(Colors.DarkOrange);
        }

        if (text.StartsWith("-")
            || text.Equals("0", StringComparison.OrdinalIgnoreCase)
            || text.Equals("0.00", StringComparison.OrdinalIgnoreCase)
            || text.Equals("0.00 Mbps", StringComparison.OrdinalIgnoreCase)
            || text.Contains("DL: 0.00 | UL: 0.00", StringComparison.OrdinalIgnoreCase)
            || text.Contains("fail", StringComparison.OrdinalIgnoreCase)
            || text.Contains("error", StringComparison.OrdinalIgnoreCase)
            || text.Contains("timeout", StringComparison.OrdinalIgnoreCase)
            || text.Contains("unable", StringComparison.OrdinalIgnoreCase))
        {
            return new SolidColorBrush(Colors.Red);
        }

        return new SolidColorBrush(Colors.Green);
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return null;
    }
}
