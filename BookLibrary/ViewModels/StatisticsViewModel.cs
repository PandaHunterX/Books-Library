using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace BookLibrary.ViewModels
{
    public record GenreBarItem(string Genre, int Count, double Fraction, string Color);

    public class StatisticsViewModel : ObservableObject
    {
        // ── Scalar stats ──────────────────────────────────────────────────────

        private int _totalBooks;
        public int TotalBooks { get => _totalBooks; private set => SetProperty(ref _totalBooks, value); }

        private int _finishedBooks;
        public int FinishedBooks { get => _finishedBooks; private set => SetProperty(ref _finishedBooks, value); }

        private string _avgRating = "—";
        public string AvgRating { get => _avgRating; private set => SetProperty(ref _avgRating, value); }

        private int _currentlyReading;
        public int CurrentlyReading { get => _currentlyReading; private set => SetProperty(ref _currentlyReading, value); }

        // ── Reading goal ──────────────────────────────────────────────────────

        private int _readingGoal = 12;
        public int ReadingGoal
        {
            get => _readingGoal;
            set
            {
                if (SetProperty(ref _readingGoal, value))
                    OnPropertyChanged(nameof(GoalPercent));
            }
        }

        public double GoalPercent => _readingGoal > 0
            ? Math.Min(1.0, (double)_finishedBooks / _readingGoal) : 0;

        // ── Goal arc geometry (for Path StrokeDashArray) ──────────────────────
        // Circle radius = 40. Circumference = 2π×40 ≈ 251.3
        private const double Circumference = 251.3;

        public double ArcDash => GoalPercent * Circumference;
        public double ArcGap => Circumference - ArcDash;

        // ── Genre breakdown ───────────────────────────────────────────────────

        public ObservableCollection<GenreBarItem> GenreBreakdown { get; } = new();

        // ── Recently finished ─────────────────────────────────────────────────

        public ObservableCollection<BookItemViewModel> RecentlyFinished { get; } = new();

        // ── Currently reading ─────────────────────────────────────────────────

        public ObservableCollection<BookItemViewModel> InProgress { get; } = new();

        // ── Update ────────────────────────────────────────────────────────────

        public void Refresh(IReadOnlyList<BookItemViewModel> allBooks)
        {
            TotalBooks = allBooks.Count;
            FinishedBooks = allBooks.Count(b => b.IsRead);
            CurrentlyReading = allBooks.Count(b => !b.IsRead && b.ReadingProgress > 0);

            var rated = allBooks.Where(b => b.Rating > 0).ToList();
            AvgRating = rated.Count > 0
                ? $"{rated.Average(b => b.Rating):F1}"
                : "—";

            // Genre bars — use first subject as genre
            var genreCounts = allBooks
                .SelectMany(b => b.Subjects.Take(1))
                .GroupBy(s => s, StringComparer.OrdinalIgnoreCase)
                .Select(g => (Genre: g.Key, Count: g.Count()))
                .OrderByDescending(x => x.Count)
                .Take(6)
                .ToList();

            int maxCount = genreCounts.Count > 0 ? genreCounts.Max(x => x.Count) : 1;
            string[] palette = { "#C0392B", "#2A7C6F", "#B8860B", "#6366F1", "#EC4899", "#0EA5E9" };

            GenreBreakdown.Clear();
            for (int i = 0; i < genreCounts.Count; i++)
            {
                var (genre, count) = genreCounts[i];
                GenreBreakdown.Add(new GenreBarItem(
                    genre, count,
                    (double)count / maxCount,
                    palette[i % palette.Length]));
            }

            RecentlyFinished.Clear();
            foreach (var b in allBooks.Where(b => b.IsRead).OrderByDescending(b => b.DateAdded).Take(5))
                RecentlyFinished.Add(b);

            InProgress.Clear();
            foreach (var b in allBooks.Where(b => !b.IsRead && b.ReadingProgress > 0))
                InProgress.Add(b);

            OnPropertyChanged(nameof(GoalPercent));
            OnPropertyChanged(nameof(ArcDash));
            OnPropertyChanged(nameof(ArcGap));
        }
    }
}