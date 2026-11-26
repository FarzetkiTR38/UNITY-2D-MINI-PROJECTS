namespace ArrowSwarm.Grid
{
    using ArrowSwarm.Core;
    using ArrowSwarm.Path;
    using UnityEngine;

    /// <summary>Renders the catalog track and grid over the existing map coordinates.</summary>
    public partial class MapContainerVisualizer
    {
        private DefenseTheme _defenseTheme;
        private Sprite _defenseGridSprite;
        private Transform _defenseTrack;
        private Material _roadMaterial;
        private LineRenderer _roadEdge;
        private LineRenderer _roadHighlight;
        private LineRenderer _road;

        private void BuildDefenseLayers(DefenseTheme theme, Vector2 center, Vector2 innerSize, float trackWidth)
        {
            if (_defenseTheme != theme)
            {
                ReleaseDefenseGridSprite();
                _defenseTheme = theme;
                _defenseGridSprite = CreateDefenseGridSprite(theme);
            }

            if (_outerContainerRenderer != null) _outerContainerRenderer.enabled = false;
            if (_rimRenderer != null) _rimRenderer.enabled = false;
            if (_shadowRenderer != null) _shadowRenderer.enabled = false;
            if (_trailRoot != null) _trailRoot.gameObject.SetActive(false);

            EnsureCardLayer(ref _innerGridRenderer, "Layer3_InnerGridCard", center,
                innerSize, Color.white, _layer3SortingOrder, 28f);
            _innerGridRenderer.sprite = _defenseGridSprite;
            DrawDefenseTrack(trackWidth, theme);
        }

        private void DrawDefenseTrack(float width, DefenseTheme theme)
        {
            var waypoints = PathManager.HasInstance ? PathManager.Instance.Waypoints : null;
            if (waypoints == null || waypoints.Count < 2)
            {
                if (_defenseTrack != null) _defenseTrack.gameObject.SetActive(false);
                return;
            }

            if (_defenseTrack == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") ?? Shader.Find("Sprites/Default");
                if (shader == null) return;
                _roadMaterial = new Material(shader) { name = "Defense Track Material" };
                _defenseTrack = new GameObject("DefenseTrack").transform;
                _defenseTrack.SetParent(transform, false);
                _roadEdge = CreateRoadLine("RoadEdge", _layer2SortingOrder - 2);
                _roadHighlight = CreateRoadLine("RoadHighlight", _layer2SortingOrder - 1);
                _road = CreateRoadLine("Road", _layer2SortingOrder);
            }

            _defenseTrack.gameObject.SetActive(true);
            bool loop = waypoints[0] == waypoints[waypoints.Count - 1];
            int points = loop ? waypoints.Count - 1 : waypoints.Count;
            ConfigureRoadLine(_roadEdge, width, theme.RoadEdge, loop, points);
            ConfigureRoadLine(_roadHighlight, width * 0.93f, theme.RoadHighlight, loop, points);
            ConfigureRoadLine(_road, width * 0.88f, theme.Road, loop, points);
            for (int i = 0; i < points; i++)
            {
                Vector2 waypoint = waypoints[i];
                Vector3 p = new Vector3(waypoint.x, waypoint.y);
                _roadEdge.SetPosition(i, p);
                _roadHighlight.SetPosition(i, p);
                _road.SetPosition(i, p);
            }
        }

        private LineRenderer CreateRoadLine(string name, int sortingOrder)
        {
            var layer = new GameObject(name);
            layer.transform.SetParent(_defenseTrack, false);
            var line = layer.AddComponent<LineRenderer>();
            line.sharedMaterial = _roadMaterial;
            line.sortingOrder = sortingOrder;
            line.numCornerVertices = 8;
            line.numCapVertices = 8;
            line.useWorldSpace = true;
            line.alignment = LineAlignment.View;
            return line;
        }

        private static void ConfigureRoadLine(LineRenderer line, float width, Color color, bool loop, int points)
        {
            line.loop = loop;
            line.positionCount = points;
            line.startWidth = line.endWidth = width;
            line.startColor = line.endColor = color;
        }

        private void ClearDefenseLayers()
        {
            if (_defenseTheme == null) return;
            if (_innerGridRenderer != null)
            {
                _innerGridRenderer.enabled = false;
                _innerGridRenderer.sprite = null;
            }
            if (_defenseTrack != null) _defenseTrack.gameObject.SetActive(false);
            ReleaseDefenseGridSprite();
        }

        private void ReleaseDefenseGridSprite()
        {
            _defenseTheme = null;
            if (_defenseGridSprite == null) return;
            Destroy(_defenseGridSprite.texture);
            Destroy(_defenseGridSprite);
            _defenseGridSprite = null;
        }

        private static Sprite CreateDefenseGridSprite(DefenseTheme theme)
        {
            const int size = 128;
            const float radius = 18f;
            const float half = size * 0.5f;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Defense Grid " + theme.Id,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                Color32 color = Color.Lerp(theme.GridBottom, theme.GridTop, y / (size - 1f));
                float dy = Mathf.Abs(y + 0.5f - half) - (half - radius);
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs(x + 0.5f - half) - (half - radius);
                    float distance = new Vector2(Mathf.Max(dx, 0f), Mathf.Max(dy, 0f)).magnitude - radius;
                    color.a = (byte)(255f * Mathf.Clamp01(0.5f - distance));
                    pixels[y * size + x] = color;
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f),
                100f, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        }
    }
}
