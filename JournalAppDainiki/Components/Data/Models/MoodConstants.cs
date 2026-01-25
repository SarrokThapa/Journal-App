namespace JournalAppDainiki.Data.Models
{
    public static class MoodConstants
    {
        // Positive Moods
        public static readonly string[] PositiveMoods = new[]
        {
            "Happy",
            "Excited",
            "Relaxed",
            "Grateful",
            "Confident"
        };

        // Neutral Moods
        public static readonly string[] NeutralMoods = new[]
        {
            "Calm",
            "Thoughtful",
            "Curious",
            "Nostalgic",
            "Bored"
        };

        // Negative Moods
        public static readonly string[] NegativeMoods = new[]
        {
            "Sad",
            "Angry",
            "Stressed",
            "Lonely",
            "Anxious"
        };

        // Helper method to get all moods
        public static string[] GetAllMoods()
        {
            var allMoods = new List<string>();
            allMoods.AddRange(PositiveMoods);
            allMoods.AddRange(NeutralMoods);
            allMoods.AddRange(NegativeMoods);
            return allMoods.ToArray();
        }

        // Helper method to get mood category
        public static MoodCategory GetMoodCategory(string mood)
        {
            if (Array.Exists(PositiveMoods, m => m == mood))
                return MoodCategory.Positive;
            if (Array.Exists(NeutralMoods, m => m == mood))
                return MoodCategory.Neutral;
            if (Array.Exists(NegativeMoods, m => m == mood))
                return MoodCategory.Negative;

            return MoodCategory.Neutral; // Default
        }

        // Emoji mappings
        public static string GetMoodEmoji(MoodCategory category)
        {
            return category switch
            {
                MoodCategory.Positive => "😊",
                MoodCategory.Neutral => "😐",
                MoodCategory.Negative => "😔",
                _ => "😐"
            };
        }
    }
}