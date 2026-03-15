using System;
using System.Linq;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using BookLibrary.Converters;
using BookLibrary.Models;
using BookLibrary.Services;
using BookLibrary.ViewModels;
using Microsoft.Win32;

namespace BookLibrary
{
    public partial class MainWindow : Window
    {
        private MainViewModel _vm = null!;
        private string _previousTheme = "Indigo";

        public MainWindow()
        {
            // Build services and ViewModel BEFORE InitializeComponent so that
            // DataContext is set when XAML bindings first evaluate.
            var http = new HttpClient();
            var db = new DatabaseService();
            var theme = new ThemeService();
            var settings = new SettingsService();
            var library = new OpenLibraryService(http);

            // Wire image cache into the converter
            var cache = new ImageCacheService(http);
            StringToImageSourceConverter.Cache = cache;

            var vm = new MainViewModel(db, library, theme, settings);
            DataContext = vm;

            InitializeComponent();

            Loaded += OnWindowLoaded;
        }

        private void OnWindowLoaded(object sender, RoutedEventArgs e)
        {
            InitVm();
        }

        private bool _vmInitialized;

        private void InitVm()
        {
            if (_vmInitialized) return;
            if (DataContext is not MainViewModel vm) return;

            _vmInitialized = true;
            _vm = vm;

            PopulateThemeCards();
            InitSettingsView();

            _vm.PropertyChanged += (_, args) =>
            {
                switch (args.PropertyName)
                {
                    case nameof(MainViewModel.IsCollectionView):
                    case nameof(MainViewModel.IsStatisticsView):
                    case nameof(MainViewModel.IsSettingsView):
                        UpdateViewVisibility();
                        break;
                    case nameof(MainViewModel.IsDetailPanelOpen)
                        when _vm.IsDetailPanelOpen:
                        PanelSlide.X = 520;
                        SlideInPanel();
                        break;
                }
                if (args.PropertyName == nameof(MainViewModel.IsStatisticsView)
                    && _vm.IsStatisticsView)
                    UpdateGoalRing();
                if (args.PropertyName == nameof(StatisticsViewModel.GoalPercent))
                    UpdateGoalRing();
            };

            _vm.Statistics.PropertyChanged += (_, args) =>
            {
                if (args.PropertyName == nameof(StatisticsViewModel.GoalPercent))
                    UpdateGoalRing();
            };

            // Set initial view visibility directly — no DataTrigger needed
            UpdateViewVisibility();
        }

        private void UpdateViewVisibility()
        {
            if (_vm == null) return;
            ViewCollection.Visibility = _vm.IsCollectionView ? Visibility.Visible : Visibility.Collapsed;
            ViewStatistics.Visibility = _vm.IsStatisticsView ? Visibility.Visible : Visibility.Collapsed;
            ViewSettings.Visibility = _vm.IsSettingsView ? Visibility.Visible : Visibility.Collapsed;
        }

        private void Window_Loaded(object sender, RoutedEventArgs e) { }

        private void UpdateGoalRing()
        {
            if (_vm == null || GoalRing == null || GoalPctLabel == null) return;
            const double circumference = 201.1; // 2π × 32
            double pct = _vm.Statistics.GoalPercent;
            double dash = pct * circumference;
            double gap = circumference - dash;
            GoalRing.StrokeDashArray = new System.Windows.Media.DoubleCollection { dash, gap };
            GoalPctLabel.Text = $"{pct:P0}";
        }

        // ── Keyboard ──────────────────────────────────────────────────────────

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (_vm == null) return;
            if (e.Key == Key.Escape && _vm.IsDetailPanelOpen)
            {
                SlideOutPanel();
                e.Handled = true;
            }
        }

        private void SearchBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (_vm == null) return;
            if (e.Key == Key.Enter && _vm.SearchCommand.CanExecute(null))
                _vm.SearchCommand.Execute(null);
        }

        // ── Detail panel animation ────────────────────────────────────────────

        private void SlideInPanel()
        {
            var anim = new DoubleAnimation(520, 0, TimeSpan.FromMilliseconds(280))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            PanelSlide.BeginAnimation(TranslateTransform.XProperty, anim);
        }

        private void SlideOutPanel()
        {
            var vm = _vm;
            if (vm == null) return;
            var anim = new DoubleAnimation(0, 520, TimeSpan.FromMilliseconds(220))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
            };
            anim.Completed += (_, _) => vm.CloseDetailCommand.Execute(null);
            PanelSlide.BeginAnimation(TranslateTransform.XProperty, anim);
        }

        private void Overlay_Click(object sender, MouseButtonEventArgs e)
            => SlideOutPanel();

        // ── Search ────────────────────────────────────────────────────────────

        private void SearchResult_DoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (_vm.SelectedSearchResult is not { } sr) return;
            _vm.OpenBookDetailPanel(sr.Key, sr.Title, sr.Authors,
                                    sr.Year, sr.CoverId, sr.Isbn, sr.Subjects);
        }

        private void SearchResultTooltip_Opened(object sender, RoutedEventArgs e)
        {
            if (sender is not ToolTip tt) return;
            if (tt.PlacementTarget is not FrameworkElement fe) return;
            if (fe.DataContext is not SearchResultItemViewModel srvm) return;
            _ = srvm.LoadSnippetAsync(_vm.LibraryService);
        }

        private void TooltipAddBtn_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button btn) return;
            var item = FindAncestor<ListBoxItem>(btn);
            if (item?.DataContext is SearchResultItemViewModel srvm)
                _vm.SelectedSearchResult = srvm;
            if (_vm.AddSelectedCommand.CanExecute(null))
                _vm.AddSelectedCommand.Execute(null);
        }

        // ── Book cards ────────────────────────────────────────────────────────

        private void BookCard_Click(object sender, MouseButtonEventArgs e)
        {
            if (sender is not FrameworkElement fe) return;
            if (fe.DataContext is not BookItemViewModel bvm) return;
            _vm.OpenBookDetailPanel(bvm.Key, bvm.Title, bvm.Authors,
                                    bvm.Year, bvm.CoverId, bvm.Isbn, bvm.Subjects);
        }

        private void Star_Click(object sender, MouseButtonEventArgs e)
        {
            if (sender is not FrameworkElement fe) return;
            if (fe.DataContext is not BookItemViewModel bvm) return;
            if (!int.TryParse(fe.Tag?.ToString(), out int star)) return;
            bvm.Rating = bvm.Rating == star ? 0 : star;
        }

        private void NotesToggle_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button btn) return;
            if (btn.Tag is not BookItemViewModel bvm) return;
            bvm.IsNotesOpen = !bvm.IsNotesOpen;
        }

        // ── Recommendations ───────────────────────────────────────────────────

        private void AddRec_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button btn) return;
            if (btn.Tag is not RecommendationItemViewModel rvm) return;
            _vm.OpenBookDetailPanel(rvm.Key, rvm.Title, rvm.Authors,
                                    rvm.Year, rvm.CoverId, rvm.Isbn, rvm.Subjects);
        }

        private void ViewMoreRec_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button btn) return;
            if (btn.Tag is not RecommendationItemViewModel rvm) return;
            _vm.OpenBookDetailPanel(rvm.Key, rvm.Title, rvm.Authors,
                                    rvm.Year, rvm.CoverId, rvm.Isbn, rvm.Subjects);
        }

        // ── Sidebar avatar ────────────────────────────────────────────────────

        private void SidebarAvatar_Click(object sender, MouseButtonEventArgs e)
        {
            if (_vm == null) return;
            _vm.NavigateCommand.Execute("Settings");
        }

        // ── Settings view ─────────────────────────────────────────────────────

        private void InitSettingsView()
        {
            SettingsNameBox.Text = _vm.UserName;
            SettingsGoalBox.Text = _vm.ReadingGoal.ToString();
            _previousTheme = GetCurrentThemeName();
        }

        private void PopulateThemeCards()
        {
            ThemePanel.Children.Clear();
            foreach (var theme in ThemeService.AllThemes)
            {
                var card = new Border
                {
                    Width = 78,
                    Height = 54,
                    CornerRadius = new CornerRadius(8),
                    Margin = new Thickness(0, 0, 8, 8),
                    Cursor = Cursors.Hand,
                    Background = new SolidColorBrush(ThemeService.ToColor(theme.Bg)),
                    BorderThickness = new Thickness(2),
                    BorderBrush = Brushes.Transparent,
                    Tag = theme.Name,
                    Child = new TextBlock
                    {
                        Text = theme.Name,
                        FontSize = 10,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center,
                        Foreground = new SolidColorBrush(ThemeService.ToColor(theme.Accent)),
                        FontWeight = FontWeights.SemiBold,
                    }
                };
                card.MouseLeftButtonUp += ThemeCard_Click;
                ThemePanel.Children.Add(card);
            }
            HighlightCurrentThemeCard();
        }

        private void ThemeCard_Click(object sender, MouseButtonEventArgs e)
        {
            if (sender is not Border card) return;
            _vm.ApplyThemeCommand.Execute(card.Tag?.ToString() ?? "");
            HighlightCurrentThemeCard();
        }

        private void HighlightCurrentThemeCard()
        {
            string current = GetCurrentThemeName();
            foreach (Border card in ThemePanel.Children.OfType<Border>())
            {
                bool active = card.Tag?.ToString() == current;
                card.BorderBrush = active
                    ? (Brush)Application.Current.Resources["AccentBrush"]
                    : Brushes.Transparent;
            }
        }

        private string GetCurrentThemeName()
        {
            try { return new SettingsService().Load().ThemeName ?? "Indigo"; }
            catch { return "Indigo"; }
        }

        private void SettingsAvatar_Click(object sender, MouseButtonEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Title = "Choose Profile Picture",
                Filter = "Images|*.png;*.jpg;*.jpeg;*.bmp;*.gif|All Files|*.*"
            };
            if (dlg.ShowDialog() == true)
                _vm.SetProfilePicture(dlg.FileName);
        }

        private void SettingsSave_Click(object sender, RoutedEventArgs e)
        {
            var settings = new UserSettings
            {
                UserName = SettingsNameBox.Text.Trim(),
                ThemeName = GetCurrentThemeName(),
                ProfilePicturePath = _vm.ProfilePicturePath,
                ReadingGoal = int.TryParse(SettingsGoalBox.Text, out int g) ? g : 12,
            };
            _previousTheme = settings.ThemeName;
            _vm.ApplySettings(settings);
            InitSettingsView();
        }

        private void SettingsDiscard_Click(object sender, RoutedEventArgs e)
        {
            _vm.ApplyThemeCommand.Execute(_previousTheme);
            _vm.NavigateCommand.Execute("Collection");
            InitSettingsView();
        }

        // ── Helpers ───────────────────────────────────────────────────────────

        private static T? FindAncestor<T>(DependencyObject? obj) where T : DependencyObject
        {
            while (obj != null)
            {
                if (obj is T t) return t;
                obj = VisualTreeHelper.GetParent(obj);
            }
            return null;
        }
    }
}