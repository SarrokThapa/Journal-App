using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace JournalAppDainiki.Data.Models
{
    public class JournalEntry
    {
        [Key]
        public int Id { get; set; }

        // Legacy column retained for schema compatibility; keep in sync with EntryDate.
        [Column("Date")]
        public DateTime LegacyDate { get; set; } = DateTime.Today;

        [Required]
        public DateTime EntryDateTime { get; set; } = DateTime.Now; // Full timestamp

        [Required]
        public DateTime EntryDate { get; set; } = DateTime.Today; // Date-only value for grouping

        [Required]
        public string Title { get; set; } = string.Empty;

        [Required]
        public string Content { get; set; } = string.Empty; // Rich text/Markdown content

        public bool IsMarkdown { get; set; } = true; // Toggle between rich text and markdown

        [Required]
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [Required]
        public DateTime UpdatedAt { get; set; } = DateTime.Now;

        // Mood Tracking
        [Required]
        public string PrimaryMood { get; set; } = string.Empty; // Required: One main mood

        public string? SecondaryMood1 { get; set; } // Optional: First secondary mood
        public string? SecondaryMood2 { get; set; } // Optional: Second secondary mood

        public MoodCategory MoodCategory { get; set; } // Positive, Neutral, Negative

        // Category
        public string? Category { get; set; }

        // Navigation properties
        public List<EntryTag> EntryTags { get; set; } = new List<EntryTag>();

        [NotMapped]
        public int WordCount => string.IsNullOrWhiteSpace(Content)
            ? 0
            : Content.Split(new[] { ' ', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries).Length;
    }

    public enum MoodCategory
    {
        Positive,
        Neutral,
        Negative
    }
}
