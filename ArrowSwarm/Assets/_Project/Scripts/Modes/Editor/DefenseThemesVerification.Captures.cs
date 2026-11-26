namespace ArrowSwarm.Modes.Editor
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using ArrowSwarm.Core;
    using ArrowSwarm.Grid;
    using ArrowSwarm.Mob;
    using ArrowSwarm.Path;
    using ArrowSwarm.UI;
    using TMPro;
    using UnityEditor;
    using UnityEngine;
    using UnityEngine.UI;

    public static partial class DefenseThemesVerification
    {
        private const string HudShader = "ArrowSwarm/UI/DefenseHudPalette";

        private static IEnumerator CheckMobAndCapture(int level)
        {
            var theme = DefenseThemePresentation.Current;
            string prefix = "Level " + level + " / " + theme.Id + " ";
            CheckThemeRendering(theme, prefix);
            var mob = MobSpawner.Instance.ActiveMobs[0];
            var body = mob.GetComponentsInChildren<SpriteRenderer>().FirstOrDefault(renderer =>
                renderer.enabled && theme.WalkFrames.Contains(renderer.sprite));
            Check(body != null && mob.IsAlive, prefix + "renders the theme's walking art on a real active pooled mob");
            Check(((Vector2)body.bounds.extents).magnitude <= PathManager.Instance.LaneHalfWidth,
                prefix + "keeps the walking silhouette inside the lane through bends");
            var hp = mob.GetComponentInChildren<TextMeshPro>();
            var collider = mob.GetComponent<CircleCollider2D>();
            float radius = collider != null ? collider.radius : 0f;
            var follower = mob.GetComponent<PathFollower>();
            Check(hp != null && hp.text == mob.Health.CurrentHP.ToString() && SameColor(hp.color, theme.HpColor) &&
                hp.GetComponent<MeshRenderer>().sortingOrder > body.sortingOrder && radius > 0f && collider.isTrigger,
                prefix + "shows live HP with the authored color and retains the original trigger collider");

            var portal = FindRenderer(theme.Portal);
            Vector3 portalCenter = portal.transform.position;
            Vector3 portalScale = portal.transform.lossyScale;
            Quaternion portalRotation = portal.transform.rotation;
            float distance = follower.CurrentDistance;
            var observed = new HashSet<Sprite> { body.sprite };
            float until = Time.time + Mathf.Min(1.5f, Mathf.Max(0.35f, theme.WalkPeriod));
            do
            {
                yield return NextFrames(1);
                observed.Add(body.sprite);
            } while (observed.Count < 2 && Time.time < until);

            Check(observed.Count >= 2 && observed.All(theme.WalkFrames.Contains) && !body.flipX &&
                follower.CurrentDistance > distance && Mathf.Approximately(follower.Speed, MobSpawner.Instance.BaseMobSpeed) &&
                Vector2.Distance(mob.transform.position, PathManager.Instance.GetPositionAtProgress(follower.Progress)) < 0.01f &&
                Mathf.Approximately(collider.radius, radius),
                prefix + "cycles native front-facing poses while the original follower moves on the unchanged route");
            Check((portal.transform.position - portalCenter).sqrMagnitude < 0.00001f &&
                (portal.transform.lossyScale - portalScale).sqrMagnitude < 0.00001f &&
                Quaternion.Angle(portal.transform.rotation, portalRotation) < 0.01f &&
                Vector2.Distance(portal.transform.position, PathManager.Instance.SpawnPoint) < 0.002f,
                prefix + "keeps the theme portal stationary and centered on the true spawn");

            string capture = System.IO.Path.Combine(_folder, "level-" + level.ToString("D3") + "-" + theme.Id + ".png");
            if (File.Exists(capture)) throw new InvalidOperationException("Refusing to overwrite " + capture);
            int frame = Time.frameCount;
            ScreenCapture.CaptureScreenshot(capture);
            yield return (Func<bool>)(() => Time.frameCount > frame + 2 && File.Exists(capture) && new FileInfo(capture).Length > 0);
            Check(true, prefix + "captured " + Screen.width + "×" + Screen.height + " in " + ThemeManager.CurrentTheme);
        }

        private static SpriteRenderer FindRenderer(Sprite sprite) =>
            UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).FirstOrDefault(renderer =>
                renderer.enabled && renderer.sprite == sprite);

        private static void CheckThemeRendering(DefenseTheme theme, string prefix)
        {
            var terrain = FindRenderer(theme.Terrain);
            var portal = FindRenderer(theme.Portal);
            var hud = UnityEngine.Object.FindFirstObjectByType<GameHUD>();
            Check(terrain != null && portal != null, prefix + "uses the catalog terrain and portal in live renderers");
            CheckBackdropCoverage(terrain, theme, prefix);
            var grid = GridManager.Instance.GetComponent<MapContainerVisualizer>().transform
                .Find("Layer3_InnerGridCard").GetComponent<SpriteRenderer>().bounds;
            Check(portal.transform.childCount == 0 && !portal.bounds.Intersects(grid),
                prefix + "keeps the empty portal clear of the grid");
            var top = hud.TopPanelRect.Find("Bg")?.GetComponent<Image>();
            var bottom = hud.BottomPanelRect.Find("Bg")?.GetComponent<Image>();
            var state = new SerializedObject(hud);
            var pause = state.FindProperty("_pauseButton").objectReferenceValue as Button;
            var image = pause != null ? pause.targetGraphic as Image : null;
            Check(HasPalette(top, theme, false) && HasPalette(bottom, theme, false) && HasPalette(image, theme, true),
                prefix + "applies the theme rim to the original top, bottom, and pause graphics");
            var level = state.FindProperty("_levelText").objectReferenceValue as TMP_Text;
            var count = state.FindProperty("_arrowCountText").objectReferenceValue as TMP_Text;
            Color expectedInk = theme.Ink;
            Check(level != null && count != null && SameColor(level.color, expectedInk) && SameColor(count.color, expectedInk),
                prefix + "applies the theme ink to both original TMP labels");
        }

        private static bool HasPalette(Image image, DefenseTheme theme, bool pause)
        {
            if (image == null || image.sprite == null || image.material == null || image.material.shader.name != HudShader)
                return false;
            var material = image.material;
            Color.RGBToHSV(theme.Rim, out float hue, out float saturation, out _);
            var palette = material.GetVector("_RimPalette");
            return Mathf.Approximately(material.GetFloat("_DarkFill"), 0f) &&
                Mathf.Approximately(material.GetFloat("_PauseArtwork"), pause ? 1f : 0f) &&
                Mathf.Approximately(palette.x, hue) && Mathf.Approximately(palette.y, saturation);
        }

        private static void CheckBackdropCoverage(SpriteRenderer terrain, DefenseTheme theme, string prefix)
        {
            var camera = UnityEngine.Camera.main;
            float depth = terrain.transform.position.z - camera.transform.position.z;
            Vector3 min = camera.ViewportToWorldPoint(new Vector3(0f, 0f, depth));
            Vector3 max = camera.ViewportToWorldPoint(new Vector3(1f, 1f, depth));
            var bounds = terrain.bounds;
            const float tolerance = 0.01f;
            Check(bounds.min.x <= min.x + tolerance && bounds.min.y <= min.y + tolerance &&
                bounds.max.x >= max.x - tolerance && bounds.max.y >= max.y - tolerance &&
                SameColor(camera.backgroundColor, theme.Ground), prefix + "covers the native camera viewport with themed terrain");
        }

        private static void CheckTrackAndGrid(DefenseTheme theme, string prefix)
        {
            var root = GridManager.Instance.GetComponent<MapContainerVisualizer>().transform;
            var inner = root.Find("Layer3_InnerGridCard")?.GetComponent<SpriteRenderer>();
            var road = root.Find("DefenseTrack/Road")?.GetComponent<LineRenderer>();
            var highlight = root.Find("DefenseTrack/RoadHighlight")?.GetComponent<LineRenderer>();
            var edge = root.Find("DefenseTrack/RoadEdge")?.GetComponent<LineRenderer>();
            var waypoints = PathManager.Instance.Waypoints;
            Check(inner != null && inner.enabled && inner.sprite != null && inner.sprite.texture.name == "Defense Grid " + theme.Id &&
                road != null && road.enabled && road.gameObject.activeInHierarchy && road.loop &&
                road.positionCount == waypoints.Count - 1 && road.startWidth > 0f && SameColor(road.startColor, theme.Road) &&
                highlight != null && SameColor(highlight.startColor, theme.RoadHighlight) &&
                edge != null && SameColor(edge.startColor, theme.RoadEdge),
                prefix + "uses distinct themed road layers and board art over the native layout");
            for (int i = 0; i < road.positionCount; i++)
            {
                if (Vector2.Distance(road.GetPosition(i), waypoints[i]) > 0.0001f)
                    throw new InvalidOperationException(prefix + "road art drifted from waypoint " + i);
            }
        }

        private static void CheckScreenLayout(GameHUD hud)
        {
            Canvas.ForceUpdateCanvases();
            string prefix = Screen.width + "×" + Screen.height + " / ";
            Rect safe = Screen.safeArea;
            safe.xMin -= 2;
            safe.xMax += 2;
            safe.yMin -= 2;
            safe.yMax += 2;
            var serialized = new SerializedObject(hud);
            var buttonFields = new[] { "_pauseButton", "_skill1TipButton", "_skill2FreezeButton" };
            foreach (string field in buttonFields)
            {
                var button = serialized.FindProperty(field).objectReferenceValue as Button;
                Check(button != null && button.gameObject.activeInHierarchy && button.IsInteractable() &&
                    IsContained((RectTransform)button.transform, safe),
                    prefix + field + " fits inside the native safe area and remains interactable");
            }
            var zoom = serialized.FindProperty("_zoomSlider").objectReferenceValue as Slider;
            Check(zoom != null && zoom.gameObject.activeInHierarchy && zoom.IsInteractable() &&
                IsContained((RectTransform)zoom.transform, safe), prefix + "zoom slider fits the native safe area");
            var camera = UnityEngine.Camera.main;
            Check(camera != null && PathManager.Instance.Waypoints.All(point => safe.Contains(camera.WorldToScreenPoint(point))),
                prefix + "production camera fits the full perimeter route");
        }

        private static void CheckPauseControl(GameHUD hud)
        {
            var pause = new SerializedObject(hud).FindProperty("_pauseButton").objectReferenceValue as Button;
            pause.onClick.Invoke();
            Check(GameManager.Instance.CurrentState == GameState.Paused && Time.timeScale == 0f,
                "Original recolored pause button invokes the production pause control");
            GameManager.Instance.ResumeGame();
            Check(GameManager.Instance.CurrentState == GameState.Playing && Time.timeScale == 1f,
                "Original Defense session resumes from the themed HUD");
        }

        private static bool IsContained(RectTransform rect, Rect bounds)
        {
            var canvas = rect.GetComponentInParent<Canvas>();
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            return corners.All(corner => bounds.Contains(RectTransformUtility.WorldToScreenPoint(camera, corner)));
        }

        private static bool SameColor(Color a, Color b) =>
            Mathf.Abs(a.r - b.r) < 0.005f && Mathf.Abs(a.g - b.g) < 0.005f && Mathf.Abs(a.b - b.b) < 0.005f;
    }
}
