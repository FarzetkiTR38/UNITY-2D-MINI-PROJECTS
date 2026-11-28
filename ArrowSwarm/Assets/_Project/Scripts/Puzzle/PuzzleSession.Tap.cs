namespace ArrowSwarm.Puzzle
{
    using ArrowSwarm.Core;
    using ArrowSwarm.Modes;
    using ArrowSwarm.Utils;
    using UnityEngine;

    /// <summary>Resolves puzzle taps while preserving exact hits and armed rocket targeting.</summary>
    public sealed partial class PuzzleSession
    {
        /// <summary>Selects an arrow for the press position and starts its normal shot or armed rocket.</summary>
        public void Tap(Vector2 world, float fingerTolerance = 0f)
        {
            if (!Ready) return;
            int best = FindTouchTarget(world, fingerTolerance);
            if (best < 0) return;
            if (RocketArmed) FireRocket(best);
            else Fire(best);
        }

        private int FindTouchTarget(Vector2 world, float fingerTolerance)
        {
            const float spacing = 1f;
            if (RocketArmed && _mode == GameModeId.Shapes)
            {
                float rocketRadius = Mathf.Max(_config.HitRadius,
                    Mathf.Min(_config.HitRadius + fingerTolerance, _config.MaxTouchRadius));
                return FindNearestTouchTarget(world, rocketRadius, useRenderedHead: true);
            }

            float radius = TapGesture.ArrowTargetRadius(spacing, fingerTolerance);
            int target = -1;
            if (_cellOwners.TryGetValue(world.WorldToPoint(spacing, _boardOrigin), out int owner) && !_removed[owner])
            {
                // A returning arrow still owns its cells. A repeat tap cannot spill into a neighboring path.
                if (_inFlight[owner]) return -1;
                target = owner;
            }
            if (target < 0) target = FindNearestTouchTarget(world, radius);
            if (target < 0 || RocketArmed || _views[target].ContainsCenteredHead(world)) return target;

            float distance = _views[target].DistanceToPath(world);
            float neighborRadius = TapGesture.ArrowNeighborRadius(spacing, fingerTolerance, radius, distance);
            if (neighborRadius <= 0f || PuzzleRules.CanRemove(Level, _removed, target, Orientation)) return target;

            int neighbor = FindNearestTouchTarget(world, neighborRadius, fireableOnly: true);
            return neighbor >= 0 ? neighbor : target;
        }

        private int FindNearestTouchTarget(Vector2 world, float radius, bool fireableOnly = false, bool useRenderedHead = false)
        {
            int best = -1;
            for (int i = 0; i < _views.Length; i++)
            {
                if (_removed[i] || _inFlight[i]) continue;
                float distance = useRenderedHead ? _views[i].DistanceTo(world) : _views[i].DistanceToPath(world);
                if (distance >= radius || (fireableOnly && !PuzzleRules.CanRemove(Level, _removed, i, Orientation))) continue;
                radius = distance;
                best = i;
            }
            return best;
        }
    }
}
