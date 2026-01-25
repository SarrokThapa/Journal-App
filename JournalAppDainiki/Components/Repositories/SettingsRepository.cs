using JournalAppDainiki.Data.Database;
using JournalAppDainiki.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace JournalAppDainiki.Data.Repositories
{
  public interface ISettingsRepository
    {
        Task<UserSettings?> GetSettingsAsync();
        Task<UserSettings> UpdateSettingsAsync(UserSettings settings);
    }

    public class SettingsRepository : ISettingsRepository
    {
        private readonly AppDbContext _context;

        public SettingsRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<UserSettings?> GetSettingsAsync()
        {
            return await _context.UserSettings.FirstOrDefaultAsync();
        }

        public async Task<UserSettings> UpdateSettingsAsync(UserSettings settings)
        {
            settings.UpdatedAt = DateTime.Now;
            _context.UserSettings.Update(settings);
            await _context.SaveChangesAsync();
            return settings;
        }
    }
}
    