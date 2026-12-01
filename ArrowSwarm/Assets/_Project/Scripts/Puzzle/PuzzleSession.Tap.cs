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

            if (!RocketArmed)
            {
                int painted = FindNearestTouchTarget(world, float.PositiveInfinity, paintedOnly: true);
                if (painted >= 0) return painted;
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
            if (target < 0 || RocketArmed || PuzzleRules.CanRemove(Level, _removed, target, Orientation)) return target;

            int neighbor = FindNearestTouchTarget(world, spacing, blockedOwner: target);
            return neighbor >= 0 ? neighbor : target;
        }

        private int FindNearestTouchTarget(Vector2 world, float radius, bool useRenderedHead = false,
            bool paintedOnly = false, int blockedOwner = -1)
        {
            Vector2 ownerPoint = blockedOwner < 0 ? default : _views[blockedOwner].ClosestOnPath(world);
            float bestSqr = radius * radius;
            int best = -1;
            for (int i = 0; i < _views.Length; i++)
            {
                var view = _views[i];
                if (_removed[i] || _inFlight[i] || (paintedOnly && !view.ContainsPaint(world))) continue;
                Vector2 closest = view.ClosestOnPath(world);
                float distance = (world - closest).sqrMagnitude;
                if (useRenderedHead) distance = view.DistanceToWithHead(world, distance);
                if (distance >= bestSqr || (blockedOwner >= 0 &&
                    (!ArrowTouchGeometry.IsBetweenNeighbors(world, ownerPoint, closest, 1f) ||
                    !PuzzleRules.CanRemove(Level, _removed, i, Orientation)))) continue;
                bestSqr = distance;
                best = i;
            }
            return best;
        }
    }
}
