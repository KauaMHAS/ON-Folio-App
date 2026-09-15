using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Saori.App.Converters
{
    namespace Saori.App.Converters
    {
        // Bolha: minha = roxo, dele = lavanda clara
        public class BoolToBolhaConverter : IValueConverter
        {
            public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
                => (value is bool b && b) ? Color.FromArgb("#7B3FBF") : Color.FromArgb("#EDE4FA");

            public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
                => throw new NotImplementedException();
        }
    }
}
