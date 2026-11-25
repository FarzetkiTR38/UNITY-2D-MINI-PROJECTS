namespace ArrowSwarm.Puzzle
{
    using System.Collections;
    using ArrowSwarm.Ads;
    using ArrowSwarm.Audio;
    using ArrowSwarm.Data;
    using ArrowSwarm.Modes;
    using UnityEngine;

    /// <summary>Per-arrow shots, exclusive frame rotation and scene-safe reward callbacks.</summary>
    public sealed partial class PuzzleSession
    {
        /// <summary>Finds the nearest stationary path within the configured radius plus finger tolerance.</summary>
        public void Tap(Vector2 world, float fingerTolerance = 0f)
        {
            if (!Ready) return;
            int best = -1;
            float distance = Mathf.Max(_config.HitRadius, Mathf.Min(_config.HitRadius + fingerTolerance, _config.MaxTouchRadius));
            for (int i = 0; i < _views.Length; i++)
            {
                if (_removed[i] || _inFlight[i]) continue;
                float d = _views[i].DistanceTo(world);
                if (d < distance) { distance = d; best = i; }
            }
            if (best >= 0) { if (RocketArmed) FireRocket(best); else Fire(best); }
        }

        /// <summary>Starts a stationary arrow; Shapes accepts other shots while this one is moving.</summary>
        public void Fire(int index)
        {
            if (!Ready || index < 0 || index >= _removed.Length || _removed[index] || _inFlight[index]) return;
            RocketArmed = false;
            ConsumeHintArrow(index);
            for (int i = 0; i < _views.Length; i++) if (!_removed[i] && !_inFlight[i]) _views[i].Highlight(false);
            RestoreHintHighlight();
            _inFlight[index] = true; _activeShots++;
            StartCoroutine(Shot(index));
            Notify();
        }

        private IEnumerator Shot(int index)
        {
            int version = _version;
            var arrow = Level.Arrows[index]; var view = _views[index];
            float obstacle = PuzzleRules.ObstacleDistance(Level, _removed, index);
            bool match = PuzzleRules.MatchesWall(Level, index, Orientation);
            bool blocked = !float.IsPositiveInfinity(obstacle) || !match;
            float wallDistance = arrow.Direction.x > 0 ? Level.Width - 1 - arrow.Head.x : arrow.Direction.x < 0 ? arrow.Head.x : arrow.Direction.y > 0 ? Level.Height - 1 - arrow.Head.y : arrow.Head.y;
            float distance = blocked ? Mathf.Max(.1f, Mathf.Min(obstacle - _config.StrokeWidth, wallDistance + _config.WallOffset - _config.StrokeWidth) - view.HeadForwardOffset)
                : wallDistance + view.Length + _config.WallOffset + _config.HeadSize;
            float speed = blocked ? _config.Speed : Mathf.Max(_config.Speed, distance / _config.MaximumFlightDuration);
            if (!blocked)
            {
                _removed[index] = true; Remaining--; ArrowSwarm.Core.HapticManager.TriggerLight();
                // Shapes: consecutive clean shots climb a musical ladder; a blocked shot resets it.
                if (_mode == GameModeId.Shapes) AudioManager.Instance?.PlayArrowFireStep(++_streak);
                else AudioManager.Instance?.PlayArrowFire(false);
                if (_silhouette != null) _silhouette.OnArrowCleared(arrow);
            }
            float travel = 0;
            while (travel < distance) { travel = Mathf.Min(distance, travel + Time.deltaTime * speed); view.RenderTravel(travel); yield return null; }
            if (blocked)
            {
                Lives = Mathf.Max(0, Lives - 1); AudioManager.Instance?.PlayArrowWrong(); ArrowSwarm.Core.HapticManager.TriggerWarning();
                _streak = 0;
                view.Flash(new Color(1f, .26f, .26f), .5f);
                if (_cameraController != null) _cameraController.Shake(.12f, .24f);
                Notify();
                if (version != _version) yield break;
                while (travel > 0) { travel = Mathf.Max(0, travel - Time.deltaTime * _config.Speed); view.RenderTravel(travel); yield return null; }
            }
            else _pool.Release(view);
            _inFlight[index] = false; _activeShots--;
            // Pending collisions must resolve before awarding stars or presenting a terminal popup.
            if (!HasActiveShots)
            {
                if (Lives <= 0) End(false);
                else if (Remaining == 0) End(true);
                else CheckStuck();
            }
            Notify();
        }

        /// <summary>Accepts one deliberate swipe while idle; reverse turns consume the same budget.</summary>
        public void Rotate(int direction)
        {
            if (!Ready || _mode != GameModeId.ColorShift || Turns <= 0) return;
            ConsumeHintRotation();
            RocketArmed = false;
            _busy = true; Turns--; Orientation ^= 1; Notify();
            StartCoroutine(Turn(direction));
        }
        private IEnumerator Turn(int direction)
        {
            yield return _frame.Rotate(direction, _config.RotationDuration);
            _busy = false; CheckStuck(); Notify();
        }
        private void CheckStuck()
        {
            RocketNeeded = false;
            if (_mode != GameModeId.ColorShift || Turns > 0) return;
            // All normally legal shots remain available, even after the last rotation.
            for (int i = 0; i < _removed.Length; i++) if (PuzzleRules.CanRemove(Level, _removed, i, Orientation)) return;
            int required = 0;
            for (int i = 0; i < _removed.Length; i++)
                if (!_removed[i] && !PuzzleRules.MatchesWall(Level, i, Orientation)) required++;
            if (required == 0 || required > RocketCharges) { SetMessage("puzzle_stuck"); End(false); }
            else { RocketNeeded = true; SetMessage("puzzle_rocket_needed"); }
        }
        private void End(bool won)
        {
            if (Won || Lost) return;
            ResetHintSuggestion();
            Won = won; Lost = !won;
            if (won)
            {
                AudioManager.Instance?.PlayLevelWin();
                ArrowSwarm.Core.HapticManager.TriggerSuccess();
                if (!_awarded && !Preview) { _awarded = true; DataManager.Instance.CompletePuzzleLevel(_mode, LevelNumber, Lives, _catalog.Count); }
                SetMessage(LastLevel ? "puzzle_campaign_complete" : "puzzle_cleared");
                if (_silhouette != null && _mode == GameModeId.Shapes) StartCoroutine(PlayReveal(_version));
            }
            else { AudioManager.Instance?.PlayLevelLose(); ArrowSwarm.Core.HapticManager.TriggerHeavy(); }
            Notify();
        }

        /// <summary>Holds the win popup while the cleared shape is revealed in colour.</summary>
        private IEnumerator PlayReveal(int version)
        {
            RevealPlaying = true; Notify();
            yield return _silhouette.Reveal();
            if (version != _version) yield break;
            RevealPlaying = false; Notify();
        }

        /// <summary>Uses the solution witness for a safe arrow or needed frame rotation.</summary>
        public void Hint()
        {
            if (!Idle) return;
            if (RepeatHintSuggestion()) return;
            RocketArmed = false;
            if (RocketNeeded)
            {
                RocketArmed = true;
                for (int i = 0; i < _removed.Length; i++)
                    if (!_removed[i] && !PuzzleRules.MatchesWall(Level, i, Orientation)) { _views[i].Highlight(true); break; }
                SetMessage("puzzle_rocket_needed"); Notify(); return;
            }
            var solution = PuzzleSolver.Solve(Level, _removed, Orientation, Turns);
            if (!solution.Solvable || solution.Steps.Count == 0) { SetMessage("puzzle_restart_hint"); Notify(); return; }
            if (!Preview && DataManager.Instance.PlayerData.tipCount <= 0)
            { HintPromptOpen = true; Notify(); return; }
            int action = solution.Steps[0];
            RememberHintSuggestion(action);
            if (!Preview) DataManager.Instance.ModifyTipCount(-1);
            SetMessage(action < 0 ? "puzzle_hint_rotate" : "puzzle_hint_arrow");
            if (action >= 0) _views[action].Highlight(true);
            AudioManager.Instance?.PlaySkillTips(); Notify();
        }
        private void RewardHint()
        {
            int version = _version;
            var data = DataManager.Instance;
            AdManager.Instance.ShowRewardedAd(success =>
            {
                if (!success) return;
                if (data != null) data.ModifyTipCount(1);
                if (this == null || version != _version) return;
                SetMessage("puzzle_hint_added"); Notify();
            });
        }

        /// <summary>Closes the authored hint popup without spending a hint.</summary>
        public void CloseHintPrompt() { HintPromptOpen = false; Notify(); }

        /// <summary>Requests the existing rewarded ad only after pressing the popup's watch button.</summary>
        public void WatchHintAd()
        {
            if (!HintPromptOpen) return;
            HintPromptOpen = false; Notify(); RewardHint();
        }

        /// <summary>One rewarded continuation restores lives and one turn only when stuck.</summary>
        public void Continue()
        {
            if (!CanContinue) return;
            int version = _version; _continued = true; Notify();
            AdManager.Instance.ShowRewardedAd(success =>
            {
                if (this == null || version != _version) return;
                if (!success) { _continued = false; Notify(); return; }
                Lives = _config.Lives; Lost = false;
                if (_mode == GameModeId.ColorShift && Turns == 0)
                    Turns = Mathf.Max(1,PuzzleSolver.Solve(Level,_removed,Orientation,int.MaxValue).RequiredTurns);
                SetMessage("puzzle_continue"); Notify();
            });
        }
    }
}
