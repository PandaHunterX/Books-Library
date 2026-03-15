using BookLibrary.Converters;
using BookLibrary.Models;
using BookLibrary.Services;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace BookLibrary.ViewModels
{
    public class SearchResultItemViewModel : ObservableObject
    {
        public SearchResultItemViewModel(SearchResult result)
        {
            Key = result.Key;
            Title = result.Title;
            Authors = result.Authors;
            Subjects = result.Subjects;
            Year = result.Year;
            CoverId = result.CoverId;
            Isbn = result.Isbn;
            _coverUrl = BuildCoverUrl(result.CoverId, result.Isbn);

            PreWarmCoverAsync(_coverUrl);
        }

        // -M (medium) has far better coverage on OpenLibrary than -L for search results.
        // Falls back to ISBN-based URL if no cover_i was returned by the API.
        private static string BuildCoverUrl(string? coverId, string? isbn)
        {
            if (!string.IsNullOrEmpty(coverId))
                return $"https://covers.openlibrary.org/b/id/{coverId}-M.jpg";
            if (!string.IsNullOrEmpty(isbn))
                return $"https://covers.openlibrary.org/b/isbn/{isbn}-M.jpg";
            return "";
        }

        public string Key { get; }
        public string Title { get; }
        public List<string> Authors { get; }
        public List<string> Subjects { get; }
        public int? Year { get; }
        public string? CoverId { get; }
        public string? Isbn { get; }

        private string _coverUrl = "";
        public string CoverUrl
        {
            get => _coverUrl;
            private set => SetProperty(ref _coverUrl, value);
        }

        // ── Tooltip description snippet ────────────────────────────────────
        // Loaded lazily when the tooltip first appears (LoadSnippetAsync).
        // Empty string → tooltip shows placeholder text instead.

        private string _descriptionSnippet = "";
        public string DescriptionSnippet
        {
            get => _descriptionSnippet;
            private set => SetProperty(ref _descriptionSnippet, value);
        }

        private bool _snippetLoaded;

        /// <summary>
        /// Called by the tooltip's Opened event (forwarded from code-behind).
        /// Fetches the Works description once and trims it to ~200 chars.
        /// </summary>
        public async Task LoadSnippetAsync(OpenLibraryService library)
        {
            if (_snippetLoaded) return;
            _snippetLoaded = true; // prevent re-entry

            DescriptionSnippet = "Loading…";

            try
            {
                var details = await library.FetchDetailsAsync(
                    Key, Title, Authors, Year, CoverId, Isbn, Subjects);

                var raw = MarkdownStripper.Strip(details.Description);
                if (string.IsNullOrWhiteSpace(raw))
                {
                    DescriptionSnippet = "No description available.";
                }
                else
                {
                    const int maxChars = 200;
                    DescriptionSnippet = raw.Length <= maxChars
                        ? raw
                        : raw[..maxChars].TrimEnd() + "…";
                }
            }
            catch
            {
                DescriptionSnippet = "Description unavailable.";
            }
        }

        // ── Display helpers ────────────────────────────────────────────────

        public string AuthorDisplay => Authors.Count > 0
            ? string.Join(", ", Authors.Take(2)) : "Unknown Author";
        public string YearDisplay => Year.HasValue ? Year.Value.ToString() : "";

        private void PreWarmCoverAsync(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return;
            var cache = StringToImageSourceConverter.Cache;
            if (cache == null) return;
            if (cache.GetIfCached(url) != null) return;

            _ = Task.Run(async () =>
            {
                var bmp = await cache.GetAsync(url);
                if (bmp == null) return;

                System.Windows.Application.Current?.Dispatcher.Invoke(() =>
                {
                    var saved = _coverUrl;
                    _coverUrl = "";
                    OnPropertyChanged(nameof(CoverUrl));
                    _coverUrl = saved;
                    OnPropertyChanged(nameof(CoverUrl));
                });
            });
        }
    }
}