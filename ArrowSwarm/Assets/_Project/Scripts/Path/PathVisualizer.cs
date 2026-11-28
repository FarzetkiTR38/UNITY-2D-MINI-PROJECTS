namespace ArrowSwarm.Path
{
    using ArrowSwarm.Core;
    using ArrowSwarm.Effects;
    using ArrowSwarm.Grid;
    using ArrowSwarm.Utils;
    using UnityEngine;

    /// <summary>Renders portals at the path's spawn and finish points.</summary>
    public class PathVisualizer : MonoBehaviour
    {
        [Header("Portal Sprites")]
        [Tooltip("Sprite for the spawn portal (where mobs appear).")]
        [SerializeField] private Sprite _spawnPortalSprite;
        [Tooltip("Sprite for the finish portal (where mobs try to reach).")]
        [SerializeField] private Sprite _finishPortalSprite;
        [SerializeField] private float _portalScale = 1.5f;
        [SerializeField, Min(0.01f)] private float _themedPortalScaleMultiplier = 1.2f;
        [SerializeField] private int _portalSortingOrder = 15;

        private Transform _portalsContainer;
        private static Sprite _cachedCircleSprite;
        private static float PortalGridClearance => PathManager.Instance.LaneHalfWidth * 0.999f;

        private void OnEnable()
        {
            PathManager.OnPathInitialized += DrawPath;
            DefenseThemePresentation.OnThemeCleared += ClearPortals;
        }

        private void OnDisable()
        {
            PathManager.OnPathInitialized -= DrawPath;
            DefenseThemePresentation.OnThemeCleared -= ClearPortals;
            ClearPath();
        }

        /// <summary>
        /// Instantiates portal sprites at the spawn and finish positions.
        /// </summary>
        public void DrawPath()
        {
            PathManager pm = PathManager.Instance;
            if (pm == null || pm.Waypoints == null || pm.Waypoints.Count < 2) return;

            ClearPortals();

            bool isLoop = Vector2.Distance(pm.SpawnPoint, pm.FinishPoint) <= 0.1f;

            if (isLoop)
            {
                // Unified portal serving as both spawn and finish in loop tracks
                CreatePortal(pm.SpawnPoint, _spawnPortalSprite, "Portal",
                    new Color(0.30f, 0.69f, 0.31f, 1f), isSpawn: true, isFinish: true);
            }
            else
            {
                CreatePortal(pm.SpawnPoint, _spawnPortalSprite, "SpawnPortal",
                    new Color(0.30f, 0.69f, 0.31f, 1f), isSpawn: true, isFinish: false);
                CreatePortal(pm.FinishPoint, _finishPortalSprite, "FinishPortal",
                    new Color(0.96f, 0.26f, 0.21f, 1f), isSpawn: false, isFinish: true);
            }
        }

        /// <summary>
        /// Clears all visual path elements and portals.
        /// </summary>
        public void ClearPath()
        {
            ClearPortals();
        }

        /// <summary>
        /// Removes all portal GameObjects cleanly.
        /// </summary>
        public void ClearPortals()
        {
            EnsurePortalsContainer();

            if (_portalsContainer != null)
            {
                for (int i = _portalsContainer.childCount - 1; i >= 0; i--)
                {
                    Transform child = _portalsContainer.GetChild(i);
                    child.SetParent(null);
                    if (Application.isPlaying) Destroy(child.gameObject);
                    else DestroyImmediate(child.gameObject);
                }
            }
        }

        private void EnsurePortalsContainer()
        {
            if (_portalsContainer != null) return;
            Transform existing = transform.Find("PathPortalsContainer");
            if (existing != null)
            {
                _portalsContainer = existing;
            }
            else if (gameObject.activeInHierarchy)
            {
                var obj = new GameObject("PathPortalsContainer");
                obj.transform.SetParent(transform, false);
                _portalsContainer = obj.transform;
            }
        }

        private void CreatePortal(Vector2 position, Sprite portalSprite, string name, Color fallbackColor, bool isSpawn, bool isFinish)
        {
            EnsurePortalsContainer();

            var portal = new GameObject(name);
            portal.transform.SetParent(_portalsContainer, false);
            portal.transform.position = new Vector3(position.x, position.y, 0f);

            var sr = portal.AddComponent<SpriteRenderer>();
            sr.sortingOrder = _portalSortingOrder;
            var theme = DefenseThemePresentation.Current;
            if (theme != null && theme.Portal != null)
            {
                sr.sprite = theme.Portal;
                Bounds artwork = theme.Portal.bounds;
                float inwardReach = Mathf.Max(artwork.max.x, -artwork.min.y);
                float gridFitScale = PortalGridClearance / inwardReach;
                FitPortalAtScale(sr, gridFitScale * _themedPortalScaleMultiplier);
                AddPortalInterior(sr, theme);
                return;
            }

            var grid = GridManager.HasInstance ? GridManager.Instance : null;
            float scaleFactor = grid != null ? DifficultyCalculator.GetMapScaleFactor(grid.Width, grid.Height) : 1f;
            if (portalSprite != null)
            {
                sr.sprite = portalSprite;
                sr.color = Color.white;
            }
            else
            {
                sr.sprite = CreateCircleSprite();
                sr.color = fallbackColor;
            }

            FitPortalAtScale(sr, _portalScale * scaleFactor);
            var effect = portal.AddComponent<PortalVisualEffect>();
            effect.Initialize(isSpawn, isFinish);
        }

        private static void FitPortalAtScale(SpriteRenderer frame, float scale)
        {
            frame.transform.localScale = Vector3.one * scale;
            // The perimeter starts at the top-left. Preserve the scale and align the art's lower edge to the grid top.
            float bottomReach = -frame.sprite.bounds.min.y * scale;
            frame.transform.position += Vector3.up * Mathf.Max(0f, bottomReach - PortalGridClearance);
        }

        private static void AddPortalInterior(SpriteRenderer frame, DefenseTheme theme)
        {
            Rect opening = theme.PortalInterior;
            if (opening.width <= 0f || opening.height <= 0f) return;

            var backing = new GameObject("Portal Interior", typeof(SpriteRenderer));
            backing.transform.SetParent(frame.transform, false);
            var renderer = backing.GetComponent<SpriteRenderer>();
            renderer.sprite = ProceduralSpriteUtility.CreateRoundedRectangleSprite(64, 64, 12f);
            renderer.color = theme.PortalInteriorColor;
            renderer.sortingLayerID = frame.sortingLayerID;
            renderer.sortingOrder = frame.sortingOrder - 1;

            Bounds bounds = frame.sprite.bounds;
            Vector2 artSize = bounds.size;
            backing.transform.localPosition = (Vector2)bounds.min + Vector2.Scale(opening.center, artSize);
            Vector2 filledSize = Vector2.Scale(opening.size, artSize);
            Vector2 backingSize = renderer.sprite.bounds.size;
            backing.transform.localScale = new Vector3(filledSize.x / backingSize.x, filledSize.y / backingSize.y, 1f);
        }

        private static Sprite CreateCircleSprite()
        {
            if (_cachedCircleSprite != null) return _cachedCircleSprite;
            int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float center = size * 0.5f;
            float radius = center - 1f;

            for (int x = 0; x < size; x++)
                for (int y = 0; y < size; y++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, dist <= radius ? 1f : 0f));
                }

            texture.Apply();
            texture.filterMode = FilterMode.Bilinear;

            _cachedCircleSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            return _cachedCircleSprite;
        }
    }
}
