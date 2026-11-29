using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastGift.UI
{
    /// <summary>
    /// Lightweight, runtime-only screen and main-menu animation.
    /// The existing menu artwork and navigation remain owned by LastGiftUIController.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class LastGiftScreenAnimator : MonoBehaviour
    {
        private const float ScreenFadeDuration = 0.20f;
        private const int SnowflakeCount = 34;

        private sealed class Snowflake
        {
            public RectTransform Rect;
            public float X;
            public float Y;
            public float Speed;
            public float Drift;
            public float Phase;
        }

        private sealed class Twinkle
        {
            public Image Image;
            public float Alpha;
            public float Frequency;
            public float Phase;
        }

        private readonly List<Snowflake> snowflakes = new List<Snowflake>();
        private readonly List<Twinkle> twinkles = new List<Twinkle>();
        private readonly System.Random random = new System.Random(20261129);

        private RectTransform rootRect;
        private CanvasGroup screenGroup;
        private RectTransform titleRect;
        private CanvasGroup titleGroup;
        private Vector2 titleBasePosition;
        private Vector3 titleBaseScale = Vector3.one;
        private bool titleFloating;
        private bool transitionRunning;
        private Coroutine screenRoutine;
        private Sprite softCircleSprite;
        private Texture2D softCircleTexture;

        private void Awake()
        {
            rootRect = GetComponent<RectTransform>();
            screenGroup = GetComponent<CanvasGroup>();
            if (screenGroup == null)
                screenGroup = gameObject.AddComponent<CanvasGroup>();

            screenGroup.alpha = 0f;
            screenGroup.interactable = false;
            screenGroup.blocksRaycasts = false;
        }

        public void PlayEntrance()
        {
            if (!isActiveAndEnabled)
                return;

            transitionRunning = false;
            if (screenRoutine != null)
                StopCoroutine(screenRoutine);

            screenGroup.alpha = 0f;
            screenGroup.interactable = false;
            screenGroup.blocksRaycasts = false;
            screenRoutine = StartCoroutine(FadeScreenIn());
        }

        private IEnumerator FadeScreenIn()
        {
            float elapsed = 0f;
            while (elapsed < ScreenFadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                screenGroup.alpha = Mathf.SmoothStep(0f, 1f,
                    Mathf.Clamp01(elapsed / ScreenFadeDuration));
                yield return null;
            }

            screenGroup.alpha = 1f;
            screenGroup.interactable = true;
            screenGroup.blocksRaycasts = true;
            screenRoutine = null;
        }

        /// <summary>Fades the current screen before invoking its existing navigation callback.</summary>
        public void TransitionOut(Action onCompleted)
        {
            if (transitionRunning)
                return;

            transitionRunning = true;
            screenGroup.interactable = false;
            screenGroup.blocksRaycasts = false;
            if (screenRoutine != null)
                StopCoroutine(screenRoutine);
            screenRoutine = StartCoroutine(FadeScreenOut(onCompleted));
        }

        private IEnumerator FadeScreenOut(Action onCompleted)
        {
            float startAlpha = screenGroup.alpha;
            const float duration = 0.15f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);
                screenGroup.alpha = Mathf.Lerp(startAlpha, 0f, progress * progress);
                yield return null;
            }

            screenGroup.alpha = 0f;
            screenRoutine = null;
            onCompleted?.Invoke();
        }

        /// <summary>
        /// Adds a restrained snowfall and warm light shimmer over the existing menu illustration,
        /// then reveals the existing title and buttons without changing their layout or callbacks.
        /// </summary>
        public void PlayMainMenu(Text title, Button[] buttons)
        {
            CreateSoftCircleSprite();
            CreateSnowfall();
            CreateLightTwinkles();

            if (title != null)
                StartCoroutine(RevealTitle(title));

            if (buttons == null)
                return;

            for (int i = 0; i < buttons.Length; i++)
            {
                Button button = buttons[i];
                if (button == null)
                    continue;

                LastGiftButtonHover.Attach(button);
                LastGiftButtonHover hover = button.GetComponent<LastGiftButtonHover>();
                if (hover != null)
                    hover.PlayEntrance(0.08f + i * 0.065f, 0.24f);
            }
        }

        private void CreateSoftCircleSprite()
        {
            if (softCircleSprite != null)
                return;

            const int size = 24;
            softCircleTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            softCircleTexture.name = "Last Gift — мягкий свет и снежинки";
            softCircleTexture.filterMode = FilterMode.Bilinear;
            softCircleTexture.wrapMode = TextureWrapMode.Clamp;

            Color32[] pixels = new Color32[size * size];
            Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            float radius = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x, y), center) / radius;
                    float alpha = Mathf.Clamp01(1f - distance);
                    alpha *= alpha;
                    pixels[y * size + x] = new Color32(255, 255, 255,
                        (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }

            softCircleTexture.SetPixels32(pixels);
            softCircleTexture.Apply(false, true);
            softCircleSprite = Sprite.Create(
                softCircleTexture,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f),
                100f);
        }

        private RectTransform CreateAtmosphereLayer(string layerName, int siblingIndex)
        {
            GameObject layerObject = new GameObject(layerName, typeof(RectTransform));
            layerObject.transform.SetParent(transform, false);

            RectTransform layer = layerObject.GetComponent<RectTransform>();
            layer.anchorMin = Vector2.zero;
            layer.anchorMax = Vector2.one;
            layer.offsetMin = Vector2.zero;
            layer.offsetMax = Vector2.zero;
            layer.SetSiblingIndex(Mathf.Clamp(siblingIndex, 0, transform.childCount - 1));
            return layer;
        }

        private void CreateSnowfall()
        {
            RectTransform layer = CreateAtmosphereLayer("Плавно падающий снег", 1);

            for (int i = 0; i < SnowflakeCount; i++)
            {
                GameObject flakeObject = new GameObject(
                    "Снежинка " + (i + 1), typeof(RectTransform), typeof(Image));
                flakeObject.transform.SetParent(layer, false);

                RectTransform rect = flakeObject.GetComponent<RectTransform>();
                float x = (float)random.NextDouble();
                float y = (float)random.NextDouble();
                float size = 5f + (float)random.NextDouble() * 5.5f;
                rect.anchorMin = new Vector2(x, y);
                rect.anchorMax = new Vector2(x, y);
                rect.sizeDelta = new Vector2(size, size);

                Image image = flakeObject.GetComponent<Image>();
                image.sprite = softCircleSprite;
                image.color = new Color(0.91f, 0.96f, 1f,
                    0.58f + (float)random.NextDouble() * 0.27f);
                image.raycastTarget = false;

                snowflakes.Add(new Snowflake
                {
                    Rect = rect,
                    X = x,
                    Y = y,
                    Speed = 24f + (float)random.NextDouble() * 25f,
                    Drift = 0.006f + (float)random.NextDouble() * 0.012f,
                    Phase = (float)random.NextDouble() * Mathf.PI * 2f
                });
            }
        }

        private void CreateLightTwinkles()
        {
            RectTransform layer = CreateAtmosphereLayer("Тёплое мерцание огоньков", 2);

            // Positions follow the existing tree lights, garland and fireplace in the 16:9 backdrop.
            Vector2[] positions =
            {
                new Vector2(0.085f, 0.35f),
                new Vector2(0.09f, 0.53f),
                new Vector2(0.10f, 0.68f),
                new Vector2(0.90f, 0.34f),
                new Vector2(0.91f, 0.53f),
                new Vector2(0.90f, 0.69f),
                new Vector2(0.19f, 0.885f),
                new Vector2(0.36f, 0.88f),
                new Vector2(0.54f, 0.885f),
                new Vector2(0.72f, 0.88f),
                new Vector2(0.88f, 0.885f),
                new Vector2(0.925f, 0.40f)
            };

            for (int i = 0; i < positions.Length; i++)
            {
                GameObject glowObject = new GameObject(
                    "Мерцание огонька " + (i + 1), typeof(RectTransform), typeof(Image));
                glowObject.transform.SetParent(layer, false);

                RectTransform rect = glowObject.GetComponent<RectTransform>();
                rect.anchorMin = positions[i];
                rect.anchorMax = positions[i];
                float size = i == positions.Length - 1 ? 24f : 13f;
                rect.sizeDelta = new Vector2(size, size);

                Image image = glowObject.GetComponent<Image>();
                image.sprite = softCircleSprite;
                image.color = new Color(1f, 0.78f, 0.43f, i == positions.Length - 1 ? 0.12f : 0.19f);
                image.raycastTarget = false;

                twinkles.Add(new Twinkle
                {
                    Image = image,
                    Alpha = i == positions.Length - 1 ? 0.12f : 0.19f,
                    Frequency = 1.1f + (float)random.NextDouble() * 1.3f,
                    Phase = (float)random.NextDouble() * Mathf.PI * 2f
                });
            }
        }

        private IEnumerator RevealTitle(Text title)
        {
            titleRect = title.rectTransform;
            titleBasePosition = titleRect.anchoredPosition;
            titleBaseScale = titleRect.localScale;

            titleGroup = title.GetComponent<CanvasGroup>();
            if (titleGroup == null)
                titleGroup = title.gameObject.AddComponent<CanvasGroup>();

            titleGroup.alpha = 0f;
            titleGroup.interactable = false;
            titleGroup.blocksRaycasts = false;
            titleRect.localScale = titleBaseScale * 0.9f;
            titleRect.anchoredPosition = titleBasePosition + Vector2.down * 5f;

            const float duration = 0.42f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);
                float eased = 1f - Mathf.Pow(1f - progress, 3f);
                titleGroup.alpha = eased;
                titleRect.localScale = Vector3.Lerp(titleBaseScale * 0.9f, titleBaseScale, eased);
                titleRect.anchoredPosition = Vector2.Lerp(
                    titleBasePosition + Vector2.down * 5f, titleBasePosition, eased);
                yield return null;
            }

            titleGroup.alpha = 1f;
            titleRect.localScale = titleBaseScale;
            titleRect.anchoredPosition = titleBasePosition;
            titleFloating = true;
        }

        private void Update()
        {
            float deltaTime = Time.unscaledDeltaTime;
            if (rootRect != null && snowflakes.Count > 0)
            {
                float width = Mathf.Max(1f, rootRect.rect.width);
                float height = Mathf.Max(1f, rootRect.rect.height);

                for (int i = 0; i < snowflakes.Count; i++)
                {
                    Snowflake flake = snowflakes[i];
                    flake.Y -= flake.Speed * deltaTime / height;
                    flake.X += Mathf.Sin(Time.unscaledTime * 0.75f + flake.Phase)
                        * flake.Drift * deltaTime;

                    if (flake.Y < -0.035f)
                    {
                        flake.Y = 1.035f;
                        flake.X = (float)random.NextDouble();
                    }

                    if (flake.X < -0.025f) flake.X = 1.025f;
                    else if (flake.X > 1.025f) flake.X = -0.025f;

                    Vector2 position = new Vector2(flake.X, flake.Y);
                    flake.Rect.anchorMin = position;
                    flake.Rect.anchorMax = position;
                }
            }

            for (int i = 0; i < twinkles.Count; i++)
            {
                Twinkle twinkle = twinkles[i];
                if (twinkle.Image == null)
                    continue;

                Color color = twinkle.Image.color;
                float pulse = 0.5f + 0.5f * Mathf.Sin(
                    Time.unscaledTime * twinkle.Frequency + twinkle.Phase);
                color.a = twinkle.Alpha * (0.32f + pulse * 0.68f);
                twinkle.Image.color = color;
            }

            if (titleFloating && titleRect != null)
            {
                float bob = Mathf.Sin(Time.unscaledTime * 0.85f) * 1.8f;
                titleRect.anchoredPosition = titleBasePosition + Vector2.up * bob;
            }
        }

        private void OnDestroy()
        {
            if (softCircleSprite != null)
                Destroy(softCircleSprite);
            if (softCircleTexture != null)
                Destroy(softCircleTexture);
        }
    }
}
