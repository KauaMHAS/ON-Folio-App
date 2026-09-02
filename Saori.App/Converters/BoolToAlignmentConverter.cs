using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Saori.App.Converters
{
    public class BoolToAlignmentConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
            => (value is bool b && b) ? LayoutOptions.End : LayoutOptions.Start;

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }
}
