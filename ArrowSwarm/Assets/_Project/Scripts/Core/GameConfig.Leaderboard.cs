namespace ArrowSwarm.Core
{
    using System;
    using UnityEngine;

    /// <summary>Leaderboard moderation: developer and test accounts that never appear on or submit to the board.</summary>
    public partial class GameConfig
    {
        [Header("Leaderboard")]
        [SerializeField, Tooltip("UGS player IDs (developer/test accounts). Hidden from every client and never submitted.")]
        private string[] _leaderboardHiddenPlayerIds = new string[0];

        /// <summary>Whether this UGS player ID is a hidden developer/test account.</summary>
        public bool IsHiddenFromLeaderboard(string playerId)
        {
            if (string.IsNullOrEmpty(playerId) || _leaderboardHiddenPlayerIds == null) return false;
            return Array.IndexOf(_leaderboardHiddenPlayerIds, playerId) >= 0;
        }
    }
}
