using JournalAppDainiki.Data.Repositories;
using JournalAppDainiki.Data.Models;
using Microsoft.JSInterop;

namespace JournalAppDainiki.Services
{
    public class ThemeService
    {
        private readonly ISettingsRepository _settingsRepo;
        private readonly IJSRuntime _jsRuntime;
        private ThemeMode _currentTheme = ThemeMode.Light;

        public event Action? OnThemeChanged;

        public ThemeService(ISettingsRepository settingsRepo, IJSRuntime jsRuntime)
        {
            _settingsRepo = settingsRepo;
            _jsRuntime = jsRuntime;
        }

        public ThemeMode CurrentTheme => _currentTheme;

        // Initialize theme on app start
        public async Task InitializeAsync()
        {
            var settings = await _settingsRepo.GetSettingsAsync();
            if (settings != null)
            {
                _currentTheme = settings.Theme;
                await ApplyThemeAsync(_currentTheme);
            }
        }

        // Set theme
        public async Task SetThemeAsync(ThemeMode theme)
        {
            _currentTheme = theme;

            // Save to settings
            var settings = await _settingsRepo.GetSettingsAsync();
            if (settings != null)
            {
                settings.Theme = theme;
                await _settingsRepo.UpdateSettingsAsync(settings);
            }

            // Apply theme to UI
            await ApplyThemeAsync(theme);

            // Notify subscribers
            OnThemeChanged?.Invoke();
        }

        // Toggle between light and dark
        public async Task ToggleThemeAsync()
        {
            var newTheme = _currentTheme == ThemeMode.Light ? ThemeMode.Dark : ThemeMode.Light;
            await SetThemeAsync(newTheme);
        }

        // Apply theme to the UI using JavaScript
        private async Task ApplyThemeAsync(ThemeMode theme)
        {
            try
            {
                var themeClass = theme switch
                {
                    ThemeMode.Dark => "dark-theme",
                    ThemeMode.Light => "light-theme",
                    ThemeMode.System => await GetSystemThemeAsync(),
                    _ => "light-theme"
                };

                await _jsRuntime.InvokeVoidAsync("setTheme", themeClass);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error applying theme: {ex.Message}");
            }
        }

        // Get system theme preference
        private async Task<string> GetSystemThemeAsync()
        {
            try
            {
                var isDark = await _jsRuntime.InvokeAsync<bool>("matchMedia", "(prefers-color-scheme: dark)");
                return isDark ? "dark-theme" : "light-theme";
            }
            catch
            {
                return "light-theme"; // Default fallback
            }
        }

        // Get theme display name
        public string GetThemeDisplayName(ThemeMode theme)
        {
            return theme switch
            {
                ThemeMode.Light => "☀️ Light",
                ThemeMode.Dark => "🌙 Dark",
                ThemeMode.System => "💻 System",
                _ => "Light"
            };
        }
    }
}