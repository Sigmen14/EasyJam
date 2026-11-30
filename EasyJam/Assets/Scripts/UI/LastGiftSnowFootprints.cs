using UnityEngine;
using UnityEngine.UI;

namespace TheLastGift.UI
{
    /// <summary>
    /// Inspector-editable appearance and cadence of the footprints Misha leaves while walking.
    /// </summary>
    [System.Serializable]
    public sealed class LastGiftSnowFootprintTrailSettings
    {
        [Min(18f)]
        [Tooltip("Расстояние, которое Миша должен пройти до следующего отпечатка.")]
        public float stepDistance = 60f;

        [Tooltip("Размер одного отпечатка до применения перспективы.")]
        public Vector2 footprintSize = new Vector2(22f, 44f);

        [Min(0f)]
        [Tooltip("Расстояние между левой и правой линией шагов.")]
        public float lateralSpacing = 7f;

        [Range(0.35f, 1.5f)]
        [Tooltip("Масштаб первых отпечатков.")]
        public float startScale = 0.85f;

        [Range(0.35f, 1.5f)]
        [Tooltip("Масштаб отпечатков к концу пути.")]
        public float endScale = 0.85f;

        [Range(0.05f, 0.6f)]
        [Tooltip("Прозрачность вдавленного следа на снегу.")]
        public float opacity = 0.43f;

        public static LastGiftSnowFootprintTrailSettings CreatePrologueDefaults()
        {
            return new LastGiftSnowFootprintTrailSettings
            {
                stepDistance = 92f,
                footprintSize = new Vector2(26f, 52f),
                lateralSpacing = 8.5f,
                startScale = 1.02f,
                endScale = 0.92f,
                opacity = 0.48f
            };
        }

        public static LastGiftSnowFootprintTrailSettings CreateGoodEndingDefaults()
        {
            return new LastGiftSnowFootprintTrailSettings
            {
                stepDistance = 61f,
                footprintSize = new Vector2(20f, 39f),
                lateralSpacing = 6f,
                startScale = 0.76f,
                endScale = 0.88f,
                opacity = 0.43f
            };
        }

        public static LastGiftSnowFootprintTrailSettings CreateBadEndingDefaults()
        {
            return new LastGiftSnowFootprintTrailSettings
            {
                stepDistance = 61f,
                footprintSize = new Vector2(20f, 40f),
                lateralSpacing = 6.5f,
                startScale = 0.78f,
                endScale = 0.94f,
                opacity = 0.43f
            };
        }
    }

    /// <summary>
    /// Remembers the character's previous ground position and leaves one shoe print
    /// each time the character has travelled another stepDistance. No future prints
    /// are created in advance.
    /// </summary>
    internal sealed class LastGiftSnowFootprintTrail
    {
        private readonly RectTransform root;
        private readonly LastGiftSnowFootprintTrailSettings settings;
        private Vector2 previousPosition;
        private float distanceUntilNextPrint;
        private float previousProgress;
        private int printIndex;
        private bool hasPreviousPosition;

        public LastGiftSnowFootprintTrail(
            RectTransform trailRoot,
            LastGiftSnowFootprintTrailSettings trailSettings)
        {
            root = trailRoot;
            settings = trailSettings ?? new LastGiftSnowFootprintTrailSettings();
            distanceUntilNextPrint = Mathf.Max(18f, settings.stepDistance);
        }

        public void RecordPosition(Vector2 currentPosition, float pathProgress)
        {
            if (root == null || settings == null)
                return;

            if (!hasPreviousPosition)
            {
                previousPosition = currentPosition;
                previousProgress = Mathf.Clamp01(pathProgress);
                hasPreviousPosition = true;
                return;
            }

            Vector2 segment = currentPosition - previousPosition;
            float segmentLength = segment.magnitude;
            if (segmentLength < 0.01f)
                return;

            Vector2 direction = segment / segmentLength;
            float consumedDistance = 0f;
            float requiredDistance = Mathf.Max(18f, settings.stepDistance);

            while (segmentLength - consumedDistance >= distanceUntilNextPrint)
            {
                consumedDistance += distanceUntilNextPrint;
                Vector2 printPosition = previousPosition + direction * consumedDistance;
                float segmentProgress = Mathf.Clamp01(consumedDistance / segmentLength);
                float printProgress = Mathf.Lerp(
                    previousProgress, Mathf.Clamp01(pathProgress), segmentProgress);
                LastGiftSnowFootprints.AddFootstep(
                    root,
                    printIndex,
                    printPosition,
                    direction,
                    printProgress,
                    settings);

                printIndex++;
                distanceUntilNextPrint = requiredDistance;
            }

            distanceUntilNextPrint -= segmentLength - consumedDistance;
            previousPosition = currentPosition;
            previousProgress = Mathf.Clamp01(pathProgress);
        }
    }

    /// <summary>
    /// Creates empty trail layers and individual sole-shaped impressions on demand.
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

        public static RectTransform CreateTrailRoot(Transform parent, string objectName)
        {
            RectTransform parentRect = parent as RectTransform;
            if (parentRect == null)
                return null;

            GameObject trailObject = new GameObject(objectName, typeof(RectTransform));
            RectTransform trailRoot = trailObject.GetComponent<RectTransform>();
            trailRoot.SetParent(parentRect, false);
            trailRoot.anchorMin = Vector2.zero;
            trailRoot.anchorMax = Vector2.one;
            trailRoot.pivot = new Vector2(0.5f, 0.5f);
            trailRoot.offsetMin = Vector2.zero;
            trailRoot.offsetMax = Vector2.zero;
            return trailRoot;
        }

        public static void AddFootstep(
            Transform parent,
            int index,
            Vector2 position,
            Vector2 walkingDirection,
            float pathProgress,
            LastGiftSnowFootprintTrailSettings settings)
        {
            if (parent == null || settings == null)
                return;

            if (walkingDirection.sqrMagnitude < 0.0001f)
                walkingDirection = Vector2.up;
            walkingDirection.Normalize();

            Vector2 sideAxis = new Vector2(-walkingDirection.y, walkingDirection.x);
            float side = index % 2 == 0 ? -1f : 1f;
            float variation = Mathf.Sin((index + 1) * 1.31f) * 0.8f;
            float scale = Mathf.Lerp(
                Mathf.Clamp(settings.startScale, 0.35f, 1.5f),
                Mathf.Clamp(settings.endScale, 0.35f, 1.5f),
                Mathf.Clamp01(pathProgress));
            Vector2 size = new Vector2(
                Mathf.Clamp(settings.footprintSize.x, 8f, 80f),
                Mathf.Clamp(settings.footprintSize.y, 16f, 120f)) * scale;

            GameObject printObject = new GameObject(
                "След обуви " + (index + 1).ToString("00"),
                typeof(RectTransform),
                typeof(Image));
            RectTransform printRect = printObject.GetComponent<RectTransform>();
            printRect.SetParent(parent, false);
            printRect.anchorMin = new Vector2(0.5f, 0.5f);
            printRect.anchorMax = new Vector2(0.5f, 0.5f);
            printRect.pivot = new Vector2(0.5f, 0.5f);
            printRect.anchoredPosition = position
                + sideAxis * (side * Mathf.Clamp(settings.lateralSpacing, 0f, 36f) + variation);
            printRect.sizeDelta = size;
            printRect.localRotation = Quaternion.Euler(
                0f,
                0f,
                Vector2.SignedAngle(Vector2.up, walkingDirection) + side * 3.5f + variation * 0.35f);

            Image image = printObject.GetComponent<Image>();
            image.sprite = GetFootprintSprite();
            image.color = new Color(
                0.26f, 0.36f, 0.46f, Mathf.Clamp(settings.opacity, 0.05f, 0.6f));
            image.preserveAspect = true;
            image.raycastTarget = false;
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

                    // Fine horizontal tread channels let the snow show through.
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

        private static float Smooth01(float value)
        {
            value = Mathf.Clamp01(value);
            return value * value * (3f - 2f * value);
        }
    }
}
