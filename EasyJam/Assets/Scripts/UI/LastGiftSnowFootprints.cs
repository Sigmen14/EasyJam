using UnityEngine;
using UnityEngine.UI;

namespace TheLastGift.UI
{
    /// <summary>
    /// Inspector-editable path layout for one short trail of human shoe prints.
    /// Anchors are normalized to the parent RectTransform (bottom-left = 0,0).
    /// </summary>
    [System.Serializable]
    public sealed class LastGiftSnowFootprintTrailSettings
    {
        [Tooltip("Начало дорожки в нормализованных координатах родительского RectTransform.")]
        public Vector2 startAnchor = new Vector2(0.05f, 0.11f);

        [Tooltip("Конец дорожки в нормализованных координатах родительского RectTransform.")]
        public Vector2 endAnchor = new Vector2(0.61f, 0.16f);

        [Range(4, 28)]
        [Tooltip("Количество отдельных отпечатков; следы чередуются слева и справа.")]
        public int printCount = 12;

        [Tooltip("Базовый размер одного отпечатка в UI-пикселях до применения перспективы.")]
        public Vector2 footprintSize = new Vector2(26f, 52f);

        [Min(0f)]
        [Tooltip("Расстояние между левой и правой линией шагов в UI-пикселях.")]
        public float lateralSpacing = 8f;

        [Range(0.35f, 1.5f)]
        [Tooltip("Масштаб отпечатков в начале дорожки.")]
        public float startScale = 1f;

        [Range(0.35f, 1.5f)]
        [Tooltip("Масштаб отпечатков в конце дорожки.")]
        public float endScale = 0.65f;

        [Range(0.05f, 0.6f)]
        [Tooltip("Прозрачность вдавленного следа на снегу.")]
        public float opacity = 0.45f;

        public static LastGiftSnowFootprintTrailSettings CreatePrologueDefaults()
        {
            return new LastGiftSnowFootprintTrailSettings
            {
                startAnchor = new Vector2(0.055f, 0.105f),
                endAnchor = new Vector2(0.61f, 0.16f),
                printCount = 13,
                footprintSize = new Vector2(26f, 52f),
                lateralSpacing = 8.5f,
                startScale = 1.05f,
                endScale = 0.72f,
                opacity = 0.48f
            };
        }

        public static LastGiftSnowFootprintTrailSettings CreateGoodEndingDefaults()
        {
            return new LastGiftSnowFootprintTrailSettings
            {
                startAnchor = new Vector2(0.50f, 0.18f),
                endAnchor = new Vector2(0.79f, 0.145f),
                printCount = 9,
                footprintSize = new Vector2(20f, 39f),
                lateralSpacing = 6f,
                startScale = 0.72f,
                endScale = 0.98f,
                opacity = 0.43f
            };
        }

        public static LastGiftSnowFootprintTrailSettings CreateBadEndingDefaults()
        {
            return new LastGiftSnowFootprintTrailSettings
            {
                startAnchor = new Vector2(0.54f, 0.165f),
                endAnchor = new Vector2(0.21f, 0.14f),
                printCount = 10,
                footprintSize = new Vector2(20f, 40f),
                lateralSpacing = 6.5f,
                startScale = 0.74f,
                endScale = 1.02f,
                opacity = 0.43f
            };
        }
    }

    /// <summary>
    /// Builds a restrained, alternating trail of shoe-shaped depressions.
    /// A small cached alpha sprite keeps the marks crisp without external art assets.
    /// </summary>
    internal static class LastGiftSnowFootprints
    {
        private const int TextureWidth = 64;
        private const int TextureHeight = 128;
        private static readonly float[] TreadChannels =
        {
            0.16f, 0.34f, 0.47f, 0.59f, 0.69f
        };
        private static Sprite cachedFootprintSprite;

        public static RectTransform CreateTrail(
            Transform parent,
            string objectName,
            LastGiftSnowFootprintTrailSettings settings)
        {
            RectTransform parentRect = parent as RectTransform;
            if (parentRect == null || settings == null)
                return null;

            Vector2 start = ClampAnchor(settings.startAnchor);
            Vector2 end = ClampAnchor(settings.endAnchor);
            Vector2 path = end - start;
            if (path.sqrMagnitude < 0.0001f)
                return null;

            path.Normalize();
            Vector2 perpendicular = new Vector2(-path.y, path.x);
            float toeAngle = Vector2.SignedAngle(Vector2.up, path);
            int count = Mathf.Clamp(settings.printCount, 4, 28);
            float lateralSpacing = Mathf.Clamp(settings.lateralSpacing, 0f, 36f);
            Vector2 baseSize = new Vector2(
                Mathf.Clamp(settings.footprintSize.x, 8f, 80f),
                Mathf.Clamp(settings.footprintSize.y, 16f, 120f));
            float startScale = Mathf.Clamp(settings.startScale, 0.35f, 1.5f);
            float endScale = Mathf.Clamp(settings.endScale, 0.35f, 1.5f);
            float opacity = Mathf.Clamp(settings.opacity, 0.05f, 0.6f);

            GameObject trailObject = new GameObject(objectName, typeof(RectTransform));
            RectTransform trailRoot = trailObject.GetComponent<RectTransform>();
            trailRoot.SetParent(parentRect, false);
            trailRoot.anchorMin = Vector2.zero;
            trailRoot.anchorMax = Vector2.one;
            trailRoot.pivot = new Vector2(0.5f, 0.5f);
            trailRoot.offsetMin = Vector2.zero;
            trailRoot.offsetMax = Vector2.zero;

            Sprite footprintSprite = GetFootprintSprite();
            // A deeper blue-grey keeps the impressions readable on bright snow
            // even before the intro's translucent title shade fades in.
            Color footprintColor = new Color(0.26f, 0.36f, 0.46f, opacity);

            for (int i = 0; i < count; i++)
            {
                float t = (i + 0.5f) / count;
                float scale = Mathf.Lerp(startScale, endScale, t);
                float side = (i % 2 == 0) ? -1f : 1f;
                float smallDrift = Mathf.Sin((i + 1) * 1.31f) * 0.8f;
                Vector2 anchor = Vector2.Lerp(start, end, t);

                GameObject printObject = new GameObject(
                    "Отпечаток обуви " + (i + 1).ToString("00"),
                    typeof(RectTransform),
                    typeof(Image));
                RectTransform printRect = printObject.GetComponent<RectTransform>();
                printRect.SetParent(trailRoot, false);
                printRect.anchorMin = anchor;
                printRect.anchorMax = anchor;
                printRect.pivot = new Vector2(0.5f, 0.5f);
                printRect.anchoredPosition = perpendicular * (side * lateralSpacing + smallDrift);
                printRect.sizeDelta = baseSize * scale;
                printRect.localRotation = Quaternion.Euler(
                    0f, 0f, toeAngle + (side * 3.5f) + smallDrift * 0.35f);

                Image image = printObject.GetComponent<Image>();
                image.sprite = footprintSprite;
                image.color = footprintColor;
                image.preserveAspect = true;
                image.raycastTarget = false;
            }

            return trailRoot;
        }

        private static Sprite GetFootprintSprite()
        {
            if (cachedFootprintSprite != null)
                return cachedFootprintSprite;

            Texture2D texture = new Texture2D(
                TextureWidth, TextureHeight, TextureFormat.RGBA32, false);
            texture.name = "The Last Gift — imprint of a winter boot";
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;

            Color32[] pixels = new Color32[TextureWidth * TextureHeight];
            for (int y = 0; y < TextureHeight; y++)
            {
                float v = (y + 0.5f) / TextureHeight;
                float halfWidth = GetHalfWidth(v);
                float endCoverage = Mathf.Min(
                    Smooth01(v / 0.075f),
                    Smooth01((1f - v) / 0.105f));

                for (int x = 0; x < TextureWidth; x++)
                {
                    float u = (x + 0.5f) / TextureWidth;
                    float edgeDistance = halfWidth - Mathf.Abs(u - 0.5f);
                    float sideCoverage = Smooth01(
                        (edgeDistance + 0.012f) * TextureWidth / 2.8f);
                    float alpha = 196f * sideCoverage * endCoverage;

                    // Fine horizontal tread channels let the snow show through,
                    // so the shape reads as a sole impression rather than a blob.
                    if (IsTreadChannel(v, u, halfWidth))
                        alpha *= 0.24f;

                    pixels[y * TextureWidth + x] =
                        new Color32(255, 255, 255, (byte)Mathf.Clamp(alpha, 0f, 196f));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            cachedFootprintSprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, TextureWidth, TextureHeight),
                new Vector2(0.5f, 0.5f),
                100f);
            cachedFootprintSprite.name = "The Last Gift — shoe print";
            return cachedFootprintSprite;
        }

        private static float GetHalfWidth(float y)
        {
            if (y < 0.1f)
                return Mathf.Lerp(0.015f, 0.22f, Smooth01(y / 0.1f));
            if (y < 0.27f)
                return 0.22f;
            if (y < 0.43f)
                return Mathf.Lerp(0.22f, 0.155f, Smooth01((y - 0.27f) / 0.16f));
            if (y < 0.62f)
                return 0.155f;
            if (y < 0.72f)
                return Mathf.Lerp(0.155f, 0.33f, Smooth01((y - 0.62f) / 0.1f));
            if (y < 0.84f)
                return 0.33f;

            float toe = Mathf.Clamp01((y - 0.84f) / 0.16f);
            return 0.33f * Mathf.Sqrt(Mathf.Max(0.001f, 1f - toe * toe));
        }

        private static bool IsTreadChannel(float y, float x, float halfWidth)
        {
            for (int i = 0; i < TreadChannels.Length; i++)
            {
                if (Mathf.Abs(y - TreadChannels[i]) < 0.012f
                    && Mathf.Abs(x - 0.5f) < halfWidth * 0.72f)
                    return true;
            }

            return false;
        }

        private static Vector2 ClampAnchor(Vector2 value)
        {
            return new Vector2(Mathf.Clamp01(value.x), Mathf.Clamp01(value.y));
        }

        private static float Smooth01(float value)
        {
            value = Mathf.Clamp01(value);
            return value * value * (3f - 2f * value);
        }
    }
}
