namespace ArrowSwarm.Core
{
    using ArrowSwarm.Puzzle;

    /// <summary>Maps Defense (GameManager/LevelManager) and puzzle (PuzzleSession) lifecycles onto analytics attempts.</summary>
    public partial class GameAnalytics
    {
        private PuzzleSession _session;
        private int _sessionVersion = int.MinValue;
        private bool _sessionResolved;

        private void SubscribeDefense()
        {
            LevelManager.OnLevelLoading += HandleDefenseLoading;
            GameManager.OnLevelWon += HandleDefenseWon;
            GameManager.OnLevelLost += HandleDefenseLost;
            GameManager.OnLevelRevived += HandleDefenseRevived;
        }

        private void UnsubscribeDefense()
        {
            LevelManager.OnLevelLoading -= HandleDefenseLoading;
            GameManager.OnLevelWon -= HandleDefenseWon;
            GameManager.OnLevelLost -= HandleDefenseLost;
            GameManager.OnLevelRevived -= HandleDefenseRevived;
        }

        private void HandleDefenseLoading(int level)
        {
            if (MapSceneController.ActiveTest == null) BeginLevel("defense", level);
        }

        private void HandleDefenseWon()
        {
            if (MapSceneController.ActiveTest == null) EndLevel("level_complete", GameManager.HasInstance ? GameManager.Instance.CurrentLives : 0);
        }

        private void HandleDefenseLost()
        {
            if (MapSceneController.ActiveTest == null) EndLevel("level_fail", 0);
        }

        private void HandleDefenseRevived()
        {
            if (MapSceneController.ActiveTest != null) return;
            // A revive continues the same attempt after a fail event.
            Send("revive_used", null);
            _open = true;
        }

        private void SubscribePuzzle() => PuzzleSession.OnChanged += HandlePuzzleChanged;
        private void UnsubscribePuzzle() => PuzzleSession.OnChanged -= HandlePuzzleChanged;

        private void HandlePuzzleChanged()
        {
            var session = PuzzleSession.Active;
            if (session == null || session.Level == null || session.Preview) return;
            if (session != _session || session.AttemptVersion != _sessionVersion)
            {
                _session = session; _sessionVersion = session.AttemptVersion; _sessionResolved = false;
                BeginLevel(session.Mode.ToString().ToLowerInvariant(), session.LevelNumber);
            }
            if (_sessionResolved) return;
            if (session.Won) { _sessionResolved = true; EndLevel("level_complete", session.Lives); }
            else if (session.Lost) { _sessionResolved = true; EndLevel("level_fail", 0); }
        }
    }
}
