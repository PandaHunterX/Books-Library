using System;
using System.Globalization;
using System.IO;
using System.Windows.Data;
using System.Windows.Media.Imaging;

namespace BookLibrary.Converters
{
    /// <summary>
    /// Converts a local file path string to a BitmapImage.
    /// Returns null for empty / invalid paths — Image will show nothing.
    /// Safe to use on any thread (Freeze() is called after load).
    /// </summary>
    [ValueConversion(typeof(string), typeof(BitmapImage))]
    public class FilePathToImageSourceConverter : IValueConverter
    {
        public object? Convert(object value, Type targetType,
                               object parameter, CultureInfo culture)
        {
            if (value is not string path || string.IsNullOrWhiteSpace(path)) return null;
            if (!File.Exists(path)) return null;

            try
            {
                var bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.UriSource = new Uri(path, UriKind.Absolute);
                bmp.DecodePixelWidth = 200;   // profile picture never needs to be huge
                bmp.EndInit();
                bmp.Freeze();
                return bmp;
            }
            catch { return null; }
        }

        public object ConvertBack(object value, Type targetType,
                                  object parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }
}