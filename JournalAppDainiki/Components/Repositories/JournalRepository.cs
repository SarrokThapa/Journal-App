using Microsoft.EntityFrameworkCore;
using JournalAppDainiki.Data.Database;
using JournalAppDainiki.Data.Models;

namespace JournalAppDainiki.Data.Repositories
{
    public interface IJournalRepository
    {
        Task<JournalEntry?> GetByDateAsync(DateTime date);
        Task<JournalEntry?> GetByIdAsync(int id);
        Task<List<JournalEntry>> GetAllAsync();
        Task<List<JournalEntry>> GetPagedAsync(int page, int pageSize);
        Task<List<JournalEntry>> GetByDateRangeAsync(DateTime startDate, DateTime endDate);
        Task<List<JournalEntry>> SearchAsync(string searchTerm);
        Task<JournalEntry> CreateAsync(JournalEntry entry);
        Task<JournalEntry> UpdateAsync(JournalEntry entry);
        Task<bool> DeleteAsync(int id);
        Task<bool> ExistsForDateAsync(DateTime date);
        Task<int> GetTotalCountAsync();
    }

    public class JournalRepository : IJournalRepository
    {
        private readonly AppDbContext _context;

        public JournalRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<JournalEntry?> GetByDateAsync(DateTime date)
        {
            var dateOnly = date.Date; // Strip time component
            return await _context.JournalEntries
                .Include(e => e.EntryTags)
                    .ThenInclude(et => et.Tag)
                .FirstOrDefaultAsync(e => e.Date.Date == dateOnly);
        }

        public async Task<JournalEntry?> GetByIdAsync(int id)
        {
            return await _context.JournalEntries
                .Include(e => e.EntryTags)
                    .ThenInclude(et => et.Tag)
                .FirstOrDefaultAsync(e => e.Id == id);
        }

        public async Task<List<JournalEntry>> GetAllAsync()
        {
            return await _context.JournalEntries
                .Include(e => e.EntryTags)
                    .ThenInclude(et => et.Tag)
                .OrderByDescending(e => e.Date)
                .ToListAsync();
        }

        public async Task<List<JournalEntry>> GetPagedAsync(int page, int pageSize)
        {
            return await _context.JournalEntries
                .Include(e => e.EntryTags)
                    .ThenInclude(et => et.Tag)
                .OrderByDescending(e => e.Date)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
        }

        public async Task<List<JournalEntry>> GetByDateRangeAsync(DateTime startDate, DateTime endDate)
        {
            return await _context.JournalEntries
                .Include(e => e.EntryTags)
                    .ThenInclude(et => et.Tag)
                .Where(e => e.Date.Date >= startDate.Date && e.Date.Date <= endDate.Date)
                .OrderByDescending(e => e.Date)
                .ToListAsync();
        }

        public async Task<List<JournalEntry>> SearchAsync(string searchTerm)
        {
            return await _context.JournalEntries
                .Include(e => e.EntryTags)
                    .ThenInclude(et => et.Tag)
                .Where(e => e.Title.Contains(searchTerm) || e.Content.Contains(searchTerm))
                .OrderByDescending(e => e.Date)
                .ToListAsync();
        }

        public async Task<JournalEntry> CreateAsync(JournalEntry entry)
        {
            entry.CreatedAt = DateTime.Now;
            entry.UpdatedAt = DateTime.Now;
            entry.Date = entry.Date.Date; // Ensure only date part

            _context.JournalEntries.Add(entry);
            await _context.SaveChangesAsync();
            return entry;
        }

        public async Task<JournalEntry> UpdateAsync(JournalEntry entry)
        {
            entry.UpdatedAt = DateTime.Now;
            _context.JournalEntries.Update(entry);
            await _context.SaveChangesAsync();
            return entry;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var entry = await _context.JournalEntries.FindAsync(id);
            if (entry == null) return false;

            _context.JournalEntries.Remove(entry);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> ExistsForDateAsync(DateTime date)
        {
            var dateOnly = date.Date;
            return await _context.JournalEntries
                .AnyAsync(e => e.Date.Date == dateOnly);
        }

        public async Task<int> GetTotalCountAsync()
        {
            return await _context.JournalEntries.CountAsync();
        }
    }
}
