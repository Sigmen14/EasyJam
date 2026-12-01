using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastGift.UI
{
    /// <summary>
    /// Persistent, lightweight visual atmosphere for the Christmas shop.
    /// Campaign time is driven by completed campaign orders, never by the system clock.
    /// Screen overlays are rebuilt for each UI root while the controller and timeline survive
    /// scene/screen transitions.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LastGiftShopAtmosphere : MonoBehaviour
    {
        private const int SnowflakeCount = 26;
        private const int GarlandBulbCount = 25;
        private const int TreeOrnamentCountPerTree = 13;
        private const float BackgroundArtworkWidth = 960f;
        private const float BackgroundArtworkHeight = 540f;
        private static readonly Color[] GarlandPalette =
        {
            new Color32(247, 193, 91, 255),
            new Color32(190, 62, 52, 255),
            new Color32(238, 225, 177, 255)
        };
        private static readonly Color[] TreeOrnamentPalette =
        {
            new Color32(239, 194, 88, 255),
            new Color32(186, 57, 52, 255),
            new Color32(230, 222, 187, 255)
        };

        private static LastGiftShopAtmosphere instance;

        private sealed class Snowflake
        {
            public RectTransform Rect;
            public Image Image;
            public Vector2 Anchor;
            public float FallSpeed;
            public float Drift;
            public float Phase;
        }

        private sealed class GarlandBulb
        {
            public Image Glow;
            public Image Core;
            public Color BaseColor;
            public float Phase;
            public float Speed;
        }

        private sealed class Spark
        {
            public Image Image;
            public Vector2 BasePosition;
            public float Phase;
        }

        private sealed class TreeOrnament
        {
            public RectTransform Pivot;
            public Image Glow;
            public Image Core;
            public Color BaseColor;
            public float Phase;
            public float Speed;
            public float SwingAmplitude;
        }

        private readonly List<Snowflake> snowflakes = new List<Snowflake>(SnowflakeCount);
        private readonly List<GarlandBulb> garlandBulbs = new List<GarlandBulb>(GarlandBulbCount);
        private readonly List<TreeOrnament> treeOrnaments =
            new List<TreeOrnament>(TreeOrnamentCountPerTree * 2);
        private readonly List<Image> houseLights = new List<Image>(4);
        private readonly List<Spark> fireplaceSparks = new List<Spark>(4);

        private System.Random random;

        private Texture2D whiteTexture;
        private Texture2D circleTexture;
        private Texture2D glowTexture;
        private Sprite whiteSprite;
        private Sprite circleSprite;
        private Sprite glowSprite;

        private RectTransform effectsRoot;
        private RectTransform artworkRoot;
        private RectTransform windowArea;
        private RectTransform bellPivot;
        private bool bellEnabledForCurrentScreen = true;

        private float artworkScaleX = 1f;
        private float artworkScaleY = 1f;
        private float fireplacePower;

        private Image nightTint;
        private Image windowTint;
        private Image fireplaceGlow;
        private Image flameOuter;
        private Image flameInner;
        private Image leftStreetLamp;
        private Image rightStreetLamp;

        private float targetProgress;
        private float currentProgress;
        private float endingMoodTarget;
        private float endingMood;
        private float bellElapsed = 10f;

        public static void EnsureInstance()
        {
            _ = Instance;
        }

        private static LastGiftShopAtmosphere Instance
        {
            get
            {
                if (instance == null)
                    instance = FindFirstObjectByType<LastGiftShopAtmosphere>();

                if (instance == null)
                {
                    GameObject atmosphereObject = new GameObject("The Last Gift — атмосфера лавки");
                    instance = atmosphereObject.AddComponent<LastGiftShopAtmosphere>();
                }

                return instance;
            }
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);
            random = new System.Random(24122026);
            CreateRuntimeSprites();
        }

        private void OnDestroy()
        {
            if (instance != this)
                return;

            if (whiteSprite != null) Destroy(whiteSprite);
            if (circleSprite != null) Destroy(circleSprite);
            if (glowSprite != null) Destroy(glowSprite);
            if (whiteTexture != null) Destroy(whiteTexture);
            if (circleTexture != null) Destroy(circleTexture);
            if (glowTexture != null) Destroy(glowTexture);
            instance = null;
        }

        /// <summary>Starts a fresh campaign timeline. Ordinary screen changes never call this.</summary>
        public static void BeginCampaign()
        {
            Instance.targetProgress = 0f;
            Instance.currentProgress = 0f;
            Instance.endingMood = 0f;
            Instance.endingMoodTarget = 0f;
            Instance.bellElapsed = 10f;
        }

        /// <summary>Resets the timeline only when the player explicitly leaves/restarts a run.</summary>
        public static void ResetCampaign()
        {
            BeginCampaign();
        }

        /// <summary>Sets the target nightfall from the number of completed campaign orders.</summary>
        public static void SetCampaignProgress(int completedOrders, int totalOrders)
        {
            if (totalOrders <= 0)
                return;

            Instance.targetProgress = Mathf.Clamp01(
                completedOrders / (float)totalOrders);
        }

        /// <summary>Called only by actual progression arrival events, not by random timers.</summary>
        public static void NotifyCustomerArrival()
        {
            Instance.bellElapsed = 0f;
        }

        /// <summary>
        /// Lets the ending flow choose the final shop mood without changing story/reward rules.
        /// True keeps the warm celebration; false gradually extinguishes the shop.
        /// </summary>
        public static void ApplyEndingMood(bool goodEnding)
        {
            Instance.endingMoodTarget = goodEnding ? 1f : -1f;
        }

        /// <summary>Reattaches the existing timeline to the background of a newly built UI screen.</summary>
        public static void AttachToScreen(Transform screenRoot, bool showBell = true)
        {
            if (screenRoot == null)
                return;

            Instance.Attach(screenRoot, showBell);
        }

        private void CreateRuntimeSprites()
        {
            whiteTexture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            whiteTexture.name = "LastGift Atmosphere White";
            whiteTexture.filterMode = FilterMode.Bilinear;
            whiteTexture.wrapMode = TextureWrapMode.Clamp;
            whiteTexture.SetPixels(new[]
            {
                Color.white, Color.white,
                Color.white, Color.white
            });
            whiteTexture.Apply(false, true);
            whiteSprite = Sprite.Create(
                whiteTexture, new Rect(0f, 0f, 2f, 2f),
                new Vector2(0.5f, 0.5f), 100f);

            circleTexture = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            circleTexture.name = "LastGift Atmosphere Circle";
            circleTexture.filterMode = FilterMode.Bilinear;
            circleTexture.wrapMode = TextureWrapMode.Clamp;
            Color[] circlePixels = new Color[32 * 32];
            for (int y = 0; y < 32; y++)
            {
                for (int x = 0; x < 32; x++)
                {
                    float dx = (x + 0.5f - 16f) / 16f;
                    float dy = (y + 0.5f - 16f) / 16f;
                    float distance = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01((1.02f - distance) * 12f);
                    circlePixels[y * 32 + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            circleTexture.SetPixels(circlePixels);
            circleTexture.Apply(false, true);
            circleSprite = Sprite.Create(
                circleTexture, new Rect(0f, 0f, 32f, 32f),
                new Vector2(0.5f, 0.5f), 100f);

            glowTexture = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            glowTexture.name = "LastGift Atmosphere Soft Glow";
            glowTexture.filterMode = FilterMode.Bilinear;
            glowTexture.wrapMode = TextureWrapMode.Clamp;
            Color[] glowPixels = new Color[64 * 64];
            for (int y = 0; y < 64; y++)
            {
                for (int x = 0; x < 64; x++)
                {
                    float dx = (x + 0.5f - 32f) / 32f;
                    float dy = (y + 0.5f - 32f) / 32f;
                    float distance = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Pow(Mathf.Clamp01(1f - distance), 2.2f);
                    glowPixels[y * 64 + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            glowTexture.SetPixels(glowPixels);
            glowTexture.Apply(false, true);
            glowSprite = Sprite.Create(
                glowTexture, new Rect(0f, 0f, 64f, 64f),
                new Vector2(0.5f, 0.5f), 100f);
        }

        private void Attach(Transform screenRoot, bool showBell)
        {
            if (effectsRoot != null && effectsRoot.parent == screenRoot
                && bellEnabledForCurrentScreen == showBell)
                return;

            if (effectsRoot != null)
                Destroy(effectsRoot.gameObject);

            // The previous UI root may still be awaiting Unity's deferred Destroy.
            // Drop every screen-local reference now so collections remain bounded
            // and no later frame attempts to update destroyed UI objects.
            effectsRoot = null;
            snowflakes.Clear();
            garlandBulbs.Clear();
            treeOrnaments.Clear();
            houseLights.Clear();
            artworkRoot = null;
            fireplaceSparks.Clear();
            nightTint = null;
            windowTint = null;
            windowArea = null;
            bellPivot = null;
            bellEnabledForCurrentScreen = showBell;
            fireplaceGlow = null;
            flameOuter = null;
            flameInner = null;
            leftStreetLamp = null;
            rightStreetLamp = null;

            RectTransform rootRect = screenRoot as RectTransform;
            if (rootRect == null)
            {
                Debug.LogWarning("LastGiftShopAtmosphere: Screen root must be a RectTransform.", this);
                return;
            }

            GameObject effectsObject = new GameObject(
                "Динамическая атмосфера лавки", typeof(RectTransform));
            effectsObject.transform.SetParent(screenRoot, false);
            effectsRoot = effectsObject.GetComponent<RectTransform>();
            effectsRoot.anchorMin = Vector2.zero;
            effectsRoot.anchorMax = Vector2.one;
            effectsRoot.offsetMin = Vector2.zero;
            effectsRoot.offsetMax = Vector2.zero;
            effectsRoot.SetSiblingIndex(Mathf.Min(1, screenRoot.childCount - 1));

            BuildAtmosphereLayers(showBell);
            ApplyVisuals();
        }

        private void BuildAtmosphereLayers(bool showBell)
        {
            nightTint = CreateImage(
                effectsRoot, "Плавное затемнение вечера", whiteSprite, Color.clear,
                Vector2.zero, Vector2.one, Vector2.zero);

            windowArea = CreateRect(
                effectsRoot, "Область окна со снегом",
                new Vector2(0.16f, 0.29f), new Vector2(0.84f, 0.80f));

            windowTint = CreateImage(
                effectsRoot, "Холодный оттенок зимнего неба", whiteSprite, Color.clear,
                new Vector2(0.16f, 0.29f), new Vector2(0.84f, 0.80f), Vector2.zero);
            // Tint the street behind the snowfall, so flakes remain crisp and readable.
            windowTint.transform.SetSiblingIndex(1);

            // Distant home windows gradually appear as the street darkens.
            AddHouseLight(new Vector2(0.285f, 0.465f), new Color(1f, 0.73f, 0.39f, 1f));
            AddHouseLight(new Vector2(0.315f, 0.445f), new Color(1f, 0.81f, 0.53f, 1f));
            AddHouseLight(new Vector2(0.685f, 0.46f), new Color(1f, 0.72f, 0.36f, 1f));
            AddHouseLight(new Vector2(0.72f, 0.435f), new Color(1f, 0.82f, 0.56f, 1f));

            leftStreetLamp = CreateAnchoredImage(
                effectsRoot, "Ореол левого уличного фонаря", glowSprite,
                new Color(1f, 0.78f, 0.48f, 0f), new Vector2(0.17f, 0.53f),
                new Vector2(170f, 190f));
            rightStreetLamp = CreateAnchoredImage(
                effectsRoot, "Ореол правого уличного фонаря", glowSprite,
                new Color(1f, 0.78f, 0.48f, 0f), new Vector2(0.82f, 0.51f),
                new Vector2(170f, 190f));

            BuildArtworkRoot();
            BuildFireplace();
            BuildGarland();
            BuildTreeOrnaments();
            BuildSnow();
            if (showBell)
                BuildBell();
        }

        private void AddHouseLight(Vector2 position, Color color)
        {
            Image image = CreateAnchoredImage(
                effectsRoot, "Свет в окне соседнего дома", glowSprite, color,
                position, new Vector2(48f, 42f));
            houseLights.Add(image);
        }

        private void BuildFireplace()
        {
            fireplaceGlow = CreateAnchoredImage(
                effectsRoot, "Мягкий свет камина", glowSprite,
                new Color(1f, 0.39f, 0.12f, 0f),
                new Vector2(0.89f, 0.29f), new Vector2(250f, 210f));

            flameOuter = CreateAnchoredImage(
                effectsRoot, "Движение внешнего пламени", circleSprite,
                new Color(1f, 0.31f, 0.08f, 0f),
                new Vector2(0.929f, 0.286f), new Vector2(48f, 86f));
            flameInner = CreateAnchoredImage(
                effectsRoot, "Золотое ядро пламени", circleSprite,
                new Color(1f, 0.78f, 0.28f, 0f),
                new Vector2(0.929f, 0.278f), new Vector2(26f, 58f));

            for (int i = 0; i < 4; i++)
            {
                Vector2 basePosition = new Vector2(
                    0.917f + (i % 2) * 0.022f,
                    0.285f + (i / 2) * 0.035f);
                Image sparkImage = CreateAnchoredImage(
                    effectsRoot, "Искорка камина", circleSprite,
                    new Color(1f, 0.78f, 0.35f, 0f),
                    basePosition, new Vector2(7f + i % 2 * 3f, 7f + i % 2 * 3f));
                fireplaceSparks.Add(new Spark
                {
                    Image = sparkImage,
                    BasePosition = basePosition,
                    Phase = i * 1.71f
                });
            }
        }

        private void BuildArtworkRoot()
        {
            artworkRoot = CreateRect(
                effectsRoot, "Область рисунка рождественской мастерской",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));

            float rootWidth = effectsRoot.rect.width;
            float rootHeight = effectsRoot.rect.height;
            if (rootWidth <= 1f || rootHeight <= 1f)
            {
                rootWidth = Screen.width;
                rootHeight = Screen.height;
            }

            float scale = Mathf.Min(
                rootWidth / BackgroundArtworkWidth,
                rootHeight / BackgroundArtworkHeight);
            scale = Mathf.Max(0.01f, scale);

            float artworkWidth = BackgroundArtworkWidth * scale;
            float artworkHeight = BackgroundArtworkHeight * scale;
            artworkRoot.sizeDelta = new Vector2(artworkWidth, artworkHeight);
            artworkScaleX = artworkWidth / BackgroundArtworkWidth;
            artworkScaleY = artworkHeight / BackgroundArtworkHeight;
        }

        private void BuildGarland()
        {
            for (int i = 0; i < GarlandBulbCount; i++)
            {
                int x = i * 40;
                int wireY = 478 - (int)(
                    18f * Mathf.Sin(x / BackgroundArtworkWidth * Mathf.PI));
                Vector2 position = new Vector2(
                    x / BackgroundArtworkWidth,
                    (wireY - 5f) / BackgroundArtworkHeight);

                Color bulbColor = i % 3 == 0
                    ? GarlandPalette[0]
                    : i % 2 == 0 ? GarlandPalette[1] : GarlandPalette[2];

                Image glow = CreateAnchoredImage(
                    artworkRoot, "Ореол существующей лампочки гирлянды", glowSprite,
                    bulbColor, position,
                    new Vector2(14f * artworkScaleX, 14f * artworkScaleY));
                Image core = CreateAnchoredImage(
                    artworkRoot, "Существующая лампочка гирлянды", circleSprite,
                    bulbColor, position,
                    new Vector2(6f * artworkScaleX, 6f * artworkScaleY));

                garlandBulbs.Add(new GarlandBulb
                {
                    Glow = glow,
                    Core = core,
                    BaseColor = bulbColor,
                    Phase = i * 0.71f,
                    Speed = 0.88f + (i % 5) * 0.12f
                });
            }
        }

        private void BuildTreeOrnaments()
        {
            // Keep ornaments on the left Christmas tree. The right tree sits behind
            // the fireplace, so its baubles would look like colourful balls inside the hearth.
            AddTreeOrnaments(83, 105, 300, 225);
        }

        private void AddTreeOrnaments(int centerX, int baseY, int height, int width)
        {
            for (int i = 0; i < TreeOrnamentCountPerTree; i++)
            {
                // Use the original integer pixel coordinates from DrawTree.
                int y = baseY + (int)(height * (0.18f + (i % 4) * 0.16f));
                int span = (int)(width
                    * (1f - (float)(y - baseY) / height) * 0.42f);
                int x = centerX + (i % 2 == 0 ? -span : span) / 2;

                Vector2 pivotAnchor = new Vector2(
                    x / BackgroundArtworkWidth,
                    (y + 8f) / BackgroundArtworkHeight);
                RectTransform pivot = CreateRect(
                    artworkRoot, "Подвес существующей ёлочной игрушки",
                    pivotAnchor, pivotAnchor);
                pivot.sizeDelta = Vector2.zero;

                Color ornamentColor = TreeOrnamentPalette[i % TreeOrnamentPalette.Length];
                Vector2 ballOffset = new Vector2(0f, -8f * artworkScaleY);

                Image glow = CreateAnchoredImage(
                    pivot, "Мягкий ореол ёлочной игрушки", glowSprite,
                    ornamentColor, new Vector2(0.5f, 0.5f),
                    new Vector2(18f * artworkScaleX, 18f * artworkScaleY));
                glow.rectTransform.anchoredPosition = ballOffset;

                Image core = CreateAnchoredImage(
                    pivot, "Ёлочная игрушка", circleSprite,
                    ornamentColor, new Vector2(0.5f, 0.5f),
                    new Vector2(10f * artworkScaleX, 10f * artworkScaleY));
                core.rectTransform.anchoredPosition = ballOffset;

                treeOrnaments.Add(new TreeOrnament
                {
                    Pivot = pivot,
                    Glow = glow,
                    Core = core,
                    BaseColor = ornamentColor,
                    Phase = i * 1.13f + centerX * 0.017f,
                    Speed = 0.58f + (i % 4) * 0.085f,
                    SwingAmplitude = 4.5f + (i % 3) * 0.8f
                });
            }
        }

        private void BuildSnow()
        {
            for (int i = 0; i < SnowflakeCount; i++)
            {
                GameObject snowObject = new GameObject(
                    "Снежинка за окном", typeof(RectTransform),
                    typeof(CanvasRenderer), typeof(Image));
                snowObject.transform.SetParent(windowArea, false);

                RectTransform rect = snowObject.GetComponent<RectTransform>();
                float x = (float)random.NextDouble();
                float y = (float)random.NextDouble();
                rect.anchorMin = new Vector2(x, y);
                rect.anchorMax = new Vector2(x, y);
                rect.sizeDelta = Vector2.one * (2.5f + (i % 4) * 1.2f);
                rect.anchoredPosition = Vector2.zero;

                Image image = snowObject.GetComponent<Image>();
                image.sprite = circleSprite;
                image.color = new Color(0.94f, 0.98f, 1f, 0.35f);
                image.raycastTarget = false;

                snowflakes.Add(new Snowflake
                {
                    Rect = rect,
                    Image = image,
                    Anchor = new Vector2(x, y),
                    FallSpeed = 12f + (float)random.NextDouble() * 18f,
                    Drift = 5f + (float)random.NextDouble() * 12f,
                    Phase = (float)random.NextDouble() * Mathf.PI * 2f
                });
            }
        }

        private void BuildBell()
        {
            bellPivot = CreateRect(
                effectsRoot, "Подвес рождественского колокольчика",
                new Vector2(0.968f, 0.71f), new Vector2(0.968f, 0.71f));
            bellPivot.sizeDelta = new Vector2(34f, 38f);
            bellPivot.pivot = new Vector2(0.5f, 0.82f);

            Image loop = CreateAnchoredImage(
                bellPivot, "Петелька колокольчика", whiteSprite,
                new Color(0.92f, 0.68f, 0.27f, 0.62f),
                new Vector2(0.5f, 0.92f), new Vector2(5f, 9f));
            Image bell = CreateAnchoredImage(
                bellPivot, "Колокольчик над дверью", circleSprite,
                new Color(0.93f, 0.69f, 0.29f, 0.88f),
                new Vector2(0.5f, 0.48f), new Vector2(23f, 23f));
            Image clapper = CreateAnchoredImage(
                bellPivot, "Язычок колокольчика", circleSprite,
                new Color(0.78f, 0.47f, 0.18f, 0.95f),
                new Vector2(0.5f, 0.14f), new Vector2(6f, 6f));

            // Keep local references alive through their parent; no per-frame allocations.
            loop.name = "Петелька колокольчика";
            bell.name = "Колокольчик над дверью";
            clapper.name = "Язычок колокольчика";
        }

        private void Update()
        {
            float delta = Time.unscaledDeltaTime;
            if (delta > 0f)
            {
                float progressBlend = 1f - Mathf.Exp(-delta / 1.7f);
                currentProgress = Mathf.Lerp(currentProgress, targetProgress, progressBlend);
                endingMood = Mathf.MoveTowards(endingMood, endingMoodTarget, delta * 0.24f);
            }

            if (effectsRoot == null)
                return;

            ApplyVisuals();
            UpdateSnow(delta);
            UpdateFireplace(delta);
            UpdateBell(delta);
        }

        private void ApplyVisuals()
        {
            float goodEnding = Mathf.Clamp01(endingMood);
            float badEnding = Mathf.Clamp01(-endingMood);
            float progress = Mathf.Clamp01(currentProgress);

            // A failed ending should feel quieter, not disappear into a near-black overlay.
            // Keep the illustrated shop and characters readable throughout the scene.
            nightTint.color = new Color(
                0.025f, 0.055f, 0.12f,
                Mathf.Clamp01(0.025f + progress * 0.10f + badEnding * 0.12f - goodEnding * 0.025f));

            windowTint.color = new Color(
                0.035f, 0.075f, 0.16f,
                Mathf.Clamp01(0.02f + progress * 0.12f + badEnding * 0.05f));

            float housePower = Mathf.Clamp01(
                (0.08f + progress * 0.58f + goodEnding * 0.12f) * (1f - badEnding * 0.55f));
            for (int i = 0; i < houseLights.Count; i++)
                SetAlpha(houseLights[i], housePower * 0.75f);

            float lampPower = Mathf.Clamp01(
                (0.06f + progress * 0.43f + goodEnding * 0.14f) * (1f - badEnding * 0.35f));
            SetAlpha(leftStreetLamp, lampPower * (0.82f + Mathf.Sin(Time.unscaledTime * 0.7f) * 0.05f));
            SetAlpha(rightStreetLamp, lampPower * (0.78f + Mathf.Sin(Time.unscaledTime * 0.7f + 1.4f) * 0.05f));

            float firePower = Mathf.Clamp01(
                (0.26f + progress * 0.43f + goodEnding * 0.22f) * (1f - badEnding * 0.65f));
            fireplacePower = firePower;
            SetAlpha(fireplaceGlow, firePower * 0.78f);
            SetAlpha(flameOuter, firePower * 0.82f);
            SetAlpha(flameInner, firePower * 0.94f);

            float snowPower = Mathf.Lerp(0.32f, 0.82f, progress) * (1f - badEnding * 0.23f);
            for (int i = 0; i < snowflakes.Count; i++)
            {
                Image image = snowflakes[i].Image;
                Color color = image.color;
                color.a = snowPower * (0.62f + (i % 5) * 0.08f);
                image.color = color;
            }

            float garlandPower = Mathf.Clamp01(
                (0.76f + progress * 0.16f + goodEnding * 0.08f)
                * (1f - badEnding * 0.22f));
            float time = Time.unscaledTime;
            for (int i = 0; i < garlandBulbs.Count; i++)
            {
                GarlandBulb bulb = garlandBulbs[i];

                // Each bulb follows its own smooth brightness cycle. The RGB
                // color changes as well as alpha, so the flicker remains visible
                // even when the core is drawn over a bright background.
                float slowWave = 0.5f
                    + 0.5f * Mathf.Sin(time * bulb.Speed + bulb.Phase);
                float shimmerWave = 0.5f
                    + 0.5f * Mathf.Sin(time * (bulb.Speed * 1.9f) + bulb.Phase * 1.73f);
                float occasionalDip = 1f - 0.10f * Mathf.Pow(
                    Mathf.Clamp01(0.5f
                        + 0.5f * Mathf.Sin(time * 0.31f + bulb.Phase * 1.91f)),
                    12f);
                float lightPulse = Mathf.Clamp01(
                    (0.12f + slowWave * 0.72f + shimmerWave * 0.16f)
                    * occasionalDip);
                float power = garlandPower * lightPulse;

                Color dimCore = bulb.BaseColor * 0.32f;
                Color brightCore = bulb.BaseColor * 1.18f;
                Color coreColor = Color.Lerp(dimCore, brightCore, lightPulse);
                coreColor.a = 0.96f;
                bulb.Core.color = coreColor;
                bulb.Core.rectTransform.localScale =
                    Vector3.one * Mathf.Lerp(0.82f, 1.18f, lightPulse);

                Color dimGlow = bulb.BaseColor * 0.12f;
                Color brightGlow = bulb.BaseColor * 1.28f;
                Color glowColor = Color.Lerp(dimGlow, brightGlow, lightPulse);
                glowColor.a = Mathf.Lerp(0.16f, 0.82f, power);
                bulb.Glow.color = glowColor;
                bulb.Glow.rectTransform.localScale =
                    Vector3.one * Mathf.Lerp(0.66f, 1.48f, lightPulse);
            }

            for (int i = 0; i < treeOrnaments.Count; i++)
            {
                TreeOrnament ornament = treeOrnaments[i];
                float sway = Mathf.Sin(time * ornament.Speed + ornament.Phase)
                    * ornament.SwingAmplitude
                    + Mathf.Sin(time * ornament.Speed * 0.53f + ornament.Phase * 1.4f) * 1.1f;
                ornament.Pivot.localRotation = Quaternion.Euler(0f, 0f, sway);

                float glowPulse = 0.5f + 0.5f
                    * Mathf.Sin(time * 0.76f + ornament.Phase);
                Color glowColor = ornament.BaseColor;
                glowColor.a = 0.10f + glowPulse * 0.075f;
                ornament.Glow.color = glowColor;
                ornament.Glow.rectTransform.localScale =
                    Vector3.one * (0.94f + glowPulse * 0.08f);
            }
        }

        private void UpdateSnow(float delta)
        {
            if (windowArea == null || snowflakes.Count == 0)
                return;

            float halfWidth = windowArea.rect.width * 0.5f;
            float halfHeight = windowArea.rect.height * 0.5f;
            if (halfWidth <= 0f || halfHeight <= 0f)
                return;

            float gust = Mathf.Sin(Time.unscaledTime * 0.28f) * 13f;
            for (int i = 0; i < snowflakes.Count; i++)
            {
                Snowflake snow = snowflakes[i];
                Vector2 anchorOffset = new Vector2(
                    (snow.Anchor.x - 0.5f) * windowArea.rect.width,
                    (snow.Anchor.y - 0.5f) * windowArea.rect.height);
                Vector2 position = snow.Rect.anchoredPosition + anchorOffset;
                position.y -= snow.FallSpeed * delta;
                position.x += (gust + Mathf.Sin(Time.unscaledTime * 0.6f + snow.Phase) * snow.Drift) * delta;

                if (position.y < -halfHeight - 8f)
                {
                    position.y = halfHeight + 8f;
                    position.x = (float)random.NextDouble() * windowArea.rect.width - halfWidth;
                }

                if (position.x < -halfWidth - 8f)
                    position.x = halfWidth + 8f;
                else if (position.x > halfWidth + 8f)
                    position.x = -halfWidth - 8f;

                snow.Rect.anchoredPosition = position - anchorOffset;
            }
        }

        private void UpdateFireplace(float delta)
        {
            if (flameOuter == null || flameInner == null)
                return;

            float time = Time.unscaledTime;
            float sway = Mathf.Sin(time * 4.1f) * 2.8f
                + Mathf.Sin(time * 6.3f + 0.8f) * 1.3f;
            float flicker = 1f + Mathf.Sin(time * 7.2f) * 0.035f
                + Mathf.Sin(time * 10.1f + 1.3f) * 0.018f;

            flameOuter.rectTransform.localScale = new Vector3(1f, flicker, 1f);
            flameInner.rectTransform.localScale = new Vector3(0.92f, 1f + (flicker - 1f) * 0.7f, 1f);
            flameOuter.rectTransform.localRotation = Quaternion.Euler(0f, 0f, sway);
            flameInner.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -sway * 0.65f);
            fireplaceGlow.rectTransform.localScale = Vector3.one * (0.98f + (flicker - 1f) * 0.5f);

            // Keep the existing hearth flame calm: brightness changes stay subtle
            // and use only smooth, low-amplitude waves (no sharp flashes).
            float brightness = 0.97f
                + Mathf.Sin(time * 4.6f) * 0.018f
                + Mathf.Sin(time * 7.1f + 1.2f) * 0.012f;
            SetAlpha(flameOuter, fireplacePower * 0.82f * brightness);
            SetAlpha(flameInner, fireplacePower * 0.94f * (1f + (brightness - 0.97f) * 0.7f));
            SetAlpha(fireplaceGlow, fireplacePower * 0.78f * (0.98f + (brightness - 0.97f) * 0.55f));

            for (int i = 0; i < fireplaceSparks.Count; i++)
            {
                Spark spark = fireplaceSparks[i];
                float rise = Mathf.Repeat(time * 0.35f + spark.Phase, 1f) * 21f;
                RectTransform rect = spark.Image.rectTransform;
                rect.anchorMin = rect.anchorMax = spark.BasePosition;
                rect.anchoredPosition = new Vector2(0f, rise);
                SetAlpha(spark.Image, 0.35f + 0.35f * Mathf.Sin(time * 3f + spark.Phase));
            }
        }

        private void UpdateBell(float delta)
        {
            if (bellPivot == null || bellElapsed > 1.45f)
                return;

            bellElapsed += delta;
            float envelope = Mathf.Exp(-bellElapsed * 3.2f);
            float angle = Mathf.Sin(bellElapsed * 16f) * 17f * envelope;
            bellPivot.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        private Image CreateImage(Transform parent, string objectName, Sprite sprite,
            Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 size)
        {
            GameObject imageObject = new GameObject(
                objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            imageObject.transform.SetParent(parent, false);

            RectTransform rect = imageObject.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            if (anchorMin == anchorMax)
                rect.sizeDelta = size;

            Image image = imageObject.GetComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            image.preserveAspect = false;
            return image;
        }

        private Image CreateAnchoredImage(Transform parent, string objectName, Sprite sprite,
            Color color, Vector2 anchor, Vector2 size)
        {
            return CreateImage(parent, objectName, sprite, color, anchor, anchor, size);
        }

        private RectTransform CreateRect(Transform parent, string objectName,
            Vector2 anchorMin, Vector2 anchorMax)
        {
            GameObject rectObject = new GameObject(objectName, typeof(RectTransform));
            rectObject.transform.SetParent(parent, false);
            RectTransform rect = rectObject.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return rect;
        }

        private static void SetAlpha(Image image, float alpha)
        {
            if (image == null)
                return;

            Color color = image.color;
            color.a = Mathf.Clamp01(alpha);
            image.color = color;
        }
    }
}
