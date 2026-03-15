using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Media;
using BookLibrary.Commands;
using BookLibrary.Models;
using BookLibrary.Services;

namespace BookLibrary.ViewModels
{
    public class BookItemViewModel : ObservableObject
    {
        private readonly Action<Book>? _onPersist;

        public BookItemViewModel(Book book, Action<Book>? onPersist = null)
        {
            _onPersist = onPersist;

            Key = book.Key;
            Title = book.Title;
            Authors = book.Authors;
            Subjects = book.Subjects;
            Year = book.Year;
            CoverId = book.CoverId;
            Isbn = book.Isbn;
            _isRead = book.IsRead;
            DateAdded = book.DateAdded;
            _rating = book.Rating;
            _notes = book.Notes ?? "";
            _readingProgress = book.ReadingProgress;

            CoverUrl = BuildCoverUrl(book.CoverId, book.Isbn);

            SetRatingCommand = new RelayCommand<int>(v => Rating = v);
        }

        // ── Identity ──────────────────────────────────────────────────────────

        public string Key { get; }
        public string Title { get; }
        public List<string> Authors { get; }
        public List<string> Subjects { get; }
        public int? Year { get; }
        public string? CoverId { get; }
        public string? Isbn { get; }
        public DateTime DateAdded { get; }
        public string CoverUrl { get; }

        // ── Read state ────────────────────────────────────────────────────────

        private bool _isRead;
        public bool IsRead
        {
            get => _isRead;
            set
            {
                if (SetProperty(ref _isRead, value))
                {
                    OnPropertyChanged(nameof(StatusText));
                    OnPropertyChanged(nameof(StatusBgColor));
                    OnPropertyChanged(nameof(StatusFgColor));
                    OnPropertyChanged(nameof(ToggleReadText));
                    OnPropertyChanged(nameof(ToggleReadBg));
                    OnPropertyChanged(nameof(ShowProgress));
                    Persist();
                }
            }
        }

        // ── Rating (1–5, 0 = none) ────────────────────────────────────────────

        private int _rating;
        public int Rating
        {
            get => _rating;
            set
            {
                if (SetProperty(ref _rating, value))
                {
                    OnPropertyChanged(nameof(Star1)); OnPropertyChanged(nameof(Star2));
                    OnPropertyChanged(nameof(Star3)); OnPropertyChanged(nameof(Star4));
                    OnPropertyChanged(nameof(Star5));
                    OnPropertyChanged(nameof(RatingLabel));
                    Persist();
                }
            }
        }

        public bool Star1 => _rating >= 1;
        public bool Star2 => _rating >= 2;
        public bool Star3 => _rating >= 3;
        public bool Star4 => _rating >= 4;
        public bool Star5 => _rating >= 5;
        public string RatingLabel => _rating == 0 ? "Not rated" : $"{_rating} / 5";

        public System.Windows.Input.ICommand SetRatingCommand { get; }

        // ── Notes ─────────────────────────────────────────────────────────────

        private string _notes;
        public string Notes
        {
            get => _notes;
            set
            {
                if (SetProperty(ref _notes, value))
                {
                    OnPropertyChanged(nameof(HasNotes));
                    Persist();
                }
            }
        }

        public bool HasNotes => !string.IsNullOrWhiteSpace(_notes);

        private bool _isNotesOpen;
        public bool IsNotesOpen
        {
            get => _isNotesOpen;
            set => SetProperty(ref _isNotesOpen, value);
        }

        // ── Reading progress ──────────────────────────────────────────────────

        private int _readingProgress;
        public int ReadingProgress
        {
            get => _readingProgress;
            set
            {
                if (SetProperty(ref _readingProgress, value))
                {
                    OnPropertyChanged(nameof(ProgressLabel));
                    Persist();
                }
            }
        }

        public string ProgressLabel => $"{_readingProgress}%";

        /// <summary>Show progress slider only for in-progress (not-read) books.</summary>
        public bool ShowProgress => !_isRead;

        // ── Display helpers ───────────────────────────────────────────────────

        public string AuthorDisplay => Authors.Count > 0
            ? string.Join(", ", Authors.Take(2)) : "Unknown Author";

        public string YearDisplay => Year.HasValue ? Year.Value.ToString() : "";

        public string DateAddedDisplay =>
            DateAdded == default ? "" : $"· {DateAdded:MMM d, yyyy}";

        public string StatusText => _isRead ? "Read" : "Unread";
        public string ToggleReadText => _isRead ? "Mark Unread" : "Mark Read";

        private string _statusBgColor = "#F3F4F6";
        private string _statusFgColor = "#6B7280";

        public string StatusBgColor => _isRead ? "#D1FAE5" : "#F3F4F6";
        public string StatusFgColor => _isRead ? "#065F46" : "#6B7280";

        private string _toggleReadBg = "#6366F1";
        public string ToggleReadBg => _isRead ? "#E5E7EB" : _toggleReadBg;

        // ── Serialization helper ──────────────────────────────────────────────

        public Book ToBook() => new()
        {
            Key = Key,
            Title = Title,
            Authors = Authors,
            Subjects = Subjects,
            Year = Year,
            CoverId = CoverId,
            Isbn = Isbn,
            IsRead = _isRead,
            DateAdded = DateAdded,
            Rating = _rating,
            Notes = _notes,
            ReadingProgress = _readingProgress,
        };

        // ── Theme ─────────────────────────────────────────────────────────────

        public void RefreshColors(Color accent)
        {
            _toggleReadBg = $"#{accent.R:X2}{accent.G:X2}{accent.B:X2}";
            OnPropertyChanged(nameof(ToggleReadBg));
        }

        // ── Private ───────────────────────────────────────────────────────────

        private void Persist() => _onPersist?.Invoke(ToBook());

        private static string BuildCoverUrl(string? coverId, string? isbn)
        {
            if (!string.IsNullOrEmpty(coverId))
                return $"https://covers.openlibrary.org/b/id/{coverId}-M.jpg";
            if (!string.IsNullOrEmpty(isbn))
                return $"https://covers.openlibrary.org/b/isbn/{isbn}-M.jpg";
            return "";
        }
    }
}