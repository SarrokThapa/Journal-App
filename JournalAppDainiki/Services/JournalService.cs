using JournalAppDainiki.Data.Repositories;
using JournalAppDainiki.Data.Models;

namespace JournalAppDainiki.Services
{
    public class JournalService
    {
        private readonly IJournalRepository _journalRepo;
        private readonly ITagRepository _tagRepo;
        private readonly StreakService _streakService;

        public JournalService(
            IJournalRepository journalRepo, 
            ITagRepository tagRepo,
            StreakService streakService)
        {
            _journalRepo = journalRepo;
            _tagRepo = tagRepo;
            _streakService = streakService;
        }

        // Get today's entries
        public async Task<List<JournalEntry>> GetTodayEntriesAsync()
        {
            return await _journalRepo.GetByDateAsync(DateTime.Today);
        }

        // Get entries by date
        public async Task<List<JournalEntry>> GetEntriesByDateAsync(DateTime date)
        {
            return await _journalRepo.GetByDateAsync(date);
        }

        // Get entry by id
        public async Task<JournalEntry?> GetEntryByIdAsync(int id)
        {
            return await _journalRepo.GetByIdAsync(id);
        }

        // Get entry by date
        public async Task<JournalEntry?> GetEntryByDateAsync(DateTime date)
        {
            var entries = await _journalRepo.GetByDateAsync(date);
            return entries.FirstOrDefault();
        }

        // Create new entry
        public async Task<JournalEntry> CreateEntryAsync(JournalEntry entry, List<string> tagNames)
        {
            NormalizeEntryDates(entry);

            var existingEntries = await _journalRepo.GetByDateAsync(entry.EntryDate);
            if (existingEntries.Any())
            {
                throw new InvalidOperationException("Limit for selected date. Edit the existing entry.");
            }

            // Set mood category based on primary mood
            entry.MoodCategory = MoodConstants.GetMoodCategory(entry.PrimaryMood);

            // Handle tags
            await AttachTagsAsync(entry, tagNames);

            // Create entry
            var created = await _journalRepo.CreateAsync(entry);

            // Update streaks
            await _streakService.UpdateStreaksAsync();

            return created;
        }

        // Update existing entry
        public async Task<JournalEntry> UpdateEntryAsync(JournalEntry entry, List<string> tagNames)
        {
            NormalizeEntryDates(entry);

            var conflicts = await _journalRepo.GetByDateAsync(entry.EntryDate);
            if (conflicts.Any(e => e.Id != entry.Id))
            {
                throw new InvalidOperationException("Limit for selected date. Edit the existing entry.");
            }

            // Update mood category
            entry.MoodCategory = MoodConstants.GetMoodCategory(entry.PrimaryMood);

            // Clear existing tags
            entry.EntryTags.Clear();

            // Attach new tags
            await AttachTagsAsync(entry, tagNames);

            // Update entry
            var updated = await _journalRepo.UpdateAsync(entry);

            return updated;
        }

        // Delete entry
        public async Task<bool> DeleteEntryAsync(int id)
        {
            var result = await _journalRepo.DeleteAsync(id);
            
            if (result)
            {
                // Update streaks after deletion
                await _streakService.UpdateStreaksAsync();
            }

            return result;
        }

        // Get all entries
        public async Task<List<JournalEntry>> GetAllEntriesAsync()
        {
            return await _journalRepo.GetAllAsync();
        }

        // Get paginated entries
        public async Task<List<JournalEntry>> GetPagedEntriesAsync(int page, int pageSize)
        {
            return await _journalRepo.GetPagedAsync(page, pageSize);
        }

        // Get total entry count
        public async Task<int> GetTotalCountAsync()
        {
            return await _journalRepo.GetTotalCountAsync();
        }

        // Helper method to attach tags to entry
        private async Task AttachTagsAsync(JournalEntry entry, List<string> tagNames)
        {
            if (tagNames == null || !tagNames.Any())
                return;

            foreach (var tagName in tagNames)
            {
                // Try to find existing tag
                var tag = await _tagRepo.GetByNameAsync(tagName);

                // If doesn't exist, create it
                if (tag == null)
                {
                    tag = await _tagRepo.CreateAsync(new Tag
                    {
                        Name = tagName,
                        IsPrebuilt = false
                    });
                }

                // Add to entry
                entry.EntryTags.Add(new EntryTag
                {
                    JournalEntry = entry,
                    Tag = tag
                });
            }
        }

        private static void NormalizeEntryDates(JournalEntry entry)
        {
            if (entry.EntryDateTime == default)
            {
                entry.EntryDateTime = DateTime.Now;
            }

            if (entry.EntryDate == default)
            {
                entry.EntryDate = entry.EntryDateTime.Date;
            }

            entry.EntryDate = entry.EntryDate.Date;
            entry.EntryDateTime = entry.EntryDate.Date.Add(entry.EntryDateTime.TimeOfDay);
            entry.LegacyDate = entry.EntryDate;
        }
    }
}
