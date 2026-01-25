using System.ComponentModel.DataAnnotations;

namespace JournalAppDainiki.Data.Models
{
    // Tag entity
    public class Tag
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string Name { get; set; } = string.Empty;

        public bool IsPrebuilt { get; set; } = false; // Custom vs pre-built tags

        public List<EntryTag> EntryTags { get; set; } = new List<EntryTag>();
    }

    // Many-to-many relationship between JournalEntry and Tag
    public class EntryTag
    {
        public int JournalEntryId { get; set; }
        public JournalEntry JournalEntry { get; set; } = null!;

        public int TagId { get; set; }
        public Tag Tag { get; set; } = null!;
    }

    // Pre-built tags as constants
    public static class PrebuiltTags
    {
        public static readonly string[] Tags = new[]
        {
            "Work", "Career", "Studies", "Family", "Friends", "Relationships",
            "Health", "Fitness", "Personal Growth", "Self-care", "Hobbies",
            "Travel", "Nature", "Finance", "Spirituality", "Birthday",
            "Holiday", "Vacation", "Celebration", "Exercise", "Reading",
            "Writing", "Cooking", "Meditation", "Yoga", "Music", "Shopping",
            "Parenting", "Projects", "Planning", "Reflection"
        };
    }
}