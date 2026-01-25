using Microsoft.EntityFrameworkCore;
using JournalAppDainiki.Data.Models;

namespace JournalAppDainiki.Data.Database
{
    public class AppDbContext : DbContext
    {
        public DbSet<JournalEntry> JournalEntries { get; set; }
        public DbSet<Tag> Tags { get; set; }
        public DbSet<EntryTag> EntryTags { get; set; }
        public DbSet<UserSettings> UserSettings { get; set; }

        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configure many-to-many relationship
            modelBuilder.Entity<EntryTag>()
                .HasKey(et => new { et.JournalEntryId, et.TagId });

            modelBuilder.Entity<EntryTag>()
                .HasOne(et => et.JournalEntry)
                .WithMany(e => e.EntryTags)
                .HasForeignKey(et => et.JournalEntryId);

            modelBuilder.Entity<EntryTag>()
                .HasOne(et => et.Tag)
                .WithMany(t => t.EntryTags)
                .HasForeignKey(et => et.TagId);

            // Index for fast date grouping/filtering
            modelBuilder.Entity<JournalEntry>()
                .HasIndex(e => e.EntryDate)
                .IsUnique();

            // Seed pre-built tags
            var prebuiltTags = PrebuiltTags.Tags
                .Select((tag, index) => new Tag
                {
                    Id = index + 1,
                    Name = tag,
                    IsPrebuilt = true
                })
                .ToArray();

            modelBuilder.Entity<Tag>().HasData(prebuiltTags);

            // Seed default user settings
            modelBuilder.Entity<UserSettings>().HasData(new UserSettings
            {
                Id = 1,
                IsPasswordProtected = false,
                Theme = ThemeMode.Light,
                UseMarkdown = true,
                EntriesPerPage = 10,
                CurrentStreak = 0,
                LongestStreak = 0,
                CreatedAt = DateTime.Now,
                UpdatedAt = DateTime.Now
            });
        }
    }
}
