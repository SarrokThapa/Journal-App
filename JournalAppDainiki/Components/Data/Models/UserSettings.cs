using System.ComponentModel.DataAnnotations;

namespace JournalAppDainiki.Data.Models
{
    public class UserSettings
    {
        [Key]
        public int Id { get; set; }

        // Security
        public bool IsPasswordProtected { get; set; } = false;
        public string? PasswordHash { get; set; } // Store hashed password (use BCrypt or similar)
        public string? PinHash { get; set; } // Store hashed PIN

        // Theme
        public ThemeMode Theme { get; set; } = ThemeMode.Light;

        // Preferences
        public bool UseMarkdown { get; set; } = true;
        public int EntriesPerPage { get; set; } = 10; // For pagination

        // Streak data
        public int CurrentStreak { get; set; } = 0;
        public int LongestStreak { get; set; } = 0;
        public DateTime? LastEntryDate { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime UpdatedAt { get; set; } = DateTime.Now;
    }

    public enum ThemeMode
    {
        Light,
        Dark,
        System // Follow system theme
    }
}