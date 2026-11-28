namespace ArrowSwarm.Arrow
{
    using System;
    using System.Collections.Generic;
    using ArrowSwarm.Audio;
    using ArrowSwarm.Core;
    using ArrowSwarm.Grid;
    using ArrowSwarm.Utils;
    using UnityEngine;

    /// <summary>
    /// Handles continuous snake-like arrow movement after firing, including:
    /// 1. Normal slither flight along grid exit and reverse enemy path.
    /// 2. Blocked bounce slither: advances forward, impacts obstacle arrow, shakes/flashes red,
    ///    and slithers back in reverse to its resting position.
    /// </summary>
    [RequireComponent(typeof(Arrow))]
    public partial class ArrowMovement : MonoBehaviour
    {
        private enum MovementMode
        {
            None,
            NormalFlight,
            BlockedBounce
        }

        private enum BlockedState
        {
            MovingForward,
            ImpactShake,
            ReturningReverse
        }

        private Arrow _arrow;
        private BoxCollider2D _boxCollider;
        private float _speed;
        private bool _isMoving;

        private MovementMode _mode = MovementMode.None;
        private BlockedState _blockedState = BlockedState.MovingForward;
        private float _shakeTimer;
        private float _maxForwardDistance;
        private Arrow _obstacleArrow;
        private Action _onBounceComplete;

        private readonly List<Vector2> _trajectory = new List<Vector2>();
        private readonly List<float> _trajectoryDistances = new List<float>();
        private readonly List<Vector3> _bodyPointsBuffer = new List<Vector3>();

        private float _bodyLength;
        private float _totalTrajectoryLength;
        private float _currentHeadDistance;

        /// <summary>Whether the arrow is currently in motion.</summary>
        public bool IsMoving => _isMoving;

        private void Awake()
        {
            _arrow = GetComponent<Arrow>();
            _boxCollider = GetComponent<BoxCollider2D>();
            if (_boxCollider == null)
            {
                _boxCollider = gameObject.AddComponent<BoxCollider2D>();
            }

            var rb = GetComponent<Rigidbody2D>();
            if (rb == null)
            {
                rb = gameObject.AddComponent<Rigidbody2D>();
            }
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.simulated = true;
        }

        /// <summary>
        /// Starts the slithering arrow movement along its unified trajectory:
        /// Tail -> Head -> Grid Exit -> Reverse Enemy Path.
        /// </summary>
        /// <param name="followMobDirection">When true the arrow turns the other way on the path and runs to the finish
        /// with the mobs (the rainbow twin), instead of back toward the spawn portal.</param>
        public void StartMovement(Arrow arrow, Vector2 gridExitPoint, bool followMobDirection = false)
        {
            _arrow = arrow;
            arrow.Visuals?.StopFeedback();
            _mode = MovementMode.NormalFlight;
            _speed = GameManager.Instance?.Config?.ArrowMoveSpeed ?? 15f;

            GridManager grid = GridManager.Instance;
            float spacing = grid.PointSpacing;
            Vector2 origin = grid.Origin;

            if (_boxCollider != null)
            {
                _boxCollider.size = Vector2.one * (spacing * 0.9f);
                _boxCollider.offset = Vector2.zero;
            }

            // 1. Build unified continuous trajectory
            _trajectory.Clear();
            var pathPoints = arrow.PathPoints;
            int n = pathPoints.Count;

            // Step A: Add resting arrow points from Tail (index n-1) to Head (index 0)
            for (int i = n - 1; i >= 0; i--)
            {
                _trajectory.Add(pathPoints[i].PointToWorld(spacing, origin));
            }

            // Step B: Add grid exit point
            Vector2 headWorld = pathPoints[0].PointToWorld(spacing, origin);
            if (Vector2.Distance(gridExitPoint, headWorld) > 0.02f)
            {
                _trajectory.Add(gridExitPoint);
            }

            // Step C: Add enemy path waypoints (reverse toward the portal, or forward for the rainbow twin)
            var pathManager = ArrowSwarm.Path.PathManager.Instance;
            var reversePath = pathManager == null ? null : followMobDirection
                ? pathManager.GetForwardPathWaypoints(gridExitPoint)
                : pathManager.GetArrowPathWaypoints(gridExitPoint);
            if (reversePath != null)
            {
                for (int i = 0; i < reversePath.Count; i++)
                {
                    if (_trajectory.Count == 0 || Vector2.Distance(_trajectory[_trajectory.Count - 1], reversePath[i]) > 0.02f)
                    {
                        _trajectory.Add(reversePath[i]);
                    }
                }
            }

            if (_trajectory.Count < 2)
            {
                CompleteMovement();
                return;
            }

            PrepareTrajectory(n);
            _isMoving = true;

            // Set initial position and rotation
            Vector2 initialHead = _trajectory[n - 1];
            transform.position = new Vector3(initialHead.x, initialHead.y, 0f);

            Vector2 initialDir = arrow.HeadDirection switch
            {
                ArrowDirection.Up => Vector2.up,
                ArrowDirection.Right => Vector2.right,
                ArrowDirection.Down => Vector2.down,
                ArrowDirection.Left => Vector2.left,
                _ => Vector2.up
            };
            RotateArrow(initialDir);
        }

        /// <summary>
        /// Starts the blocked bounce animation:
        /// Slithers forward to the obstacle collision point, impacts with red flash & shake,
        /// and slithers back in reverse to its resting position.
        /// </summary>
        public void StartBlockedBounce(Arrow arrow, Vector2 collisionPoint, Arrow obstacleArrow, Action onComplete)
        {
            _arrow = arrow;
            arrow.Visuals?.StopFeedback();
            _obstacleArrow = obstacleArrow;
            _onBounceComplete = onComplete;
            _mode = MovementMode.BlockedBounce;
            _blockedState = BlockedState.MovingForward;
            _speed = GameManager.Instance?.Config?.ArrowMoveSpeed ?? 15f;

            GridManager grid = GridManager.Instance;
            float spacing = grid.PointSpacing;
            Vector2 origin = grid.Origin;

            // Build bounce trajectory: Tail -> Head -> CollisionPoint
            _trajectory.Clear();
            var pathPoints = arrow.PathPoints;
            int n = pathPoints.Count;

            for (int i = n - 1; i >= 0; i--)
            {
                _trajectory.Add(pathPoints[i].PointToWorld(spacing, origin));
            }

            Vector2 headWorld = pathPoints[0].PointToWorld(spacing, origin);
            if (Vector2.Distance(collisionPoint, headWorld) > 0.02f)
            {
                _trajectory.Add(collisionPoint);
            }

            if (_trajectory.Count < 2)
            {
                CompleteBlockedBounce();
                return;
            }

            PrepareTrajectory(n);
            _maxForwardDistance = _totalTrajectoryLength;
            _isMoving = true;
        }

        private void Update()
        {
            if (!_isMoving || _trajectory.Count < 2) return;

            if (_mode == MovementMode.NormalFlight)
            {
                UpdateNormalFlight();
            }
            else if (_mode == MovementMode.BlockedBounce)
            {
                UpdateBlockedBounce();
            }
        }

        private void UpdateNormalFlight()
        {
            _currentHeadDistance += _speed * Time.deltaTime;
            float tailDistance = Mathf.Max(0f, _currentHeadDistance - _bodyLength);

            // Complete movement once the tail has fully passed through the entire path
            if (tailDistance >= _totalTrajectoryLength)
            {
                _isMoving = false;
                _mode = MovementMode.None;
                // A long frame can jump past the end without a final draw; never leave the last body on the path.
                _arrow?.Visuals?.UpdateSlitheringBody(null, transform.position, transform.rotation, false);
                CompleteMovement();
                return;
            }

            bool isHeadActive = _currentHeadDistance <= _totalTrajectoryLength;
            float clampedHeadDist = Mathf.Min(_currentHeadDistance, _totalTrajectoryLength);

            RenderSlither(tailDistance, clampedHeadDist, isHeadActive);
        }

        private void UpdateBlockedBounce()
        {
            if (_blockedState == BlockedState.MovingForward)
            {
                float forwardSpeed = _speed * 1.3f;
                _currentHeadDistance += forwardSpeed * Time.deltaTime;

                if (_currentHeadDistance >= _maxForwardDistance)
                {
                    _currentHeadDistance = _maxForwardDistance;
                    _blockedState = BlockedState.ImpactShake;
                    _shakeTimer = 0.08f;

                    // Trigger impact effects
                    _arrow.Visuals?.PlayBlockedEffect();

                    if (_trajectory.Count > 0 && ArrowSwarm.Effects.ArrowEffects.HasInstance)
                    {
                        ArrowSwarm.Effects.ArrowEffects.Instance.PlayClashSparks(_trajectory[_trajectory.Count - 1]);
                    }

                    if (_obstacleArrow != null && _obstacleArrow.Visuals != null)
                    {
                        Vector2 impactDir = (_trajectory[_trajectory.Count - 1] - _trajectory[_trajectory.Count - 2]).normalized;
                        _obstacleArrow.Visuals.PlayBumpedReactionEffect(impactDir);
                    }
                }
            }
            else if (_blockedState == BlockedState.ImpactShake)
            {
                _shakeTimer -= Time.deltaTime;
                if (_shakeTimer <= 0f)
                {
                    _blockedState = BlockedState.ReturningReverse;
                }
            }
            else if (_blockedState == BlockedState.ReturningReverse)
            {
                float returnSpeed = _speed * 1.5f;
                _currentHeadDistance -= returnSpeed * Time.deltaTime;

                if (_currentHeadDistance <= _bodyLength)
                {
                    _currentHeadDistance = _bodyLength;
                    CompleteBlockedBounce();
                    return;
                }
            }

            float tailDistance = Mathf.Max(0f, _currentHeadDistance - _bodyLength);
            RenderSlither(tailDistance, _currentHeadDistance, true);
        }

        private void CompleteBlockedBounce()
        {
            _isMoving = false;
            _mode = MovementMode.None;
            _obstacleArrow = null;
            var complete = _onBounceComplete;
            _onBounceComplete = null;
            _arrow.Visuals?.RestoreRestingVisuals();
            complete?.Invoke();
        }

        private void RotateArrow(Vector2 dir)
        {
            if (dir == Vector2.zero) return;
            Quaternion targetRot = SnapHeadRotation(dir);
            transform.rotation = targetRot;

            if (_arrow != null && _arrow.Visuals != null && _arrow.Visuals.HeadTransform != null)
            {
                _arrow.Visuals.HeadTransform.rotation = targetRot;
            }
        }

        private void CompleteMovement()
        {
            _arrow.OnPathComplete();
        }

        /// <summary>
        /// Handles collision with mobs while arrow is moving in normal flight mode.
        /// </summary>
        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!IsMoving || _mode != MovementMode.NormalFlight) return;

            // Most trigger contacts are not mobs; TryGetComponent avoids the null-result overhead.
            if (other.TryGetComponent(out ArrowSwarm.Mob.Mob mob))
            {
                ArrowCombo.Hit(_arrow, mob);
            }
        }

        /// <summary>
        /// Resets movement state for pool reuse.
        /// </summary>
        public void ResetMovement()
        {
            _isMoving = false;
            _mode = MovementMode.None;
            _obstacleArrow = null;
            _onBounceComplete = null;
            _trajectory.Clear();
            _trajectoryDistances.Clear();
            _bodyPointsBuffer.Clear();
            transform.rotation = Quaternion.identity;
        }

        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        private void LogDebug(string message)
        {
            Debug.Log($"[ArrowSwarm] ArrowMovement: {message}");
        }
    }
}
