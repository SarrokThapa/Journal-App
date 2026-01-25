using JournalAppDainiki.Data.Repositories;
using JournalAppDainiki.Data.Models;

namespace JournalAppDainiki.Services
{
    public class AnalyticsService
    {
        private readonly IJournalRepository _journalRepo;

        public AnalyticsService(IJournalRepository journalRepo)
        {
            _journalRepo = journalRepo;
        }

        // Get mood distribution (Positive, Neutral, Negative percentages)
        public async Task<Dictionary<MoodCategory, double>> GetMoodDistributionAsync(DateTime? startDate = null, DateTime? endDate = null)
        {
            var entries = startDate.HasValue && endDate.HasValue
                ? await _journalRepo.GetByDateRangeAsync(startDate.Value, endDate.Value)
                : await _journalRepo.GetAllAsync();

            var total = entries.Count;
            if (total == 0) return new Dictionary<MoodCategory, double>();

            var distribution = entries
                .GroupBy(e => e.MoodCategory)
                .ToDictionary(
                    g => g.Key,
                    g => (double)g.Count() / total * 100
                );

            return distribution;
        }

        // Get most frequent mood
        public async Task<string?> GetMostFrequentMoodAsync(DateTime? startDate = null, DateTime? endDate = null)
        {
            var entries = startDate.HasValue && endDate.HasValue
                ? await _journalRepo.GetByDateRangeAsync(startDate.Value, endDate.Value)
                : await _journalRepo.GetAllAsync();

            return entries
                .GroupBy(e => e.PrimaryMood)
                .OrderByDescending(g => g.Count())
                .FirstOrDefault()?.Key;
        }

        // Get most used tags
        public async Task<Dictionary<string, int>> GetMostUsedTagsAsync(int topN = 10, DateTime? startDate = null, DateTime? endDate = null)
        {
            var entries = startDate.HasValue && endDate.HasValue
                ? await _journalRepo.GetByDateRangeAsync(startDate.Value, endDate.Value)
                : await _journalRepo.GetAllAsync();

            var tagCounts = entries
                .SelectMany(e => e.EntryTags.Select(et => et.Tag.Name))
                .GroupBy(tag => tag)
                .OrderByDescending(g => g.Count())
                .Take(topN)
                .ToDictionary(g => g.Key, g => g.Count());

            return tagCounts;
        }

        // Get tag breakdown (percentage of entries per tag)
        public async Task<Dictionary<string, double>> GetTagBreakdownAsync(DateTime? startDate = null, DateTime? endDate = null)
        {
            var entries = startDate.HasValue && endDate.HasValue
                ? await _journalRepo.GetByDateRangeAsync(startDate.Value, endDate.Value)
                : await _journalRepo.GetAllAsync();

            var total = entries.Count;
            if (total == 0) return new Dictionary<string, double>();

            var tagBreakdown = entries
                .SelectMany(e => e.EntryTags.Select(et => et.Tag.Name))
                .GroupBy(tag => tag)
                .ToDictionary(
                    g => g.Key,
                    g => (double)g.Count() / total * 100
                );

            return tagBreakdown;
        }

        // Get word count trends
        public async Task<Dictionary<DateTime, int>> GetWordCountTrendsAsync(DateTime? startDate = null, DateTime? endDate = null)
        {
            var entries = startDate.HasValue && endDate.HasValue
                ? await _journalRepo.GetByDateRangeAsync(startDate.Value, endDate.Value)
                : await _journalRepo.GetAllAsync();

            return entries
                .GroupBy(e => e.EntryDate)
                .OrderBy(g => g.Key)
                .ToDictionary(g => g.Key, g => g.Sum(e => e.WordCount));
        }

        // Get average word count
        public async Task<double> GetAverageWordCountAsync(DateTime? startDate = null, DateTime? endDate = null)
        {
            var entries = startDate.HasValue && endDate.HasValue
                ? await _journalRepo.GetByDateRangeAsync(startDate.Value, endDate.Value)
                : await _journalRepo.GetAllAsync();

            return entries.Count > 0 ? entries.Average(e => e.WordCount) : 0;
        }

        // Get total entries count
        public async Task<int> GetTotalEntriesAsync(DateTime? startDate = null, DateTime? endDate = null)
        {
            var entries = startDate.HasValue && endDate.HasValue
                ? await _journalRepo.GetByDateRangeAsync(startDate.Value, endDate.Value)
                : await _journalRepo.GetAllAsync();

            return entries.Count;
        }
    }
}
