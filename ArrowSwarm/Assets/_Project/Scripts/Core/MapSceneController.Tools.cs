namespace ArrowSwarm.Core
{
    using ArrowSwarm.Grid;
    using ArrowSwarm.Tutorial;
    using UnityEngine;

    /// <summary>Camera and gameplay shortcuts used by the Map Test inspector.</summary>
    public partial class MapSceneController
    {
        /// <summary>Enables the real Defense tutorial and starts it if a board is already playing.</summary>
        [ContextMenu("Start Interactive Tutorial")]
        public void StartTutorialTest()
        {
            EnableTutorialTest = true;
            if (ActiveTest != this || !IsDefensePreview) return;
            RestartCurrentLevel();
        }

        /// <summary>Disables Defense tutorial guidance without completing it.</summary>
        [ContextMenu("Stop Interactive Tutorial")]
        public void StopTutorialTest()
        {
            EnableTutorialTest = false;
            if (ActiveTest != this || !IsDefensePreview) return;
            FindFirstObjectByType<TutorialManager>()?.EndTutorialSilently();
        }

        /// <summary>Refits the active gameplay camera to its current board.</summary>
        public void FitCameraToPreview()
        {
            if (Application.isPlaying)
            {
                ArrowSwarm.Camera.CameraController.Instance?.ResetCamera();
                return;
            }
#if UNITY_EDITOR
            if (IsDefensePreview && GetActiveMap() is MapData map)
            {
                var dimensions = new Vector3(map.GridWidth + 2, map.GridHeight + 2, 0);
                UnityEditor.SceneView.lastActiveSceneView?.Frame(new Bounds(Vector3.zero, dimensions), false);
            }
#endif
        }

        /// <summary>Publishes the normal Defense victory event for outcome testing.</summary>
        public void TestDefenseWin()
        {
            if (ActiveTest == this && IsDefensePreview) GameManager.Instance.HandleAllArrowsFired();
        }

        /// <summary>Consumes the remaining Defense lives through the normal leak event.</summary>
        public void TestDefenseLoss()
        {
            if (ActiveTest != this || !IsDefensePreview) return;
            var game = GameManager.Instance;
            while (game.CurrentState == GameState.Playing && game.CurrentLives > 0)
                game.HandleMobReachedFinish();
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            if (!IsDefensePreview) return;
            MapData map = GetActiveMap();
            if (map == null) return;

            float s = (Application.isPlaying && GridManager.HasInstance)
                ? GridManager.Instance.PointSpacing
                : 1.0f;

            int w = map.GridWidth;
            int h = map.GridHeight;
            float totalW = (w - 1) * s;
            float totalH = (h - 1) * s;
            Vector2 origin = new Vector2(-totalW / 2f, -totalH / 2f);
            Vector2 center = origin + new Vector2(totalW * 0.5f, totalH * 0.5f);
            float pathOffset = 1.10f;

            // Outer Card (Layer 2)
            Gizmos.color = new Color(0.92f, 0.89f, 0.85f, 0.5f);
            Gizmos.DrawWireCube(center, new Vector3(totalW + 2f * (pathOffset + 0.60f) * s, totalH + 2f * (pathOffset + 0.60f) * s, 0f));

            // Inner Card (Layer 3)
            Gizmos.color = new Color(0.99f, 0.98f, 0.97f, 0.7f);
            Gizmos.DrawWireCube(center, new Vector3(totalW + 2f * (pathOffset - 0.60f) * s, totalH + 2f * (pathOffset - 0.60f) * s, 0f));

            // Path Rectangle
            Gizmos.color = new Color(0.55f, 0.48f, 0.41f, 0.8f);
            Vector3 tl = new Vector3(origin.x - pathOffset * s, origin.y + totalH + pathOffset * s, 0f);
            Vector3 tr = new Vector3(origin.x + totalW + pathOffset * s, origin.y + totalH + pathOffset * s, 0f);
            Vector3 br = new Vector3(origin.x + totalW + pathOffset * s, origin.y - pathOffset * s, 0f);
            Vector3 bl = new Vector3(origin.x - pathOffset * s, origin.y - pathOffset * s, 0f);
            Gizmos.DrawLine(tl, tr); Gizmos.DrawLine(tr, br); Gizmos.DrawLine(br, bl); Gizmos.DrawLine(bl, tl);

            // Grid Dots
            for (int x = 0; x < w; x++)
            {
                for (int y = 0; y < h; y++)
                {
                    Vector3 pos = new Vector3(origin.x + x * s, origin.y + y * s, 0f);
                    bool isEdge = (x == 0 || x == w - 1 || y == 0 || y == h - 1);
                    Gizmos.color = isEdge ? new Color(0.4f, 0.4f, 0.6f, 0.7f) : new Color(0.3f, 0.3f, 0.5f, 0.5f);
                    Gizmos.DrawSphere(pos, s * 0.05f);
                }
            }

            UnityEditor.Handles.color = Color.white;
            UnityEditor.Handles.Label(new Vector3(center.x, center.y + totalH * 0.5f + 1.2f, 0f), $"{map.MapName} ({w}×{h}) - Level {_defaultLevel}");
        }
#endif
    }
}
