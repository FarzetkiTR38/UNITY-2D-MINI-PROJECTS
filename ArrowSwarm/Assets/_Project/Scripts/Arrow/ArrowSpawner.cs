namespace ArrowSwarm.Arrow
{
    using System;
    using System.Collections.Generic;
    using ArrowSwarm.Core;
    using ArrowSwarm.Grid;
    using ArrowSwarm.Utils;
    using UnityEngine;

    /// <summary>
    /// Spawns and places multi-point arrows on the grid using object pooling.
    /// Manages rainbow promotion: when only 1 arrow remains, it becomes rainbow.
    /// </summary>
    public class ArrowSpawner : Singleton<ArrowSpawner>
    {
        [SerializeField] private Arrow _arrowPrefab;
        [SerializeField] private Transform _arrowParent;

        private ObjectPool<Arrow> _arrowPool;
        private readonly List<Arrow> _activeArrows = new List<Arrow>();

        /// <summary>List of currently active (placed) arrows.</summary>
        public IReadOnlyList<Arrow> ActiveArrows => _activeArrows;

        private int _movingArrowsCount = 0;

        /// <summary>Number of arrows remaining (not yet fired).</summary>
        public int RemainingArrows
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _activeArrows.Count; i++)
                {
                    if (!_activeArrows[i].IsFired) count++;
                }
                return count;
            }
        }

        /// <summary>Total arrows placed this level.</summary>
        public int TotalArrows => _activeArrows.Count;

        /// <summary>Fired when all arrows have been fired.</summary>
        public static event Action OnAllArrowsFired;

        protected override void OnSingletonAwake()
        {
            if (_arrowParent == null)
            {
                _arrowParent = transform;
            }
        }

        /// <summary>
        /// Initializes the arrow pool with the arrow prefab.
        /// </summary>
        public void InitializePool()
        {
            if (_arrowParent == null)
            {
                _arrowParent = transform;
            }

            if (_arrowPool != null)
            {
                _arrowPool.Clear();
            }

            if (_arrowPrefab == null)
            {
#if UNITY_EDITOR
                _arrowPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<Arrow>("Assets/_Project/Prefabs/Arrow.prefab");
#endif
                if (_arrowPrefab == null)
                {
                    Debug.LogError("[ArrowSwarm] ArrowSpawner: Arrow prefab not assigned!");
                    return;
                }
            }

            _arrowPool = new ObjectPool<Arrow>(
                _arrowPrefab, _arrowParent, 20, 100,
                onGet: a => { if (a != null) a.gameObject.SetActive(true); },
                onRelease: a =>
                {
                    if (a != null)
                    {
                        a.ResetArrow();
                        a.gameObject.SetActive(false);
                    }
                }
            );
        }

        /// <summary>
        /// Spawns arrows on the grid based on pre-generated placements.
        /// Each placement contains a multi-point path and head direction.
        /// </summary>
        public void SpawnArrows(List<SolvabilityChecker.ArrowPlacement> placements, MapData mapData)
        {
            ClearAllArrows();

            GridManager grid = GridManager.Instance;
            float spacing = grid.PointSpacing;
            Vector2 origin = grid.Origin;

            Vector2 gridCenter = origin + new Vector2((grid.Width - 1) * spacing * 0.5f, (grid.Height - 1) * spacing * 0.5f);
            float maxDistFromCenter = Vector2.Distance(gridCenter, origin);

            for (int i = 0; i < placements.Count; i++)
            {
                var placement = placements[i];

                Arrow arrow = _arrowPool.Get();

                // Position at head point
                Vector2 headWorld = placement.PathPoints[0].PointToWorld(spacing, origin);
                arrow.transform.position = new Vector3(headWorld.x, headWorld.y, 0f);

                // Radial wave delay from center outward (smooth 0 to 0.22s ripple)
                float distFromCenter = Vector2.Distance(headWorld, gridCenter);
                float normDist = maxDistFromCenter > 0.001f ? distFromCenter / maxDistFromCenter : 0f;
                float staggerDelay = normDist * 0.22f;

                Color? arrowColor = null;
                GameConfig config = GameManager.Instance?.Config;
                if (config != null && config.ArrowColors != null && config.ArrowColors.Length > 0)
                {
                    if (placement.ColorIndex >= 0 && placement.ColorIndex < config.ArrowColors.Length)
                    {
                        arrowColor = config.ArrowColors[placement.ColorIndex];
                    }
                }

                // Initialize with path data, rainbow = false, trigger birth growth animation, and harmonious color
                arrow.Initialize(placement.PathPoints, placement.HeadDirection, false, staggerDelay, true, arrowColor);

                // Register on grid
                grid.PlaceArrowOnPoints(placement.PathPoints, arrow);
                _activeArrows.Add(arrow);
            }

            // Subscribe to arrow fire events
            Arrow.OnArrowFiredEvent += HandleArrowFired;
            Arrow.OnArrowCompleted += HandleArrowCompleted;

            _movingArrowsCount = 0;
            LogDebug($"Spawned {placements.Count} multi-point arrows.");
        }

        /// <summary>
        /// Clears all active arrows and returns them to pool.
        /// </summary>
        public void ClearAllArrows()
        {
            Arrow.OnArrowFiredEvent -= HandleArrowFired;
            Arrow.OnArrowCompleted -= HandleArrowCompleted;

            for (int i = _activeArrows.Count - 1; i >= 0; i--)
            {
                _arrowPool.Release(_activeArrows[i]);
            }
            _activeArrows.Clear();
            _movingArrowsCount = 0;
        }

        private void HandleArrowFired(Arrow arrow)
        {
            _movingArrowsCount++;
            int remaining = RemainingArrows;

            if (remaining == 1)
            {
                // Promote last remaining arrow to rainbow
                PromoteLastArrowToRainbow();
            }
            
            CheckWinCondition();
        }

        private void HandleArrowCompleted(Arrow arrow)
        {
            _movingArrowsCount--;
            CheckWinCondition();
        }

        private void CheckWinCondition()
        {
            LogDebug($"CheckWinCondition: Remaining={RemainingArrows}, Moving={_movingArrowsCount}");
            if (!GameManager.HasInstance || GameManager.Instance.CurrentState != GameState.Playing) return;
            if (RemainingArrows <= 0 && _movingArrowsCount <= 0)
            {
                // Unsubscribe to avoid multiple triggers
                Arrow.OnArrowCompleted -= HandleArrowCompleted;
                
                OnAllArrowsFired?.Invoke();
                GameManager.Instance.HandleAllArrowsFired();
                LogDebug("All arrows fired AND finished moving!");
            }
        }

        /// <summary>
        /// Finds the active (unfired) arrow that occupies the specified grid coordinate.
        /// </summary>
        public Arrow GetArrowAt(Vector2Int gridPoint)
        {
            for (int i = 0; i < _activeArrows.Count; i++)
            {
                var arrow = _activeArrows[i];
                if (arrow != null && !arrow.IsFired)
                {
                    var points = arrow.PathPoints;
                    for (int j = 0; j < points.Count; j++)
                    {
                        if (points[j] == gridPoint)
                        {
                            return arrow;
                        }
                    }
                }
            }
            return null;
        }

        /// <summary>
        /// Spawns a rainbow copy of <paramref name="source"/> that overlaps it until the path and then
        /// sweeps the other half of the loop. Counted as a moving arrow so the win waits for both.
        /// </summary>
        internal void LaunchRainbowTwin(Arrow source, Vector2 exitPoint)
        {
            if (_arrowPool == null || source == null) return;
            Arrow twin = _arrowPool.Get();
            twin.transform.position = source.transform.position;
            twin.Initialize(new List<Vector2Int>(source.PathPoints), source.HeadDirection, true, 0f, false);
            _activeArrows.Add(twin);
            _movingArrowsCount++;
            twin.LaunchAsRainbowTwin(exitPoint);
            LogDebug($"Rainbow twin launched from {source.HeadPoint}");
        }

        /// <summary>
        /// Finds the last unfired arrow and promotes it to rainbow.
        /// </summary>
        private void PromoteLastArrowToRainbow()
        {
            for (int i = 0; i < _activeArrows.Count; i++)
            {
                if (!_activeArrows[i].IsFired)
                {
                    _activeArrows[i].SetRainbow(true);
                    LogDebug($"Arrow at {_activeArrows[i].HeadPoint} promoted to RAINBOW!");
                    break;
                }
            }
        }

        protected override void OnDestroy()
        {
            ClearAllArrows();
            base.OnDestroy();
        }

        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        private void LogDebug(string message)
        {
            Debug.Log($"[ArrowSwarm] ArrowSpawner: {message}");
        }
    }
}
