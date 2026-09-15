using System.Globalization;
using Microsoft.Maui.Controls;

namespace Saori.App.Converters
{
    // Aba ativa = roxo, inativa = transparente
    public class BoolToColorConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
            => (value is bool b && b) ? Color.FromArgb("#7B3FBF") : Colors.Transparent;

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }

    // Texto da aba ativa = branco, inativa = roxo
    public class BoolToTextoConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
            => (value is bool b && b) ? Colors.White : Color.FromArgb("#8B7BA8");

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }

    // Bolha: minha = roxo, dele = lavanda clara
    public class BoolToBolhaConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
            => (value is bool b && b) ? Color.FromArgb("#7B3FBF") : Color.FromArgb("#EDE4FA");

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }

    // Texto da bolha: minha = branco, dele = roxo escuro
    public class BoolToTextoBolhaConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
            => (value is bool b && b) ? Colors.White : Color.FromArgb("#2E0D52");

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }
}