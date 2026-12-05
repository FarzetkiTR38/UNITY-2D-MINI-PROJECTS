namespace ArrowSwarm.Modes.Editor
{
    using System.IO;
    using ArrowSwarm.Data;
    using ArrowSwarm.Puzzle;
    using UnityEditor;
    using UnityEngine;

    public static partial class ColorShiftUnityReview
    {
        private static Texture2D _pixels;
        private static LineRenderer[] _walls;
        private static SpriteRenderer[] _marks;

        private static string ScreenPath(int number, ThemeMode theme) => Folder + "/screens/" +
            number.ToString("D4") + (theme == ThemeMode.Light ? "-light.jpg" : "-dark.jpg");

        private static void VerifyFrame(PuzzleFrame frame, PuzzleSession session)
        {
            if (_walls == null)
            {
                var settings = new SerializedObject(frame);
                var property = settings.FindProperty("_walls");
                _walls = new LineRenderer[property.arraySize];
                for (int i = 0; i < _walls.Length; i++)
                    _walls[i] = (LineRenderer)property.GetArrayElementAtIndex(i).objectReferenceValue;
                _marks = (SpriteRenderer[])typeof(PuzzleFrame).GetField("_wallSymbols",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(frame);
            }
            Check(!frame.IsAnimating && frame.VisualOrientation == session.Orientation, Status + " visual turn differs");
            var view = UnityEngine.Camera.main;
            var area = _walls[0].bounds;
            var theme = ArrowSwarm.Core.ThemeManager.VisualTheme;
            for (int side = 0; side < 4; side++)
            {
                area.Encapsulate(_walls[side].bounds);
                int id = PuzzleRules.WallId(session.Level, side, session.Orientation);
                var expected = session.Config.ThemeColor(session.Level.WallColors[id], theme);
                var visible = _walls[side].colorGradient.Evaluate(.5f);
                Check(Mathf.Abs(visible.r - expected.r) < .02f && Mathf.Abs(visible.g - expected.g) < .02f &&
                    Mathf.Abs(visible.b - expected.b) < .02f, Status + " exit color " + side);
                Check(_marks[side] != null && _marks[side].enabled && _marks[side].sprite != null &&
                    Mathf.RoundToInt(_marks[side].sprite.rect.y / _marks[side].sprite.rect.height) == id, Status + " exit symbol " + side);
            }
            var lower = view.WorldToViewportPoint(area.min);
            var upper = view.WorldToViewportPoint(area.max);
            ArrowSwarm.Camera.CameraController.Instance.GetHudRatios(out float top, out float bottom);
            Check(lower.x > 0 && upper.x < 1 && lower.y > bottom && upper.y < 1 - top, Status + " frame intersects HUD");
        }

        private static void Capture(int number, ThemeMode theme)
        {
            var capture = ScreenCapture.CaptureScreenshotAsTexture();
            Check(capture != null, "Missing native Game View");
            try
            {
                int width = Mathf.Min(540, capture.width);
                int height = Mathf.RoundToInt(width * capture.height / (float)capture.width);
                Check(width >= 360 && height > width, "Use a portrait Game View with at least 360 pixels across");
                if (_pixels == null) _pixels = new Texture2D(width, height, TextureFormat.RGBA32, false);
                var source = capture.GetPixels32();
                var target = _pixels.GetRawTextureData<Color32>();
                for (int y = 0; y < height; y++)
                {
                    int sourceRow = (int)((y + .5f) * capture.height / height) * capture.width;
                    for (int x = 0; x < width; x++)
                        target[y * width + x] = source[sourceRow + (int)((x + .5f) * capture.width / width)];
                }
                var edge = target[height / 2 * width + 2];
                Check(theme == ThemeMode.Light ? edge.r + edge.g + edge.b > 330 : edge.r + edge.g + edge.b < 330,
                    Status + " theme pixels");
                File.WriteAllBytes(ScreenPath(number, theme), _pixels.EncodeToJPG(90));
            }
            finally { UnityEngine.Object.Destroy(capture); }
        }

        private static void ReleaseCapture()
        {
            if (_pixels != null) UnityEngine.Object.Destroy(_pixels);
            _pixels = null; _walls = null; _marks = null;
        }
    }
}
