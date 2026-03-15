using BookLibrary.Converters;
using BookLibrary.Models;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace BookLibrary.ViewModels
{
    public class RecommendationItemViewModel : ObservableObject
    {
        public RecommendationItemViewModel(Recommendation rec)
        {
            Key = rec.Key;
            Title = rec.Title;
            Authors = rec.Authors;
            Subjects = rec.Subjects;
            Year = rec.Year;
            CoverId = rec.CoverId;
            Isbn = rec.Isbn;
            _coverUrl = BuildCoverUrl(rec.CoverId, rec.Isbn);

            PreWarmCoverAsync(_coverUrl);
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

        public string AuthorDisplay => Authors.Count > 0
            ? string.Join(", ", Authors.Take(2)) : "Unknown Author";

        public string YearDisplay => Year.HasValue ? Year.Value.ToString() : "";

        // -M (medium) has far better coverage on OpenLibrary than -L for list thumbnails.
        // Falls back to ISBN-based URL if no cover_i was returned by the API.
        private static string BuildCoverUrl(string? coverId, string? isbn)
        {
            if (!string.IsNullOrEmpty(coverId))
                return $"https://covers.openlibrary.org/b/id/{coverId}-M.jpg";
            if (!string.IsNullOrEmpty(isbn))
                return $"https://covers.openlibrary.org/b/isbn/{isbn}-M.jpg";
            return "";
        }

        // Pre-warms the image cache and nudges the binding to re-evaluate once loaded.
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