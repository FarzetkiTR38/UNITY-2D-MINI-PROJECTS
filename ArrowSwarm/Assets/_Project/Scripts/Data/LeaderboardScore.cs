namespace ArrowSwarm.Data
{
    using System.Collections.Generic;

    /// <summary>
    /// Leaderboard ranking rule: total stars across every mode first, the Defense level breaks ties.
    /// The cloud score packs both so the provider's own order matches the displayed order.
    /// </summary>
    public static class LeaderboardScore
    {
        /// <summary>Score multiplier for stars; Defense levels stay far below it.</summary>
        public const double StarWeight = 100000.0;

        /// <summary>Bumped when the packing changes so every player resubmits once.</summary>
        public const int FormulaVersion = 2;

        /// <summary>Packs total stars and the Defense level into one sortable score.</summary>
        public static double Encode(int defenseLevel, int totalStars) => totalStars * StarWeight + defenseLevel;

        /// <summary>Unpacks a score written by <see cref="Encode"/> (used when metadata is missing).</summary>
        public static void Decode(double score, out int defenseLevel, out int totalStars)
        {
            totalStars = (int)(score / StarWeight);
            defenseLevel = (int)(score - totalStars * StarWeight);
        }

        /// <summary>Orders rows by stars, then Defense level; equal rows keep their provider order.</summary>
        public static void Sort(List<LeaderboardEntry> rows)
        {
            if (rows == null) return;
            var indexed = new List<KeyValuePair<int, LeaderboardEntry>>(rows.Count);
            for (int i = 0; i < rows.Count; i++) indexed.Add(new KeyValuePair<int, LeaderboardEntry>(i, rows[i]));
            indexed.Sort((a, b) =>
            {
                if (a.Value == null || b.Value == null) return a.Value == null ? (b.Value == null ? 0 : 1) : -1;
                int stars = b.Value.TotalStars.CompareTo(a.Value.TotalStars);
                if (stars != 0) return stars;
                int level = b.Value.HighestLevel.CompareTo(a.Value.HighestLevel);
                return level != 0 ? level : a.Key.CompareTo(b.Key);
            });
            for (int i = 0; i < rows.Count; i++) rows[i] = indexed[i].Value;
        }
    }
}
