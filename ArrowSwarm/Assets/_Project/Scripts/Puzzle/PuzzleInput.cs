namespace ArrowSwarm.Puzzle
{
    using System.Collections.Generic;
    using UnityEngine;
    using UnityEngine.EventSystems;
    using UnityEngine.InputSystem;
    using ArrowSwarm.Core;

    /// <summary>Tap/flick input shares the camera's pan rules and respects UI, pinch gestures and puzzle locks.</summary>
    public sealed class PuzzleInput : MonoBehaviour
    {
        [SerializeField] private PuzzleSession _session;
        [SerializeField] private UnityEngine.Camera _camera;
        private readonly List<RaycastResult> _hits = new List<RaycastResult>();
        private PointerEventData _pointer;
        private Vector2 _down;
        private float _downTime;
        private bool _valid;
        private bool _blockedTouch;
        private double _scanFloor, _lastScan, _handledStart = -1;
        private void Update()
        {
            _scanFloor = _lastScan; _lastScan = UnityEngine.InputSystem.LowLevel.InputState.currentTime;
            if (!_session.Ready)
            {
                _valid = false;
                if (Touchscreen.current != null) _handledStart = Touchscreen.current.primaryTouch.startTime.ReadValue();
                return;
            }
            var touch = Touchscreen.current;
            if (touch != null)
            {
                int count = 0;
                foreach (var item in touch.touches) if (item.press.isPressed) count++;
                if (count > 1) _blockedTouch = true;
                var primary = touch.primaryTouch;
                var phase = primary.phase.ReadValue();
                double start = primary.startTime.ReadValue();
                if (_blockedTouch || phase == UnityEngine.InputSystem.TouchPhase.Canceled)
                {
                    _valid = false;
                    _handledStart = start;
                    if (count == 0) _blockedTouch = false;
                    if (count > 0 || primary.press.wasReleasedThisFrame) return;
                }
                else
                {
                    bool ended = phase == UnityEngine.InputSystem.TouchPhase.Ended;
                    bool unseenTap = ended && start > _scanFloor && start != _handledStart;
                    if (start != _handledStart && (primary.press.isPressed || unseenTap))
                    {
                        Down(primary.startPosition.ReadValue(), (float)System.Math.Max(0.0, _lastScan - start));
                        _handledStart = start;
                    }
                    if (primary.press.isPressed) Move(primary.position.ReadValue());
                    if (primary.press.wasReleasedThisFrame || unseenTap) Up(primary.position.ReadValue());
                    if (count > 0 || primary.press.wasReleasedThisFrame || unseenTap) return;
                }
            }
            var mouse = Mouse.current;
            if (mouse == null) return;
            if (mouse.leftButton.wasPressedThisFrame) Down(mouse.position.ReadValue());
            else if (mouse.leftButton.isPressed) Move(mouse.position.ReadValue());
            if (mouse.leftButton.wasReleasedThisFrame) Up(mouse.position.ReadValue());
        }
        private void Down(Vector2 p, float heldSeconds = 0f)
        {
            _down = p;
            _downTime = Time.unscaledTime - heldSeconds;
            _valid = !OverUI(p);
        }
        private void Move(Vector2 p) { if (_valid && IsPan(p)) _valid = false; }
        private bool IsPan(Vector2 p) => TapGesture.IsPanIntent(Vector2.Distance(_down, p), Time.unscaledTime - _downTime);
        private void Up(Vector2 p)
        {
            // Short holds and small pulls fire the arrow under the original press.
            bool valid = _valid && !IsPan(p); _valid = false;
            if (!valid || OverUI(_down)) return;
            if (ArrowSwarm.Camera.CameraController.Instance.IsDragging) return;
            float worldPerPixel = _camera.orthographicSize * 2f / Mathf.Max(1f, Screen.height);
            float finger = TapGesture.ArrowTouchTolerance(worldPerPixel);
            _session.Tap(_camera.ScreenToWorldPoint(new Vector3(_down.x, _down.y, -_camera.transform.position.z)), finger);
        }
        private bool OverUI(Vector2 p)
        {
            var system = EventSystem.current;
            if (system == null) return false;
            if (_pointer == null) _pointer = new PointerEventData(system);
            _pointer.position = p; _hits.Clear(); system.RaycastAll(_pointer,_hits);
            return _hits.Count > 0;
        }
    }
}
