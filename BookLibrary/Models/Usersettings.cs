namespace BookLibrary.Models
{
    /// <summary>
    /// Persisted user preferences. Serialized to JSON via SettingsService.
    /// Keep all properties nullable/defaulted so older settings files
    /// deserialize cleanly when new fields are added.
    /// </summary>
    public class UserSettings
    {
        public string UserName { get; set; } = "Reader";
        public string ThemeName { get; set; } = "Indigo";

        /// <summary>Absolute path to the user's chosen profile picture.</summary>
        public string? ProfilePicturePath { get; set; }

        /// <summary>Annual reading goal (books). Default 12.</summary>
        public int ReadingGoal { get; set; } = 12;
    }
}