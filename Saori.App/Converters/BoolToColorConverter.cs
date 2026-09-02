using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Saori.App.Converters
{
    public class BoolToColorConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
            => (value is bool b && b) ? Color.FromArgb("#7C3AED") : Color.FromArgb("#9CA3AF");

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }
}
