using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Navigation;
using BookLibrary.ViewModels;

namespace BookLibrary.Views
{
    /// <summary>
    /// Detail window for a single book.
    /// Code-behind handles only two things XAML cannot:
    ///   1. Opening the OpenLibrary URL in the system browser.
    ///   2. Building subject chip Border controls from the flat SubjectsDisplay string.
    /// </summary>
    public partial class BookDetailWindow : Window
    {
        public BookDetailWindow(BookDetailViewModel vm, Window owner)
        {
            InitializeComponent();
            DataContext = vm;
            Owner = owner;

            BuildSubjectChips(vm);

            vm.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(BookDetailViewModel.SubjectsDisplay))
                    BuildSubjectChips(vm);
            };
        }

        private void BuildSubjectChips(BookDetailViewModel vm)
        {
            SubjectChips.Items.Clear();
            if (string.IsNullOrWhiteSpace(vm.SubjectsDisplay)) return;

            foreach (var subject in vm.SubjectsDisplay.Split(" · "))
            {
                SubjectChips.Items.Add(new Border
                {
                    Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#EEF2FF")),
                    CornerRadius = new CornerRadius(20),
                    Padding = new Thickness(10, 4, 10, 4),
                    Margin = new Thickness(0, 0, 6, 6),
                    Child = new TextBlock
                    {
                        Text = subject.Trim(),
                        FontSize = 11,
                        FontWeight = FontWeights.SemiBold,
                        Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#6366F1")),
                    }
                });
            }
        }

        private void Hyperlink_RequestNavigate(object sender, RequestNavigateEventArgs e)
        {
            Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
            e.Handled = true;
        }
    }
}