namespace ArrowSwarm.Core
{
    using UnityEngine;

    public sealed partial class DefenseThemePresentation
    {
        private HitLook _hitLook;
        private Sprite _hitSprite;
        private string _hitThemeId;

        private void SelectHitDesign(string id)
        {
            if (_hitThemeId == id) return;
            _hitThemeId = id;
            _hitLook = HitLook.ForTheme(id);
            if (_hitSprite != null)
            {
                Destroy(_hitSprite.texture);
                Destroy(_hitSprite);
                _hitSprite = null;
            }
        }

        private void SetThemedMote(ref Spore p, int index)
        {
            var look = _hitLook;
            if (_hitSprite == null) _hitSprite = DefenseHitGlyph.Bake(look);
            p.Renderer.sprite = _hitSprite;
            float variant = (index * 7 % 11) * .1f;
            p.Size = look.Size * Mathf.Lerp(.70f, 1f, variant);
            p.Rise = look.Rise * Mathf.Lerp(.64f, 1.05f, variant);
            p.Drift = look.Drift * (.30f + .70f * index / Mathf.Max(1, look.Count - 1));
            p.Life = look.Life * (.86f + .14f * variant);
            p.Spread = (index * 13 % 33) - 16;
        }

        private void DrawThemedMote(ref Spore p, float t, Vector3 origin, float floor, float ceiling,
            float pixels, float units)
        {
            var look = _hitLook;
            float ease = 1f - (1f - t) * (1f - t);
            float dx = p.Drift * ease;
            float dy = p.Rise * ease;
            float radians = t * Mathf.PI;
            float width = 1f, height = 1f, angle = 0f;
            switch (look.Motion)
            {
                case Motion.Ripple:
                    width = .45f + t * 1.6f;
                    height = width * .48f;
                    break;
                case Motion.Sway:
                    dx += Mathf.Sin(radians * 2f) * p.Size * .55f;
                    angle = 24f * Mathf.Sin(radians * 2f);
                    break;
                case Motion.Spin:
                    angle = t * 245f;
                    break;
                case Motion.Glide:
                    angle = 8f * Mathf.Sin(radians);
                    dy *= .65f;
                    break;
                case Motion.Pulse:
                    width = height = .80f + .32f * Mathf.Sin(radians * 3f);
                    break;
                case Motion.Hop:
                    dy = p.Rise * Mathf.Sin(radians);
                    angle = 32f * Mathf.Sin(radians * 2f);
                    break;
                case Motion.Flash:
                    width = height = .48f + .72f * Mathf.Sin(radians);
                    break;
                case Motion.Orbit:
                    dx += Mathf.Sin(radians * 2f) * p.Size * .62f;
                    dy += (1f - Mathf.Cos(radians * 2f)) * p.Size * .40f;
                    angle = 54f * Mathf.Sin(radians * 2f);
                    break;
            }
            // A rotated quad can exceed its original width. Bound its full diagonal, including transparent edges.
            float diameter = Mathf.Min(p.Size * pixels, (ceiling - floor - 4f * pixels) /
                Mathf.Max(.01f, Mathf.Sqrt(width * width + height * height)));
            p.Renderer.enabled = diameter >= 4f * pixels;
            if (!p.Renderer.enabled) return;
            float pad = 1.5f * pixels + .5f * diameter * Mathf.Sqrt(width * width + height * height);
            float x = Mathf.Clamp(origin.x + (p.Spread + dx * look.Direction) * pixels, pad, _camera.pixelWidth - pad);
            float baseY = Mathf.Clamp(origin.y, floor + pad, ceiling - pad);
            float y = Mathf.Clamp(baseY + dy * pixels, floor + pad, ceiling - pad);
            var tr = p.Renderer.transform;
            tr.position = _camera.ScreenToWorldPoint(new Vector3(x, y, origin.z));
            tr.localScale = new Vector3(width, height, 1f) * (diameter * units);
            tr.rotation = Quaternion.Euler(0f, 0f, angle * look.Direction);
            p.Renderer.color = new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, t / .10f) *
                (1f - Mathf.SmoothStep(0f, 1f, (t - .44f) / .56f)));
        }
    }
}
