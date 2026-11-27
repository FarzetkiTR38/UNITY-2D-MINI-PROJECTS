namespace ArrowSwarm.Core
{
    using ArrowSwarm.Data;
    using ArrowSwarm.Grid;
    using ArrowSwarm.UI;
    using UnityEngine;

    public sealed partial class DefenseThemePresentation
    {
        private const int BurstSize = 12;
        private struct Spore
        {
            public SpriteRenderer Renderer;
            public float Birth, Life, Drift, Rise, Size, Spread;
        }

        private Spore[] _spores;
        private Sprite _sporeSprite;
        private SpriteRenderer _groveRoad;
        private GameHUD _groveHud;
        private readonly Vector3[] _hudCorners = new Vector3[4];
        private int _activeSpores, _sporeCursor;
        private float _nextBurst;

        private void OnLandscapeHit()
        {
            if ((_hitLook == null && _theme?.Id != "grove") || Time.time < _nextBurst ||
                _backdrop == null || _camera == null || DataManager.Instance?.PlayerData?.vfxEnabled == false) return;
            if (_groveRoad == null) _groveRoad = FindFirstObjectByType<MapContainerVisualizer>()?.DefenseRoadEdge;
            if (_groveHud == null) _groveHud = FindFirstObjectByType<GameHUD>();
            if (_groveRoad == null || _groveHud?.BottomPanelRect == null) return;
            if (_spores == null) CreateSporePool();
            _nextBurst = Time.time + 0.23f;
            for (int i = 0; i < (_hitLook?.Count ?? BurstSize); i++)
            {
                ref Spore p = ref _spores[_sporeCursor];
                if (p.Life <= 0) _activeSpores++;
                p.Birth = Time.time + (i % 4) * 0.032f;
                p.Life = 0.59f + (i * 7 % 11) * 0.025f;
                p.Size = i % 4 == 0 ? 18f : 8f + i % 5;
                p.Drift = 25f + (i * 29 % 130);
                p.Rise = 21f + (i * 7 % 34);
                p.Spread = (i * 17 % 55) - 27f;
                if (_hitLook != null) SetThemedMote(ref p, i);
                else
                {
                    p.Renderer.sprite = _sporeSprite;
                    p.Renderer.transform.rotation = Quaternion.identity;
                }
                _sporeCursor = (_sporeCursor + 1) % _spores.Length;
            }
        }

        private void UpdateSpores()
        {
            if (_groveRoad == null || _groveHud == null || DataManager.Instance?.PlayerData?.vfxEnabled == false)
            {
                ResetSpores();
                return;
            }
            var hud = _groveHud.BottomPanelRect;
            hud.GetWorldCorners(_hudCorners);
            var canvas = hud.GetComponentInParent<Canvas>().rootCanvas;
            var hudCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            float floor = RectTransformUtility.WorldToScreenPoint(hudCamera, _hudCorners[1]).y;
            float ceiling = _camera.WorldToScreenPoint(_groveRoad.bounds.min).y;
            var terrain = _backdrop.bounds;
            Vector3 origin = _camera.WorldToScreenPoint(terrain.min + Vector3.Scale(terrain.size, new Vector3(_hitLook?.Anchor ?? .13f,.18f,0)));
            float scale = _camera.pixelWidth / 1080f;
            float worldPerPixel = 2f * _camera.orthographicSize / _camera.pixelHeight;
            for (int i = 0; i < _spores.Length; i++)
            {
                ref Spore p = ref _spores[i];
                if (p.Life <= 0f) continue;
                float t = (Time.time - p.Birth) / p.Life;
                float pad = (6f + p.Size * .5f) * scale;
                p.Renderer.enabled = t >= 0f && t < 1f && (_hitLook != null || ceiling - floor > 2f * pad);
                if (t >= 1f) { p.Life = 0f; _activeSpores--; }
                if (!p.Renderer.enabled) continue;
                if (_hitLook != null)
                {
                    DrawThemedMote(ref p, t, origin, floor, ceiling, scale, worldPerPixel);
                    continue;
                }
                float progress = 1f - (1f-t)*(1f-t);
                float x = Mathf.Clamp(origin.x + (p.Spread + p.Drift * progress) * scale, pad, _camera.pixelWidth-pad);
                float startY = Mathf.Clamp(origin.y + p.Spread * .22f * scale, floor+pad, ceiling-pad);
                float y = Mathf.Lerp(startY, Mathf.Min(ceiling-pad, startY + p.Rise * scale), progress);
                p.Renderer.transform.position = _camera.ScreenToWorldPoint(new Vector3(x,y,origin.z));
                p.Renderer.transform.localScale = Vector3.one * (p.Size * scale * worldPerPixel);
                p.Renderer.color = new Color(1,1,1, Mathf.SmoothStep(0,1,t/.12f) * (1f-Mathf.SmoothStep(0,1,(t-.32f)/.68f)));
            }
        }

        private void CreateSporePool()
        {
            const int size = 32;
            var texture = new Texture2D(size,size,TextureFormat.RGBA32,false) {wrapMode=TextureWrapMode.Clamp};
            var pixels = new Color32[size*size];
            for (int y=0; y<size; y++)
            for (int x=0; x<size; x++)
            {
                float r = new Vector2(x+.5f-size*.5f,y+.5f-size*.5f).magnitude / (size*.5f);
                var color = Color.Lerp(new Color32(255,243,167,255),new Color32(255,167,44,255),Mathf.SmoothStep(0,1,r/.68f));
                color.a = Mathf.Max(1f-Mathf.SmoothStep(0,1,(r-.25f)/.18f),.38f*(1f-Mathf.SmoothStep(0,1,r)));
                pixels[y*size+x]=color;
            }
            texture.SetPixels32(pixels);
            texture.Apply(false,true);
            _sporeSprite = Sprite.Create(texture,new Rect(0,0,size,size),Vector2.one*.5f,size);
            _spores = new Spore[BurstSize*2];
            for (int i=0; i<_spores.Length; i++)
            {
                var renderer = new GameObject("Defense landscape mote").AddComponent<SpriteRenderer>();
                renderer.transform.SetParent(transform,false);
                renderer.sprite = _sporeSprite;
                renderer.sortingLayerID = _backdrop.sortingLayerID;
                renderer.sortingOrder = _backdrop.sortingOrder+1;
                renderer.enabled = false;
                _spores[i].Renderer = renderer;
            }
        }

        private void ResetSpores()
        {
            if (_spores != null)
                for (int i=0; i<_spores.Length; i++)
                {
                    _spores[i].Life = 0f;
                    _spores[i].Renderer.enabled = false;
                }
            _activeSpores = 0;
            _nextBurst = 0f;
        }

        private void ReleaseSporeArt()
        {
            if (_sporeSprite == null) return;
            Destroy(_sporeSprite.texture);
            Destroy(_sporeSprite);
        }
    }
}
