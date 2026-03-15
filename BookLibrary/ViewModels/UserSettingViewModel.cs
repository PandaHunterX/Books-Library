using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Input;
using BookLibrary.Commands;
using BookLibrary.Models;
using BookLibrary.Services;

namespace BookLibrary.ViewModels
{
    public class UserSettingsViewModel : ObservableObject
    {
        private readonly SettingsService _settingsService;
        private readonly Action<UserSettings> _onSaved;
        private readonly Action<string>? _onPreviewTheme;

        public UserSettingsViewModel(
            UserSettings current,
            SettingsService settingsService,
            Action<UserSettings> onSaved,
            Action<string>? onPreviewTheme = null)
        {
            _settingsService = settingsService;
            _onSaved = onSaved;
            _onPreviewTheme = onPreviewTheme;

            _userName = current.UserName;
            _themeName = current.ThemeName;
            _profilePicturePath = current.ProfilePicturePath ?? "";

            ThemeOptions = ThemeService.AllThemes.Select(t => t.Name).ToList();

            SaveCommand = new RelayCommand(_ => Save());
            CancelCommand = new RelayCommand(_ => RequestClose?.Invoke());
            BrowsePictureCommand = new RelayCommand(_ => BrowsePicture());
            RemovePictureCommand = new RelayCommand(_ => ProfilePicturePath = "",
                                                   _ => !string.IsNullOrEmpty(ProfilePicturePath));
        }

        // ── Profile picture ───────────────────────────────────────────────────

        private string _profilePicturePath = "";
        public string ProfilePicturePath
        {
            get => _profilePicturePath;
            set
            {
                if (SetProperty(ref _profilePicturePath, value))
                {
                    OnPropertyChanged(nameof(HasProfilePicture));
                    OnPropertyChanged(nameof(ProfilePictureUri));
                    ((RelayCommand)RemovePictureCommand).RaiseCanExecuteChanged();
                }
            }
        }

        public bool HasProfilePicture => !string.IsNullOrWhiteSpace(ProfilePicturePath);

        /// <summary>Converts local path → file:// URI for StringToImageSourceConverter.</summary>
        public string ProfilePictureUri =>
            string.IsNullOrWhiteSpace(_profilePicturePath) ? "" :
            new Uri(_profilePicturePath, UriKind.Absolute).AbsoluteUri;

        // ── Name ──────────────────────────────────────────────────────────────

        private string _userName = "Reader";
        public string UserName
        {
            get => _userName;
            set => SetProperty(ref _userName, value);
        }

        // ── Theme ─────────────────────────────────────────────────────────────

        private string _themeName = "Indigo";
        public string ThemeName
        {
            get => _themeName;
            set
            {
                if (SetProperty(ref _themeName, value))
                    _onPreviewTheme?.Invoke(value);
            }
        }

        public List<string> ThemeOptions { get; }

        // ── Commands ──────────────────────────────────────────────────────────

        public ICommand SaveCommand { get; }
        public ICommand CancelCommand { get; }
        public ICommand BrowsePictureCommand { get; }
        public ICommand RemovePictureCommand { get; }

        /// <summary>True after Save was successfully called.</summary>
        public bool Saved { get; private set; }

        /// <summary>Window subscribes to close itself.</summary>
        public Action? RequestClose { get; set; }

        // ── Helpers ───────────────────────────────────────────────────────────

        private void BrowsePicture()
        {
            var dlg = new Microsoft.Win32.OpenFileDialog
            {
                Title = "Choose profile picture",
                Filter = "Image files (*.png;*.jpg;*.jpeg;*.bmp;*.gif)|*.png;*.jpg;*.jpeg;*.bmp;*.gif",
                CheckFileExists = true,
            };
            if (dlg.ShowDialog() == true)
                ProfilePicturePath = dlg.FileName;
        }

        private void Save()
        {
            var settings = new UserSettings
            {
                UserName = string.IsNullOrWhiteSpace(UserName) ? "Reader" : UserName.Trim(),
                ThemeName = ThemeName,
                ProfilePicturePath = string.IsNullOrWhiteSpace(ProfilePicturePath)
                                         ? null : ProfilePicturePath.Trim(),
            };

            _settingsService.Save(settings);   // persist to disk first
            Saved = true;
            _onSaved(settings);                // notify MainViewModel
            RequestClose?.Invoke();
        }
    }
}