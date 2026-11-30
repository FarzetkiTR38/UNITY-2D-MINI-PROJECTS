namespace ArrowSwarm.Modes.Editor
{
    using System;
    using System.Collections;
    using System.IO;
    using System.Security.Cryptography;
    using ArrowSwarm.Core;
    using ArrowSwarm.Data;
    using ArrowSwarm.Puzzle;
    using Newtonsoft.Json;
    using Newtonsoft.Json.Linq;
    using UnityEditor;
    using UnityEngine;

    /// <summary>Captures completed Game View frames including the live HUD, and records resumable proofs.</summary>
    public static partial class ShapesRevision3Verification
    {
        private static Texture2D _reviewPixels;
        private static bool _allowResume;

        private static IEnumerator CaptureBothThemes(PuzzleSession session)
        {
            foreach (ThemeMode theme in new[] { ThemeMode.Light, ThemeMode.Dark })
            {
                try { SetTheme(theme); }
                catch (Exception error) { EndExpansion("FAIL at Shapes " + _level + ": " + error); yield break; }
                // StartCoroutine can be called at any point in the editor update. Give this
                // camera, overlay canvases and card shader a full render after changing theme.
                yield return null;
                yield return Rendered;
                try
                {
                    Require(ThemeManager.VisualTheme == theme && session.Remaining == session.Level.Arrows.Count,
                        "theme or untouched state changed before capture");
                    _metrics.SetDisplay(session);
                    SaveRenderedScreen(theme);
                }
                catch (Exception error) { EndExpansion("FAIL at Shapes " + _level + ": " + error); yield break; }
            }
            _captureJob = null; _stage = 2;
        }

        private static void SaveRenderedScreen(ThemeMode theme)
        {
            var frame = ScreenCapture.CaptureScreenshotAsTexture();
            if (!frame) throw new InvalidOperationException("Game View returned no screenshot.");
            try
            {
                Require(frame.width == Screen.width && frame.height == Screen.height && frame.height > frame.width,
                    "expected a portrait Game View frame at its native resolution");
                int width = Mathf.Min(540, frame.width);
                int height = Mathf.RoundToInt(width * frame.height / (float)frame.width);
                if (_reviewPixels == null || _reviewPixels.width != width || _reviewPixels.height != height)
                {
                    ReleaseScreenBuffers();
                    _reviewPixels = new Texture2D(width, height, TextureFormat.RGBA32, false);
                    _reviewPixels.hideFlags = HideFlags.HideAndDontSave;
                }
                // The screen already contains display-encoded RGB. Sample those bytes directly;
                // an sRGB intermediate would apply a second transfer and lift the dark palette.
                var source = frame.GetPixels32();
                var dest = _reviewPixels.GetRawTextureData<Color32>();
                for (int y = 0; y < height; y++)
                {
                    int top = ((4 * y + 1) * frame.height / (4 * height)) * frame.width;
                    int bottom = ((4 * y + 3) * frame.height / (4 * height)) * frame.width;
                    for (int x = 0; x < width; x++)
                    {
                        int left = (4 * x + 1) * frame.width / (4 * width);
                        int right = (4 * x + 3) * frame.width / (4 * width);
                        var a = source[top + left]; var b = source[top + right];
                        var c = source[bottom + left]; var d = source[bottom + right];
                        dest[y * width + x] = new Color32((byte)((a.r + b.r + c.r + d.r + 2) / 4),
                            (byte)((a.g + b.g + c.g + d.g + 2) / 4), (byte)((a.b + b.b + c.b + d.b + 2) / 4), 255);
                    }
                }
                // The outermost middle column is clear of arrows, popups and the top/bottom HUDs.
                float ground = _reviewPixels.GetPixel(2, height / 2).grayscale;
                Require(theme == ThemeMode.Light ? ground > .48f : ground < .38f,
                    "rendered background does not match " + theme + " (" + ground + ")");
                string path = _expansionEvidence + "/" + ScreenPath(_level, theme == ThemeMode.Light ? "light" : "dark");
                File.WriteAllBytes(path, _reviewPixels.EncodeToJPG(89));
            }
            finally { UnityEngine.Object.DestroyImmediate(frame); }
        }

        private static void ReleaseScreenBuffers()
        {
            if (_reviewPixels != null) UnityEngine.Object.DestroyImmediate(_reviewPixels);
            _reviewPixels = null;
        }

        private static string ScreenPath(int number, string theme) => "screens/" + number.ToString("D4") + "-" + theme + ".jpg";
        private static string RecordPath(int number) => _expansionEvidence + "/records/" + number.ToString("D4") + ".json";
        private static string ExpansionFingerprint() => "unity-review-3/" + AssetDatabase.GetAssetDependencyHash(
            "Assets/_Project/Scenes/ShapesScene.unity") + "/" + Screen.width + "x" + Screen.height + "/" +
            Application.unityVersion + "/" + ExpansionPackageHash() + "/" + (_verifyBothThemes ? "light-dark" : "dark");
        internal static string ExpansionPackageHash()
        {
            using var sha = SHA256.Create();
            using var package = File.OpenRead("Assets/_Project/ScriptableObjects/Puzzles/ShapesExpansion.bytes");
            return BitConverter.ToString(sha.ComputeHash(package)).Replace("-", "").ToLowerInvariant();
        }
        private static void SaveRecord(int number, JObject row)
        {
            string path = RecordPath(number);
            File.WriteAllText(path + ".tmp", row.ToString(Formatting.None));
            if (File.Exists(path)) File.Replace(path + ".tmp", path, null);
            else File.Move(path + ".tmp", path);
        }

        private static void SkipVerified()
        {
            if (!_allowResume) return;
            while (_level <= _lastNumber && File.Exists(RecordPath(_level)))
            {
                JObject record;
                try { record = JObject.Parse(File.ReadAllText(RecordPath(_level))); }
                catch (JsonReaderException) { break; }
                if ((string)record["proof"] != _proofKey || (int?)record["level"] != _level ||
                    (string)record["result"] != "PASS" || !ExistsScreen(_level, "light") || !ExistsScreen(_level, "dark")) break;
                _level++;
            }
        }

        private static bool ExistsScreen(int number, string theme)
        {
            var file = new FileInfo(_expansionEvidence + "/" + ScreenPath(number, theme));
            return file.Exists && file.Length > 1024;
        }
    }
}
