namespace ArrowSwarm.Core
{
    using UnityEngine;
    using ArrowSwarm.Arrow;
    using ArrowSwarm.Grid;
    using ArrowSwarm.Tutorial;
    using ArrowSwarm.Utils;

    /// <summary>Resolves Defense taps, preferring a nearby fireable path only when the original hit is ambiguous.</summary>
    public partial class InputManager
    {
        private void ProcessClick(Vector2 screenPosition)
        {
            if (MainCamera == null) return;
            float camDist = Mathf.Abs(MainCamera.transform.position.z);
            if (camDist < 0.1f) camDist = 10f;
            Vector2 worldPos = MainCamera.ScreenToWorldPoint(new Vector3(screenPosition.x, screenPosition.y, camDist));

            var grid = GridManager.Instance;
            var spawner = ArrowSpawner.Instance;
            if (grid != null && spawner != null)
            {
                if (TryFire(FindTouchTarget(worldPos, grid, spawner))) return;
            }

            // 3. Physics fallback for off-grid colliders.
            RaycastHit2D[] hits = Physics2D.RaycastAll(worldPos, Vector2.zero);
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i].collider != null && TryFire(hits[i].collider.GetComponentInParent<Arrow>())) break;
            }
        }

        private bool TryFire(Arrow arrow)
        {
            if (arrow == null || arrow.IsFired || !IsAllowedInTutorial(arrow)) return false;
            arrow.OnPlayerClick();
            return true;
        }

        private Arrow FindTouchTarget(Vector2 world, GridManager grid, ArrowSpawner spawner)
        {
            float spacing = grid.PointSpacing;
            float worldPerPixel = MainCamera.orthographicSize * 2f / Mathf.Max(1f, Screen.height);
            float finger = TapGesture.ArrowTouchTolerance(worldPerPixel);
            float radius = TapGesture.ArrowTargetRadius(spacing, finger);
            bool tutorial = TutorialManager.Instance != null && TutorialManager.Instance.IsTutorialActive;
            if (!tutorial)
            {
                var painted = FindNearestArrow(world, grid, spawner, float.PositiveInfinity, paintedOnly: true);
                if (painted != null) return painted;
            }

            var point = grid.WorldToPoint(world);
            var owner = point != null ? spawner.GetArrowAt(point.GridPosition) : null;
            if (owner == null || owner.IsFired || !IsAllowedInTutorial(owner))
                owner = FindNearestArrow(world, grid, spawner, radius);
            if (owner == null || owner.IsBlockedAnimating || tutorial ||
                grid.IsPathClear(owner.HeadPoint, owner.HeadDirection)) return owner;

            return FindNearestArrow(world, grid, spawner, spacing, blockedOwner: owner) ?? owner;
        }

        private static Arrow FindNearestArrow(Vector2 world, GridManager grid, ArrowSpawner spawner, float radius,
            bool paintedOnly = false, Arrow blockedOwner = null)
        {
            Vector2 ownerPoint = blockedOwner == null ? default : ClosestOnPath(world, blockedOwner, grid);
            float bestSqr = radius * radius;
            Arrow best = null;
            var arrows = spawner.ActiveArrows;
            for (int i = 0; i < arrows.Count; i++)
            {
                var arrow = arrows[i];
                if (arrow == null || arrow.IsFired || arrow.PathPoints.Count == 0 ||
                    (paintedOnly && (arrow.Visuals == null || !arrow.Visuals.ContainsPaint(world)))) continue;
                Vector2 closest = ClosestOnPath(world, arrow, grid);
                float distance = (world - closest).sqrMagnitude;
                if (distance >= bestSqr || (blockedOwner != null &&
                    (arrow.IsBlockedAnimating || !ArrowTouchGeometry.IsBetweenNeighbors(world, ownerPoint, closest, grid.PointSpacing) ||
                    !grid.IsPathClear(arrow.HeadPoint, arrow.HeadDirection)))) continue;
                bestSqr = distance;
                best = arrow;
            }
            return best;
        }

        private static Vector2 ClosestOnPath(Vector2 world, Arrow arrow, GridManager grid)
        {
            var points = arrow.PathPoints;
            Vector2 previous = points[0].PointToWorld(grid.PointSpacing, grid.Origin);
            Vector2 closest = previous;
            for (int i = 1; i < points.Count; i++)
            {
                Vector2 next = points[i].PointToWorld(grid.PointSpacing, grid.Origin);
                Vector2 candidate = ArrowTouchGeometry.ClosestOnSegment(world, previous, next);
                if ((world - candidate).sqrMagnitude < (world - closest).sqrMagnitude) closest = candidate;
                previous = next;
            }
            return closest;
        }
    }
}
