using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using BookLibrary.Commands;
using BookLibrary.Converters;
using BookLibrary.Models;
using BookLibrary.Services;

namespace BookLibrary.ViewModels
{
    public class BookDetailViewModel : ObservableObject
    {
        private readonly Action<BookDetails> _onAddToLibrary;
        private readonly Action<string> _onToggleRead;
        private readonly Func<string, bool> _checkIsInLibrary;
        private readonly Func<string, bool> _checkIsRead;
        private readonly OpenLibraryService _libraryService;

        public BookDetailViewModel(
            BookDetails seed,
            OpenLibraryService libraryService,
            Action<BookDetails> onAddToLibrary,
            Action<string> onToggleRead,
            Func<string, bool> isInLibrary,
            Func<string, bool> isRead)
        {
            _libraryService = libraryService;
            _onAddToLibrary = onAddToLibrary;
            _onToggleRead = onToggleRead;
            _checkIsInLibrary = isInLibrary;
            _checkIsRead = isRead;

            // Commands must be assigned BEFORE ApplySeed, because ApplySeed calls
            // RefreshLibraryState → sets IsInLibrary → setter calls RaiseCanExecuteChanged.
            // Assigning commands after would cause a NullReferenceException on those casts.
            AddToLibraryCommand = new RelayCommand(
                _ => { _onAddToLibrary(BuildDetails()); RequestClose?.Invoke(); },
                _ => !IsInLibrary);

            ToggleReadCommand = new RelayCommand(
                _ => { _onToggleRead(Key); RefreshLibraryState(); },
                _ => IsInLibrary);

            ApplySeed(seed);

            _ = LoadCoverAsync(seed.CoverUrl);
            _ = LoadDetailsAsync(seed);
        }

        // ── Identity ─────────────────────────────────────────────────────────

        private string _key = "";
        public string Key { get => _key; private set => SetProperty(ref _key, value); }

        private string _title = "";
        public string Title { get => _title; private set => SetProperty(ref _title, value); }

        private string _authorDisplay = "";
        public string AuthorDisplay { get => _authorDisplay; private set => SetProperty(ref _authorDisplay, value); }

        private string _yearDisplay = "";
        public string YearDisplay { get => _yearDisplay; private set => SetProperty(ref _yearDisplay, value); }

        private string _coverUrl = "";
        public string CoverUrl { get => _coverUrl; private set => SetProperty(ref _coverUrl, value); }

        private string _openLibraryUrl = "";
        public string OpenLibraryUrl { get => _openLibraryUrl; private set => SetProperty(ref _openLibraryUrl, value); }

        // ── ISBN ──────────────────────────────────────────────────────────────

        private string _isbnDisplay = "";
        public string IsbnDisplay { get => _isbnDisplay; private set => SetProperty(ref _isbnDisplay, value); }

        private bool _hasIsbn;
        public bool HasIsbn { get => _hasIsbn; private set => SetProperty(ref _hasIsbn, value); }

        // ── Rating ────────────────────────────────────────────────────────────

        private string _ratingStars = "";
        public string RatingStars { get => _ratingStars; private set => SetProperty(ref _ratingStars, value); }

        private string _ratingSummary = "";
        public string RatingSummary { get => _ratingSummary; private set => SetProperty(ref _ratingSummary, value); }

        private bool _hasRating;
        public bool HasRating { get => _hasRating; private set => SetProperty(ref _hasRating, value); }

        // ── Async-loaded details ──────────────────────────────────────────────

        private string _description = "";
        public string Description { get => _description; private set => SetProperty(ref _description, value); }

        private bool _isLoading = true;
        public bool IsLoading { get => _isLoading; private set => SetProperty(ref _isLoading, value); }

        private string _pageCountDisplay = "";
        public string PageCountDisplay { get => _pageCountDisplay; private set => SetProperty(ref _pageCountDisplay, value); }

        private bool _hasPageCount;
        public bool HasPageCount { get => _hasPageCount; private set => SetProperty(ref _hasPageCount, value); }

        private string _publishersDisplay = "";
        public string PublishersDisplay { get => _publishersDisplay; private set => SetProperty(ref _publishersDisplay, value); }

        private bool _hasPublishers;
        public bool HasPublishers { get => _hasPublishers; private set => SetProperty(ref _hasPublishers, value); }

        private string _subjectsDisplay = "";
        public string SubjectsDisplay { get => _subjectsDisplay; private set => SetProperty(ref _subjectsDisplay, value); }

        private bool _hasSubjects;
        public bool HasSubjects { get => _hasSubjects; private set => SetProperty(ref _hasSubjects, value); }

        public System.Collections.ObjectModel.ObservableCollection<string> SubjectPills { get; } = new();

        // ── Library state ─────────────────────────────────────────────────────

        private bool _isInLibrary;
        public bool IsInLibrary
        {
            get => _isInLibrary;
            private set
            {
                if (SetProperty(ref _isInLibrary, value))
                {
                    OnPropertyChanged(nameof(AddButtonText));
                    OnPropertyChanged(nameof(ToggleReadText));
                    ((RelayCommand)AddToLibraryCommand).RaiseCanExecuteChanged();
                    ((RelayCommand)ToggleReadCommand).RaiseCanExecuteChanged();
                }
            }
        }

        private bool _isReadState;
        public bool IsReadState
        {
            get => _isReadState;
            private set { if (SetProperty(ref _isReadState, value)) OnPropertyChanged(nameof(ToggleReadText)); }
        }

        public string AddButtonText => IsInLibrary ? "✓ In Library" : "+ Add to Library";
        public string ToggleReadText => IsReadState ? "Mark as Unread" : "Mark as Read";

        // ── Commands ──────────────────────────────────────────────────────────

        /// <summary>Wired by BookDetailWindow to close itself when invoked.</summary>
        public Action? RequestClose { get; set; }

        public ICommand AddToLibraryCommand { get; }
        public ICommand ToggleReadCommand { get; }

        // ── Raw values for BuildDetails() ─────────────────────────────────────

        private List<string> _authors = new();
        private List<string> _subjects = new();
        private int? _year;
        private string? _coverId;
        private string? _isbn;
        private string _descriptionRaw = "";
        private int? _pageCount;
        private List<string> _publishers = new();

        // ── Helpers ───────────────────────────────────────────────────────────

        private void ApplySeed(BookDetails seed)
        {
            Key = seed.Key;
            Title = seed.Title;
            _authors = seed.Authors;
            _subjects = seed.Subjects;
            _year = seed.Year;
            _coverId = seed.CoverId;
            _isbn = seed.Isbn;

            AuthorDisplay = seed.Authors.Count > 0 ? string.Join(", ", seed.Authors) : "Unknown Author";
            YearDisplay = seed.Year.HasValue ? seed.Year.Value.ToString() : "";
            OpenLibraryUrl = seed.OpenLibraryUrl;

            // ISBN
            IsbnDisplay = !string.IsNullOrWhiteSpace(seed.Isbn) ? seed.Isbn! : "";
            HasIsbn = !string.IsNullOrWhiteSpace(seed.Isbn);

            var chips = seed.Subjects.Take(8).ToList();
            SubjectsDisplay = chips.Count > 0 ? string.Join(" · ", chips) : "";
            HasSubjects = chips.Count > 0;

            RefreshLibraryState();
        }

        private async System.Threading.Tasks.Task LoadCoverAsync(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return;

            var cache = StringToImageSourceConverter.Cache;
            if (cache == null)
            {
                Application.Current.Dispatcher.Invoke(() => CoverUrl = url);
                return;
            }

            if (cache.GetIfCached(url) != null)
            {
                Application.Current.Dispatcher.Invoke(() => CoverUrl = url);
                return;
            }

            await cache.GetAsync(url).ConfigureAwait(false);

            Application.Current.Dispatcher.Invoke(() =>
            {
                _coverUrl = "";
                OnPropertyChanged(nameof(CoverUrl));
                _coverUrl = url;
                OnPropertyChanged(nameof(CoverUrl));
            });
        }

        private async System.Threading.Tasks.Task LoadDetailsAsync(BookDetails seed)
        {
            IsLoading = true;
            Description = "Loading description…";

            var full = await _libraryService.FetchDetailsAsync(
                seed.Key, seed.Title, seed.Authors,
                seed.Year, seed.CoverId, seed.Isbn, seed.Subjects);

            Application.Current.Dispatcher.Invoke(() =>
            {
                _descriptionRaw = MarkdownStripper.Strip(full.Description);
                _pageCount = full.PageCount;
                _publishers = full.Publishers;

                Description = string.IsNullOrWhiteSpace(_descriptionRaw)
                    ? "No description available." : _descriptionRaw;

                PageCountDisplay = full.PageCount.HasValue ? $"{full.PageCount.Value:N0} pages" : "";
                HasPageCount = full.PageCount.HasValue;

                PublishersDisplay = full.Publishers.Count > 0 ? string.Join(", ", full.Publishers) : "";
                HasPublishers = full.Publishers.Count > 0;

                // Rating
                if (full.Rating != null)
                {
                    RatingStars = full.Rating.StarsDisplay;
                    RatingSummary = full.Rating.SummaryDisplay;
                    HasRating = true;
                }
                else
                {
                    HasRating = false;
                }

                // Cover
                if (!string.IsNullOrEmpty(full.CoverId) && full.CoverId != _coverId)
                {
                    _coverId = full.CoverId;
                    _ = LoadCoverAsync(full.CoverUrl);
                }

                // Subjects
                if (full.Subjects.Count > _subjects.Count)
                {
                    _subjects = full.Subjects;
                    var chips = full.Subjects.Take(8).ToList();
                    SubjectsDisplay = chips.Count > 0 ? string.Join(" · ", chips) : "";
                    HasSubjects = chips.Count > 0;
                    SubjectPills.Clear();
                    foreach (var s in chips) SubjectPills.Add(s);
                }

                IsLoading = false;
            });
        }

        private void RefreshLibraryState()
        {
            IsInLibrary = _checkIsInLibrary(_key);
            IsReadState = _checkIsRead(_key);
        }

        private BookDetails BuildDetails() => new()
        {
            Key = _key,
            Title = _title,
            Authors = _authors,
            Subjects = _subjects,
            Year = _year,
            CoverId = _coverId,
            Isbn = _isbn,
            Description = _descriptionRaw,
            PageCount = _pageCount,
            Publishers = _publishers,
        };
    }
}