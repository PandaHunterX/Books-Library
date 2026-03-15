using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace BookLibrary.Converters
{
    /// <summary>
    /// Converts bool → Visibility (true = Visible, false = Collapsed).
    /// Pass parameter "Invert" to flip the logic.
    /// </summary>
    [ValueConversion(typeof(bool), typeof(Visibility))]
    public class BoolToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType,
                              object parameter, CultureInfo culture)
        {
            bool flag = value is bool b && b;
            if (parameter is string s && s == "Invert") flag = !flag;
            return flag ? Visibility.Visible : Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType,
                                  object parameter, CultureInfo culture)
        {
            bool vis = value is Visibility v && v == Visibility.Visible;
            if (parameter is string s && s == "Invert") vis = !vis;
            return vis;
        }
    }
}