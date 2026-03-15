using System;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media.Imaging;
using BookLibrary.Services;

namespace BookLibrary.Converters
{
    /// <summary>
    /// Converts a URL string (http://, https://, or file://) to a BitmapImage.
    ///
    /// • file:// URIs  → loaded directly from disk, no cache involved.
    /// • http(s):// URIs → routed through ImageCacheService (disk cache).
    /// </summary>
    [ValueConversion(typeof(string), typeof(BitmapImage))]
    public class StringToImageSourceConverter : IValueConverter
    {
        public static ImageCacheService? Cache { get; set; }

        public object? Convert(object value, Type targetType,
                               object parameter, CultureInfo culture)
        {
            if (value is not string url || string.IsNullOrWhiteSpace(url))
                return null;

            // ── Local file path (file:// URI) → load straight from disk ──────
            if (url.StartsWith("file://", StringComparison.OrdinalIgnoreCase))
                return LoadDirect(url);

            // ── Remote URL — route through cache ─────────────────────────────
            if (Cache == null)
                return LoadDirect(url);

            var cached = Cache.GetIfCached(url);
            if (cached != null) return cached;

            // Cold path: kick off async download
            _ = Task.Run(async () =>
            {
                var bmp = await Cache.GetAsync(url);
                if (bmp == null) return;

                Application.Current?.Dispatcher.BeginInvoke(
                    System.Windows.Threading.DispatcherPriority.Background,
                    new Action(() => { /* binding re-evaluates on next pass */ }));
            });

            return null;
        }

        public object ConvertBack(object value, Type targetType,
                                  object parameter, CultureInfo culture)
            => throw new NotImplementedException();

        private static BitmapImage? LoadDirect(string url)
        {
            try
            {
                var bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.UriSource = new Uri(url, UriKind.Absolute);
                bmp.DecodePixelWidth = 300;
                bmp.EndInit();
                bmp.Freeze();
                return bmp;
            }
            catch { return null; }
        }
    }
}