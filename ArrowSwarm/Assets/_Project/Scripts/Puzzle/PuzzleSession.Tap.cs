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
            bool useCellOwner = _mode == GameModeId.ColorShift;
            float radius = useCellOwner ? TapGesture.ArrowTargetRadius(spacing, fingerTolerance) :
                Mathf.Max(_config.HitRadius, Mathf.Min(_config.HitRadius + fingerTolerance, _config.MaxTouchRadius));

            int target = -1;
            if (useCellOwner && _cellOwners.TryGetValue(world.WorldToPoint(spacing, _boardOrigin), out int owner) &&
                !_removed[owner] && !_inFlight[owner]) target = owner;
            if (target < 0) target = FindNearestTouchTarget(world, radius);
            if (RocketArmed) return target;

            // At high zoom the Shapes hit radius can leave a narrow gap between adjacent shafts.
            float assistReach = useCellOwner ? radius :
                Mathf.Max(radius, Mathf.Min(_config.MaxTouchRadius, TapGesture.ArrowTargetRadius(spacing, fingerTolerance)));
            bool needsPair = target < 0;
            if (needsPair && assistReach > radius) target = FindNearestTouchTarget(world, assistReach);
            if (target < 0) return -1;

            if (!needsPair && _views[target].ContainsCenteredHead(world)) return target;
            float distance = _views[target].DistanceToPath(world);
            float neighborRadius = TapGesture.ArrowNeighborRadius(spacing, fingerTolerance, assistReach, distance);
            if (neighborRadius <= 0f) return needsPair ? -1 : target;
            bool fireable = PuzzleRules.CanRemove(Level, _removed, target, Orientation);
            if (fireable && !needsPair) return target;

            int neighbor = FindNearestTouchTarget(world, neighborRadius, fireable: !fireable);
            if (neighbor < 0) return needsPair ? -1 : target;
            return fireable ? target : neighbor;
        }

        private int FindNearestTouchTarget(Vector2 world, float radius, bool? fireable = null)
        {
            int best = -1;
            for (int i = 0; i < _views.Length; i++)
            {
                if (_removed[i] || _inFlight[i]) continue;
                float distance = fireable.HasValue ? _views[i].DistanceToPath(world) : _views[i].DistanceTo(world);
                if (distance >= radius || (fireable.HasValue &&
                    fireable.Value != PuzzleRules.CanRemove(Level, _removed, i, Orientation))) continue;
                radius = distance;
                best = i;
            }
            return best;
        }
    }
}
