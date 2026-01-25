using JournalAppDainiki.Data.Database;
using JournalAppDainiki.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace JournalAppDainiki.Data.Repositories
{
    // Tag Repository
    public interface ITagRepository
    {
        Task<List<Tag>> GetAllAsync();
        Task<List<Tag>> GetPrebuiltTagsAsync();
        Task<List<Tag>> GetCustomTagsAsync();
        Task<Tag?> GetByIdAsync(int id);
        Task<Tag?> GetByNameAsync(string name);
        Task<Tag> CreateAsync(Tag tag);
        Task<bool> DeleteAsync(int id);
    }

    public class TagRepository : ITagRepository
    {
        private readonly AppDbContext _context;

        public TagRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<Tag>> GetAllAsync()
        {
            return await _context.Tags.OrderBy(t => t.Name).ToListAsync();
        }

        public async Task<List<Tag>> GetPrebuiltTagsAsync()
        {
            return await _context.Tags
                .Where(t => t.IsPrebuilt)
                .OrderBy(t => t.Name)
                .ToListAsync();
        }

        public async Task<List<Tag>> GetCustomTagsAsync()
        {
            return await _context.Tags
                .Where(t => !t.IsPrebuilt)
                .OrderBy(t => t.Name)
                .ToListAsync();
        }

        public async Task<Tag?> GetByIdAsync(int id)
        {
            return await _context.Tags.FindAsync(id);
        }

        public async Task<Tag?> GetByNameAsync(string name)
        {
            return await _context.Tags
                .FirstOrDefaultAsync(t => t.Name.ToLower() == name.ToLower());
        }

        public async Task<Tag> CreateAsync(Tag tag)
        {
            // Check if tag already exists
            var existing = await GetByNameAsync(tag.Name);
            if (existing != null) return existing;

            _context.Tags.Add(tag);
            await _context.SaveChangesAsync();
            return tag;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var tag = await _context.Tags.FindAsync(id);
            if (tag == null || tag.IsPrebuilt) return false; // Can't delete prebuilt tags

            _context.Tags.Remove(tag);
            await _context.SaveChangesAsync();
            return true;
        }
    }
}
