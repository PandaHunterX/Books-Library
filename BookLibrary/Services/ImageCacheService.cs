using System;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;

namespace BookLibrary.Services
{
    /// <summary>
    /// Persistent disk cache for cover images.
    ///
    /// Flow:
    ///   1. Caller requests a BitmapImage for a URL.
    ///   2. If a file already exists in the cache folder → load from disk (fast, no network).
    ///   3. Otherwise → download asynchronously, save to disk, return BitmapImage from the
    ///      saved file (so future calls are instant).
    ///
    /// Cache folder: %LOCALAPPDATA%\GrandLibrary\Covers\
    /// File names:   MD5(url).jpg  — deterministic, URL-safe, no collisions in practice.
    ///
    /// Thread safety: safe to call from any thread. BitmapImage is always constructed
    /// on the calling thread with OnLoad so it is immediately usable (no async WPF binding
    /// dance required after the first download).
    /// </summary>
    public class ImageCacheService
    {
        private static readonly string CacheDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "GrandLibrary", "Covers");

        private readonly HttpClient _http;

        public ImageCacheService(HttpClient http)
        {
            _http = http;
            Directory.CreateDirectory(CacheDir);
        }

        // ─── Public API ───────────────────────────────────────────────────────

        /// <summary>
        /// Returns a loaded BitmapImage for <paramref name="url"/>.
        /// - If already cached on disk: loads synchronously from the local file.
        /// - Otherwise: downloads asynchronously, caches, then returns.
        /// Never throws — returns null on any error.
        /// </summary>
        public async Task<BitmapImage?> GetAsync(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return null;

            try
            {
                var path = CachePath(url);

                if (!File.Exists(path))
                    await DownloadAsync(url, path).ConfigureAwait(false);

                // File must exist now (download either succeeded or we return null below)
                if (!File.Exists(path)) return null;

                return LoadFromDisk(path);
            }
            catch { return null; }
        }

        /// <summary>
        /// Synchronous check: is this URL already on disk?
        /// Used by the converter to avoid an async round-trip for warm cache hits.
        /// </summary>
        public BitmapImage? GetIfCached(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return null;
            try
            {
                var path = CachePath(url);
                return File.Exists(path) ? LoadFromDisk(path) : null;
            }
            catch { return null; }
        }

        /// <summary>
        /// Wipes the entire cache folder. Useful for a "Clear cache" settings button.
        /// </summary>
        public void ClearCache()
        {
            try
            {
                foreach (var f in Directory.GetFiles(CacheDir))
                    File.Delete(f);
            }
            catch { /* best-effort */ }
        }

        /// <summary>Returns the total size of cached files in bytes.</summary>
        public long CacheSizeBytes()
        {
            try
            {
                long total = 0;
                foreach (var f in Directory.GetFiles(CacheDir))
                    total += new FileInfo(f).Length;
                return total;
            }
            catch { return 0; }
        }

        // ─── Helpers ──────────────────────────────────────────────────────────

        /// <summary>Deterministic cache file path for a URL.</summary>
        private static string CachePath(string url)
        {
            // MD5 is fine here — we only need a collision-free filename, not security
            var hash = MD5.HashData(Encoding.UTF8.GetBytes(url));
            var hex = Convert.ToHexString(hash).ToLowerInvariant();
            return Path.Combine(CacheDir, hex + ".jpg");
        }

        private async Task DownloadAsync(string url, string destPath)
        {
            var bytes = await _http.GetByteArrayAsync(url).ConfigureAwait(false);
            // Write to a temp file first, then rename — prevents partial/corrupt cache files
            var tmp = destPath + ".tmp";
            await File.WriteAllBytesAsync(tmp, bytes).ConfigureAwait(false);
            File.Move(tmp, destPath, overwrite: true);
        }

        /// <summary>
        /// Loads a JPEG from disk into a frozen BitmapImage.
        /// OnLoad is safe here because we are reading from a local file (no HTTP deadlock).
        /// Freeze() is safe because the file is fully written before we reach this point.
        /// </summary>
        private static BitmapImage LoadFromDisk(string path)
        {
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.CacheOption = BitmapCacheOption.OnLoad;  // read all bytes into memory now
            bmp.UriSource = new Uri(path, UriKind.Absolute);
            bmp.DecodePixelWidth = 300;
            bmp.EndInit();
            bmp.Freeze();   // safe — fully loaded from local file, can cross threads freely
            return bmp;
        }
    }
}