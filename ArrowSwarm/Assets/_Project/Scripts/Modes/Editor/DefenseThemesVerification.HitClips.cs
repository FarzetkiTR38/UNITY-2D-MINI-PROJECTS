namespace ArrowSwarm.Modes.Editor
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using ArrowSwarm.Arrow;
    using ArrowSwarm.Core;
    using ArrowSwarm.Data;
    using ArrowSwarm.Grid;
    using ArrowSwarm.Mob;
    using ArrowSwarm.Localization;
    using ArrowSwarm.UI;
    using UnityEngine;

    public static partial class DefenseThemesVerification
    {
        /// <summary>Records successful, legal projectile contacts on live boards in a scoped Play Mode session.</summary>
        public static void BeginHitClips(string folder, int first, int last, bool tall)
        {
            Begin(folder, tall ? ThemeMode.Dark : ThemeMode.Light, HitClips(first, last, tall));
        }

        private static IEnumerator HitClips(int first, int last, bool tall)
        {
            LocalizationManager.Instance.SetLanguage(tall ? "en" : "tr", false);
            DataManager.Instance.PlayerData.vfxEnabled = true;
            Time.captureFramerate = 20;
            for (int slot = first; slot <= last; slot++)
            {
                if (slot == 2) continue; // The approved Grove clip already exists.
                int level = slot * LevelsPerTheme + 1;
                Status = "Hit review: level " + level;
                LevelManager.Instance.LoadLevel(level);
                yield return NextFrames(3);
                var hud = CheckBoard(level);
                CheckScreenLayout(hud);
                yield return (Func<bool>)(() => MobSpawner.Instance.ActiveMobs.Count > 0);
                string id = ExpectedIds[slot - 1];
                var result = new ClipResult();
                string folder = System.IO.Path.Combine(_folder, id);
                Directory.CreateDirectory(folder);
                _runner.StartCoroutine(ObserveHits(result, folder, hud, !tall));
                yield return (Func<bool>)(() => result.Done);
                Check(result.Error == null, id + " " + result.Error);
                File.WriteAllText(System.IO.Path.Combine(folder, "result.txt"),
                    $"level={level} id={id} resolution={Screen.width}x{Screen.height} hits={result.Hits} visibleFrames={result.Visible} overlaps={result.Overlaps} frames={result.Frames}");
            }
        }

        private sealed class ClipResult
        {
            internal int Hits, Visible, Overlaps, Frames;
            internal bool Done;
            internal string Error;
        }

        private static IEnumerator ObserveHits(ClipResult result, string folder, GameHUD hud, bool record)
        {
            var wait = new WaitForEndOfFrame();
            var ring = new Queue<byte[]>();
            var corner = new Vector3[4];
            var cam = UnityEngine.Camera.main;
            var canvas = hud.BottomPanelRect.GetComponentInParent<Canvas>().rootCanvas;
            var track = UnityEngine.Object.FindFirstObjectByType<MapContainerVisualizer>().DefenseRoadEdge;
            var host = FindPresentation();
            var sprites = host.GetComponentsInChildren<SpriteRenderer>();
            int firstHit = -1;
            Action hit = () => result.Hits++;
            ArrowCombo.OnProjectileHit += hit;
            var full = record ? RenderTexture.GetTemporary(Screen.width, Screen.height, 0) : null;
            var small = record ? RenderTexture.GetTemporary(540, 960, 0) : null;
            var buffer = record ? new Texture2D(540, 960, TextureFormat.RGB24, false) : null;
            try
            {
                for (int frame = 0; frame < 320; frame++)
                {
                    yield return wait;
                    try
                    {
                        if (frame >= 12 && (frame - 12) % 12 == 0)
                        {
                            var arrow = ArrowSpawner.Instance.ActiveArrows.FirstOrDefault(a => a != null && !a.IsFired &&
                                !a.IsBlockedAnimating && GridManager.Instance.IsPathClear(a.HeadPoint, a.HeadDirection));
                            if (arrow != null) arrow.OnPlayerClick();
                        }
                        if (result.Hits > 0 && firstHit < 0)
                        {
                            firstHit = frame;
                            sprites = host.GetComponentsInChildren<SpriteRenderer>();
                            while (ring.Count > 0) SaveHitFrame(folder, result, ring.Dequeue());
                        }
                        if (result.Hits > 0)
                        {
                            hud.BottomPanelRect.GetWorldCorners(corner);
                            float bottom = RectTransformUtility.WorldToScreenPoint(canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera, corner[1]).y;
                            float top = cam.WorldToScreenPoint(track.bounds.min).y;
                            bool visible = false;
                            foreach (var sprite in sprites)
                            {
                                if (!sprite.enabled || sprite.name != "Defense landscape mote" || sprite.color.a < .08f) continue;
                                visible = true;
                                if (cam.WorldToScreenPoint(sprite.bounds.min).y < bottom - 1 || cam.WorldToScreenPoint(sprite.bounds.max).y > top + 1)
                                    result.Overlaps++;
                            }
                            if (visible) result.Visible++;
                        }
                        if (record)
                        {
                            var previous = RenderTexture.active;
                            try
                            {
                                ScreenCapture.CaptureScreenshotIntoRenderTexture(full);
                                Graphics.Blit(full, small);
                                RenderTexture.active = small;
                                buffer.ReadPixels(new Rect(0, 0, 540, 960), 0, 0);
                                var bytes = buffer.EncodeToJPG(93);
                                if (firstHit >= 0) SaveHitFrame(folder, result, bytes);
                                else { ring.Enqueue(bytes); if (ring.Count > 20) ring.Dequeue(); }
                            }
                            finally { RenderTexture.active = previous; }
                        }
                    }
                    catch (Exception ex) { result.Error = ex.ToString(); break; }
                    if (firstHit >= 0 && frame >= firstHit + (record ? 56 : 22)) break;
                }
                if (result.Error == null && (result.Visible < 3 || result.Overlaps > 0 || result.Hits == 0))
                    result.Error = $"hits={result.Hits} visible={result.Visible} overlaps={result.Overlaps}";
            }
            finally
            {
                ArrowCombo.OnProjectileHit -= hit;
                if (full != null) RenderTexture.ReleaseTemporary(full);
                if (small != null) RenderTexture.ReleaseTemporary(small);
                if (buffer != null) UnityEngine.Object.Destroy(buffer);
                result.Done = true;
            }
        }

        private static void SaveHitFrame(string folder, ClipResult result, byte[] data)
        {
            File.WriteAllBytes(System.IO.Path.Combine(folder, result.Frames.ToString("D3") + ".jpg"), data);
            result.Frames++;
        }
    }
}
