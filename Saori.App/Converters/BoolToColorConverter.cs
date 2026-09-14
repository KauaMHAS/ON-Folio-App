using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Saori.App.Converters
{
    public class BoolToColorConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => (value is bool b && b) ? Color.FromArgb("#6A1B9A") : Color.FromArgb("#D8C6EF");

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => throw new NotImplementedException();


    }
}
