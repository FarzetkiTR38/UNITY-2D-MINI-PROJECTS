namespace ArrowSwarm.Modes.Editor
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.Linq;
    using ArrowSwarm.Core;
    using ArrowSwarm.Grid;
    using ArrowSwarm.Path;
    using UnityEngine;

    public static partial class DefenseThemesVerification
    {
        private static Transform MapLayers => GridManager.Instance.GetComponent<MapContainerVisualizer>().transform;

        private static Bounds GridCardBounds => MapLayers.Find("Layer3_InnerGridCard").GetComponent<SpriteRenderer>().bounds;

        private static void CheckPortalClearance(string prefix)
        {
            var grid = GridCardBounds;
            var theme = DefenseThemePresentation.Current;
            var portals = UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None)
                .Where(renderer => renderer.enabled && renderer.transform.parent?.name == "PathPortalsContainer").ToArray();
            Check(portals.Length > 0, prefix + "has a live portal renderer");
            foreach (var portal in portals)
            {
                Check(!portal.bounds.Intersects(grid), prefix + portal.name + " stays outside the grid");
                var path = PathManager.Instance;
                var map = GridManager.Instance;
                var artwork = portal.sprite.bounds;
                float previousThemedScale = path.LaneHalfWidth * 0.999f / Mathf.Max(artwork.max.x, -artwork.min.y);
                float expectedScale = theme != null ? previousThemedScale * 1.2f :
                    1.5f * DifficultyCalculator.GetMapScaleFactor(map.Width, map.Height);
                Check((portal.transform.localScale - Vector3.one * expectedScale).sqrMagnitude < 0.000001f &&
                    Quaternion.Angle(portal.transform.rotation, Quaternion.identity) < 0.01f &&
                    Mathf.Approximately(portal.transform.position.x, path.SpawnPoint.x) &&
                    portal.bounds.Contains(path.SpawnPoint),
                    prefix + $"portal uses scale {expectedScale:F3}, faces upright and covers the real spawn point");
                if (theme == null) continue;
                float topGap = portal.bounds.min.y - grid.max.y;
                Check(topGap >= 0f && topGap <= path.LaneHalfWidth * 0.003f,
                    prefix + $"portal is 1.2× its previous size and aligns its lower edge with the grid (gap {topGap:F4})");
                bool hasOpening = theme.PortalInterior.width > 0f;
                var backing = portal.transform.Find("Portal Interior")?.GetComponent<SpriteRenderer>();
                Check(portal.transform.childCount == (hasOpening ? 1 : 0) && (!hasOpening ||
                    backing != null && backing.enabled && backing.color.a == 1f && SameColor(backing.color, theme.PortalInteriorColor) &&
                    backing.sortingLayerID == portal.sortingLayerID && backing.sortingOrder < portal.sortingOrder &&
                    portal.bounds.Contains(backing.bounds.min) && portal.bounds.Contains(backing.bounds.max)),
                    prefix + "uses only the authored opaque interior where required");
            }
        }

        private static IEnumerator CheckCornersAndCapture(SpriteRenderer body, PathFollower follower, int level,
            string themeId, string prefix)
        {
            var renderers = new[] { body };
            var outlines = DefenseSpriteOutline.Read(DefenseThemePresentation.Current.WalkFrames);
            yield return CheckBends(renderers, follower, level, themeId, prefix, outlines, "DefenseRoadEdge");
        }

        private static IEnumerator CheckClassicCorners(int level)
        {
            var mob = ArrowSwarm.Mob.MobSpawner.Instance.ActiveMobs[0];
            var renderers = mob.GetComponentsInChildren<SpriteRenderer>().Where(sprite =>
                sprite.enabled && !sprite.forceRenderingOff && sprite.sprite != null).ToArray();
            var outlines = renderers.GroupBy(renderer => renderer.sprite.texture)
                .SelectMany(group => DefenseSpriteOutline.Read(group.Select(renderer => renderer.sprite).ToArray()))
                .ToDictionary(outline => outline.Key, outline => outline.Value);
            yield return CheckBends(renderers, mob.GetComponent<PathFollower>(), level, "classic", "Classic level " + level + " ",
                outlines, "Layer2_OuterCard");
        }

        private static IEnumerator CheckBends(SpriteRenderer[] renderers, PathFollower follower, int level, string themeId,
            string prefix, Dictionary<Sprite, Vector2[]> outlines, string edgeName)
        {
            var edge = MapLayers.Find(edgeName).GetComponent<SpriteRenderer>();
            Bounds road = edge.bounds;
            float radius = SlicedRadius(edge);
            var grid = GridCardBounds;
            var bends = GetBends(PathManager.Instance.Waypoints);
            Check(bends.Count == 3 && radius > 0f, prefix + "has three rounded walking bends around the portal");
            for (int i = 0; i < bends.Count; i++)
            {
                var bend = bends[i];
                // Seek between corners only. The native follower still advances and animates at each corner.
                follower.SetDistance(bend.x - 0.12f);
                int sampled = 0;
                bool captured = false;
                do
                {
                    foreach (var renderer in renderers)
                        CheckBodyInRoad(renderer, outlines[renderer.sprite], grid, road, radius, prefix, i + 1, follower.CurrentDistance);
                    sampled++;
                    if (!captured && follower.CurrentDistance >= Mathf.Lerp(bend.x, bend.y, 0.42f))
                    {
                        yield return CaptureFrame($"corner-{level:D3}-{themeId}-{i + 1}.png");
                        captured = true;
                    }
                    yield return NextFrames(1);
                } while (follower.CurrentDistance <= bend.y + 0.06f);
                Check(sampled >= 2 && captured,
                    prefix + $"corner {i + 1}: {sampled} live frames keep the body inside the rendered road and clear of the grid");
            }
        }

        private static List<Vector2> GetBends(IReadOnlyList<Vector2> waypoints)
        {
            var bends = new List<Vector2>();
            float walked = 0f;
            float start = -1f;
            for (int i = 1; i < waypoints.Count; i++)
            {
                Vector2 delta = waypoints[i] - waypoints[i - 1];
                bool curved = Mathf.Abs(delta.x) > 0.0001f && Mathf.Abs(delta.y) > 0.0001f;
                if (curved && start < 0f) start = walked;
                if (!curved && start >= 0f)
                {
                    bends.Add(new Vector2(start, walked));
                    start = -1f;
                }
                walked += delta.magnitude;
            }
            return bends;
        }

        private static void CheckBodyInRoad(SpriteRenderer body, Vector2[] outline, Bounds grid, Bounds road, float radius,
            string prefix, int corner, float distance)
        {
            if (body.enabled)
            {
                foreach (Vector2 local in outline)
                {
                    Vector3 point = body.transform.TransformPoint(new Vector2(body.flipX ? -local.x : local.x,
                        body.flipY ? -local.y : local.y));
                    if (grid.Contains(point) || !IsInsideRoad(point, road, radius))
                        throw new InvalidOperationException(prefix + $"corner {corner}, distance {distance:F3}: " +
                            $"visible body at {point:F3} left the road or entered the grid (center {body.bounds.center:F3}).");
                }
                return;
            }
            throw new InvalidOperationException(prefix + "lost the body renderer before the end of the test");
        }

        private static float SlicedRadius(SpriteRenderer sprite) =>
            sprite.sprite.border.x / sprite.sprite.pixelsPerUnit * Mathf.Abs(sprite.transform.lossyScale.x);

        private static bool IsInsideRoad(Vector2 point, Bounds road, float radius)
        {
            Vector2 local = point - (Vector2)road.center;
            float x = Mathf.Max(0f, Mathf.Abs(local.x) - (road.extents.x - radius));
            float y = Mathf.Max(0f, Mathf.Abs(local.y) - (road.extents.y - radius));
            return x * x + y * y <= radius * radius;
        }
    }
}
