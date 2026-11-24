namespace ArrowSwarm.Data
{
    using System.Collections.Generic;
    using ArrowSwarm.Core;
    using Unity.Services.Authentication;

    /// <summary>Keeps developer/test accounts (GameConfig > Leaderboard) off the board: filtered rows, no submissions.</summary>
    public partial class LeaderboardManager
    {
        private static bool IsHiddenPlayer(string playerId)
        {
            var config = GameManager.HasInstance ? GameManager.Instance.Config : null;
            return config != null && config.IsHiddenFromLeaderboard(playerId);
        }

        /// <summary>Removes hidden accounts from a row list and returns how many were removed.</summary>
        private static int RemoveHiddenPlayers(List<LeaderboardEntry> entries)
        {
            return entries == null ? 0 : entries.RemoveAll(entry => entry != null && IsHiddenPlayer(entry.PlayerId));
        }

        /// <summary>True when the signed-in UGS account on this device is a hidden developer/test account.</summary>
        private bool IsCurrentPlayerHidden()
        {
            if (!(_cloudService is UnityCloudService)) return false;
            try
            {
                var auth = AuthenticationService.Instance;
                return auth != null && auth.IsSignedIn && IsHiddenPlayer(auth.PlayerId);
            }
            catch { return false; }
        }
    }
}
