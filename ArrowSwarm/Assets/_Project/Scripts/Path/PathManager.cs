namespace ArrowSwarm.Path
{
    using System;
    using System.Collections.Generic;
    using ArrowSwarm.Core;
    using ArrowSwarm.Grid;
    using ArrowSwarm.Utils;
    using UnityEngine;

    /// <summary>
    /// Manages the path waypoints that mobs follow.
    /// Provides waypoint data for both mob movement and arrow path-following.
    /// </summary>
    public class PathManager : Singleton<PathManager>
    {
        private List<Vector2> _waypoints = new List<Vector2>();
        private Vector2 _spawnPoint;
        private Vector2 _finishPoint;
        private float _totalPathLength;

        /// <summary>Ordered path waypoints (spawn → finish).</summary>
        public IReadOnlyList<Vector2> Waypoints => _waypoints;

        /// <summary>Where mobs spawn.</summary>
        public Vector2 SpawnPoint => _spawnPoint;

        /// <summary>Where mobs are trying to reach.</summary>
        public Vector2 FinishPoint => _finishPoint;

        /// <summary>Total length of the path in world units.</summary>
        public float TotalPathLength => _totalPathLength;

        /// <summary>Fired when path is initialized.</summary>
        public static event Action OnPathInitialized;

        [SerializeField] private float _pathOffsetMultiplier = 1.10f;

        /// <summary>Multiplier defining how far the path wraps outside the grid points.</summary>
        public float PathOffsetMultiplier => _pathOffsetMultiplier;

        /// <summary>Distance from the path center to the straight edge of the grid card.</summary>
        public float LaneHalfWidth => (_pathOffsetMultiplier - 0.5f) * GridManager.Instance.PointSpacing;

        /// <summary>World radius of the route centerline at the perimeter bends.</summary>
        public float CornerRadius => LaneHalfWidth * 0.72f;

        /// <summary>
        /// Initializes the perimeter route, rounding the corners between the portal endpoints.
        /// </summary>
        public void InitializePath(MapData mapData)
        {
            _waypoints.Clear();
            float s = GridManager.Instance.PointSpacing;
            Vector2 o = GridManager.Instance.Origin;
            
            float scaleFactor = DifficultyCalculator.GetMapScaleFactor(mapData.GridWidth, mapData.GridHeight);
            _pathOffsetMultiplier = 0.50f + 0.60f * scaleFactor;

            float minX = -_pathOffsetMultiplier * s;
            float maxX = (mapData.GridWidth - 1 + _pathOffsetMultiplier) * s;
            float minY = -_pathOffsetMultiplier * s;
            float maxY = (mapData.GridHeight - 1 + _pathOffsetMultiplier) * s;

            // Rectangle path waypoints wrapping around the grid
            _spawnPoint = new Vector2(minX, maxY) + o; // Top-Left
            Vector2 tr = new Vector2(maxX, maxY) + o;  // Top-Right
            Vector2 br = new Vector2(maxX, minY) + o;  // Bottom-Right
            Vector2 bl = new Vector2(minX, minY) + o;  // Bottom-Left
            
            _finishPoint = _spawnPoint;
            
            _waypoints.Add(_spawnPoint);
            float bend = CornerRadius;
            AddCorner(tr, Vector2.left, Vector2.down, bend);
            AddCorner(br, Vector2.up, Vector2.left, bend);
            AddCorner(bl, Vector2.right, Vector2.up, bend);
            _waypoints.Add(_finishPoint); // Go Up to finish

            CalculateTotalLength();
            OnPathInitialized?.Invoke();

            // Direct call ensures immediate path rendering even if event
            // subscriptions haven't been set up yet (first click scenario)
            PathVisualizer pathVis = GetComponent<PathVisualizer>();
            if (pathVis == null)
            {
                pathVis = FindFirstObjectByType<PathVisualizer>();
            }
            if (pathVis != null)
            {
                pathVis.DrawPath();
            }

            LogDebug($"Path initialized: {_waypoints.Count} waypoints, Length={_totalPathLength:F1}");
        }

        private void AddCorner(Vector2 corner, Vector2 incoming, Vector2 outgoing, float bend)
        {
            Vector2 center = corner + (incoming + outgoing) * bend;
            const int segments = 8;
            for (int i = 0; i <= segments; i++)
            {
                float angle = i * (Mathf.PI * 0.5f / segments);
                _waypoints.Add(center - bend * (Mathf.Sin(angle) * incoming + Mathf.Cos(angle) * outgoing));
            }
        }

        /// <summary>
        /// Clears the path and removes all visual portals and path lines.
        /// </summary>
        public void ClearPath()
        {
            _waypoints.Clear();
            _totalPathLength = 0f;

            PathVisualizer pathVis = GetComponent<PathVisualizer>();
            if (pathVis == null)
            {
                pathVis = FindFirstObjectByType<PathVisualizer>();
            }
            if (pathVis != null)
            {
                pathVis.ClearPath();
            }
        }

        /// <summary>
        /// Gets the waypoints for an arrow to follow on the path
        /// (reversed direction — from entry point toward spawn point).
        /// </summary>
        /// <param name="entryWorldPos">Where the arrow enters the path.</param>
        /// <returns>Ordered waypoints from entry to spawn point.</returns>
        public List<Vector2> GetArrowPathWaypoints(Vector2 entryWorldPos)
        {
            // Find the closest segment on the path
            int closestSegmentIndex = FindClosestSegment(entryWorldPos);

            // Build reverse path: from entry point back toward spawn
            List<Vector2> arrowPath = new List<Vector2>();
            arrowPath.Add(GetClosestPointOnSegment(entryWorldPos, closestSegmentIndex));

            // Add waypoints in reverse from closest segment back to spawn
            for (int i = closestSegmentIndex; i >= 0; i--)
            {
                arrowPath.Add(_waypoints[i]);
            }

            return arrowPath;
        }

        /// <summary>
        /// Gets the position along the path at a given normalized progress (0-1).
        /// </summary>
        public Vector2 GetPositionAtProgress(float progress)
        {
            if (_waypoints.Count < 2) return _spawnPoint;

            progress = Mathf.Clamp01(progress);
            float targetDist = progress * _totalPathLength;
            float accumulated = 0f;

            for (int i = 0; i < _waypoints.Count - 1; i++)
            {
                float segmentLength = Vector2.Distance(_waypoints[i], _waypoints[i + 1]);
                if (accumulated + segmentLength >= targetDist)
                {
                    float t = (targetDist - accumulated) / segmentLength;
                    return Vector2.Lerp(_waypoints[i], _waypoints[i + 1], t);
                }
                accumulated += segmentLength;
            }

            return _finishPoint;
        }

        /// <summary>
        /// Builds the forward route from the entry point to the finish, the same way the mobs walk.
        /// Used by the rainbow twin so the two halves of the loop are cleared at once.
        /// </summary>
        public List<Vector2> GetForwardPathWaypoints(Vector2 entryWorldPos)
        {
            int closestSegmentIndex = FindClosestSegment(entryWorldPos);
            var forwardPath = new List<Vector2> { GetClosestPointOnSegment(entryWorldPos, closestSegmentIndex) };
            for (int i = closestSegmentIndex + 1; i < _waypoints.Count; i++)
            {
                forwardPath.Add(_waypoints[i]);
            }

            return forwardPath;
        }

        private int FindClosestSegment(Vector2 point)
        {
            float minDist = float.MaxValue;
            int closestIndex = 0;

            for (int i = 0; i < _waypoints.Count - 1; i++)
            {
                Vector2 closest = ClosestPointOnLine(_waypoints[i], _waypoints[i + 1], point);
                float dist = Vector2.Distance(point, closest);
                if (dist < minDist)
                {
                    minDist = dist;
                    closestIndex = i;
                }
            }

            return closestIndex;
        }

        private Vector2 GetClosestPointOnSegment(Vector2 point, int segmentIndex)
        {
            if (segmentIndex >= _waypoints.Count - 1) return _waypoints[_waypoints.Count - 1];
            return ClosestPointOnLine(_waypoints[segmentIndex], _waypoints[segmentIndex + 1], point);
        }

        private static Vector2 ClosestPointOnLine(Vector2 a, Vector2 b, Vector2 point)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(point - a, ab) / Vector2.Dot(ab, ab));
            return a + ab * t;
        }

        private void CalculateTotalLength()
        {
            _totalPathLength = 0f;
            for (int i = 0; i < _waypoints.Count - 1; i++)
            {
                _totalPathLength += Vector2.Distance(_waypoints[i], _waypoints[i + 1]);
            }
        }

        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        private void LogDebug(string message)
        {
            Debug.Log($"[ArrowSwarm] PathManager: {message}");
        }
    }
}
