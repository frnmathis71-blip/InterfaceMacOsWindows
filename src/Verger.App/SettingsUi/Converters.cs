using System.Globalization;
using System.Windows.Data;
using Verger.Core.Input;

namespace Verger.App.SettingsUi;

/// <summary>Lie un groupe de boutons radio à une valeur d'énumération.</summary>
public sealed class EnumIsConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        string.Equals(value?.ToString(), parameter?.ToString(), StringComparison.Ordinal);

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is true ? Enum.Parse(targetType, (string)parameter) : Binding.DoNothing;
}

/// <summary>Affiche un raccourci en français (« Ctrl+Alt+Maj+Q »).</summary>
public sealed class GestureTextConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        KeyGesture.TryParse(value as string, out var gesture) ? gesture.ToString() : value ?? "";

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => Binding.DoNothing;
}
