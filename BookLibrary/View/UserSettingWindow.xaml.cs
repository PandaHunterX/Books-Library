using System.Windows;
using System.Windows.Controls;
using BookLibrary.ViewModels;

namespace BookLibrary.Views
{
    public partial class UserSettingsWindow : Window
    {
        private readonly UserSettingsViewModel _vm;

        public UserSettingsWindow(UserSettingsViewModel vm, Window owner)
        {
            InitializeComponent();
            _vm = vm;
            DataContext = vm;
            Owner = owner;

            vm.RequestClose = Close;
        }

        /// <summary>
        /// Handles clicks on the theme cards inside the Settings window.
        /// Delegates to the VM's ThemeName property which fires the preview callback.
        /// </summary>
        private void ThemeCardClick(object sender, RoutedEventArgs e)
        {
            if (sender is Button { Tag: string name })
                _vm.ThemeName = name;
        }
    }
}