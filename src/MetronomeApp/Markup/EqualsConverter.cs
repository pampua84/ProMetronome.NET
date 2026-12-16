using System.Globalization;
using System.Windows.Data;

namespace MetronomeApp.Markup;

/// <summary>True when the value equals the parameter. Binds a group of choices to one enum property.</summary>
public sealed class EqualsConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Equals(value, parameter);

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is true ? parameter : Binding.DoNothing;
}
