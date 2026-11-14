using System.Globalization;
using System.Windows.Data;

namespace AIInterviewCopilot.Desktop.Converters;

public class EnumBooleanConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value == null || parameter == null) return false;
        return value.ToString()?.Equals(parameter.ToString(), StringComparison.OrdinalIgnoreCase) ?? false;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is bool isChecked && isChecked && parameter is string paramString)
        {
            return Enum.Parse(targetType, paramString);
        }
        return Binding.DoNothing;
    }
}

