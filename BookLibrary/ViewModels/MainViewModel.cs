using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using BookLibrary.Commands;
using BookLibrary.Models;
using BookLibrary.Services;

namespace BookLibrary.ViewModels
{
    public class MainViewModel : ObservableObject
    {
        private readonly DatabaseService _db;
        private readonly OpenLibraryService _library;
        private readonly ThemeService _themeService;
        private readonly SettingsService _settingsService;

        public OpenLibraryService LibraryService => _library;

        private readonly List<BookItemViewModel> _allBooks = new();

        public ObservableCollection<BookItemViewModel> MyBooks { get; } = new();
        public ObservableCollection<SearchResultItemViewModel> SearchResults { get; } = new();
        public ObservableCollection<RecommendationItemViewModel> Recommendations { get; } = new();

        private Color _accentColor = ThemeService.ToColor("#C0392B");

        private string _userName = "Reader";
        public string UserName
        {
            get => _userName;
            set { if (SetProperty(ref _userName, value)) OnPropertyChanged(nameof(UserGreeting)); }
        }
        public string UserGreeting => $"Hello, {UserName}";

        public StatisticsViewModel Statistics { get; }

        // =====================================================================
        // Construction
        // =====================================================================

        public MainViewModel(DatabaseService db, OpenLibraryService library,
                             ThemeService themeService, SettingsService settingsService)
        {
            _db = db; _library = library;
            _themeService = themeService; _settingsService = settingsService;

            Statistics = new StatisticsViewModel();

            NavigateCommand = new RelayCommand<string>(NavigateTo);
            CloseDetailCommand = new RelayCommand(_ => CloseDetailPanel());
            OpenSettingsCommand = new RelayCommand(_ => NavigateTo("Settings"));

            SearchCommand = new RelayCommand(async _ => await DoSearchAsync(),
                _ => !IsSearching && !string.IsNullOrWhiteSpace(SearchQuery));
            AddSelectedCommand = new RelayCommand(async _ => await AddSelectedBookAsync(),
                _ => SelectedSearchResult != null);

            ToggleReadCommand = new RelayCommand<string>(key => ToggleRead(key));
            RemoveBookCommand = new RelayCommand<string>(async key => await RemoveBookAsync(key));
            ExportCsvCommand = new RelayCommand(ExportCsv);
            ExportJsonCommand = new RelayCommand(ExportJson);
            ApplyThemeCommand = new RelayCommand<string>(ApplyTheme);
            FilterStatusCommand = new RelayCommand<string>(s => { StatusFilter = s; ApplyFilter(); });
            FilterGenreCommand = new RelayCommand<string>(g => { GenreFilter = g; ApplyFilter(); });

            var saved = _settingsService.Load();
            _userName = saved.UserName;
            _profilePicturePath = saved.ProfilePicturePath ?? "";
            _readingGoal = saved.ReadingGoal;
            Statistics.ReadingGoal = _readingGoal;
            ApplyTheme(saved.ThemeName);
            LoadLibrary();

            // Raise PropertyChanged for all view-flag properties so DataTriggers
            // fire on first render (field initializer doesn't raise PropertyChanged).
            OnPropertyChanged(nameof(IsCollectionView));
            OnPropertyChanged(nameof(IsStatisticsView));
            OnPropertyChanged(nameof(IsSettingsView));
        }

        // =====================================================================
        // View navigation
        // =====================================================================

        public enum AppView { Collection, Statistics, Settings }

        private AppView _currentView = AppView.Collection;
        public AppView CurrentView
        {
            get => _currentView;
            private set
            {
                if (SetProperty(ref _currentView, value))
                {
                    OnPropertyChanged(nameof(IsCollectionView));
                    OnPropertyChanged(nameof(IsStatisticsView));
                    OnPropertyChanged(nameof(IsSettingsView));
                }
            }
        }

        public bool IsCollectionView => _currentView == AppView.Collection;
        public bool IsStatisticsView => _currentView == AppView.Statistics;
        public bool IsSettingsView => _currentView == AppView.Settings;

        public ICommand NavigateCommand { get; }

        private void NavigateTo(string? view)
        {
            CurrentView = view switch
            {
                "Statistics" => AppView.Statistics,
                "Settings" => AppView.Settings,
                _ => AppView.Collection,
            };
            if (CurrentView == AppView.Statistics)
                Statistics.Refresh(_allBooks);
        }

        // =====================================================================
        // Detail panel
        // =====================================================================

        private BookDetailViewModel? _detailPanelVm;
        public BookDetailViewModel? DetailPanelVm
        {
            get => _detailPanelVm;
            private set { if (SetProperty(ref _detailPanelVm, value)) OnPropertyChanged(nameof(IsDetailPanelOpen)); }
        }

        public bool IsDetailPanelOpen => _detailPanelVm != null;

        public ICommand CloseDetailCommand { get; }

        public void OpenBookDetailPanel(
            string key, string title, List<string> authors,
            int? year, string? coverId, string? isbn, List<string> subjects)
        {
            var seed = new BookDetails
            {
                Key = key,
                Title = title,
                Authors = authors,
                Subjects = subjects,
                Year = year,
                CoverId = coverId,
                Isbn = isbn,
            };

            var vm = new BookDetailViewModel(seed, _library,
                onAddToLibrary: details => { AddBookFromDetails(details); CloseDetailPanel(); },
                onToggleRead: bookKey => ToggleRead(bookKey),
                isInLibrary: bookKey => _allBooks.Any(b => b.Key == bookKey),
                isRead: bookKey => _allBooks.FirstOrDefault(b => b.Key == bookKey)?.IsRead ?? false);

            vm.RequestClose = () => CloseDetailPanel();
            DetailPanelVm = vm;
        }

        private void CloseDetailPanel()
        {
            DetailPanelVm = null;
            ApplyFilter();
            UpdateStats();
        }

        // =====================================================================
        // Reading goal
        // =====================================================================

        private int _readingGoal = 12;
        public int ReadingGoal
        {
            get => _readingGoal;
            set { if (SetProperty(ref _readingGoal, value)) Statistics.ReadingGoal = value; }
        }

        // =====================================================================
        // Search
        // =====================================================================

        private string _searchQuery = "";
        public string SearchQuery
        {
            get => _searchQuery;
            set
            {
                if (SetProperty(ref _searchQuery, value))
                    ((RelayCommand)SearchCommand).RaiseCanExecuteChanged();
            }
        }

        private bool _isSearching;
        public bool IsSearching
        {
            get => _isSearching;
            private set
            {
                if (SetProperty(ref _isSearching, value))
                    ((RelayCommand)SearchCommand).RaiseCanExecuteChanged();
            }
        }

        private string _searchStatus = "";
        public string SearchStatus
        {
            get => _searchStatus;
            private set => SetProperty(ref _searchStatus, value);
        }

        private bool _showSearchEmptyState = true;
        public bool ShowSearchEmptyState
        {
            get => _showSearchEmptyState;
            private set => SetProperty(ref _showSearchEmptyState, value);
        }

        private SearchResultItemViewModel? _selectedSearchResult;
        public SearchResultItemViewModel? SelectedSearchResult
        {
            get => _selectedSearchResult;
            set
            {
                if (SetProperty(ref _selectedSearchResult, value))
                {
                    OnPropertyChanged(nameof(CanAddSelected));
                    ((RelayCommand)AddSelectedCommand).RaiseCanExecuteChanged();
                }
            }
        }

        public bool CanAddSelected => SelectedSearchResult != null;

        public ICommand SearchCommand { get; }
        public ICommand AddSelectedCommand { get; }

        private async Task DoSearchAsync()
        {
            string query = SearchQuery.Trim();
            if (string.IsNullOrEmpty(query)) return;

            IsSearching = true; SearchStatus = "Searching…";
            SearchResults.Clear(); ShowSearchEmptyState = false; SelectedSearchResult = null;

            try
            {
                var results = await _library.SearchAsync(query);
                foreach (var r in results) SearchResults.Add(new SearchResultItemViewModel(r));
                SearchStatus = SearchResults.Count == 0 ? "No results found" : $"{SearchResults.Count} results";
                ShowSearchEmptyState = SearchResults.Count == 0;
            }
            catch (Exception ex) { SearchStatus = $"Error: {ex.Message}"; ShowSearchEmptyState = true; }
            finally { IsSearching = false; }
        }

        // =====================================================================
        // Add book
        // =====================================================================

        private async Task AddSelectedBookAsync()
        {
            if (SelectedSearchResult is not { } selected) return;

            if (_allBooks.Any(b => b.Key == selected.Key))
            { SearchStatus = "Already in your library!"; return; }

            var book = new Book
            {
                Key = selected.Key,
                Title = selected.Title,
                Authors = selected.Authors,
                Subjects = selected.Subjects,
                Year = selected.Year,
                CoverId = selected.CoverId,
                Isbn = selected.Isbn,
                IsRead = false,
                DateAdded = DateTime.Now,
            };

            var vm = new BookItemViewModel(book, b => _db.Upsert(b));
            vm.RefreshColors(_accentColor);
            _allBooks.Add(vm);
            _db.Upsert(book);
            ApplyFilter(); UpdateStats();
            SearchStatus = "Added!"; SelectedSearchResult = null;
            await RefreshRecommendationsAsync();
        }

        // =====================================================================
        // Collection
        // =====================================================================

        private string _collectionSearchText = "";
        public string CollectionSearchText
        {
            get => _collectionSearchText;
            set { if (SetProperty(ref _collectionSearchText, value)) ApplyFilter(); }
        }

        private string _statusFilter = "All";
        public string StatusFilter
        {
            get => _statusFilter;
            private set => SetProperty(ref _statusFilter, value);
        }

        private string _genreFilter = "";
        public string GenreFilter
        {
            get => _genreFilter;
            private set => SetProperty(ref _genreFilter, value);
        }

        public ICommand FilterStatusCommand { get; }
        public ICommand FilterGenreCommand { get; }

        public ObservableCollection<string> AvailableGenres { get; } = new();

        private bool _showEmptyState = true;
        public bool ShowEmptyState
        {
            get => _showEmptyState;
            private set => SetProperty(ref _showEmptyState, value);
        }

        private int _totalBooks;
        public int TotalBooks { get => _totalBooks; private set => SetProperty(ref _totalBooks, value); }

        private int _readBooks;
        public int ReadBooks { get => _readBooks; private set => SetProperty(ref _readBooks, value); }

        private string _collectionBadge = "0 books";
        public string CollectionBadge { get => _collectionBadge; private set => SetProperty(ref _collectionBadge, value); }

        public ICommand ToggleReadCommand { get; }
        public ICommand RemoveBookCommand { get; }
        public ICommand ExportCsvCommand { get; }
        public ICommand ExportJsonCommand { get; }
        public ICommand ApplyThemeCommand { get; }
        public ICommand OpenSettingsCommand { get; }

        private void ToggleRead(string key)
        {
            var vm = _allBooks.FirstOrDefault(b => b.Key == key);
            if (vm == null) return;
            vm.IsRead = !vm.IsRead;
            _db.Upsert(vm.ToBook());
            ApplyFilter(); UpdateStats();
            _ = RefreshRecommendationsAsync();
        }

        private async Task RemoveBookAsync(string key)
        {
            var vm = _allBooks.FirstOrDefault(b => b.Key == key);
            if (vm == null) return;
            _allBooks.Remove(vm); _db.Delete(key);
            ApplyFilter(); UpdateStats();
            await RefreshRecommendationsAsync();
        }

        private void ExportCsv(object? _)
        {
            try
            {
                var dlg = new Microsoft.Win32.SaveFileDialog
                {
                    FileName = "library_export",
                    DefaultExt = ".csv",
                    Filter = "CSV Files (*.csv)|*.csv"
                };
                if (dlg.ShowDialog() != true) return;
                ExportService.SaveToFile(ExportService.ExportToCsv(_allBooks), dlg.FileName);
                System.Windows.MessageBox.Show("Exported to CSV.", "Done",
                    System.Windows.MessageBoxButton.OK,
                    System.Windows.MessageBoxImage.Information);
            }
            catch { }
        }

        private void ExportJson(object? _)
        {
            try
            {
                var dlg = new Microsoft.Win32.SaveFileDialog
                {
                    FileName = "library_export",
                    DefaultExt = ".json",
                    Filter = "JSON Files (*.json)|*.json"
                };
                if (dlg.ShowDialog() != true) return;
                ExportService.SaveToFile(ExportService.ExportToJson(_allBooks), dlg.FileName);
                System.Windows.MessageBox.Show("Exported to JSON.", "Done",
                    System.Windows.MessageBoxButton.OK,
                    System.Windows.MessageBoxImage.Information);
            }
            catch { }
        }

        private void ApplyFilter()
        {
            MyBooks.Clear();
            var filtered = _allBooks.AsEnumerable();

            filtered = _statusFilter switch
            {
                "Read" => filtered.Where(b => b.IsRead),
                "Unread" => filtered.Where(b => !b.IsRead && b.ReadingProgress == 0),
                "Reading" => filtered.Where(b => !b.IsRead && b.ReadingProgress > 0),
                _ => filtered,
            };

            if (!string.IsNullOrEmpty(_genreFilter))
                filtered = filtered.Where(b =>
                    b.Subjects.Any(s => s.Equals(_genreFilter, StringComparison.OrdinalIgnoreCase)));

            var q = _collectionSearchText.Trim().ToLower();
            if (!string.IsNullOrEmpty(q))
                filtered = filtered.Where(b =>
                    b.Title.ToLower().Contains(q) || b.AuthorDisplay.ToLower().Contains(q));

            foreach (var b in filtered.OrderByDescending(b => b.DateAdded))
                MyBooks.Add(b);

            ShowEmptyState = MyBooks.Count == 0;
            RefreshGenrePills();
        }

        private void RefreshGenrePills()
        {
            var genres = _allBooks
                .SelectMany(b => b.Subjects.Take(1))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(s => s).ToList();

            AvailableGenres.Clear();
            foreach (var g in genres) AvailableGenres.Add(g);
        }

        private void UpdateStats()
        {
            TotalBooks = _allBooks.Count;
            ReadBooks = _allBooks.Count(b => b.IsRead);
            CollectionBadge = $"{TotalBooks} book{(TotalBooks != 1 ? "s" : "")}";
        }

        // =====================================================================
        // Recommendations
        // =====================================================================

        private bool _showRecommendations;
        public bool ShowRecommendations
        {
            get => _showRecommendations;
            private set => SetProperty(ref _showRecommendations, value);
        }

        private string _recommendSubtitle = "";
        public string RecommendSubtitle
        {
            get => _recommendSubtitle;
            private set => SetProperty(ref _recommendSubtitle, value);
        }

        private async Task RefreshRecommendationsAsync()
        {
            if (_allBooks.Count == 0) { ShowRecommendations = false; return; }

            RecommendSubtitle = "Loading…"; ShowRecommendations = true;

            var recs = await _library.GetRecommendationsAsync(_allBooks.Select(b => b.ToBook()).ToList());

            Recommendations.Clear();
            foreach (var r in recs) Recommendations.Add(new RecommendationItemViewModel(r));

            ShowRecommendations = Recommendations.Count > 0;
            if (ShowRecommendations)
                RecommendSubtitle = $"Based on your {_allBooks.Count} books";
        }

        // =====================================================================
        // Profile picture
        // =====================================================================

        private string _profilePicturePath = "";
        public string ProfilePicturePath
        {
            get => _profilePicturePath;
            private set
            {
                if (SetProperty(ref _profilePicturePath, value))
                {
                    OnPropertyChanged(nameof(HasProfilePicture));
                    OnPropertyChanged(nameof(ProfilePictureUri));
                }
            }
        }

        public bool HasProfilePicture => !string.IsNullOrWhiteSpace(_profilePicturePath);

        public string ProfilePictureUri =>
            string.IsNullOrWhiteSpace(_profilePicturePath) ? "" :
            new Uri(_profilePicturePath, UriKind.Absolute).AbsoluteUri;

        /// <summary>Called from settings avatar picker in code-behind.</summary>
        public void SetProfilePicture(string path) => ProfilePicturePath = path;

        // =====================================================================
        // Settings save (called from SettingsView code-behind)
        // =====================================================================

        public void ApplySettings(Models.UserSettings settings)
        {
            UserName = settings.UserName;
            ProfilePicturePath = settings.ProfilePicturePath ?? "";
            ReadingGoal = settings.ReadingGoal;
            ApplyTheme(settings.ThemeName);
            _settingsService.Save(settings);
            NavigateTo("Collection");
        }

        // =====================================================================
        // Theme
        // =====================================================================

        private void ApplyTheme(string? name)
        {
            if (name is null) return;
            var theme = ThemeService.AllThemes.FirstOrDefault(t => t.Name == name);
            if (theme is null) return;
            _themeService.Apply(theme, Application.Current.Resources);
            _accentColor = ThemeService.ToColor(theme.Accent);
            foreach (var b in _allBooks) b.RefreshColors(_accentColor);
        }

        // =====================================================================
        // Persistence
        // =====================================================================

        private void LoadLibrary()
        {
            try
            {
                foreach (var book in _db.LoadAll())
                {
                    var vm = new BookItemViewModel(book, b => _db.Upsert(b));
                    vm.RefreshColors(_accentColor);
                    _allBooks.Add(vm);
                }
                ApplyFilter(); UpdateStats();
                _ = RefreshRecommendationsAsync();
            }
            catch { }
        }

        private void AddBookFromDetails(BookDetails details)
        {
            if (_allBooks.Any(b => b.Key == details.Key)) return;

            var book = new Book
            {
                Key = details.Key,
                Title = details.Title,
                Authors = details.Authors,
                Subjects = details.Subjects,
                Year = details.Year,
                CoverId = details.CoverId,
                Isbn = details.Isbn,
                IsRead = false,
                DateAdded = DateTime.Now,
            };

            var vm = new BookItemViewModel(book, b => _db.Upsert(b));
            vm.RefreshColors(_accentColor);
            _allBooks.Add(vm); _db.Upsert(book);
            ApplyFilter(); UpdateStats();
            _ = RefreshRecommendationsAsync();
        }
    }
}