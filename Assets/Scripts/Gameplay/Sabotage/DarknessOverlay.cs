using System.Collections.Generic;
using UnityEngine;

namespace Game.Gameplay
{
    /// <summary>
    /// "Lights out" visual: darkens one side of the kitchen, leaving a small lit circle around that side's chef.
    /// Created on first use; nothing has to be placed in the scene. Gameplay state (slowdown, IsInDark)
    /// lives in ChefStatus; this class is only the picture.
    /// </summary>
    public sealed class DarknessOverlay : MonoBehaviour
    {
        private const int TextureSize = 512;
        private const float ShadeWorldSize = 26f;
        private const float LitRadius = 1.3f;
        private const float FadeRadius = 2.4f;
        private const float MaxDarkness = 0.93f;
        private const float FadeTime = 0.25f;
        // Above stations and chefs, below the world-space labels.
        private const string ShadeSortingLayer = SortingLayers.Chefs;
        private const int PlayerSortingOrder = 100;
        private const int OpponentSortingOrder = 102;

        private static readonly Dictionary<ChefSide, DarknessOverlay> s_bySide = new Dictionary<ChefSide, DarknessOverlay>();
        private static Sprite s_shadeSprite;
        private static Sprite s_maskSprite;
        private static bool s_warned;

        private Chef _chef;
        private SpriteRenderer _shade;
        private SpriteMask _mask;
        private float _remaining;
        private float _alpha;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_bySide.Clear();
            s_warned = false;
        }

        /// <summary>True while the given side is dark (fading out counts as lit).</summary>
        public static bool IsDark(ChefSide side) =>
            s_bySide.TryGetValue(side, out DarknessOverlay overlay) && overlay != null && overlay._remaining > 0f;

        /// <summary>Turns the lights off on one side for <paramref name="duration"/> seconds.</summary>
        public static void Darken(ChefSide side, float duration)
        {
            if (!s_bySide.TryGetValue(side, out DarknessOverlay overlay) || overlay == null)
            {
                overlay = Create(side);
                if (overlay == null) return;
                s_bySide[side] = overlay;
            }
            overlay._remaining = Mathf.Max(overlay._remaining, duration);
        }

        /// <summary>Darkness (0..1) at a distance from the chef: clear inside litRadius, full beyond fadeRadius.</summary>
        public static float ShadeAlpha(float distance, float litRadius, float fadeRadius)
        {
            float t = Mathf.InverseLerp(litRadius, fadeRadius, distance);
            return t * t * (3f - 2f * t);
        }

        private static DarknessOverlay Create(ChefSide side)
        {
            Chef chef = null;
            foreach (Chef candidate in FindObjectsByType<Chef>(FindObjectsSortMode.None))
                if (candidate.Side == side) chef = candidate;

            GameObject floor = GameObject.Find(side == ChefSide.Player ? "PlayerFloor" : "OpponentFloor");
            if (chef == null || floor == null || !floor.TryGetComponent(out SpriteRenderer floorRenderer))
            {
                if (!s_warned) Debug.LogWarning($"[Darkness] Chef or floor for {side} not found; no darkness picture.");
                s_warned = true;
                return null;
            }

            var root = new GameObject($"Darkness_{side}");
            var overlay = root.AddComponent<DarknessOverlay>();
            overlay._chef = chef;

            // The mask keeps the shade inside this side's floor. Its custom range makes it affect
            // only this side's shade, so the two sides never darken each other.
            int order = side == ChefSide.Player ? PlayerSortingOrder : OpponentSortingOrder;
            int layerId = SortingLayer.NameToID(ShadeSortingLayer);
            Bounds bounds = floorRenderer.bounds;
            var maskObject = new GameObject("Mask");
            maskObject.transform.SetParent(root.transform, false);
            maskObject.transform.position = bounds.center;
            maskObject.transform.localScale = new Vector3(bounds.size.x, bounds.size.y, 1f);
            overlay._mask = maskObject.AddComponent<SpriteMask>();
            overlay._mask.sprite = MaskSprite();
            overlay._mask.isCustomRangeActive = true;
            overlay._mask.frontSortingLayerID = layerId;
            overlay._mask.frontSortingOrder = order;
            overlay._mask.backSortingLayerID = layerId;
            overlay._mask.backSortingOrder = order - 1;
            overlay._mask.enabled = false;

            var shadeObject = new GameObject("Shade");
            shadeObject.transform.SetParent(root.transform, false);
            overlay._shade = shadeObject.AddComponent<SpriteRenderer>();
            overlay._shade.sprite = ShadeSprite();
            overlay._shade.sortingLayerName = ShadeSortingLayer;
            overlay._shade.sortingOrder = order;
            overlay._shade.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            overlay._shade.color = new Color(1f, 1f, 1f, 0f);
            overlay._shade.enabled = false;
            return overlay;
        }

        private void LateUpdate()
        {
            if (_chef == null)
            {
                Destroy(gameObject);
                return;
            }

            _remaining = Mathf.Max(0f, _remaining - Time.deltaTime);
            float target = _remaining > 0f ? 1f : 0f;
            _alpha = Mathf.MoveTowards(_alpha, target, Time.deltaTime / FadeTime);

            _shade.enabled = _alpha > 0f;
            _mask.enabled = _shade.enabled;
            if (!_shade.enabled) return;
            _shade.color = new Color(1f, 1f, 1f, _alpha);
            _shade.transform.position = _chef.transform.position;
        }

        private static Sprite ShadeSprite()
        {
            if (s_shadeSprite != null) return s_shadeSprite;

            var texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            float unitsPerPixel = ShadeWorldSize / TextureSize;
            float center = (TextureSize - 1) * 0.5f;
            var pixels = new Color32[TextureSize * TextureSize];
            for (int y = 0; y < TextureSize; y++)
            for (int x = 0; x < TextureSize; x++)
            {
                float distance = new Vector2(x - center, y - center).magnitude * unitsPerPixel;
                byte a = (byte)(ShadeAlpha(distance, LitRadius, FadeRadius) * MaxDarkness * 255f);
                pixels[y * TextureSize + x] = new Color32(8, 8, 20, a);
            }
            texture.SetPixels32(pixels);
            texture.Apply();

            s_shadeSprite = Sprite.Create(texture, new Rect(0, 0, TextureSize, TextureSize),
                new Vector2(0.5f, 0.5f), TextureSize / ShadeWorldSize);
            return s_shadeSprite;
        }

        private static Sprite MaskSprite()
        {
            if (s_maskSprite != null) return s_maskSprite;
            Texture2D white = Texture2D.whiteTexture;
            s_maskSprite = Sprite.Create(white, new Rect(0, 0, white.width, white.height),
                new Vector2(0.5f, 0.5f), white.width);
            return s_maskSprite;
        }
    }
}
