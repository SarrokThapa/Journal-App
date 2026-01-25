using JournalAppDainiki.Data.Repositories;
using JournalAppDainiki.Data.Models;

namespace JournalAppDainiki.Services
{
    public class StreakService
    {
        private readonly IJournalRepository _journalRepo;
        private readonly ISettingsRepository _settingsRepo;

        public StreakService(IJournalRepository journalRepo, ISettingsRepository settingsRepo)
        {
            _journalRepo = journalRepo;
            _settingsRepo = settingsRepo;
        }

        // Calculate current streak
        public async Task<int> GetCurrentStreakAsync()
        {
            var entries = await _journalRepo.GetAllAsync();
            if (entries.Count == 0) return 0;

            var sortedDates = entries
                .Select(e => e.EntryDate)
                .Distinct()
                .OrderByDescending(d => d)
                .ToList();

            // Check if there's an entry today or yesterday
            var today = DateTime.Today;
            var yesterday = today.AddDays(-1);

            if (!sortedDates.Contains(today) && !sortedDates.Contains(yesterday))
            {
                return 0; // Streak broken
            }

            int streak = 0;
            var currentDate = sortedDates.Contains(today) ? today : yesterday;

            foreach (var date in sortedDates)
            {
                if (date == currentDate)
                {
                    streak++;
                    currentDate = currentDate.AddDays(-1);
                }
                else if (date < currentDate)
                {
                    break; // Gap found, streak ends
                }
            }

            return streak;
        }

        // Calculate longest streak ever
        public async Task<int> GetLongestStreakAsync()
        {
            var entries = await _journalRepo.GetAllAsync();
            if (entries.Count == 0) return 0;

            var sortedDates = entries
                .Select(e => e.EntryDate)
                .Distinct()
                .OrderBy(d => d)
                .ToList();

            int maxStreak = 1;
            int currentStreak = 1;

            for (int i = 1; i < sortedDates.Count; i++)
            {
                if ((sortedDates[i] - sortedDates[i - 1]).Days == 1)
                {
                    currentStreak++;
                    maxStreak = Math.Max(maxStreak, currentStreak);
                }
                else
                {
                    currentStreak = 1;
                }
            }

            return maxStreak;
        }

        // Get missed days in a date range
        public async Task<List<DateTime>> GetMissedDaysAsync(DateTime startDate, DateTime endDate)
        {
            var entries = await _journalRepo.GetByDateRangeAsync(startDate, endDate);
            var entryDates = entries.Select(e => e.EntryDate).ToHashSet();

            var missedDays = new List<DateTime>();
            for (var date = startDate.Date; date <= endDate.Date; date = date.AddDays(1))
            {
                if (!entryDates.Contains(date))
                {
                    missedDays.Add(date);
                }
            }

            return missedDays;
        }

        // Update streak in user settings
        public async Task UpdateStreaksAsync()
        {
            var currentStreak = await GetCurrentStreakAsync();
            var longestStreak = await GetLongestStreakAsync();
            var latestEntryDate = await GetLatestEntryDateAsync();

            var settings = await _settingsRepo.GetSettingsAsync();
            if (settings != null)
            {
                settings.CurrentStreak = currentStreak;
                settings.LongestStreak = Math.Max(settings.LongestStreak, longestStreak);
                settings.LastEntryDate = latestEntryDate;
                await _settingsRepo.UpdateSettingsAsync(settings);
            }
        }

        // Get streak stats
        public async Task<StreakStats> GetStreakStatsAsync()
        {
            var currentStreak = await GetCurrentStreakAsync();
            var longestStreak = await GetLongestStreakAsync();
            var missedDaysLastMonth = await GetMissedDaysAsync(
                DateTime.Today.AddMonths(-1),
                DateTime.Today
            );

            return new StreakStats
            {
                CurrentStreak = currentStreak,
                LongestStreak = longestStreak,
                MissedDaysCount = missedDaysLastMonth.Count,
                MissedDays = missedDaysLastMonth
            };
        }

        private async Task<DateTime?> GetLatestEntryDateAsync()
        {
            var entries = await _journalRepo.GetAllAsync();
            return entries.Count == 0
                ? null
                : entries.Max(e => e.EntryDate);
        }
    }

    public class StreakStats
    {
        public int CurrentStreak { get; set; }
        public int LongestStreak { get; set; }
        public int MissedDaysCount { get; set; }
        public List<DateTime> MissedDays { get; set; } = new();
    }
}
