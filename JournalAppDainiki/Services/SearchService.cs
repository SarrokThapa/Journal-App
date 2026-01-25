using JournalAppDainiki.Data.Repositories;
using JournalAppDainiki.Data.Models;

namespace JournalAppDainiki.Services
{
    public class SearchService
    {
        private readonly IJournalRepository _journalRepo;

        public SearchService(IJournalRepository journalRepo)
        {
            _journalRepo = journalRepo;
        }

        // Search by title or content
        public async Task<List<JournalEntry>> SearchByTextAsync(string searchTerm)
        {
            if (string.IsNullOrWhiteSpace(searchTerm))
                return await _journalRepo.GetAllAsync();

            return await _journalRepo.SearchAsync(searchTerm);
        }

        // Filter by date range
        public async Task<List<JournalEntry>> FilterByDateRangeAsync(DateTime startDate, DateTime endDate)
        {
            return await _journalRepo.GetByDateRangeAsync(startDate, endDate);
        }

        // Filter by mood(s)
        public async Task<List<JournalEntry>> FilterByMoodsAsync(List<string> moods)
        {
            var allEntries = await _journalRepo.GetAllAsync();
            
            return allEntries
                .Where(e => moods.Contains(e.PrimaryMood) ||
                           (e.SecondaryMood1 != null && moods.Contains(e.SecondaryMood1)) ||
                           (e.SecondaryMood2 != null && moods.Contains(e.SecondaryMood2)))
                .ToList();
        }

        // Filter by mood category
        public async Task<List<JournalEntry>> FilterByMoodCategoryAsync(List<MoodCategory> categories)
        {
            var allEntries = await _journalRepo.GetAllAsync();
            
            return allEntries
                .Where(e => categories.Contains(e.MoodCategory))
                .ToList();
        }

        // Filter by tags
        public async Task<List<JournalEntry>> FilterByTagsAsync(List<string> tagNames)
        {
            var allEntries = await _journalRepo.GetAllAsync();
            
            return allEntries
                .Where(e => e.EntryTags.Any(et => tagNames.Contains(et.Tag.Name)))
                .ToList();
        }

        // Advanced search with multiple filters
        public async Task<List<JournalEntry>> AdvancedSearchAsync(
            string? searchTerm = null,
            DateTime? startDate = null,
            DateTime? endDate = null,
            List<string>? moods = null,
            List<MoodCategory>? moodCategories = null,
            List<string>? tags = null)
        {
            var entries = await _journalRepo.GetAllAsync();

            // Apply text search
            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                entries = entries
                    .Where(e => e.Title.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ||
                               e.Content.Contains(searchTerm, StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }

            // Apply date range filter
            if (startDate.HasValue && endDate.HasValue)
            {
                entries = entries
                    .Where(e => e.EntryDate >= startDate.Value.Date &&
                               e.EntryDate <= endDate.Value.Date)
                    .ToList();
            }

            // Apply mood filter
            if (moods != null && moods.Any())
            {
                entries = entries
                    .Where(e => moods.Contains(e.PrimaryMood) ||
                               (e.SecondaryMood1 != null && moods.Contains(e.SecondaryMood1)) ||
                               (e.SecondaryMood2 != null && moods.Contains(e.SecondaryMood2)))
                    .ToList();
            }

            // Apply mood category filter
            if (moodCategories != null && moodCategories.Any())
            {
                entries = entries
                    .Where(e => moodCategories.Contains(e.MoodCategory))
                    .ToList();
            }

            // Apply tag filter
            if (tags != null && tags.Any())
            {
                entries = entries
                    .Where(e => e.EntryTags.Any(et => tags.Contains(et.Tag.Name)))
                    .ToList();
            }

            return entries.OrderByDescending(e => e.EntryDateTime).ToList();
        }
    }
}
