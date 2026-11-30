using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using TheLastGift.Audio;
using TheLastGift.Packing;

namespace TheLastGift.UI
{
    /// <summary>Presentation-only reaction levels; this enum never changes order rewards.</summary>
    public enum CustomerReactionTier
    {
        Disappointed,
        Standard,
        Delighted,
        Perfect
    }

    public sealed partial class LastGiftUIController : MonoBehaviour
    {
        public Action ConfirmPacking, Continue, StartGame, OpenWorkshop;
        public Action LeaveGameplay;
        public Func<WorkshopUpgradeType, bool> PurchaseWorkshopUpgrade;
        public Action<GiftWrappingSelection> ConfirmWrapping;
        public Action SecretWishShown;
        public Func<bool, int, int> AwardSecretWishBonus;

        private const string PackingMiniGameSceneName = "SampleScene";
        private static LastGiftUIController activeInstance;
        private Camera shopCamera;
        private bool packingMiniGameOpen;
        private GameObject wrappingRoot;
        private bool wrappingSubmitted;
        private GiftWrappingPaper selectedPaper;
        private GiftWrappingRibbon selectedRibbon;
        private GiftWrappingCard selectedCard;
        private GiftWrappingAnimationController wrappingAnimationController;
        private Text wrappingPreferenceLabel;
        private readonly Button[] wrappingPaperButtons = new Button[5];
        private readonly Button[] wrappingRibbonButtons = new Button[5];
        private readonly Button[] wrappingCardButtons = new Button[5];

        [Header("Настройки интерфейса")]
        [SerializeField, Range(1f, 1.8f)]
        [Tooltip("Общий размер шрифта игрового интерфейса. Увеличен для комфортного чтения.")]
        private float uiFontScale = 1.6f;

        [SerializeField, Range(1f, 1.2f)]
        [Tooltip("Минимальный масштаб текста перед учётом фактического разрешения экрана.")]
        private float minimumFontScale = 1.2f;

        [SerializeField]
        [Tooltip("Необязательно: собственный шрифт. Если поле пустое, используется встроенный шрифт Unity.")]
        private Font customFont;

        [SerializeField]
        [Tooltip("Неактивный дочерний объект пролога. Его копия формирует двускатную снежную крышу дома, как в финальной концовке.")]
        private RectTransform prologueHouseRoofPrefab;

        [Header("Сюжетные следы на снегу")]
        [SerializeField]
        [Tooltip("Частота появления, размер и перспектива следов Миши в прологе.")]
        private LastGiftSnowFootprintTrailSettings prologueSnowFootprints =
            LastGiftSnowFootprintTrailSettings.CreatePrologueDefaults();

        [SerializeField]
        [Tooltip("Частота появления, размер и перспектива следов в хорошей концовке.")]
        private LastGiftSnowFootprintTrailSettings goodEndingSnowFootprints =
            LastGiftSnowFootprintTrailSettings.CreateGoodEndingDefaults();

        [SerializeField]
        [Tooltip("Частота появления, размер и перспектива следов во второй концовке.")]
        private LastGiftSnowFootprintTrailSettings badEndingSnowFootprints =
            LastGiftSnowFootprintTrailSettings.CreateBadEndingDefaults();

        public LastGiftSnowFootprintTrailSettings PrologueSnowFootprints =>
            prologueSnowFootprints ?? LastGiftSnowFootprintTrailSettings.CreatePrologueDefaults();

        public LastGiftSnowFootprintTrailSettings GoodEndingSnowFootprints =>
            goodEndingSnowFootprints ?? LastGiftSnowFootprintTrailSettings.CreateGoodEndingDefaults();

        public LastGiftSnowFootprintTrailSettings BadEndingSnowFootprints =>
            badEndingSnowFootprints ?? LastGiftSnowFootprintTrailSettings.CreateBadEndingDefaults();

        private Canvas canvas;
        private Font font;
        private Texture2D christmasBackgroundTexture;
        private Sprite christmasBackground;
        private GameObject root;
        private LastGiftScreenAnimator screenAnimator;
        private LastGiftShopCatController shopCat;
        private Text feedback;
        private RectTransform packingRect;
        private Text packingHint;
        private int day = 1;
        private int coins = 0;
        private int reputation = 0;
        private int order = 1;
        private int placedGiftCount = 0;
        private readonly List<string> placedGiftNames = new List<string>();
        private bool tutorialShown = false;
        private bool secretWishAnswered;
        private bool introTransitionPending;
        private bool introCompleted;
        private bool workshopGarland;
        private bool workshopExtraShelf;
        private bool workshopPremiumWrapping;
        private Text workshopStatus;
        private Action workshopReturnAction;
        private int lastResultEarned;
        private int lastResultWrappingBonus;
        private int lastResultReputationBonus;
        private int lastResultUrgencyBonus;
        private int lastResultStartBalance;
        private string lastResultCustomerName = string.Empty;
        private CustomerReactionTier lastResultReactionTier = CustomerReactionTier.Standard;
        private int lastResultVisualBonus;
        private Text resultBalanceLabel;
        private Coroutine orderResultPresentationRoutine;
        private bool orderResultPresentationRunning;
        private bool lastResultCanOpenWorkshop;
        private OrderQueueEntry activeOrderQueueEntry;
        private Text activeUrgencyLabel;
        private readonly List<OrderQueueEntry> displayedQueueEntries = new List<OrderQueueEntry>();
        private readonly List<Text> displayedQueueWaitLabels = new List<Text>();
        private LastGiftDialogueAnimator storyDialogueAnimator;
        private Action storyDialogueContinue;
        private Coroutine storyDialogueInputRoutine;
        private static readonly string[] SortingEventGiftNames =
        {
            "МИШКА", "ПОДАРОК", "ЛЕДЕНЕЦ", "СНЕЖНЫЙ ШАР"
        };

        private static readonly string[] SortingEventTargetNames =
        {
            "ОБЪЯТИЯ", "ПОД ЁЛКУ", "СЛАДОСТИ", "ЗИМНЕЕ ЧУДО"
        };

        private readonly RectTransform[] sortingEventTargets = new RectTransform[4];
        private readonly GameObject[] sortingEventCards = new GameObject[4];
        private readonly bool[] sortingEventPlaced = new bool[4];
        private Text sortingEventStatus;
        private Text sortingEventTimer;
        private Coroutine sortingEventTimerRoutine;
        private Action sortingEventCompleted;
        private int sortingEventPlacedCount;
        private int sortingEventSecondsRemaining;
        private bool sortingEventSolved;
        private bool randomEventClosing;

        private sealed class CustomerOrderData
        {
            public readonly string CustomerName;
            public readonly string Wish;
            public readonly string[] RequiredGifts;
            public readonly GiftBoxSize BoxSize;
            public readonly GiftOrderDefinition Definition;
            public readonly bool SecretWishAssigned;
            public readonly bool HasValidSecretWishData;

            public CustomerOrderData(GiftOrderDefinition definition, bool secretWishAssigned, params string[] requiredGifts)
            {
                Definition = definition;
                CustomerName = definition.CustomerName;
                Wish = definition.CustomerWish;
                BoxSize = definition.BoxSize;
                RequiredGifts = requiredGifts;

                SecretWishAssigned = secretWishAssigned;
                SecretCustomerWishDefinition secretWish = definition.SecretWish;
                HasValidSecretWishData = secretWish != null
                    && !string.IsNullOrWhiteSpace(secretWish.Clue)
                    && secretWish.GiftOptions != null
                    && secretWish.GiftOptions.Count >= 2
                    && secretWish.GiftOptions.Count <= 3
                    && !string.IsNullOrWhiteSpace(secretWish.CorrectGiftName);
            }
        }

        private static readonly string[] AllGiftNames =
        {
            "МИШКА", "ПОДАРОК", "ЛЕДЕНЕЦ", "СНЕЖНЫЙ ШАР", "ШАРФ"
        };

        /// <summary>
        /// Shared by Gameplay and the editor smoke test: saved wish data alone never
        /// requests the question screen; this decision requires this run's assignment.
        /// </summary>
        public static bool DispatchGameplayScreen(
            bool secretWishAssigned,
            bool hasValidSecretWishData,
            bool secretWishAnswered,
            Action showSecretWishScreen,
            Action showRegularGameplayScreen)
        {
            bool shouldShowSecretWish = secretWishAssigned
                && hasValidSecretWishData
                && !secretWishAnswered;

            if (shouldShowSecretWish)
                showSecretWishScreen?.Invoke();
            else
                showRegularGameplayScreen?.Invoke();

            return shouldShowSecretWish;
        }

        private CustomerOrderData currentOrder;

        private Texture2D customerPortraitAtlas;
        private readonly Sprite[] customerPortraits = new Sprite[9];

        private readonly Color cream = new Color32(250, 239, 215, 255);
        private readonly Color paper = new Color32(255, 249, 235, 255);
        private readonly Color brown = new Color32(82, 52, 36, 255);
        private readonly Color wood = new Color32(125, 82, 52, 255);
        private readonly Color red = new Color32(159, 52, 48, 255);
        private readonly Color green = new Color32(48, 96, 65, 255);
        private readonly Color gold = new Color32(218, 166, 74, 255);
        private readonly Color paleBlue = new Color32(224, 239, 244, 255);

        private void Awake()
        {
            activeInstance = this;
            LastGiftLocalization.LanguageChanged -= HandleLanguageChanged;
            LastGiftLocalization.LanguageChanged += HandleLanguageChanged;
            EnsureCamera();
            LastGiftAudioManager.EnsureInstance();
            font = customFont != null
                ? customFont
                : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            LoadCustomerPortraits();
            christmasBackgroundTexture = LastGiftChristmasBackground.CreateTexture();
            christmasBackground = Sprite.Create(
                christmasBackgroundTexture,
                new Rect(0f, 0f, christmasBackgroundTexture.width, christmasBackgroundTexture.height),
                new Vector2(0.5f, 0.5f),
                100f);
            SetupCanvas();
            shopCat = new GameObject("Рыжий котик рождественской лавки", typeof(RectTransform))
                .AddComponent<LastGiftShopCatController>();
            shopCat.Initialize();
            InitializeDisplaySettings();
            MainMenu();
        }

        private void OnDestroy()
        {
            LastGiftLocalization.LanguageChanged -= HandleLanguageChanged;
            StopStoryDialogueInput();
            RestorePausedStateOnDestroy();

            if (sortingEventTimerRoutine != null)
                StopCoroutine(sortingEventTimerRoutine);

            if (christmasBackground != null)
                Destroy(christmasBackground);
            if (christmasBackgroundTexture != null)
                Destroy(christmasBackgroundTexture);
            for (int i = 0; i < customerPortraits.Length; i++)
            {
                if (customerPortraits[i] != null)
                    Destroy(customerPortraits[i]);
            }

            if (activeInstance == this)
                activeInstance = null;
        }

        // A Screen Space Overlay canvas can display without a camera, but the
        // Game view still reports "No cameras rendering". Supply a basic 2D
        // camera for scenes where the prototype UI was added to an empty scene.
        private void EnsureCamera()
        {
            Camera sceneCamera = Camera.main;
            if (sceneCamera == null)
                sceneCamera = FindFirstObjectByType<Camera>();

            if (sceneCamera != null)
            {
                sceneCamera.enabled = true;
                shopCamera = sceneCamera;
                return;
            }

            GameObject cameraObject = new GameObject("Main Camera", typeof(Camera));
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);

            Camera fallbackCamera = cameraObject.GetComponent<Camera>();
            fallbackCamera.clearFlags = CameraClearFlags.SolidColor;
            fallbackCamera.backgroundColor = new Color32(38, 29, 25, 255);
            fallbackCamera.orthographic = true;
            fallbackCamera.orthographicSize = 5f;
            fallbackCamera.nearClipPlane = 0.1f;
            fallbackCamera.farClipPlane = 1000f;
            fallbackCamera.depth = -10f;
            fallbackCamera.enabled = true;
            shopCamera = fallbackCamera;
        }

        private void LoadCustomerPortraits()
        {
            customerPortraitAtlas = Resources.Load<Texture2D>("LastGift/CustomerPortraits");
            if (customerPortraitAtlas == null)
            {
                Debug.LogWarning("Не найден набор портретов покупателей: Resources/LastGift/CustomerPortraits.jpg");
                return;
            }

            customerPortraitAtlas.filterMode = FilterMode.Bilinear;
            customerPortraitAtlas.wrapMode = TextureWrapMode.Clamp;

            int cellWidth = customerPortraitAtlas.width / 3;
            int cellHeight = customerPortraitAtlas.height / 3;
            for (int row = 0; row < 3; row++)
            {
                for (int column = 0; column < 3; column++)
                {
                    int portraitIndex = row * 3 + column;
                    int textureY = (2 - row) * cellHeight;
                    Rect portraitRect = new Rect(
                        column * cellWidth,
                        textureY,
                        cellWidth,
                        cellHeight);

                    customerPortraits[portraitIndex] = Sprite.Create(
                        customerPortraitAtlas,
                        portraitRect,
                        new Vector2(0.5f, 0.5f),
                        96f);
                    customerPortraits[portraitIndex].name = "Портрет покупателя " + (portraitIndex + 1);
                }
            }
        }

        private Sprite GetCurrentCustomerPortrait()
        {
            return currentOrder == null
                ? null
                : GetCustomerPortrait(currentOrder.CustomerName);
        }

        private Sprite GetCustomerPortrait(string customerName)
        {
            if (string.IsNullOrWhiteSpace(customerName) || customerPortraits.Length == 0)
                return null;

            // Match each campaign customer to the correct person in the portrait atlas.
            // Indices use the atlas order: left-to-right, top-to-bottom.
            int portraitIndex;
            switch (customerName.Trim().ToUpperInvariant())
            {
                case "ЭММА": portraitIndex = 0; break;   // young woman
                case "НОЙ": portraitIndex = 1; break;    // young man with glasses
                case "ОЛИВЕР": portraitIndex = 3; break; // man in green
                case "ИТАН": portraitIndex = 5; break;   // man with winter scarf
                case "ЛИЛИ": portraitIndex = 2; break;   // woman with white hair
                case "МИЯ": portraitIndex = 4; break;    // blonde young woman
                case "АВА": portraitIndex = 6; break;    // red-haired woman
                case "ФРЕЯ": portraitIndex = 8; break;   // woman in cream sweater
                case "ТЕО": portraitIndex = 7; break;    // young man in red sweater
                case "МИША": portraitIndex = 7; break;   // use the closest existing youthful male portrait
                default:
                    // Keep a deterministic fallback for any future customer.
                    portraitIndex = ((Mathf.Max(1, day) - 1) * 3
                        + (Mathf.Max(1, order) - 1)) % customerPortraits.Length;
                    break;
            }

            return customerPortraits[portraitIndex];
        }

        private void SetupCanvas()
        {
            canvas = GetComponentInChildren<Canvas>();
            if (canvas == null)
            {
                GameObject canvasObject = new GameObject(
                    "LastGift Canvas",
                    typeof(RectTransform),
                    typeof(Canvas),
                    typeof(CanvasScaler),
                    typeof(GraphicRaycaster));

                canvasObject.transform.SetParent(transform, false);
                canvas = canvasObject.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 10;

                CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                scaler.matchWidthOrHeight = 0.5f;
            }

            EventSystem eventSystem = FindFirstObjectByType<EventSystem>();
            if (eventSystem == null)
            {
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            }
            else if (!eventSystem.GetComponent<BaseInputModule>())
            {
                eventSystem.gameObject.AddComponent<StandaloneInputModule>();
            }
        }

        private void Build(string screenName)
        {
            if (orderResultPresentationRoutine != null)
                StopCoroutine(orderResultPresentationRoutine);
            orderResultPresentationRoutine = null;
            orderResultPresentationRunning = false;
            resultBalanceLabel = null;

            activeUrgencyLabel = null;
            storyDialogueContinue = null;
            StopStoryDialogueInput();
            if (storyDialogueAnimator != null)
            {
                Destroy(storyDialogueAnimator);
                storyDialogueAnimator = null;
            }

            GameObject previousRoot = root;
            GameObject previousWrappingRoot = wrappingRoot;
            wrappingRoot = null;

            root = new GameObject(screenName, typeof(RectTransform));
            root.transform.SetParent(canvas.transform, false);
            // Reparent the existing cat before the old screen root is destroyed.
            // Its rig and current idle animation continue running across this rebuild.
            if (shopCat != null)
                shopCat.SetScreenRoot(root.transform, screenName);

            RectTransform rootRect = root.GetComponent<RectTransform>();
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = Vector2.zero;
            rootRect.offsetMax = Vector2.zero;

            screenAnimator = null;
            if (screenName == "Главное меню")
                screenAnimator = root.AddComponent<LastGiftScreenAnimator>();

            GameObject outgoingRoot = previousWrappingRoot != null
                ? previousWrappingRoot
                : previousRoot;
            if (previousWrappingRoot != null && previousRoot != null
                && previousRoot != previousWrappingRoot)
                Destroy(previousRoot);

            LastGiftGlobalUIAnimator.Attach(root).PlayScreenTransition(outgoingRoot);

            Image background = ImageAt(
                root.transform,
                "Рождественский фон мастерской",
                Vector2.zero,
                Vector2.one,
                christmasBackground,
                Color.white);

            if (background == null)
                Panel(root.transform, "Фон", Vector2.zero, Vector2.one, cream);
            else
                background.transform.SetAsFirstSibling();

            LastGiftShopAtmosphere.AttachToScreen(root.transform);

            // A slim wooden frame keeps the art visible while preserving a
            // clear edge around the customer, packing and gift panels.
            Panel(root.transform, "Рамка — верх", new Vector2(0f, 0.986f), new Vector2(1f, 1f), wood);
            Panel(root.transform, "Рамка — низ", new Vector2(0f, 0f), new Vector2(1f, 0.014f), wood);
            Panel(root.transform, "Рамка — слева", new Vector2(0f, 0.014f), new Vector2(0.012f, 0.986f), wood);
            Panel(root.transform, "Рамка — справа", new Vector2(0.988f, 0.014f), new Vector2(1f, 0.986f), wood);

            Label("❄     ✦     ❅     ✦     ❄     ✦     ❅     ✦     ❄", 20, red,
                new Vector2(0.02f, 0.925f), new Vector2(0.98f, 0.985f), TextAnchor.MiddleCenter);
            Label("✦     ❅     ✦     ❄     ✦     ❅     ✦     ❄", 18, green,
                new Vector2(0.02f, 0.025f), new Vector2(0.98f, 0.075f), TextAnchor.MiddleCenter);
        }

        public void NotifyShopCatCustomerArrived()
        {
            if (shopCat != null)
                shopCat.ReactToCustomerArrival();
        }

        public void NotifyShopCatOrderCompleted(CustomerReactionTier reactionTier)
        {
            if (shopCat != null)
                shopCat.ReactToCompletedOrder(
                    reactionTier == CustomerReactionTier.Delighted
                    || reactionTier == CustomerReactionTier.Perfect);
        }

        public void SetShopCatEndingPresentation(bool goodEnding, Transform endingParent)
        {
            if (shopCat != null)
                shopCat.SetEndingPresentation(goodEnding, endingParent);
        }

        public void NotifyShopCatEndingMoment()
        {
            if (shopCat != null)
                shopCat.ReactToHappyEndingMoment();
        }

        public void RestoreShopCatToShop()
        {
            if (shopCat != null && root != null)
                shopCat.RestoreToShop(root.transform, root.name);
        }

        public void MainMenu()
        {
            LastGiftAudioManager.PlayMusic(LastGiftMusicTheme.MainMenu);
            Build("Главное меню");
            RectTransform menuCard = Card(
                "Добро пожаловать в «Последний подарок»",
                "Добро пожаловать в маленькую рождественскую лавку!\nСобирай подарки по пожеланиям покупателей.\nЗа выполненные заказы получай монеты.\nВыбирай подарки и перетаскивай их в коробку мышью.",
                true);

            ButtonAt("НАЧАТЬ ИГРУ", green,
                () => TransitionFromMainMenu(BeginGameFromMenu),
                new Vector2(0.25f, 0.18f), new Vector2(0.49f, 0.275f));

            ButtonAt("НАСТРОЙКИ", wood,
                () => TransitionFromMainMenu(SettingsMenu),
                new Vector2(0.51f, 0.18f), new Vector2(0.75f, 0.275f));

            ButtonAt("ВЫЙТИ", wood,
                () => TransitionFromMainMenu(Application.Quit),
                new Vector2(0.41f, 0.085f), new Vector2(0.59f, 0.16f));

            Text menuTitle = null;
            Text[] menuTexts = menuCard.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < menuTexts.Length; i++)
            {
                if (menuTexts[i].text == "Добро пожаловать в «Последний подарок»")
                {
                    menuTitle = menuTexts[i];
                    break;
                }
            }

            if (screenAnimator != null)
                screenAnimator.PlayMainMenu(menuTitle, root.GetComponentsInChildren<Button>(true));
        }

        private void TransitionFromMainMenu(Action action)
        {
            if (screenAnimator != null)
                screenAnimator.TransitionOut(action);
            else
                action?.Invoke();
        }

        private void BeginGameFromMenu()
        {
            if (introTransitionPending)
                return;

            // Once completed or skipped, returning to the menu must not replay the intro.
            if (introCompleted)
            {
                ContinueStartGameFlow();
                return;
            }

            introTransitionPending = true;
            bool started = LastGiftIntroController.TryPlay(() =>
            {
                introTransitionPending = false;
                introCompleted = true;
                ContinueStartGameFlow();
            }, prologueHouseRoofPrefab, PrologueSnowFootprints);

            if (!started)
                introTransitionPending = false;
        }

        private void ContinueStartGameFlow()
        {
            if (!tutorialShown)
            {
                ShowTutorial();
                return;
            }

            if (StartGame != null) StartGame.Invoke();
            else Gameplay();
        }

        private void SettingsMenu()
        {
            LastGiftAudioManager.EnsureInstance();
            Build("Настройки");
            BuildSettingsPanel(root.transform, MainMenu, "НАЗАД В МЕНЮ");
        }

        public void ShowTutorial()
        {
            Build("Обучение");
            Card(
                "Как играть",
                "1. ЗАКАЗ: слева читай пожелание и список подарков. Перетаскивай нужные предметы с полки справа в коробку по центру.\n\n" +
                "2. ОЧЕРЕДЬ: после заказа выбери следующего покупателя. В очереди бывает до трёх заказов. У срочного заказа есть таймер бонуса: если время выйдет, пропадёт только бонус, а не сам заказ.\n\n" +
                "3. ТАЙНОЕ ЖЕЛАНИЕ: иногда нужно угадать подходящий подарок по подсказке покупателя. Верный ответ приносит монеты; ошибка не мешает выполнить заказ.\n\n" +
                "4. ГОЛОВОЛОМКА 4×4: открой её отдельной кнопкой, размести детали в клетках и поворачивай правой кнопкой мыши, клавишей R или пробелом. После решения появится короткая проверка качества.\n\n" +
                "5. ОФОРМЛЕНИЕ: когда коробка готова, нажми «ПРОВЕРИТЬ ЗАКАЗ», затем выбери бумагу, ленту и открытку. Совпадение с 2 из 3 предпочтений покупателя даёт бонус, все 3 — репутацию. Некоторые события могут временно требовать все три совпадения.\n\n" +
                "6. ПРОВЕРКА КАЧЕСТВА: поправь ленту, прикрепи открытку или заклей отмеченное место. Есть таймер и кнопка «ПРОПУСТИТЬ»; основная награда за заказ сохранится.\n\n" +
                "7. СОБЫТИЯ И УЛУЧШЕНИЯ: между заказами иногда появляются сюрпризы и задания — например, нужно рассортировать перепутанные подарки. Читай условия на карточке. Монеты можно тратить на улучшения мастерской.\n\n" +
                "8. ПАУЗА И НАСТРОЙКИ: нажми ESC во время игры. В меню паузы можно продолжить, вернуться в меню или настроить общую громкость, музыку, эффекты и параметры экрана.");

            ButtonAt("ПОНЯТНО, НАЧИНАЕМ!", green, () =>
            {
                tutorialShown = true;
                if (StartGame != null) StartGame.Invoke();
                else Gameplay();
            }, new Vector2(0.27f, 0.085f), new Vector2(0.73f, 0.19f));
        }

        public void Gameplay()
        {
            if (currentOrder == null)
            {
                SetStatus("Не удалось загрузить заказ. Вернись в меню и начни игру заново.", false);
                return;
            }

            LastGiftAudioManager.PlayMusic(LastGiftMusicTheme.Workshop);

            bool showSecretWish = DispatchGameplayScreen(
                currentOrder.SecretWishAssigned,
                currentOrder.HasValidSecretWishData,
                secretWishAnswered,
                ShowSecretWish,
                BuildGameplayScreen);

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Debug.Log(
                $"[SecretWishFlow] Gameplay decision for {currentOrder.CustomerName}: " +
                $"assigned={currentOrder.SecretWishAssigned}, answered={secretWishAnswered}, " +
                $"showSecretWish={showSecretWish}.",
                this);
#endif
        }

        public void ShowOrderQueue(IReadOnlyList<OrderQueueEntry> entries,
            Action<GiftOrderDefinition> onSelectOrder)
        {
            Build("Очередь покупателей");
            displayedQueueEntries.Clear();
            displayedQueueWaitLabels.Clear();

            FestiveHeader(root.transform, "Заголовок очереди",
                "ПОКУПАТЕЛИ ОЖИДАЮТ", new Vector2(0.12f, 0.83f),
                new Vector2(0.88f, 0.93f), red, 27);
            FestivePanel(root.transform, "Подложка описания очереди",
                new Vector2(0.06f, 0.665f), new Vector2(0.94f, 0.82f), cream);
            Label("В мастерской ждут рождественские заказы", 23, brown,
                new Vector2(0.10f, 0.755f), new Vector2(0.90f, 0.81f), TextAnchor.MiddleCenter);
            Label("Выбери, какой заказ выполнять следующим.\nОстальные останутся в очереди.",
                19, brown, new Vector2(0.09f, 0.67f), new Vector2(0.91f, 0.755f),
                TextAnchor.MiddleCenter);

            if (entries == null || entries.Count == 0)
            {
                FestivePanel(root.transform, "Пустая очередь",
                    new Vector2(0.23f, 0.32f), new Vector2(0.77f, 0.64f), paper);
                Label("Сейчас покупателей нет. Новые заказы появятся здесь.",
                    22, brown, new Vector2(0.27f, 0.38f), new Vector2(0.73f, 0.58f),
                    TextAnchor.MiddleCenter);
                return;
            }

            int count = Mathf.Min(entries.Count, 3);
            float cardWidth = count == 1 ? 0.46f : count == 2 ? 0.39f : 0.285f;
            float cardGap = count == 1 ? 0f : count == 2 ? 0.055f : 0.022f;
            float totalWidth = count * cardWidth + (count - 1) * cardGap;
            float startX = (1f - totalWidth) * 0.5f;

            for (int i = 0; i < count; i++)
            {
                OrderQueueEntry entry = entries[i];
                if (entry == null || entry.Order == null)
                    continue;

                float x = startX + i * (cardWidth + cardGap);
                CreateOrderQueueCard(entry, x, cardWidth, onSelectOrder);
            }

            FestivePanel(root.transform, "Подложка подсказки о срочности",
                new Vector2(0.06f, 0.085f), new Vector2(0.94f, 0.175f), cream);
            Label("ЗАКАЗ НЕ ПРОПАДЁТ, ДАЖЕ ЕСЛИ БОНУС ЗА СРОЧНОСТЬ УЖЕ НЕДОСТУПЕН.",
                16, new Color32(29, 78, 50, 255),
                new Vector2(0.08f, 0.095f), new Vector2(0.92f, 0.165f),
                TextAnchor.MiddleCenter);
        }

        private void CreateOrderQueueCard(OrderQueueEntry entry, float left, float width,
            Action<GiftOrderDefinition> onSelectOrder)
        {
            GameObject card = new GameObject("Карточка заказа — " + entry.Order.CustomerName,
                typeof(RectTransform), typeof(Image), typeof(Button));
            card.transform.SetParent(root.transform, false);

            RectTransform rect = card.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(left, 0.195f);
            rect.anchorMax = new Vector2(left + width, 0.64f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            Image background = card.GetComponent<Image>();
            background.color = entry.IsUrgent ? new Color32(255, 242, 226, 255) : paper;

            Button button = card.GetComponent<Button>();
            LastGiftButtonHover.Attach(button);
            ColorBlock colors = button.colors;
            colors.normalColor = background.color;
            colors.highlightedColor = Color.Lerp(background.color, Color.white, 0.16f);
            colors.pressedColor = Color.Lerp(background.color, gold, 0.18f);
            colors.selectedColor = Color.Lerp(background.color, Color.white, 0.12f);
            button.colors = colors;
            button.onClick.AddListener(() => onSelectOrder?.Invoke(entry.Order));
            AddGoldOutline(card, 2.5f);

            FestivePanel(card.transform, "Праздничная рамка карточки",
                Vector2.zero, Vector2.one, paper);

            Sprite customerPortrait = GetCustomerPortrait(entry.Order.CustomerName);
            Sprite giftSprite = entry.Order.GiftNames != null && entry.Order.GiftNames.Count > 0
                ? GetGiftSprite(entry.Order.GiftNames[0]) : null;
            if (customerPortrait != null)
            {
                ImageAt(card.transform, "Портрет покупателя",
                    new Vector2(0.055f, 0.735f), new Vector2(0.27f, 0.96f),
                    customerPortrait, Color.white);
            }
            else if (giftSprite != null)
            {
                ImageAt(card.transform, "Иконка подарка",
                    new Vector2(0.055f, 0.735f), new Vector2(0.27f, 0.96f),
                    giftSprite, Color.white);
            }
            else
            {
                ChildLabel(card.transform, "✦", 38, red,
                    new Vector2(0.055f, 0.735f), new Vector2(0.27f, 0.96f),
                    TextAnchor.MiddleCenter);
            }

            ChildLabel(card.transform, entry.Order.CustomerName, 21, brown,
                new Vector2(0.29f, 0.79f), new Vector2(0.95f, 0.94f),
                TextAnchor.MiddleCenter);

            string giftCaption = "ПОДАРОК";
            if (entry.Order.GiftNames != null && entry.Order.GiftNames.Count > 0)
            {
                giftCaption = GetGiftDisplayName(entry.Order.GiftNames[0]).ToUpperInvariant();
                if (entry.Order.GiftNames.Count > 1)
                    giftCaption += " +" + (entry.Order.GiftNames.Count - 1);
            }
            ChildLabel(card.transform, giftCaption, 17, green,
                new Vector2(0.07f, 0.68f), new Vector2(0.93f, 0.755f),
                TextAnchor.MiddleCenter);

            Color priorityColor = entry.IsUrgent ? red : green;
            Panel(card.transform, entry.IsUrgent ? "Срочная метка" : "Обычная метка",
                new Vector2(0.12f, 0.585f), new Vector2(0.88f, 0.66f), priorityColor);
            ChildLabel(card.transform, entry.IsUrgent ? "СРОЧНО" : "ОБЫЧНЫЙ ЗАКАЗ",
                16, paper, new Vector2(0.13f, 0.59f), new Vector2(0.87f, 0.655f),
                TextAnchor.MiddleCenter);

            ChildLabel(card.transform, entry.Order.CustomerWish, 16, brown,
                new Vector2(0.08f, 0.365f), new Vector2(0.92f, 0.565f),
                TextAnchor.MiddleCenter);

            Text waitLabel = ChildLabel(card.transform, FormatQueueWaitLabel(entry),
                15, entry.IsUrgent ? red : green,
                new Vector2(0.07f, 0.245f), new Vector2(0.93f, 0.34f),
                TextAnchor.MiddleCenter);
            displayedQueueEntries.Add(entry);
            displayedQueueWaitLabels.Add(waitLabel);

            ChildLabel(card.transform, "ВЫБРАТЬ ЗАКАЗ", 17, gold,
                new Vector2(0.08f, 0.065f), new Vector2(0.92f, 0.17f),
                TextAnchor.MiddleCenter);

            StartCoroutine(Pop(card.transform));
        }

        private string FormatQueueWaitLabel(OrderQueueEntry entry)
        {
            if (entry.IsUrgent)
            {
                if (entry.UrgencyBonusAvailable)
                    return "БОНУС +" + entry.UrgencyBonusCoins + " • ЕЩЁ "
                        + FormatQueueTime(entry.UrgencySecondsRemaining);
                return "БОНУС ЗА СРОЧНОСТЬ УЖЕ НЕДОСТУПЕН";
            }

            return "ОЖИДАНИЕ " + FormatQueueTime(entry.WaitedSeconds);
        }

        private static string FormatQueueTime(float seconds)
        {
            int totalSeconds = Mathf.Max(0, Mathf.CeilToInt(seconds));
            return (totalSeconds / 60).ToString("00") + ":" + (totalSeconds % 60).ToString("00");
        }

        public void UpdateOrderQueueWaitTimes(IReadOnlyList<OrderQueueEntry> entries)
        {
            if (entries == null)
                return;

            for (int i = 0; i < displayedQueueEntries.Count; i++)
            {
                OrderQueueEntry displayedEntry = displayedQueueEntries[i];
                Text label = displayedQueueWaitLabels[i];
                if (displayedEntry == null || label == null)
                    continue;

                for (int j = 0; j < entries.Count; j++)
                {
                    if (entries[j] != displayedEntry)
                        continue;

                    label.text = LastGiftLocalization.Tr(FormatQueueWaitLabel(displayedEntry));
                    label.color = displayedEntry.IsUrgent
                        ? (displayedEntry.UrgencyBonusAvailable ? red : brown)
                        : green;
                    break;
                }
            }
        }

        public void SetActiveOrderQueueEntry(OrderQueueEntry entry)
        {
            activeOrderQueueEntry = entry;
            UpdateActiveOrderQueueWaitTime(entry);
        }

        public void UpdateActiveOrderQueueWaitTime(OrderQueueEntry entry)
        {
            if (activeUrgencyLabel == null || entry == null || !entry.IsUrgent)
                return;

            activeUrgencyLabel.text = LastGiftLocalization.Tr(entry.UrgencyBonusAvailable
                ? "СРОЧНО • +" + entry.UrgencyBonusCoins + " • "
                    + FormatQueueTime(entry.UrgencySecondsRemaining)
                : "СРОЧНО • БОНУС УТРАЧЕН");
            activeUrgencyLabel.color = entry.UrgencyBonusAvailable ? paper : cream;
        }

        private void BuildGameplayScreen()
        {
            Build("Игровой экран");
            placedGiftCount = 0;
            placedGiftNames.Clear();

            FestivePanel(root.transform, "Верхняя праздничная панель",
                new Vector2(0.02f, 0.875f), new Vector2(0.98f, 0.925f), wood);
            Label(workshopGarland ? "✦ ПОСЛЕДНИЙ ПОДАРОК ✦" : "ПОСЛЕДНИЙ ПОДАРОК ✦", 25, cream,
                new Vector2(0.035f, 0.875f), new Vector2(0.34f, 0.925f), TextAnchor.MiddleLeft);
            Label("ДЕНЬ " + day, 21, cream,
                new Vector2(0.37f, 0.875f), new Vector2(0.51f, 0.925f), TextAnchor.MiddleCenter);
            Label("✦ " + coins, 21, gold,
                new Vector2(0.54f, 0.875f), new Vector2(0.65f, 0.925f), TextAnchor.MiddleCenter);
            Label("РЕП. " + reputation, 18, gold,
                new Vector2(0.66f, 0.875f), new Vector2(0.78f, 0.925f), TextAnchor.MiddleCenter);
            Label("ЗАКАЗ №" + order.ToString("00"), 21, cream,
                new Vector2(0.80f, 0.875f), new Vector2(0.96f, 0.925f), TextAnchor.MiddleRight);

            BuildCustomerPanel();
            BuildPackingArea();
            BuildGiftShelf();

            ButtonAt("ГОЛОВОЛОМКА 4×4", gold, OpenPackingMiniGame,
                new Vector2(0.045f, 0.215f), new Vector2(0.245f, 0.27f));

            FestivePanel(root.transform, "Подложка подсказки игроку",
                new Vector2(0.275f, 0.172f), new Vector2(0.725f, 0.242f), cream);
            feedback = Label("Перетащи подарки с правой полки в коробку по центру.",
                18, brown, new Vector2(0.285f, 0.18f), new Vector2(0.715f, 0.235f), TextAnchor.MiddleCenter);

            ButtonAt("В МЕНЮ", wood, LeaveGameplayToMenu,
                new Vector2(0.035f, 0.075f), new Vector2(0.19f, 0.145f));

            ButtonAt("ПРОВЕРИТЬ ЗАКАЗ", green, CheckOrder,
                new Vector2(0.405f, 0.065f), new Vector2(0.665f, 0.155f));

            ButtonAt("ОЧИСТИТЬ КОРОБКУ", red, ClearPackingBox,
                new Vector2(0.70f, 0.075f), new Vector2(0.965f, 0.145f));
        }

        private void ShowSecretWish()
        {
            if (currentOrder == null)
                return;

            if (!currentOrder.SecretWishAssigned || !currentOrder.HasValidSecretWishData)
            {
                Debug.LogError(
                    $"[SecretWishFlow] Refusing to show an unassigned or invalid wish for {currentOrder.CustomerName}.",
                    this);
                secretWishAnswered = true;
                BuildGameplayScreen();
                return;
            }

            SecretCustomerWishDefinition wish = currentOrder.Definition.SecretWish;
            Debug.Log($"[SecretWishFlow] ShowSecretWish invoked for {currentOrder.CustomerName}.", this);
            Build("Тайное желание покупателя");
            FestivePanel(root.transform, "Праздничная карточка тайного желания",
                new Vector2(0.10f, 0.14f), new Vector2(0.90f, 0.90f), paper);

            FestiveHeader(root.transform, "Лента тайного желания", "ТАЙНОЕ ЖЕЛАНИЕ ПОКУПАТЕЛЯ",
                new Vector2(0.14f, 0.785f), new Vector2(0.86f, 0.895f), red, 24);
            Panel(root.transform, "Рамка портрета",
                new Vector2(0.17f, 0.55f), new Vector2(0.30f, 0.74f), gold);

            Sprite portrait = GetCurrentCustomerPortrait();
            if (portrait != null)
                ImageAt(root.transform, "Портрет покупателя",
                    new Vector2(0.175f, 0.555f), new Vector2(0.295f, 0.735f), portrait, Color.white);
            else
                Label("☺", 64, red,
                    new Vector2(0.17f, 0.55f), new Vector2(0.30f, 0.74f), TextAnchor.MiddleCenter);

            Label(currentOrder.CustomerName, 19, brown,
                new Vector2(0.15f, 0.49f), new Vector2(0.32f, 0.55f), TextAnchor.MiddleCenter);
            FestivePanel(root.transform, "Праздничная карточка реплики покупателя",
                new Vector2(0.34f, 0.55f), new Vector2(0.83f, 0.74f), cream);
            Label("«" + wish.Clue + "»", 24, brown,
                new Vector2(0.36f, 0.56f), new Vector2(0.81f, 0.73f), TextAnchor.MiddleCenter);
            Label("Какой подарок подойдёт этому человеку?", 23, green,
                new Vector2(0.18f, 0.41f), new Vector2(0.82f, 0.49f), TextAnchor.MiddleCenter);

            float totalWidth = 0.72f;
            float gap = 0.025f;
            float optionWidth = (totalWidth - gap * (wish.GiftOptions.Count - 1)) / wish.GiftOptions.Count;
            float startX = (1f - totalWidth) * 0.5f;
            for (int i = 0; i < wish.GiftOptions.Count; i++)
            {
                float x = startX + i * (optionWidth + gap);
                AddSecretWishOption(wish.GiftOptions[i],
                    new Vector2(x, 0.22f), new Vector2(x + optionWidth, 0.40f));
            }

            Label("За правильный ответ: +" + wish.BonusCoins + " монет",
                17, wood, new Vector2(0.20f, 0.14f), new Vector2(0.80f, 0.21f), TextAnchor.MiddleCenter);

            // The progression manager records that this exact order's assigned clue was displayed.
            SecretWishShown?.Invoke();
        }

        private void AddSecretWishOption(string giftName, Vector2 min, Vector2 max)
        {
            string displayName = GetGiftDisplayName(giftName);
            GameObject optionObject = new GameObject("Вариант подарка " + displayName,
                typeof(RectTransform), typeof(Image), typeof(Button));
            optionObject.transform.SetParent(root.transform, false);

            RectTransform rect = optionObject.GetComponent<RectTransform>();
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            Image background = optionObject.GetComponent<Image>();
            background.color = paleBlue;
            background.raycastTarget = true;
            AddGoldOutline(optionObject, 2.5f);

            Button button = optionObject.GetComponent<Button>();
            LastGiftButtonHover.Attach(button);
            button.targetGraphic = background;
            ColorBlock colors = button.colors;
            colors.normalColor = paleBlue;
            colors.highlightedColor = Color.Lerp(paleBlue, Color.white, 0.2f);
            colors.pressedColor = Color.Lerp(paleBlue, gold, 0.25f);
            colors.selectedColor = Color.Lerp(paleBlue, gold, 0.15f);
            button.colors = colors;
            button.onClick.AddListener(() => SelectSecretWish(giftName));

            Image icon = ImageAt(optionObject.transform, "Иконка варианта",
                new Vector2(0.16f, 0.29f), new Vector2(0.84f, 0.92f),
                GetGiftSprite(giftName), Color.white);
            ChildLabel(optionObject.transform, displayName, 16, brown,
                new Vector2(0.04f, icon != null ? 0.04f : 0.04f),
                new Vector2(0.96f, icon != null ? 0.30f : 0.96f), TextAnchor.MiddleCenter);
        }

        private void SelectSecretWish(string selectedGift)
        {
            if (currentOrder == null || !currentOrder.SecretWishAssigned
                || !currentOrder.HasValidSecretWishData || secretWishAnswered)
                return;

            secretWishAnswered = true;
            SecretCustomerWishDefinition wish = currentOrder.Definition.SecretWish;
            bool correct = string.Equals(selectedGift, wish.CorrectGiftName,
                StringComparison.OrdinalIgnoreCase);

            int awarded = AwardSecretWishBonus != null
                ? AwardSecretWishBonus(correct, wish.BonusCoins)
                : 0;
            ShowSecretWishResult(correct, awarded);
        }

        private void ShowSecretWishResult(bool correct, int awarded)
        {
            Build(correct ? "Угаданное желание" : "Ответ на тайное желание");
            string body = correct
                ? "Верно! Покупатель будет очень рад такому подарку."
                : "Похоже, этот подарок не совсем подходит. Ничего страшного — заказ остаётся в силе, и ты всё равно можешь собрать коробку.";

            if (correct && awarded > 0)
                body += "\n\n+" + awarded + " МОНЕТ ✦";

            Card(correct ? "Отличный выбор!" : "Попробуем другой подарок в следующий раз", body);
            ButtonAt("ПЕРЕЙТИ К СБОРКЕ КОРОБКИ", green, Gameplay,
                new Vector2(0.27f, 0.085f), new Vector2(0.73f, 0.19f));
        }

        /// <summary>Opens gift wrapping after the existing exact-content validation has passed.</summary>
        public void ShowGiftWrappingScreen()
        {
            GiftWrappingSelection fallback = currentOrder != null && currentOrder.Definition != null
                ? new GiftWrappingSelection(
                    currentOrder.Definition.PreferredWrappingPaper,
                    currentOrder.Definition.PreferredWrappingRibbon,
                    currentOrder.Definition.PreferredWrappingCard)
                : new GiftWrappingSelection(GiftWrappingPaper.Blue, GiftWrappingRibbon.ThinBlue, GiftWrappingCard.WarmWishes);

            if (root == null || canvas == null || currentOrder == null)
            {
                Debug.LogWarning("Экран оформления недоступен. Заказ будет завершён без блокировки.", this);
                ConfirmWrapping?.Invoke(fallback);
                return;
            }

            // Start from neutral choices for every order; customer preferences are shown as a hint.
            selectedPaper = workshopPremiumWrapping ? GiftWrappingPaper.Gold : GiftWrappingPaper.Blue;
            selectedRibbon = workshopPremiumWrapping ? GiftWrappingRibbon.BigGold : GiftWrappingRibbon.ThinBlue;
            selectedCard = GiftWrappingCard.MerryChristmas;
            wrappingSubmitted = false;
            wrappingAnimationController = null;
            Array.Clear(wrappingPaperButtons, 0, wrappingPaperButtons.Length);
            Array.Clear(wrappingRibbonButtons, 0, wrappingRibbonButtons.Length);
            Array.Clear(wrappingCardButtons, 0, wrappingCardButtons.Length);
            CreateWrappingScreen(GiftWrappingAnimationController.AnimationStage.Opening);
        }

        private void CreateWrappingScreen(GiftWrappingAnimationController.AnimationStage stage)
        {
            GameObject previousWrappingRoot = wrappingRoot;
            wrappingRoot = new GameObject("Экран оформления подарка", typeof(RectTransform));
            wrappingRoot.transform.SetParent(canvas.transform, false);

            RectTransform screenRect = wrappingRoot.GetComponent<RectTransform>();
            screenRect.anchorMin = Vector2.zero;
            screenRect.anchorMax = Vector2.one;
            screenRect.offsetMin = Vector2.zero;
            screenRect.offsetMax = Vector2.zero;

            LastGiftGlobalUIAnimator wrappingAnimator =
                LastGiftGlobalUIAnimator.Attach(wrappingRoot);
            if (previousWrappingRoot != null)
                wrappingAnimator.PlayScreenTransition(previousWrappingRoot);
            else if (root != null && root.activeSelf)
                wrappingAnimator.PlayScreenTransition(root, false, true);
            else
                wrappingAnimator.PlayScreenTransition(null);

            Panel(wrappingRoot.transform, "Затемнение", Vector2.zero, Vector2.one,
                new Color(0.035f, 0.075f, 0.12f, 0.92f));
            FestivePanel(wrappingRoot.transform, "Большая праздничная панель оформления",
                new Vector2(0.035f, 0.055f), new Vector2(0.965f, 0.945f), paper);

            FestiveHeader(wrappingRoot.transform, "Лента оформления подарка", "УКРАШЕНИЕ ПОДАРКА",
                new Vector2(0.08f, 0.855f), new Vector2(0.92f, 0.935f), red, 30);

            string hint = GetCurrentWrappingHint();
            FestivePanel(wrappingRoot.transform, "Карточка пожелания покупателя",
                new Vector2(0.065f, 0.778f), new Vector2(0.635f, 0.852f), cream);
            wrappingPreferenceLabel = CreateText(wrappingRoot.transform,
                LastGiftLocalization.Tr(currentOrder.CustomerName) + ": " + hint, 20, brown,
                new Vector2(0.075f, 0.785f), new Vector2(0.625f, 0.85f), TextAnchor.MiddleCenter, Vector2.zero);

            FestiveHeader(wrappingRoot.transform, "Заголовок выбора бумаги", "УПАКОВОЧНАЯ БУМАГА",
                new Vector2(0.07f, 0.705f), new Vector2(0.635f, 0.76f), green, 15, false);
            GiftWrappingPaper[] papers = {
                GiftWrappingPaper.Red, GiftWrappingPaper.Green, GiftWrappingPaper.Blue,
                GiftWrappingPaper.Gold, GiftWrappingPaper.Blush
            };
            string[] paperNames = { "КРАСНАЯ", "ЗЕЛЁНАЯ", "СИНЯЯ", "ЗОЛОТАЯ", "РОЗОВАЯ" };
            for (int i = 0; i < papers.Length; i++)
            {
                GiftWrappingPaper option = papers[i];
                float left = 0.07f + i * 0.114f;
                wrappingPaperButtons[i] = CreateWrappingOptionButton(wrappingRoot.transform, paperNames[i], GetWrappingPaperColor(option),
                    new Vector2(left, 0.605f), new Vector2(left + 0.108f, 0.695f),
                    selectedPaper == option, () => { selectedPaper = option; RefreshWrappingScreen(GiftWrappingAnimationController.AnimationStage.Paper); });
            }

            FestiveHeader(wrappingRoot.transform, "Заголовок выбора ленты", "ЛЕНТА И СТИЛЬ",
                new Vector2(0.07f, 0.505f), new Vector2(0.635f, 0.56f), red, 15, false);
            GiftWrappingRibbon[] ribbons = {
                GiftWrappingRibbon.BigRed, GiftWrappingRibbon.BigGold, GiftWrappingRibbon.ClassicGreen,
                GiftWrappingRibbon.ThinBlue, GiftWrappingRibbon.SoftPink
            };
            string[] ribbonNames = {
                "БОЛЬШАЯ\nКРАСНАЯ", "БОЛЬШАЯ\nЗОЛОТАЯ", "ЗЕЛЁНАЯ\nКЛАССИЧЕСКАЯ",
                "ТОНКАЯ\nСИНЯЯ", "НЕЖНО-\nРОЗОВАЯ"
            };
            for (int i = 0; i < ribbons.Length; i++)
            {
                GiftWrappingRibbon option = ribbons[i];
                float left = 0.07f + i * 0.114f;
                wrappingRibbonButtons[i] = CreateWrappingOptionButton(wrappingRoot.transform, ribbonNames[i], GetWrappingRibbonColor(option),
                    new Vector2(left, 0.405f), new Vector2(left + 0.108f, 0.495f),
                    selectedRibbon == option, () => { selectedRibbon = option; RefreshWrappingScreen(GiftWrappingAnimationController.AnimationStage.Ribbon); });
            }

            FestiveHeader(wrappingRoot.transform, "Заголовок выбора открытки", "ПРАЗДНИЧНАЯ ОТКРЫТКА",
                new Vector2(0.07f, 0.305f), new Vector2(0.635f, 0.36f), green, 15, false);
            GiftWrappingCard[] cards = {
                GiftWrappingCard.MerryChristmas, GiftWrappingCard.WarmWishes,
                GiftWrappingCard.DreamsComeTrue, GiftWrappingCard.WithLove,
                GiftWrappingCard.HappyHolidays
            };
            string[] cardNames = { "РОЖДЕСТВО", "ТЁПЛЫХ ПРАЗДНИКОВ", "МЕЧТЫ", "С ЛЮБОВЬЮ", "СЧАСТЬЯ" };
            for (int i = 0; i < cards.Length; i++)
            {
                GiftWrappingCard option = cards[i];
                float left = 0.07f + i * 0.114f;
                wrappingCardButtons[i] = CreateWrappingOptionButton(wrappingRoot.transform, cardNames[i], new Color32(236, 218, 180, 255),
                    new Vector2(left, 0.205f), new Vector2(left + 0.108f, 0.295f),
                    selectedCard == option, () => { selectedCard = option; RefreshWrappingScreen(GiftWrappingAnimationController.AnimationStage.Postcard); });
            }

            FestivePanel(wrappingRoot.transform, "Праздничная рамка предпросмотра",
                new Vector2(0.665f, 0.285f), new Vector2(0.94f, 0.765f), cream);
            FestiveHeader(wrappingRoot.transform, "Заголовок предпросмотра", "ТВОЙ ПОДАРОК",
                new Vector2(0.68f, 0.70f), new Vector2(0.925f, 0.755f), green, 15, false);
            DrawWrappingPreview(stage);

            ButtonAtOnParent(wrappingRoot.transform, "НАЗАД", wood, BackToGameplay,
                new Vector2(0.07f, 0.075f), new Vector2(0.24f, 0.155f));
            ButtonAtOnParent(wrappingRoot.transform, "ЗАВЕРШИТЬ УПАКОВКУ", green, FinishGiftWrapping,
                new Vector2(0.66f, 0.075f), new Vector2(0.94f, 0.165f));
        }

        private void RefreshWrappingScreen(GiftWrappingAnimationController.AnimationStage stage)
        {
            if (wrappingSubmitted || wrappingRoot == null)
                return;

            if (wrappingAnimationController == null)
            {
                CreateWrappingScreen(stage);
                return;
            }

            // Do not rebuild/cross-fade the whole screen for an option click.
            // Keep the animation rig alive and animate only the selected wrapping part.
            wrappingAnimationController.PlaySelectedStage(
                GetWrappingPaperColor(selectedPaper),
                GetWrappingRibbonColor(selectedRibbon),
                selectedRibbon,
                LastGiftLocalization.Tr(GetWrappingCardText(selectedCard)),
                stage);
            RefreshWrappingOptionHighlights();
        }

        private void BackToGameplay()
        {
            GameObject outgoingWrappingRoot = wrappingRoot;
            wrappingRoot = null;

            if (root != null)
            {
                root.SetActive(true);
                LastGiftGlobalUIAnimator.Attach(root)
                    .PlayScreenTransition(outgoingWrappingRoot);
            }
            else if (outgoingWrappingRoot != null)
            {
                Destroy(outgoingWrappingRoot);
            }
        }

        private void FinishGiftWrapping()
        {
            if (wrappingSubmitted)
                return;

            wrappingSubmitted = true;
            GiftWrappingSelection selection = new GiftWrappingSelection(selectedPaper, selectedRibbon, selectedCard);
            if (ConfirmWrapping != null)
                ConfirmWrapping.Invoke(selection);
            else
                OrderSuccess(25);
        }

        private void RefreshWrappingOptionHighlights()
        {
            GiftWrappingPaper[] papers =
            {
                GiftWrappingPaper.Red, GiftWrappingPaper.Green, GiftWrappingPaper.Blue,
                GiftWrappingPaper.Gold, GiftWrappingPaper.Blush
            };
            GiftWrappingRibbon[] ribbons =
            {
                GiftWrappingRibbon.BigRed, GiftWrappingRibbon.BigGold, GiftWrappingRibbon.ClassicGreen,
                GiftWrappingRibbon.ThinBlue, GiftWrappingRibbon.SoftPink
            };
            GiftWrappingCard[] cards =
            {
                GiftWrappingCard.MerryChristmas, GiftWrappingCard.WarmWishes,
                GiftWrappingCard.DreamsComeTrue, GiftWrappingCard.WithLove,
                GiftWrappingCard.HappyHolidays
            };

            UpdateWrappingOptionHighlights(wrappingPaperButtons, papers, selectedPaper);
            UpdateWrappingOptionHighlights(wrappingRibbonButtons, ribbons, selectedRibbon);
            UpdateWrappingOptionHighlights(wrappingCardButtons, cards, selectedCard);
        }

        private static void UpdateWrappingOptionHighlights<T>(Button[] buttons, T[] options, T selected)
        {
            if (buttons == null || options == null)
                return;

            for (int i = 0; i < buttons.Length; i++)
            {
                Button button = buttons[i];
                if (button == null)
                    continue;

                Outline outline = button.GetComponent<Outline>();
                if (outline == null)
                    continue;

                bool isSelected = i < options.Length
                    && EqualityComparer<T>.Default.Equals(options[i], selected);
                outline.effectDistance = isSelected
                    ? new Vector2(4f, 4f)
                    : new Vector2(2f, 2f);
            }
        }

        private void DrawWrappingPreview(GiftWrappingAnimationController.AnimationStage stage)
        {
            wrappingAnimationController =
                wrappingRoot.AddComponent<GiftWrappingAnimationController>();
            wrappingAnimationController.BuildWrappingPreview(
                wrappingRoot.transform,
                GetWrappingPaperColor(selectedPaper),
                GetWrappingRibbonColor(selectedRibbon),
                selectedRibbon,
                LastGiftLocalization.Tr(GetWrappingCardText(selectedCard)),
                stage);
        }

        private Button CreateWrappingOptionButton(Transform parent, string caption, Color color,
            Vector2 min, Vector2 max, bool selected, Action onClick)
        {
            GameObject buttonObject = new GameObject("Выбор " + caption,
                typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);

            RectTransform rect = buttonObject.GetComponent<RectTransform>();
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            Image background = buttonObject.GetComponent<Image>();
            background.color = color;

            Button button = buttonObject.GetComponent<Button>();
            LastGiftButtonHover.Attach(button);
            ColorBlock colors = button.colors;
            colors.normalColor = color;
            colors.highlightedColor = Color.Lerp(color, Color.white, 0.18f);
            colors.pressedColor = Color.Lerp(color, Color.black, 0.18f);
            colors.selectedColor = Color.Lerp(color, Color.white, 0.12f);
            button.colors = colors;
            button.onClick.AddListener(() => onClick?.Invoke());

            Outline outline = buttonObject.AddComponent<Outline>();
            outline.effectColor = gold;
            outline.effectDistance = selected ? new Vector2(4f, 4f) : new Vector2(2f, 2f);
            outline.useGraphicAlpha = false;

            Color labelColor = color.grayscale > 0.72f ? brown : paper;
            Text label = ChildLabel(buttonObject.transform, LastGiftLocalization.Tr(caption), 13, labelColor,
                new Vector2(0.02f, 0.02f), new Vector2(0.98f, 0.98f), TextAnchor.MiddleCenter);
            label.resizeTextMinSize = 14;
            label.resizeTextMaxSize = label.fontSize;
            label.raycastTarget = false;
            return button;
        }

        private void ButtonAtOnParent(Transform parent, string caption, Color color, Action action,
            Vector2 min, Vector2 max)
        {
            GameObject buttonObject = new GameObject("Кнопка " + caption,
                typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);

            RectTransform rect = buttonObject.GetComponent<RectTransform>();
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            Image background = buttonObject.GetComponent<Image>();
            background.color = color;

            Button button = buttonObject.GetComponent<Button>();
            LastGiftButtonHover.Attach(button);
            ColorBlock colors = button.colors;
            colors.normalColor = color;
            colors.highlightedColor = Color.Lerp(color, Color.white, 0.18f);
            colors.pressedColor = Color.Lerp(color, Color.black, 0.18f);
            colors.selectedColor = Color.Lerp(color, Color.white, 0.12f);
            button.colors = colors;
            button.onClick.AddListener(() => action?.Invoke());
            AddGoldOutline(buttonObject, 2f);

            Text label = ChildLabel(buttonObject.transform, caption, 18, paper,
                Vector2.zero, Vector2.one, TextAnchor.MiddleCenter);
            label.raycastTarget = false;
        }

        private Color GetWrappingPaperColor(GiftWrappingPaper option)
        {
            switch (option)
            {
                case GiftWrappingPaper.Red: return red;
                case GiftWrappingPaper.Green: return green;
                case GiftWrappingPaper.Blue: return new Color32(55, 112, 166, 255);
                case GiftWrappingPaper.Gold: return gold;
                default: return new Color32(235, 178, 191, 255);
            }
        }

        private Color GetWrappingRibbonColor(GiftWrappingRibbon option)
        {
            switch (option)
            {
                case GiftWrappingRibbon.BigRed: return red;
                case GiftWrappingRibbon.BigGold: return gold;
                case GiftWrappingRibbon.ClassicGreen: return green;
                case GiftWrappingRibbon.ThinBlue: return new Color32(55, 112, 166, 255);
                default: return new Color32(218, 132, 155, 255);
            }
        }

        private static float GetWrappingRibbonWidthFactor(GiftWrappingRibbon option)
        {
            switch (option)
            {
                case GiftWrappingRibbon.BigRed:
                case GiftWrappingRibbon.BigGold:
                    return 1.35f;
                case GiftWrappingRibbon.ClassicGreen:
                    return 1f;
                case GiftWrappingRibbon.ThinBlue:
                    return 0.65f;
                default:
                    return 0.82f;
            }
        }

        private string BuildWrappingPreferenceHint(GiftOrderDefinition definition)
        {
            if (definition == null)
                return LastGiftLocalization.Tr("Покупатель не указал предпочтения по оформлению. Выбери подходящий вариант самостоятельно.");

            string template = LastGiftLocalization.Tr("Нужны {0} бумага, {1} лента и открытка «{2}».");
            return string.Format(template,
                LastGiftLocalization.Tr(GetWrappingPaperPreferenceText(definition.PreferredWrappingPaper)),
                LastGiftLocalization.Tr(GetWrappingRibbonPreferenceText(definition.PreferredWrappingRibbon)),
                LastGiftLocalization.Tr(GetWrappingCardText(definition.PreferredWrappingCard)));
        }

        private string GetCurrentWrappingHint()
        {
            string hint = currentOrder != null && currentOrder.Definition != null
                ? currentOrder.Definition.WrappingHint
                : string.Empty;

            return string.IsNullOrWhiteSpace(hint)
                ? BuildWrappingPreferenceHint(currentOrder != null ? currentOrder.Definition : null)
                : LastGiftLocalization.Tr(hint);
        }

        private void HandleLanguageChanged()
        {
            if (wrappingRoot == null || wrappingSubmitted || currentOrder == null)
                return;

            if (wrappingPreferenceLabel != null)
            {
                wrappingPreferenceLabel.text = LastGiftLocalization.Tr(currentOrder.CustomerName)
                    + ": " + GetCurrentWrappingHint();
            }

            if (wrappingAnimationController != null)
            {
                wrappingAnimationController.SetPostcardMessage(
                    LastGiftLocalization.Tr(GetWrappingCardText(selectedCard)));
            }
        }

        private static string GetWrappingPaperPreferenceText(GiftWrappingPaper option)
        {
            switch (option)
            {
                case GiftWrappingPaper.Red: return "красная";
                case GiftWrappingPaper.Green: return "зелёная";
                case GiftWrappingPaper.Blue: return "синяя";
                case GiftWrappingPaper.Gold: return "золотая";
                default: return "нежно-розовая";
            }
        }

        private static string GetWrappingRibbonPreferenceText(GiftWrappingRibbon option)
        {
            switch (option)
            {
                case GiftWrappingRibbon.BigRed: return "большая красная";
                case GiftWrappingRibbon.BigGold: return "большая золотая";
                case GiftWrappingRibbon.ClassicGreen: return "классическая зелёная";
                case GiftWrappingRibbon.ThinBlue: return "тонкая синяя";
                default: return "нежно-розовая";
            }
        }

        private string GetWrappingCardText(GiftWrappingCard option)
        {
            switch (option)
            {
                case GiftWrappingCard.WarmWishes: return "Тёплых и уютных праздников!";
                case GiftWrappingCard.DreamsComeTrue: return "Пусть мечты сбываются!";
                case GiftWrappingCard.WithLove: return "С теплом и любовью!";
                case GiftWrappingCard.HappyHolidays: return "Радости и чудес!";
                default: return "Счастливого Рождества!";
            }
        }

        private void OpenPackingMiniGame()
        {
            if (packingMiniGameOpen || canvas == null)
                return;

            packingMiniGameOpen = true;
            canvas.enabled = false;
            if (shopCamera != null)
                shopCamera.enabled = false;

            StartCoroutine(LoadPackingMiniGame());
        }

        private IEnumerator LoadPackingMiniGame()
        {
            AsyncOperation loadOperation;
            try
            {
                loadOperation = SceneManager.LoadSceneAsync(
                    PackingMiniGameSceneName, LoadSceneMode.Additive);
            }
            catch (Exception exception)
            {
                Debug.LogError("Не удалось открыть головоломку: " + exception.Message, this);
                RestoreShopAfterMiniGame();
                yield break;
            }

            if (loadOperation == null)
            {
                Debug.LogError("Сцена головоломки не найдена в Build Settings: " + PackingMiniGameSceneName, this);
                RestoreShopAfterMiniGame();
                yield break;
            }

            while (!loadOperation.isDone)
                yield return null;

            Scene miniGameScene = SceneManager.GetSceneByName(PackingMiniGameSceneName);
            if (!miniGameScene.IsValid() || !miniGameScene.isLoaded)
            {
                Debug.LogError("Сцена головоломки не загрузилась: " + PackingMiniGameSceneName, this);
                RestoreShopAfterMiniGame();
                yield break;
            }

            SceneManager.SetActiveScene(miniGameScene);
        }

        public static void ReturnFromPackingMiniGame()
        {
            if (activeInstance == null || !activeInstance.packingMiniGameOpen)
                return;

            activeInstance.StartCoroutine(activeInstance.UnloadPackingMiniGame());
        }

        private IEnumerator UnloadPackingMiniGame()
        {
            Scene miniGameScene = SceneManager.GetSceneByName(PackingMiniGameSceneName);
            if (miniGameScene.IsValid() && miniGameScene.isLoaded)
            {
                AsyncOperation unloadOperation = SceneManager.UnloadSceneAsync(miniGameScene);
                if (unloadOperation != null)
                {
                    while (!unloadOperation.isDone)
                        yield return null;
                }
            }

            RestoreShopAfterMiniGame();
        }

        private void RestoreShopAfterMiniGame()
        {
            Scene shopScene = gameObject.scene;
            if (shopScene.IsValid() && shopScene.isLoaded)
                SceneManager.SetActiveScene(shopScene);

            if (shopCamera != null)
                shopCamera.enabled = true;
            if (canvas != null)
                canvas.enabled = true;

            packingMiniGameOpen = false;
            StartQueuedQualityCheckAfterPuzzle();
        }

        private void BuildCustomerPanel()
        {
            FestivePanel(root.transform, "Карточка покупателя",
                new Vector2(0.025f, 0.205f), new Vector2(0.265f, 0.855f), paper);

            Panel(root.transform, "Золотая основа заголовка покупателя",
                new Vector2(0.038f, 0.792f), new Vector2(0.252f, 0.848f), gold);
            Panel(root.transform, "Бордовая лента заголовка покупателя",
                new Vector2(0.042f, 0.800f), new Vector2(0.248f, 0.840f), red);

            Label("ВАШ ПОКУПАТЕЛЬ", 18, paper,
                new Vector2(0.04f, 0.795f), new Vector2(0.25f, 0.845f), TextAnchor.MiddleCenter);

            Panel(root.transform, "Портрет покупателя",
                new Vector2(0.05f, 0.655f), new Vector2(0.15f, 0.785f), gold);
            Sprite customerPortrait = GetCurrentCustomerPortrait();
            if (customerPortrait != null)
            {
                ImageAt(root.transform, "Фото покупателя",
                    new Vector2(0.054f, 0.659f), new Vector2(0.146f, 0.781f),
                    customerPortrait, Color.white);
            }
            else
            {
                Label("☺", 70, red,
                    new Vector2(0.05f, 0.655f), new Vector2(0.15f, 0.785f), TextAnchor.MiddleCenter);
            }
            Label(currentOrder.CustomerName, 21, brown,
                new Vector2(0.155f, 0.665f), new Vector2(0.255f, 0.775f), TextAnchor.MiddleCenter);

            bool isUrgentOrder = activeOrderQueueEntry != null && activeOrderQueueEntry.IsUrgent;
            FestivePanel(root.transform, "Пожелание покупателя",
                new Vector2(0.045f, 0.47f), new Vector2(0.245f, 0.65f), cream);
            if (isUrgentOrder)
            {
                Panel(root.transform, "Лента срочного заказа",
                    new Vector2(0.052f, 0.612f), new Vector2(0.238f, 0.655f), red);
                activeUrgencyLabel = Label("СРОЧНО • БОНУС +" + activeOrderQueueEntry.UrgencyBonusCoins,
                    12, paper, new Vector2(0.055f, 0.615f),
                    new Vector2(0.235f, 0.652f), TextAnchor.MiddleCenter);
                UpdateActiveOrderQueueWaitTime(activeOrderQueueEntry);
            }
            Label(currentOrder.Wish, 19, brown,
                new Vector2(0.05f, 0.475f), new Vector2(0.24f, isUrgentOrder ? 0.605f : 0.645f),
                TextAnchor.MiddleCenter);

            FestiveHeader(root.transform, "Метка состава заказа", "В ЗАКАЗЕ НУЖНО",
                new Vector2(0.045f, 0.425f), new Vector2(0.245f, 0.465f), green, 13, false);

            float itemWidth = 0.06f;
            float itemGap = 0.006f;
            float totalWidth = currentOrder.RequiredGifts.Length * itemWidth
                + (currentOrder.RequiredGifts.Length - 1) * itemGap;
            float itemStart = 0.145f - totalWidth * 0.5f;

            for (int i = 0; i < currentOrder.RequiredGifts.Length; i++)
            {
                string gift = currentOrder.RequiredGifts[i];
                float x = itemStart + i * (itemWidth + itemGap);
                AddRequestedGift(GetGiftSprite(gift), GetGiftDisplayName(gift),
                    new Vector2(x, 0.285f), new Vector2(x + itemWidth, 0.415f));
            }
        }

        private void BuildPackingArea()
        {
            FestivePanel(root.transform, "Стол упаковки",
                new Vector2(0.285f, 0.265f), new Vector2(0.715f, 0.725f),
                new Color32(216, 190, 156, 255));

            Panel(root.transform, "Золотая основа заголовка коробки",
                new Vector2(0.298f, 0.782f), new Vector2(0.702f, 0.842f), gold);
            Panel(root.transform, "Зелёная лента заголовка коробки",
                new Vector2(0.304f, 0.790f), new Vector2(0.696f, 0.834f), green);
            Label("КОРОБКА ДЛЯ УПАКОВКИ — " + GetBoxSizeLabel(currentOrder.BoxSize), 21, paper,
                new Vector2(0.29f, 0.785f), new Vector2(0.71f, 0.84f), TextAnchor.MiddleCenter);
            FestivePanel(root.transform, "Подсказка над коробкой",
                new Vector2(0.29f, 0.745f), new Vector2(0.71f, 0.785f), cream);
            Label("Перетаскивай сюда подарки с полки справа", 18, brown,
                new Vector2(0.30f, 0.748f), new Vector2(0.70f, 0.782f), TextAnchor.MiddleCenter);

            FestivePanel(root.transform, "Коробка — декоративная рамка",
                new Vector2(0.300f, 0.280f), new Vector2(0.700f, 0.710f), paper);
            packingRect = Panel(root.transform, "Коробка",
                new Vector2(0.315f, 0.295f), new Vector2(0.685f, 0.695f), cream);

            int columns = GetBoxColumns(currentOrder.BoxSize);
            int rows = GetBoxRows(currentOrder.BoxSize);
            for (int i = 1; i < columns; i++)
            {
                float p = i / (float)columns;
                Panel(packingRect, "Вертикальная линия",
                    new Vector2(p - 0.0015f, 0f), new Vector2(p + 0.0015f, 1f), new Color32(204, 174, 123, 255));
            }
            for (int i = 1; i < rows; i++)
            {
                float p = i / (float)rows;
                Panel(packingRect, "Горизонтальная линия",
                    new Vector2(0f, p - 0.002f), new Vector2(1f, p + 0.002f), new Color32(204, 174, 123, 255));
            }

            packingHint = Label("ПЕРЕТАЩИ СЮДА ПОДАРОК", 19, wood,
                new Vector2(0.32f, 0.43f), new Vector2(0.68f, 0.56f), TextAnchor.MiddleCenter);
        }

        private void BuildGiftShelf()
        {
            FestivePanel(root.transform, "Полка с подарками",
                new Vector2(0.735f, 0.205f), new Vector2(0.975f, 0.855f), paper);

            Panel(root.transform, "Золотая основа заголовка полки",
                new Vector2(0.746f, 0.792f), new Vector2(0.964f, 0.848f), gold);
            Panel(root.transform, "Зелёная лента заголовка полки",
                new Vector2(0.750f, 0.800f), new Vector2(0.960f, 0.840f), green);

            Label(workshopExtraShelf ? "ПОДАРКИ И НОВАЯ ПОЛКА ✦" : "ПОДАРКИ НА ПОЛКЕ", 18, paper,
                new Vector2(0.75f, 0.795f), new Vector2(0.96f, 0.845f), TextAnchor.MiddleCenter);
            Label("Зажми предмет и перетащи его", 16, brown,
                new Vector2(0.75f, 0.755f), new Vector2(0.96f, 0.795f), TextAnchor.MiddleCenter);

            if (currentOrder.Definition != null && currentOrder.Definition.IsStoryFinaleOrder)
            {
                // A light tile keeps the dark red scarf distinct from its background.
                AddShelfGift("ШАРФ", GetGiftSprite("ШАРФ"), new Vector2(0.795f, 0.425f), new Vector2(0.915f, 0.695f), cream);
            }
            else
            {
                AddShelfGift("МИШКА", GetGiftSprite("МИШКА"), new Vector2(0.755f, 0.535f), new Vector2(0.855f, 0.735f), wood);
                AddShelfGift("ПОДАРОК", GetGiftSprite("ПОДАРОК"), new Vector2(0.865f, 0.535f), new Vector2(0.965f, 0.735f), red);
                AddShelfGift("ЛЕДЕНЕЦ", GetGiftSprite("ЛЕДЕНЕЦ"), new Vector2(0.755f, 0.305f), new Vector2(0.855f, 0.505f), red);
                AddShelfGift("СНЕЖНЫЙ ШАР", GetGiftSprite("СНЕЖНЫЙ ШАР"), new Vector2(0.865f, 0.305f), new Vector2(0.965f, 0.505f), green);
            }
            if (workshopExtraShelf)
            {
                Panel(root.transform, "Дополнительная декоративная полка",
                    new Vector2(0.755f, 0.245f), new Vector2(0.965f, 0.275f), gold);
                Label("НОВАЯ ПОЛКА ✦", 12, brown,
                    new Vector2(0.76f, 0.245f), new Vector2(0.96f, 0.275f), TextAnchor.MiddleCenter);
            }
        }

        private void AddRequestedGift(Sprite sprite, string caption, Vector2 min, Vector2 max)
        {
            Panel(root.transform, "Золотая рамка требуемого подарка", min, max, gold);
            Vector2 tileInset = new Vector2(0.004f, 0.004f);
            Panel(root.transform, "Кремовая подложка требуемого подарка",
                min + tileInset, max - tileInset, cream);

            Vector2 imageInset = new Vector2(0.008f, 0.012f);
            Image image = ImageAt(root.transform, "Подарок в заказе",
                min + imageInset, max - imageInset, sprite, Color.white);
            if (image == null)
            {
                Label(caption, 13, brown, min, max, TextAnchor.MiddleCenter);
                return;
            }

            image.preserveAspect = true;
            Label(caption, 13, brown,
                new Vector2(min.x - 0.005f, min.y - 0.04f),
                new Vector2(max.x + 0.005f, min.y + 0.005f),
                TextAnchor.MiddleCenter);
        }

        private void AddShelfGift(string caption, Sprite sprite, Vector2 min, Vector2 max, Color tileColor)
        {
            GameObject tile = new GameObject("Подарок " + caption, typeof(RectTransform), typeof(Image));
            tile.transform.SetParent(root.transform, false);

            RectTransform rect = tile.GetComponent<RectTransform>();
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            Image background = tile.GetComponent<Image>();
            background.color = tileColor;
            background.raycastTarget = true;
            AddGoldOutline(tile, 2.5f);

            Image icon = ImageAt(tile.transform, "Картинка " + caption,
                new Vector2(0.10f, 0.22f), new Vector2(0.90f, 0.94f), sprite, Color.white);

            Color captionColor = tileColor == cream ? brown : paper;
            if (icon == null)
            {
                ChildLabel(tile.transform, caption, 15, captionColor, new Vector2(0.05f, 0.30f), new Vector2(0.95f, 0.70f), TextAnchor.MiddleCenter);
            }
            else
            {
                icon.preserveAspect = true;
                Text captionText = ChildLabel(tile.transform, caption, 13, captionColor,
                    new Vector2(0.02f, 0.02f), new Vector2(0.98f, 0.24f), TextAnchor.MiddleCenter);
                captionText.raycastTarget = false;
            }

            LastGiftDraggableGift draggable = tile.AddComponent<LastGiftDraggableGift>();
            draggable.Initialize(this, sprite, caption);
        }

        private void CheckOrder()
        {
            if (placedGiftCount == 0)
            {
                SetStatus("Сначала перетащи подарки с полки в коробку.", false);
                return;
            }

            List<string> missing = new List<string>();
            List<string> unexpected = new List<string>();

            for (int i = 0; i < AllGiftNames.Length; i++)
            {
                string gift = AllGiftNames[i];
                int requiredCount = CountGift(currentOrder.RequiredGifts, gift);
                int placedCount = CountGift(placedGiftNames, gift);

                if (placedCount < requiredCount)
                    missing.Add(GetGiftDisplayName(gift) + " (ещё " + (requiredCount - placedCount) + ")");
                else if (placedCount > requiredCount)
                    unexpected.Add(GetGiftDisplayName(gift) + " (лишний ×" + (placedCount - requiredCount) + ")");
            }

            if (missing.Count > 0 || unexpected.Count > 0)
            {
                string message = "Заказ пока собран неверно. ";
                if (missing.Count > 0)
                    message += "Не хватает: " + string.Join(", ", missing.ToArray()) + ". ";
                if (unexpected.Count > 0)
                    message += "Лишние подарки: " + string.Join(", ", unexpected.ToArray()) + ".";
                SetStatus(message, false);
                return;
            }

            if (ConfirmPacking != null)
                ConfirmPacking.Invoke();
            else
                OrderSuccess(25);
        }

        public int PlacedGiftCount => placedGiftCount;

        /// <summary>Applies an order supplied by OrderProgressionManager.</summary>
        public void SetProgressionOrder(GiftOrderDefinition orderData, int currentDay,
            int currentOrderNumber, int currentBalance)
        {
            SetProgressionOrder(orderData, currentDay, currentOrderNumber,
                currentBalance, reputation, false);
        }

        public void SetProgressionOrder(GiftOrderDefinition orderData, int currentDay,
            int currentOrderNumber, int currentBalance, int currentReputation, bool showSecretWish)
        {
            ResetQualityCheckForNewOrder();
            if (orderData == null)
            {
                currentOrder = null;
                secretWishAnswered = false;
                return;
            }

            List<string> requiredGifts = new List<string>();
            if (orderData.GiftNames != null)
            {
                for (int i = 0; i < orderData.GiftNames.Count; i++)
                {
                    if (!string.IsNullOrWhiteSpace(orderData.GiftNames[i]))
                        requiredGifts.Add(orderData.GiftNames[i].Trim().ToUpperInvariant());
                }
            }

            currentOrder = new CustomerOrderData(orderData, showSecretWish, requiredGifts.ToArray());
            secretWishAnswered = false;

            Debug.Log(
                $"[SecretWishFlow] UI received {orderData.CustomerName}: " +
                $"showSecretWish={showSecretWish}, hasValidSecretWishData={currentOrder.HasValidSecretWishData}.",
                this);

            day = currentDay;
            order = currentOrderNumber;
            coins = currentBalance;
            reputation = currentReputation;
        }

        public void SetProgressionBalance(int currentBalance, int currentReputation = 0)
        {
            coins = currentBalance;
            reputation = currentReputation;
            if (resultBalanceLabel != null && !orderResultPresentationRunning)
                resultBalanceLabel.text = LastGiftLocalization.Tr("БАЛАНС: " + coins);
        }

        public void SetWorkshopDecorations(bool garland, bool extraShelf, bool premiumWrapping)
        {
            workshopGarland = garland;
            workshopExtraShelf = extraShelf;
            workshopPremiumWrapping = premiumWrapping;
        }

        public void ShowStoryDialogue(string speaker, string line, Action onContinue)
        {
            if (storyDialogueAnimator == null)
                BuildStoryDialogueUI();

            storyDialogueContinue = onContinue;
            if (storyDialogueAnimator.IsVisible)
                storyDialogueAnimator.SetLine(speaker, line);
            else
                storyDialogueAnimator.Show(speaker, line);

            if (storyDialogueInputRoutine == null)
                storyDialogueInputRoutine = StartCoroutine(ReadStoryDialogueInput());
        }

        public void HideStoryDialogue(Action onHidden)
        {
            storyDialogueContinue = null;
            StopStoryDialogueInput();
            if (storyDialogueAnimator != null && storyDialogueAnimator.IsVisible)
                storyDialogueAnimator.Hide(onHidden);
            else
                onHidden?.Invoke();
        }

        // Poll Space only while a story dialogue is active. Keeping this input
        // loop in a coroutine avoids adding another Update() to this partial class.
        private IEnumerator ReadStoryDialogueInput()
        {
            while (storyDialogueAnimator != null && storyDialogueContinue != null)
            {
                Keyboard keyboard = Keyboard.current;
                if (keyboard != null && keyboard.spaceKey.wasPressedThisFrame)
                    AdvanceStoryDialogue();

                yield return null;
            }

            storyDialogueInputRoutine = null;
        }

        private void StopStoryDialogueInput()
        {
            if (storyDialogueInputRoutine == null)
                return;

            StopCoroutine(storyDialogueInputRoutine);
            storyDialogueInputRoutine = null;
        }

        private void AdvanceStoryDialogue()
        {
            if (storyDialogueAnimator == null)
                return;

            // First Space completes the typewriter. The next one advances the story.
            if (storyDialogueAnimator.CompleteTyping())
                return;

            Action onContinue = storyDialogueContinue;
            storyDialogueContinue = null;
            onContinue?.Invoke();
        }

        private void BuildStoryDialogueUI()
        {
            Build("Сюжетный диалог");

            Rect safePixels = Screen.safeArea;
            Vector2 safeMin = new Vector2(
                Mathf.Clamp01(safePixels.xMin / Mathf.Max(1f, Screen.width)),
                Mathf.Clamp01(safePixels.yMin / Mathf.Max(1f, Screen.height)));
            Vector2 safeMax = new Vector2(
                Mathf.Clamp01(safePixels.xMax / Mathf.Max(1f, Screen.width)),
                Mathf.Clamp01(safePixels.yMax / Mathf.Max(1f, Screen.height)));

            GameObject safeAreaObject = new GameObject("Безопасная область сюжетного диалога",
                typeof(RectTransform));
            safeAreaObject.transform.SetParent(root.transform, false);
            RectTransform safeArea = safeAreaObject.GetComponent<RectTransform>();
            safeArea.anchorMin = safeMin;
            safeArea.anchorMax = safeMax;
            safeArea.offsetMin = Vector2.zero;
            safeArea.offsetMax = Vector2.zero;

            // A shallow lower-third panel keeps the live shop scene visible
            // while leaving enough room for the portrait, name and wrapped line.
            RectTransform dialoguePanel = Panel(safeArea, "Золотая рамка сюжетного диалога",
                new Vector2(0.025f, 0.035f), new Vector2(0.975f, 0.245f), gold);
            Panel(dialoguePanel, "Деревянная поверхность сюжетного диалога",
                new Vector2(0.008f, 0.025f), new Vector2(0.992f, 0.975f), wood);
            Panel(dialoguePanel, "Кремовая подложка сюжетного диалога",
                new Vector2(0.018f, 0.055f), new Vector2(0.982f, 0.945f), paper);

            GameObject portraitAreaObject = new GameObject("Сцена персонажей сюжетного диалога",
                typeof(RectTransform));
            portraitAreaObject.transform.SetParent(safeArea, false);
            RectTransform portraitArea = portraitAreaObject.GetComponent<RectTransform>();
            portraitArea.anchorMin = new Vector2(0f, 0.29f);
            portraitArea.anchorMax = new Vector2(1f, 0.81f);
            portraitArea.offsetMin = Vector2.zero;
            portraitArea.offsetMax = Vector2.zero;
            portraitArea.SetAsFirstSibling();

            Text speakerLabel = CreateText(dialoguePanel, string.Empty, 23, brown,
                new Vector2(0.205f, 0.69f), new Vector2(0.955f, 0.90f),
                TextAnchor.MiddleLeft, Vector2.zero);
            speakerLabel.fontStyle = FontStyle.Bold;

            Text bodyLabel = CreateText(dialoguePanel, string.Empty, 24, brown,
                new Vector2(0.205f, 0.255f), new Vector2(0.955f, 0.67f),
                TextAnchor.MiddleLeft, Vector2.zero);
            bodyLabel.verticalOverflow = VerticalWrapMode.Truncate;
            bodyLabel.gameObject.AddComponent<RectMask2D>();

            GameObject promptObject = new GameObject("Подсказка продолжения диалога",
                typeof(RectTransform));
            promptObject.transform.SetParent(dialoguePanel, false);
            RectTransform prompt = promptObject.GetComponent<RectTransform>();
            prompt.anchorMin = new Vector2(0.205f, 0.055f);
            prompt.anchorMax = new Vector2(0.965f, 0.225f);
            prompt.offsetMin = Vector2.zero;
            prompt.offsetMax = Vector2.zero;

            Text promptLabel = CreateText(prompt, "ПРОБЕЛ — продолжить", 16, wood,
                new Vector2(0.01f, 0.08f), new Vector2(0.54f, 0.92f),
                TextAnchor.MiddleRight, Vector2.zero);
            promptLabel.fontStyle = FontStyle.Bold;
            ButtonAtOnParent(prompt, "ПРОДОЛЖИТЬ", green, AdvanceStoryDialogue,
                new Vector2(0.60f, 0.08f), new Vector2(0.99f, 0.92f));

            storyDialogueAnimator = gameObject.AddComponent<LastGiftDialogueAnimator>();
            storyDialogueAnimator.Initialize(dialoguePanel, speakerLabel, bodyLabel, prompt, portraitArea);
        }

        public void ShowWorkshopScreen()
        {
            LastGiftAudioManager.PlayMusic(LastGiftMusicTheme.Workshop);
            workshopReturnAction = RenderOrderSuccessScreen;
            Build("Улучшения мастерской");
            FestivePanel(root.transform, "Панель улучшений мастерской",
                new Vector2(0.08f, 0.12f), new Vector2(0.92f, 0.92f), paper);
            FestiveHeader(root.transform, "Заголовок улучшений", "МАСТЕРСКАЯ",
                new Vector2(0.14f, 0.82f), new Vector2(0.86f, 0.91f), red, 30);
            Label("БАЛАНС: " + coins + " МОНЕТ", 22, gold,
                new Vector2(0.18f, 0.75f), new Vector2(0.82f, 0.81f), TextAnchor.MiddleCenter);
            DrawWorkshopUpgrade(WorkshopUpgradeType.FestiveGarland,
                "РОЖДЕСТВЕНСКАЯ ГИРЛЯНДА", "Добавит тёплые огоньки в заголовок лавки.",
                LastGiftWorkshopUpgradeManager.GarlandCost, workshopGarland,
                new Vector2(0.15f, 0.57f), new Vector2(0.85f, 0.71f));
            DrawWorkshopUpgrade(WorkshopUpgradeType.ExtraShelf,
                "ДОПОЛНИТЕЛЬНАЯ ПОЛКА", "Небольшое украшение и новая полка в мастерской.",
                LastGiftWorkshopUpgradeManager.ExtraShelfCost, workshopExtraShelf,
                new Vector2(0.15f, 0.39f), new Vector2(0.85f, 0.53f));
            DrawWorkshopUpgrade(WorkshopUpgradeType.PremiumWrapping,
                "ПРЕМИАЛЬНАЯ УПАКОВКА", "Золотая бумага и лента станут выбором по умолчанию.",
                LastGiftWorkshopUpgradeManager.PremiumWrappingCost, workshopPremiumWrapping,
                new Vector2(0.15f, 0.21f), new Vector2(0.85f, 0.35f));
            workshopStatus = Label("Улучшения сохраняются до конца этого прохождения.",
                16, green, new Vector2(0.16f, 0.16f), new Vector2(0.84f, 0.20f), TextAnchor.MiddleCenter);
            ButtonAt("НАЗАД К ЗАКАЗУ", green, ReturnFromWorkshop,
                new Vector2(0.34f, 0.055f), new Vector2(0.66f, 0.135f));
        }

        private void DrawWorkshopUpgrade(WorkshopUpgradeType upgrade, string title, string description,
            int cost, bool purchased, Vector2 min, Vector2 max)
        {
            FestivePanel(root.transform, "Карточка улучшения " + title, min, max, cream);
            Label(title, 17, brown, new Vector2(min.x + 0.02f, min.y + 0.075f),
                new Vector2(min.x + 0.43f, max.y - 0.015f), TextAnchor.MiddleLeft);
            Label(description, 13, brown, new Vector2(min.x + 0.02f, min.y + 0.015f),
                new Vector2(min.x + 0.48f, min.y + 0.08f), TextAnchor.MiddleLeft);
            string caption = purchased ? "КУПЛЕНО" : "КУПИТЬ · " + cost + " ✦";
            ButtonAt(caption, purchased ? wood : green, () => TryPurchaseWorkshopUpgrade(upgrade),
                new Vector2(max.x - 0.25f, min.y + 0.035f),
                new Vector2(max.x - 0.025f, max.y - 0.035f));
        }

        private void TryPurchaseWorkshopUpgrade(WorkshopUpgradeType upgrade)
        {
            if (PurchaseWorkshopUpgrade != null && PurchaseWorkshopUpgrade.Invoke(upgrade))
            {
                ShowWorkshopScreen();
                return;
            }
            if (workshopStatus != null)
            {
                workshopStatus.text = LastGiftLocalization.Tr("Недостаточно монет или улучшение уже куплено.");
                workshopStatus.color = red;
            }
        }

        private void ReturnFromWorkshop()
        {
            Action returnAction = workshopReturnAction;
            workshopReturnAction = null;
            returnAction?.Invoke();
        }

        private void ClearPackingBox()
        {
            if (packingRect == null)
                return;

            for (int i = packingRect.childCount - 1; i >= 0; i--)
            {
                Transform child = packingRect.GetChild(i);
                if (child.name.StartsWith("Упакованный подарок", StringComparison.Ordinal))
                    Destroy(child.gameObject);
            }

            placedGiftCount = 0;
            placedGiftNames.Clear();
            if (packingHint != null)
                packingHint.gameObject.SetActive(true);

            SetStatus("Коробка очищена. Можно собрать заказ заново.", true);
        }

        private int CountGift(IList<string> gifts, string giftName)
        {
            int count = 0;
            for (int i = 0; i < gifts.Count; i++)
            {
                if (string.Equals(gifts[i], giftName, StringComparison.OrdinalIgnoreCase))
                    count++;
            }

            return count;
        }

        private int GetBoxColumns(GiftBoxSize size)
        {
            return size == GiftBoxSize.Small ? 2 : 3;
        }

        private int GetBoxRows(GiftBoxSize size)
        {
            switch (size)
            {
                case GiftBoxSize.Small: return 2;
                case GiftBoxSize.Medium: return 2;
                default: return 3;
            }
        }

        private string GetBoxSizeLabel(GiftBoxSize size)
        {
            switch (size)
            {
                case GiftBoxSize.Small: return "МАЛЕНЬКАЯ";
                case GiftBoxSize.Medium: return "СРЕДНЯЯ";
                default: return "БОЛЬШАЯ";
            }
        }

        private Sprite GetGiftSprite(string giftName)
        {
            return GiftIllustrationFactory.CreateForName(giftName);
        }

        private string GetGiftDisplayName(string giftName)
        {
            switch (giftName)
            {
                case "МИШКА": return "мишка";
                case "ПОДАРОК": return "подарок";
                case "ЛЕДЕНЕЦ": return "леденец";
                case "СНЕЖНЫЙ ШАР": return "снежный шар";
                case "ШАРФ": return "шарф";
                case "КНИГА": return "книга";
                case "МАШИНКА": return "машинка";
                case "КРУЖКА": return "кружка";
                case "КУКЛА": return "кукла";
                case "СЛАДОСТИ": return "сладости";
                case "ПОЕЗД": return "поезд";
                default: return giftName.ToLowerInvariant();
            }
        }

        public void TryDropGift(Sprite sprite, string giftName, Vector2 screenPosition)
        {
            if (packingRect == null || !RectTransformUtility.RectangleContainsScreenPoint(packingRect, screenPosition, null))
            {
                SetStatus("Отпусти подарок над коробкой, чтобы положить его внутрь.", false);
                return;
            }

            if (sprite == null)
            {
                SetStatus("Не удалось загрузить картинку подарка.", false);
                return;
            }

            int columns = GetBoxColumns(currentOrder.BoxSize);
            int rows = GetBoxRows(currentOrder.BoxSize);
            int capacity = columns * rows;
            if (placedGiftCount >= capacity)
            {
                SetStatus("Коробка заполнена. Очисти её или проверь заказ.", false);
                return;
            }

            int column = placedGiftCount % columns;
            int row = placedGiftCount / columns;

            GameObject placed = new GameObject("Упакованный подарок " + giftName, typeof(RectTransform), typeof(Image));
            placed.transform.SetParent(packingRect, false);

            RectTransform rect = placed.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(column / (float)columns, row / (float)rows);
            rect.anchorMax = new Vector2((column + 1) / (float)columns, (row + 1) / (float)rows);
            rect.offsetMin = new Vector2(7, 7);
            rect.offsetMax = new Vector2(-7, -7);

            Image image = placed.GetComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;

            placedGiftCount++;
            placedGiftNames.Add(giftName);

            if (packingHint != null)
                packingHint.gameObject.SetActive(false);

            SetStatus("Подарок «" + giftName + "» помещён в коробку. Можно добавить ещё.", true);
        }

        public GameObject CreateDragPreview(Sprite sprite, Vector2 screenPosition)
        {
            if (sprite == null)
                return null;

            GameObject preview = new GameObject("Перетаскиваемый подарок", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
            preview.transform.SetParent(canvas.transform, false);

            RectTransform rect = preview.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(125, 125);
            rect.position = screenPosition;

            Image image = preview.GetComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;

            CanvasGroup group = preview.GetComponent<CanvasGroup>();
            group.alpha = 0.85f;
            group.blocksRaycasts = false;

            preview.transform.SetAsLastSibling();
            return preview;
        }

        public void MoveDragPreview(GameObject preview, Vector2 screenPosition)
        {
            if (preview != null)
                preview.transform.position = screenPosition;
        }

        public void PackingFeedback(string message, bool success)
        {
            SetStatus(message, success);
            if (success && feedback != null)
                StartCoroutine(Pop(feedback.transform));
        }

        /// <summary>
        /// Shows a short randomized workshop event without interrupting an active order.
        /// The caller resumes progression only after the player closes this card.
        /// </summary>
        public void ShowRandomChristmasEvent(string title, string description, string effect, Action onContinue)
        {
            randomEventClosing = false;
            Build("Рождественское событие");

            // Animate the complete card (frame, surface and controls) independently
            // from the screen-level CanvasGroup managed by LastGiftGlobalUIAnimator.
            GameObject cardRootObject = new GameObject(
                "Контейнер анимации случайного события", typeof(RectTransform));
            RectTransform cardRoot = cardRootObject.GetComponent<RectTransform>();
            cardRoot.SetParent(root.transform, false);
            cardRoot.anchorMin = Vector2.zero;
            cardRoot.anchorMax = Vector2.one;
            cardRoot.offsetMin = Vector2.zero;
            cardRoot.offsetMax = Vector2.zero;

            RectTransform card = FestivePanel(cardRoot, "Карточка случайного события",
                new Vector2(0.085f, 0.12f), new Vector2(0.915f, 0.91f), paper);

            FestiveHeader(card, "Заголовок случайного события", title,
                new Vector2(0.055f, 0.80f), new Vector2(0.945f, 0.96f), red, 30);

            FestivePanel(card, "Описание случайного события",
                new Vector2(0.085f, 0.47f), new Vector2(0.915f, 0.74f), cream);
            ChildLabel(card, description, 23, brown,
                new Vector2(0.115f, 0.49f), new Vector2(0.885f, 0.72f),
                TextAnchor.MiddleCenter);

            FestivePanel(card, "Эффект случайного события",
                new Vector2(0.12f, 0.285f), new Vector2(0.88f, 0.43f),
                new Color32(246, 232, 195, 255));
            ChildLabel(card, effect, 21, green,
                new Vector2(0.15f, 0.30f), new Vector2(0.85f, 0.415f),
                TextAnchor.MiddleCenter);

            ChildLabel(card, "✦       ❄       ✦       ❄       ✦", 18, gold,
                new Vector2(0.20f, 0.205f), new Vector2(0.80f, 0.265f),
                TextAnchor.MiddleCenter);

            ButtonAtOnParent(cardRoot, "ПРОДОЛЖИТЬ", green,
                () => BeginRandomEventDismiss(cardRoot, onContinue),
                new Vector2(0.34f, 0.145f), new Vector2(0.66f, 0.235f));

            CanvasGroup transition = cardRoot.GetComponent<CanvasGroup>();
            if (transition == null)
                transition = cardRoot.gameObject.AddComponent<CanvasGroup>();
            transition.alpha = 0f;
            transition.interactable = false;
            transition.blocksRaycasts = false;
            cardRoot.localScale = Vector3.one * 0.92f;

            StartCoroutine(AnimateRandomEventIn(cardRoot, transition));
            LastGiftAudioManager.PlayChristmasEventChime();
        }

        private IEnumerator AnimateRandomEventIn(RectTransform card, CanvasGroup transition)
        {
            const float duration = 0.16f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float progress = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
                if (card != null)
                    card.localScale = Vector3.Lerp(Vector3.one * 0.92f, Vector3.one, progress);
                if (transition != null)
                    transition.alpha = progress;
                yield return null;
            }

            if (card != null)
                card.localScale = Vector3.one;
            if (transition != null)
            {
                transition.alpha = 1f;
                transition.interactable = true;
                transition.blocksRaycasts = true;
            }
        }

        private void BeginRandomEventDismiss(RectTransform card, Action onContinue)
        {
            if (randomEventClosing)
                return;

            randomEventClosing = true;
            CanvasGroup transition = card != null ? card.GetComponent<CanvasGroup>() : null;
            if (transition != null)
            {
                transition.interactable = false;
                transition.blocksRaycasts = false;
            }

            StartCoroutine(AnimateRandomEventOut(card, transition, onContinue));
        }

        private IEnumerator AnimateRandomEventOut(
            RectTransform card, CanvasGroup transition, Action onContinue)
        {
            const float duration = 0.13f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float progress = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
                if (card != null)
                    card.localScale = Vector3.Lerp(Vector3.one, Vector3.one * 0.94f, progress);
                if (transition != null)
                    transition.alpha = 1f - progress;
                yield return null;
            }

            if (transition != null)
                transition.alpha = 0f;
            onContinue?.Invoke();
        }

        /// <summary>
        /// Opens the short in-shop sorting challenge. Gift visuals come from the same
        /// resource atlas used by the regular customer order shelf.
        /// </summary>
        public void ShowMixedGiftSortingEvent(Action onCompleted)
        {
            if (sortingEventTimerRoutine != null)
                StopCoroutine(sortingEventTimerRoutine);

            sortingEventCompleted = onCompleted;
            sortingEventPlacedCount = 0;
            sortingEventSolved = false;
            Array.Clear(sortingEventPlaced, 0, sortingEventPlaced.Length);
            Array.Clear(sortingEventCards, 0, sortingEventCards.Length);
            Array.Clear(sortingEventTargets, 0, sortingEventTargets.Length);

            Build("Перепутанные подарки");

            FestivePanel(root.transform, "Праздничная карточка события",
                new Vector2(0.065f, 0.15f), new Vector2(0.935f, 0.95f), paper);
            FestiveHeader(root.transform, "Лента рождественского происшествия",
                "РОЖДЕСТВЕНСКОЕ ПРОИСШЕСТВИЕ ✦",
                new Vector2(0.10f, 0.83f), new Vector2(0.90f, 0.95f), red, 25);
            FestivePanel(root.transform, "Описание происшествия",
                new Vector2(0.08f, 0.745f), new Vector2(0.92f, 0.82f), cream);
            Label("Эльфы перепутали подарки! Перетащи каждый подарок в правильное место.",
                21, brown, new Vector2(0.095f, 0.75f), new Vector2(0.905f, 0.815f), TextAnchor.MiddleCenter);

            int[] shuffledGiftIndices = { 0, 1, 2, 3 };
            for (int i = shuffledGiftIndices.Length - 1; i > 0; i--)
            {
                int swapIndex = UnityEngine.Random.Range(0, i + 1);
                int temporary = shuffledGiftIndices[i];
                shuffledGiftIndices[i] = shuffledGiftIndices[swapIndex];
                shuffledGiftIndices[swapIndex] = temporary;
            }

            const float tileWidth = 0.17f;
            const float tileGap = 0.035f;
            float tileStart = (1f - (tileWidth * 4f + tileGap * 3f)) * 0.5f;

            for (int visualIndex = 0; visualIndex < shuffledGiftIndices.Length; visualIndex++)
            {
                int giftIndex = shuffledGiftIndices[visualIndex];
                string giftName = SortingEventGiftNames[giftIndex];
                float left = tileStart + visualIndex * (tileWidth + tileGap);

                GameObject card = new GameObject(
                    "Карточка подарка " + giftName,
                    typeof(RectTransform), typeof(Image));
                card.transform.SetParent(root.transform, false);

                RectTransform cardRect = card.GetComponent<RectTransform>();
                cardRect.anchorMin = new Vector2(left, 0.44f);
                cardRect.anchorMax = new Vector2(left + tileWidth, 0.64f);
                cardRect.offsetMin = Vector2.zero;
                cardRect.offsetMax = Vector2.zero;

                Image cardBackground = card.GetComponent<Image>();
                cardBackground.color = giftIndex % 2 == 0 ? cream : paleBlue;
                cardBackground.raycastTarget = true;
                AddGoldOutline(card, 2.5f);

                Image giftImage = ImageAt(card.transform, "Изображение " + giftName,
                    new Vector2(0.14f, 0.24f), new Vector2(0.86f, 0.91f),
                    GetGiftSprite(giftName), Color.white);

                if (giftImage == null)
                {
                    ChildLabel(card.transform, GetGiftDisplayName(giftName), 17, brown,
                        new Vector2(0.06f, 0.28f), new Vector2(0.94f, 0.88f), TextAnchor.MiddleCenter);
                }

                Text giftCaption = ChildLabel(card.transform, GetGiftDisplayName(giftName).ToUpperInvariant(),
                    14, brown, new Vector2(0.03f, 0.02f), new Vector2(0.97f, 0.25f), TextAnchor.MiddleCenter);
                giftCaption.raycastTarget = false;

                LastGiftEventDraggableGift draggable = card.AddComponent<LastGiftEventDraggableGift>();
                draggable.Initialize(this, GetGiftSprite(giftName), giftName);
                sortingEventCards[giftIndex] = card;
            }

            for (int targetIndex = 0; targetIndex < SortingEventTargetNames.Length; targetIndex++)
            {
                float left = tileStart + targetIndex * (tileWidth + tileGap);
                RectTransform target = Panel(root.transform,
                    "Место сортировки " + SortingEventTargetNames[targetIndex],
                    new Vector2(left, 0.20f),
                    new Vector2(left + tileWidth, 0.40f),
                    targetIndex % 2 == 0 ? new Color32(249, 239, 216, 255) : new Color32(224, 239, 232, 255));
                AddGoldOutline(target.gameObject, 2.5f);

                sortingEventTargets[targetIndex] = target;
                ChildLabel(target, SortingEventTargetNames[targetIndex], 15, green,
                    new Vector2(0.04f, 0.70f), new Vector2(0.96f, 0.98f), TextAnchor.MiddleCenter);
            }

            sortingEventStatus = Label("Перетащи подарки в нужные места. Ошибка не страшна — попробуй ещё раз!",
                17, brown, new Vector2(0.08f, 0.11f), new Vector2(0.92f, 0.17f), TextAnchor.MiddleCenter);
            sortingEventTimer = Label("ОСТАЛОСЬ: 30 С", 17, red,
                new Vector2(0.36f, 0.045f), new Vector2(0.64f, 0.10f), TextAnchor.MiddleCenter);

            sortingEventSecondsRemaining = 30;
            sortingEventTimerRoutine = StartCoroutine(SortingEventCountdown());
        }

        /// <summary>Called by the event-specific drag component when a gift is released.</summary>
        public void TrySortMixedGift(string giftName, Vector2 screenPosition)
        {
            if (sortingEventSolved || string.IsNullOrEmpty(giftName))
                return;

            int giftIndex = Array.IndexOf(SortingEventGiftNames, giftName.ToUpperInvariant());
            if (giftIndex < 0 || sortingEventPlaced[giftIndex])
                return;

            int targetIndex = -1;
            for (int i = 0; i < sortingEventTargets.Length; i++)
            {
                RectTransform target = sortingEventTargets[i];
                if (target != null && RectTransformUtility.RectangleContainsScreenPoint(
                    target, screenPosition, null))
                {
                    targetIndex = i;
                    break;
                }
            }

            if (targetIndex < 0)
            {
                SetSortingEventStatus("Отпусти подарок над одним из четырёх мест сортировки.", false);
                return;
            }

            if (targetIndex != giftIndex)
            {
                SetSortingEventStatus("Не подходит. Попробуй другое место.", false);
                StartCoroutine(Pop(sortingEventTargets[targetIndex]));
                return;
            }

            sortingEventPlaced[giftIndex] = true;
            sortingEventPlacedCount++;

            if (sortingEventCards[giftIndex] != null)
                sortingEventCards[giftIndex].SetActive(false);

            Image placedIcon = ImageAt(sortingEventTargets[targetIndex],
                "Рассортированный подарок " + giftName,
                new Vector2(0.22f, 0.04f), new Vector2(0.78f, 0.69f),
                GetGiftSprite(giftName), Color.white);
            if (placedIcon != null)
                placedIcon.raycastTarget = false;

            SetSortingEventStatus(
                sortingEventPlacedCount == SortingEventGiftNames.Length
                    ? "Все подарки на местах! Сейчас проверим работу эльфов…"
                    : "Верно! Осталось подарков: " + (SortingEventGiftNames.Length - sortingEventPlacedCount) + ".",
                true);

            if (sortingEventPlacedCount == SortingEventGiftNames.Length)
                StartCoroutine(FinishMixedGiftSorting());
        }

        private IEnumerator SortingEventCountdown()
        {
            while (sortingEventSecondsRemaining > 0 && !sortingEventSolved)
            {
                if (sortingEventTimer != null)
                    sortingEventTimer.text = LastGiftLocalization.Tr("ОСТАЛОСЬ: " + sortingEventSecondsRemaining + " С");

                yield return new WaitForSeconds(1f);
                sortingEventSecondsRemaining--;
            }

            if (!sortingEventSolved && sortingEventTimer != null)
            {
                sortingEventTimer.text = LastGiftLocalization.Tr("МОЖНО ПРОДОЛЖАТЬ — НЕ СПЕШИ!");
                SetSortingEventStatus("Время вышло, но прогресс сохранён. Закончи сортировку в своём темпе.", false);
            }

            sortingEventTimerRoutine = null;
        }

        private IEnumerator FinishMixedGiftSorting()
        {
            sortingEventSolved = true;
            if (sortingEventTimerRoutine != null)
                StopCoroutine(sortingEventTimerRoutine);
            sortingEventTimerRoutine = null;

            if (sortingEventTimer != null)
                sortingEventTimer.text = LastGiftLocalization.Tr("ГОТОВО!");
            SetSortingEventStatus("✦ УРА! ВСЕ ПОДАРКИ РАССОРТИРОВАНЫ! ✦", true);

            yield return new WaitForSeconds(0.75f);

            Action completed = sortingEventCompleted;
            sortingEventCompleted = null;
            completed?.Invoke();
        }

        private void SetSortingEventStatus(string message, bool success)
        {
            if (sortingEventStatus == null)
                return;

            sortingEventStatus.text = LastGiftLocalization.Tr(message);
            sortingEventStatus.color = success ? green : red;
            if (success)
                StartCoroutine(Pop(sortingEventStatus.transform));
        }

        /// <summary>Shows the reward screen after a sorting event has been completed.</summary>
        public void ShowChristmasEventSuccess(int rewardCoins, Action continueToShop)
        {
            if (sortingEventTimerRoutine != null)
                StopCoroutine(sortingEventTimerRoutine);
            sortingEventTimerRoutine = null;
            sortingEventStatus = null;
            sortingEventTimer = null;
            sortingEventCompleted = null;

            Build("Происшествие завершено");

            // Keep the winter illustration visible around the card and use a
            // layered evergreen surface instead of the large plain paper panel.
            Color evergreen = new Color32(22, 65, 47, 255);
            Color deepEvergreen = new Color32(13, 43, 33, 210);
            Color ribbonRed = new Color32(151, 43, 43, 255);
            Color warmCream = new Color32(255, 246, 224, 255);
            Color softCream = new Color32(249, 235, 203, 255);

            Panel(root.transform, "Мягкая тень праздничной карточки",
                new Vector2(0.065f, 0.058f), new Vector2(0.935f, 0.942f),
                new Vector2(16f, -18f), new Vector2(8f, -10f), deepEvergreen);

            Panel(root.transform, "Внешняя золотая окантовка",
                new Vector2(0.075f, 0.075f), new Vector2(0.925f, 0.925f), gold);
            RectTransform successCard = Panel(root.transform, "Праздничная зелёная карточка",
                new Vector2(0.087f, 0.087f), new Vector2(0.913f, 0.913f), evergreen);

            // A second fine gold line creates a double frame around the dark-green surface.
            Panel(successCard, "Внутренняя золотая окантовка",
                new Vector2(0.022f, 0.022f), new Vector2(0.978f, 0.978f), gold);
            Panel(successCard, "Внутренняя хвойная поверхность",
                new Vector2(0.032f, 0.032f), new Vector2(0.968f, 0.968f), evergreen);

            // Small festive corner details keep the frame warm without crowding the content.
            ChildLabel(successCard, "✦", 22, gold,
                new Vector2(0.045f, 0.91f), new Vector2(0.12f, 0.98f), TextAnchor.MiddleCenter);
            ChildLabel(successCard, "✦", 22, gold,
                new Vector2(0.88f, 0.91f), new Vector2(0.955f, 0.98f), TextAnchor.MiddleCenter);
            ChildLabel(successCard, "❄", 17, warmCream,
                new Vector2(0.045f, 0.045f), new Vector2(0.12f, 0.11f), TextAnchor.MiddleCenter);
            ChildLabel(successCard, "❄", 17, warmCream,
                new Vector2(0.88f, 0.045f), new Vector2(0.955f, 0.11f), TextAnchor.MiddleCenter);

            // Red title ribbon with a gold backing, slim edge and star accents.
            Panel(successCard, "Золотая основа праздничной ленты",
                new Vector2(0.115f, 0.765f), new Vector2(0.885f, 0.925f), gold);
            Panel(successCard, "Красная праздничная лента",
                new Vector2(0.128f, 0.782f), new Vector2(0.872f, 0.908f), ribbonRed);
            Panel(successCard, "Золотая линия на ленте",
                new Vector2(0.145f, 0.792f), new Vector2(0.855f, 0.799f), gold);
            Panel(successCard, "Нижняя золотая линия ленты",
                new Vector2(0.145f, 0.891f), new Vector2(0.855f, 0.898f), gold);
            ChildLabel(successCard, "✦", 22, gold,
                new Vector2(0.145f, 0.815f), new Vector2(0.21f, 0.88f), TextAnchor.MiddleCenter);
            ChildLabel(successCard, "✦", 22, gold,
                new Vector2(0.79f, 0.815f), new Vector2(0.855f, 0.88f), TextAnchor.MiddleCenter);
            Text successHeading = CreateText(successCard, "Эльфам снова можно доверять!", 34, warmCream,
                new Vector2(0.20f, 0.805f), new Vector2(0.80f, 0.885f),
                TextAnchor.MiddleCenter, Vector2.zero);
            LastGiftGlobalUIAnimator successAnimator =
                successCard.GetComponentInParent<LastGiftGlobalUIAnimator>();
            if (successAnimator != null)
                successAnimator.RegisterHeading(successHeading);

            // A compact cream inset keeps the result message legible against green.
            Panel(successCard, "Золотая рамка основного текста",
                new Vector2(0.17f, 0.605f), new Vector2(0.83f, 0.745f), gold);
            Panel(successCard, "Светлая область основного текста",
                new Vector2(0.179f, 0.615f), new Vector2(0.821f, 0.735f), warmCream);
            CreateText(successCard,
                "Все подарки вернулись на свои места. Лавка снова готова принимать покупателей!",
                24, brown, new Vector2(0.205f, 0.622f), new Vector2(0.795f, 0.728f),
                TextAnchor.MiddleCenter, Vector2.zero);

            // Four small existing in-game gift sprites form a decorative reward row.
            string[] giftNames =
            {
                "МИШКА", "КОРОБКА", "ЛЕДЕНЕЦ", "СНЕЖНЫЙ ШАР"
            };
            Sprite[] giftSprites =
            {
                GetGiftSprite("МИШКА"), GetGiftSprite("КОРОБКА"),
                GetGiftSprite("ЛЕДЕНЕЦ"), GetGiftSprite("СНЕЖНЫЙ ШАР")
            };

            const float tileWidth = 0.132f;
            const float tileGap = 0.035f;
            float tileStart = (1f - (tileWidth * 4f + tileGap * 3f)) * 0.5f;

            for (int i = 0; i < giftSprites.Length; i++)
            {
                float left = tileStart + i * (tileWidth + tileGap);
                RectTransform tile = Panel(successCard, "Подарочная миниатюра " + giftNames[i],
                    new Vector2(left - 0.008f, 0.385f),
                    new Vector2(left + tileWidth + 0.008f, 0.565f), gold);
                Panel(tile, "Светлая подложка подарка",
                    new Vector2(0.045f, 0.045f), new Vector2(0.955f, 0.955f), softCream);

                ImageAt(tile, "Спрайт " + giftNames[i],
                    new Vector2(0.16f, 0.24f), new Vector2(0.84f, 0.94f),
                    giftSprites[i], Color.white);
                ChildLabel(tile, giftNames[i], 12, brown,
                    new Vector2(0.025f, 0.035f), new Vector2(0.975f, 0.23f),
                    TextAnchor.MiddleCenter);
            }

            // The burgundy reward plaque has its own gold border and clear spacing.
            Panel(successCard, "Золотая рамка награды",
                new Vector2(0.22f, 0.205f), new Vector2(0.78f, 0.345f), gold);
            RectTransform rewardPlaque = Panel(successCard, "Бордовая плашка награды",
                new Vector2(0.232f, 0.218f), new Vector2(0.768f, 0.332f), ribbonRed);
            ChildLabel(rewardPlaque,
                rewardCoins > 0 ? "+" + rewardCoins + " МОНЕТ ✦" : "БОНУС ЗА ЭТО ПРОИСШЕСТВИЕ УЖЕ ПОЛУЧЕН",
                rewardCoins > 0 ? 34 : 16, warmCream,
                new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.92f),
                TextAnchor.MiddleCenter);

            // The button is layered over a gold backplate but keeps the existing callback.
            Panel(root.transform, "Тень кнопки продолжения",
                new Vector2(0.325f, 0.112f), new Vector2(0.675f, 0.208f),
                new Vector2(5f, -5f), new Vector2(3f, -3f), deepEvergreen);
            Panel(root.transform, "Золотая окантовка кнопки продолжения",
                new Vector2(0.325f, 0.12f), new Vector2(0.675f, 0.205f), gold);
            ButtonAt("ПРОДОЛЖИТЬ РАБОТУ", green, () => continueToShop?.Invoke(),
                new Vector2(0.337f, 0.132f), new Vector2(0.663f, 0.193f));

            StartCoroutine(Pop(successCard));
        }

        /// <summary>
        /// Advances the campaign, then redraws the next order only when the progression
        /// manager has actually supplied one. Day summaries and the final screen stay visible
        /// until their own flow advances the campaign.
        /// </summary>
        private void ContinueProgressionAndRefresh()
        {
            if (Continue == null)
            {
                Gameplay();
                return;
            }

            Continue.Invoke();

            if (currentOrder != null)
                Gameplay();
        }

        public void OrderSuccess(int earned)
        {
            OrderSuccess(earned, 0, 0);
        }

        public void OrderSuccess(int earned, int wrappingBonus, int reputationBonus,
            bool allowWorkshop = true, int urgencyBonus = 0)
        {
            string customerName = currentOrder == null ? string.Empty : currentOrder.CustomerName;
            OrderSuccess(earned, wrappingBonus, reputationBonus, allowWorkshop, urgencyBonus,
                customerName, CustomerReactionTier.Standard, wrappingBonus + urgencyBonus);
        }

        /// <summary>
        /// Presents an already-awarded order result. The supplied reaction and bonus values
        /// are visual metadata only; this method never calls the progression reward system.
        /// </summary>
        public void OrderSuccess(int earned, int wrappingBonus, int reputationBonus,
            bool allowWorkshop, int urgencyBonus, string customerName,
            CustomerReactionTier reactionTier, int visualBonusEarned)
        {
            lastResultStartBalance = coins;
            coins += earned;
            order++;
            currentOrder = null;
            activeOrderQueueEntry = null;
            lastResultEarned = earned;
            lastResultWrappingBonus = wrappingBonus;
            lastResultReputationBonus = reputationBonus;
            lastResultUrgencyBonus = urgencyBonus;
            lastResultCustomerName = customerName ?? string.Empty;
            lastResultReactionTier = reactionTier;
            lastResultVisualBonus = Mathf.Max(0, visualBonusEarned);
            lastResultCanOpenWorkshop = allowWorkshop;
            RenderOrderSuccessScreen();
        }

        private void RenderOrderSuccessScreen()
        {
            Build("Заказ выполнен");

            bool isMishaFinale = string.Equals(
                lastResultCustomerName, "МИША", StringComparison.OrdinalIgnoreCase);
            RectTransform successCard = Card("Заказ выполнен!", null);
            Image customerPortraitImage = null;
            CanvasGroup customerPortraitGroup = null;
            Text smileBadge = null;

            // Reuse the same atlas sprite that is shown on the active customer panel.
            // Misha's unique scarf reaction is staged in the existing story ending instead.
            if (!isMishaFinale)
            {
                Sprite portraitSprite = GetCustomerPortrait(lastResultCustomerName);
                if (portraitSprite != null)
                {
                    Panel(successCard, "Золотая рамка портрета покупателя",
                        new Vector2(0.055f, 0.445f), new Vector2(0.265f, 0.795f), gold);
                    customerPortraitImage = ImageAt(successCard, "Портрет покупателя — реакция",
                        new Vector2(0.065f, 0.455f), new Vector2(0.255f, 0.785f),
                        portraitSprite, Color.white);
                    if (customerPortraitImage != null)
                    {
                        customerPortraitGroup = customerPortraitImage.gameObject.AddComponent<CanvasGroup>();
                        customerPortraitGroup.alpha = 0f;
                        smileBadge = ChildLabel(successCard, GetCustomerReactionFace(), 18,
                            GetCustomerReactionColor(),
                            new Vector2(0.205f, 0.455f), new Vector2(0.255f, 0.505f),
                            TextAnchor.MiddleCenter);
                        smileBadge.rectTransform.sizeDelta = new Vector2(30f, 30f);
                    }
                }
            }

            string resultMessage = GetCustomerReactionSummary();
            if (lastResultWrappingBonus > 0)
                resultMessage += "\nБонус за удачное оформление: +" + lastResultWrappingBonus + " монет.";
            if (lastResultUrgencyBonus > 0)
                resultMessage += "\nБонус за срочность: +" + lastResultUrgencyBonus + " монет.";
            if (lastResultReputationBonus > 0)
                resultMessage += "\nИдеальное сочетание! Репутация +" + lastResultReputationBonus + ".";

            string reactionLine = GetCustomerReactionLine();
            if (!string.IsNullOrEmpty(reactionLine))
            {
                Vector2 reactionMin = customerPortraitImage != null
                    ? new Vector2(0.29f, 0.625f) : new Vector2(0.08f, 0.625f);
                Vector2 reactionMax = customerPortraitImage != null
                    ? new Vector2(0.925f, 0.785f) : new Vector2(0.92f, 0.785f);
                ChildLabel(successCard, "«" + reactionLine + "»", 22, red,
                    reactionMin, reactionMax, TextAnchor.MiddleCenter);
            }

            Vector2 summaryMin = customerPortraitImage != null
                ? new Vector2(0.29f, 0.435f) : new Vector2(0.08f, 0.435f);
            Vector2 summaryMax = customerPortraitImage != null
                ? new Vector2(0.925f, 0.615f) : new Vector2(0.92f, 0.765f);
            ChildLabel(successCard, resultMessage, 18, brown,
                summaryMin, summaryMax, TextAnchor.MiddleCenter);

            ChildLabel(successCard, "+ " + lastResultEarned + " МОНЕТ ✦", 44, gold,
                new Vector2(0.10f, 0.21f), new Vector2(0.90f, 0.41f), TextAnchor.MiddleCenter);

            Panel(successCard, "Плашка текущего баланса",
                new Vector2(0.285f, 0.065f), new Vector2(0.955f, 0.175f),
                new Color32(246, 232, 199, 255));
            resultBalanceLabel = ChildLabel(successCard, "БАЛАНС: " + lastResultStartBalance,
                19, brown, new Vector2(0.30f, 0.075f),
                new Vector2(0.70f, 0.165f), TextAnchor.MiddleCenter);

            Text bonusEffect = null;
            if (lastResultVisualBonus > 0)
            {
                bonusEffect = ChildLabel(successCard, "✦ БОНУС", 15, gold,
                    new Vector2(0.735f, 0.085f), new Vector2(0.94f, 0.16f),
                    TextAnchor.MiddleCenter);
            }

            List<Text> reactionSparkles = new List<Text>();
            bool showReactionSparkles = lastResultReactionTier == CustomerReactionTier.Delighted
                || lastResultReactionTier == CustomerReactionTier.Perfect;
            if (showReactionSparkles && customerPortraitImage != null)
            {
                int sparkleCount = lastResultReactionTier == CustomerReactionTier.Perfect ? 5 : 3;
                float[,] sparkleAnchors =
                {
                    { 0.045f, 0.79f }, { 0.255f, 0.79f }, { 0.05f, 0.45f },
                    { 0.25f, 0.46f }, { 0.15f, 0.82f }
                };
                for (int i = 0; i < sparkleCount; i++)
                {
                    float x = sparkleAnchors[i, 0];
                    float y = sparkleAnchors[i, 1];
                    Text sparkle = ChildLabel(successCard, "✦", 17 + (i % 2) * 4, gold,
                        new Vector2(x, y), new Vector2(x, y), TextAnchor.MiddleCenter);
                    sparkle.rectTransform.sizeDelta = new Vector2(28f, 28f);
                    sparkle.gameObject.SetActive(false);
                    reactionSparkles.Add(sparkle);
                }
            }

            Button("СЛЕДУЮЩИЙ ПОКУПАТЕЛЬ", green, ContinueProgressionAndRefresh, 0, -245, 430, 66);
            if (lastResultCanOpenWorkshop)
                Button("УЛУЧШИТЬ ЛАВКУ", wood, () => OpenWorkshop?.Invoke(), 0, -330, 330, 58);

            orderResultPresentationRunning = true;
            orderResultPresentationRoutine = StartCoroutine(
                AnimateOrderResultPresentation(successCard, customerPortraitImage,
                    customerPortraitGroup, reactionSparkles, bonusEffect));
        }

        private string GetCustomerReactionLine()
        {
            if (string.Equals(lastResultCustomerName, "МИША", StringComparison.OrdinalIgnoreCase))
                return string.Empty;

            string normalizedName = (lastResultCustomerName ?? string.Empty).Trim().ToUpperInvariant();
            bool femaleCustomer = normalizedName == "ЭММА" || normalizedName == "ЛИЛИ"
                || normalizedName == "МИЯ" || normalizedName == "АВА" || normalizedName == "ФРЕЯ";

            string[] phrases;
            switch (lastResultReactionTier)
            {
                case CustomerReactionTier.Perfect:
                    phrases = femaleCustomer
                        ? new[]
                        {
                            "Невероятно! Каждая деталь на своём месте!",
                            "Идеально! Столько заботы в каждой мелочи!",
                            "Ты настоящий мастер упаковки!"
                        }
                        : new[]
                        {
                            "Вот это мастерство! Всё получилось идеально!",
                            "Каждая деталь на своём месте. Невероятно!",
                            "Ты настоящий мастер упаковки!"
                        };
                    break;
                case CustomerReactionTier.Disappointed:
                    phrases = femaleCustomer
                        ? new[]
                        {
                            "Спасибо, но я просила немного другое оформление.",
                            "Жаль, что не все мои пожелания по упаковке учтены.",
                            "Подарок собран, но упаковка не совсем такая, как я представляла."
                        }
                        : new[]
                        {
                            "Спасибо, но я просил немного другое оформление.",
                            "Жаль, что не все мои пожелания по упаковке учтены.",
                            "Подарок собран, но упаковка не совсем такая, как я представлял."
                        };
                    break;
                case CustomerReactionTier.Standard:
                    phrases = new[]
                    {
                        "Спасибо. Подарок получился неплохим.",
                        "Благодарю. В следующий раз можно постараться ещё аккуратнее.",
                        "Спасибо за работу. Есть несколько деталей, которые можно улучшить."
                    };
                    break;
                case CustomerReactionTier.Delighted:
                    phrases = femaleCustomer
                        ? new[]
                        {
                            "Как красиво! Именно такой подарок я и хотела!",
                            "Ты настоящий мастер упаковки!",
                            "Спасибо! Я уверена, близкому человеку очень понравится!"
                        }
                        : new[]
                        {
                            "Как красиво! Именно такой подарок я и хотел!",
                            "Ты настоящий мастер упаковки!",
                            "Спасибо! Я уверен, близкому человеку очень понравится!"
                        };
                    break;
                default:
                    phrases = femaleCustomer
                        ? new[]
                        {
                            "Спасибо! Получилось очень аккуратно.",
                            "Получилось просто замечательно!",
                            "Спасибо, я очень довольна подарком!"
                        }
                        : new[]
                        {
                            "Спасибо! Получилось очень аккуратно.",
                            "Получилось просто замечательно!",
                            "Спасибо, я очень доволен подарком!"
                        };
                    break;
            }

            int characterSeed = 0;
            for (int i = 0; i < lastResultCustomerName.Length; i++)
                characterSeed += lastResultCustomerName[i] * (i + 1);
            int index = Mathf.Abs(characterSeed + day * 7 + order * 3) % phrases.Length;
            return phrases[index];
        }

        private string GetCustomerReactionSummary()
        {
            if (string.Equals(lastResultCustomerName, "МИША", StringComparison.OrdinalIgnoreCase))
                return "Особенный подарок готов.";

            switch (lastResultReactionTier)
            {
                case CustomerReactionTier.Disappointed:
                    return "Оформление не совпало с пожеланиями покупателя. В следующий раз стоит внимательнее выбрать бумагу, ленту и открытку.";
                case CustomerReactionTier.Standard:
                    return "Заказ выполнен. Покупатель принимает подарок, но некоторые детали упаковки можно улучшить.";
                case CustomerReactionTier.Delighted:
                    return "Покупателю очень понравилось оформление подарка!";
                case CustomerReactionTier.Perfect:
                    return "Покупатель в восторге! Все пожелания выполнены, а упаковка безупречна.";
                default:
                    return "Подарок передан покупателю.";
            }
        }

        private string GetCustomerReactionFace()
        {
            switch (lastResultReactionTier)
            {
                case CustomerReactionTier.Disappointed: return ":(";
                case CustomerReactionTier.Standard: return ":|";
                case CustomerReactionTier.Delighted: return ":)";
                case CustomerReactionTier.Perfect: return ":D";
                default: return ":|";
            }
        }

        private Color GetCustomerReactionColor()
        {
            switch (lastResultReactionTier)
            {
                case CustomerReactionTier.Disappointed: return new Color32(176, 76, 65, 255);
                case CustomerReactionTier.Standard: return wood;
                case CustomerReactionTier.Delighted: return green;
                case CustomerReactionTier.Perfect: return gold;
                default: return brown;
            }
        }

        private IEnumerator AnimateOrderResultPresentation(RectTransform successCard,
            Image portraitImage, CanvasGroup portraitGroup, List<Text> reactionSparkles, Text bonusEffect)
        {
            const float duration = 0.92f;
            RectTransform portraitRect = portraitImage == null ? null : portraitImage.rectTransform;

            List<Text> coinTokens = new List<Text>();
            List<Vector2> coinTargets = new List<Vector2>();
            List<float> coinDelays = new List<float>();
            int coinCount = Mathf.Clamp(3 + lastResultEarned / 25, 3, 7);
            for (int i = 0; i < coinCount; i++)
            {
                float anchorX = 0.39f + (i % 5) * 0.055f;
                const float anchorY = 0.42f;
                Text token = ChildLabel(successCard, "●", 20, gold,
                    new Vector2(anchorX, anchorY), new Vector2(anchorX, anchorY),
                    TextAnchor.MiddleCenter);
                token.rectTransform.sizeDelta = new Vector2(26f, 26f);
                coinTokens.Add(token);
                coinTargets.Add(new Vector2(
                    (0.5f - anchorX) * successCard.rect.width,
                    (0.12f - anchorY) * successCard.rect.height));
                coinDelays.Add(0.10f + i * 0.075f);
            }

            for (int i = 0; i < reactionSparkles.Count; i++)
                reactionSparkles[i].gameObject.SetActive(true);

            float elapsed = 0f;
            while (elapsed < duration && successCard != null)
            {
                elapsed += Time.unscaledDeltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);
                float eased = 1f - Mathf.Pow(1f - progress, 3f);

                if (portraitRect != null && portraitGroup != null)
                {
                    float scale = Mathf.Lerp(0.84f, 1f, eased);
                    bool blink = elapsed > 0.46f && elapsed < 0.54f;
                    portraitRect.localScale = new Vector3(scale, scale * (blink ? 0.88f : 1f), scale);
                    float nodStrength = lastResultReactionTier == CustomerReactionTier.Perfect
                        ? 2.4f
                        : lastResultReactionTier == CustomerReactionTier.Delighted ? 1.8f
                        : lastResultReactionTier == CustomerReactionTier.Standard ? 0.75f : 0.45f;
                    float headTilt = lastResultReactionTier == CustomerReactionTier.Disappointed
                        ? -1.8f : 0f;
                    float headMotion = Mathf.Sin(elapsed * 6.5f) * nodStrength
                        * (1f - progress * 0.55f);
                    if (lastResultReactionTier == CustomerReactionTier.Disappointed)
                        headMotion += Mathf.Sin(elapsed * 9f) * 0.35f;
                    portraitRect.localRotation = Quaternion.Euler(
                        0f, 0f, headTilt + headMotion);
                    portraitGroup.alpha = Mathf.Clamp01(progress * 2.4f);
                }

                for (int i = 0; i < reactionSparkles.Count; i++)
                {
                    Text sparkle = reactionSparkles[i];
                    if (sparkle == null) continue;
                    float phase = Mathf.Repeat(elapsed * 1.5f + i * 0.19f, 1f);
                    float pulse = Mathf.Sin(phase * Mathf.PI);
                    sparkle.rectTransform.localScale = Vector3.one * (0.65f + pulse * 0.55f);
                    Color sparkleColor = gold;
                    sparkleColor.a = 0.25f + pulse * 0.75f;
                    sparkle.color = sparkleColor;
                }

                for (int i = 0; i < coinTokens.Count; i++)
                {
                    Text token = coinTokens[i];
                    if (token == null) continue;
                    float travel = Mathf.Clamp01((elapsed - coinDelays[i]) / 0.62f);
                    float tokenEase = 1f - Mathf.Pow(1f - travel, 2f);
                    token.rectTransform.anchoredPosition = Vector2.Lerp(
                        Vector2.zero, coinTargets[i], tokenEase);
                    Color tokenColor = gold;
                    tokenColor.a = 1f - travel * 0.35f;
                    token.color = tokenColor;
                    token.rectTransform.localScale = Vector3.one * (1f - travel * 0.28f);
                }

                if (resultBalanceLabel != null)
                {
                    float balanceProgress = Mathf.Clamp01(elapsed / 0.82f);
                    int displayedBalance = Mathf.RoundToInt(Mathf.Lerp(
                        lastResultStartBalance, coins, balanceProgress));
                    resultBalanceLabel.text = LastGiftLocalization.Tr("БАЛАНС: " + displayedBalance);
                }

                if (bonusEffect != null)
                {
                    Color bonusColor = gold;
                    bonusColor.a = 0.45f + (Mathf.Sin(elapsed * 8f) + 1f) * 0.25f;
                    bonusEffect.color = bonusColor;
                }

                yield return null;
            }

            if (resultBalanceLabel != null)
                resultBalanceLabel.text = LastGiftLocalization.Tr("БАЛАНС: " + coins);
            if (portraitGroup != null)
                portraitGroup.alpha = 1f;
            if (portraitRect != null)
            {
                portraitRect.localScale = Vector3.one;
                portraitRect.localRotation = Quaternion.identity;
            }
            for (int i = 0; i < coinTokens.Count; i++)
            {
                if (coinTokens[i] != null)
                    Destroy(coinTokens[i].gameObject);
            }

            orderResultPresentationRunning = false;
            orderResultPresentationRoutine = null;
        }

        public void DayEnd(int orders, int earnings)
        {
            day++;
            Build("Конец дня");
            Card("Рабочий день окончен!", "Выполнено заказов: " + orders + "\nЗаработано монет: " + earnings + "\n\nОтличная работа! Завтра лавка снова откроется.");
            Button("НАЧАТЬ НОВЫЙ ДЕНЬ", green, ContinueProgressionAndRefresh, 0, -250, 380, 70);
        }

        public void FinalScreen(GameSummaryData summary)
        {
            Build("Финал");
            // Keep the final festive card clean: its long summary text was obscured
            // by the decorative wooden layers, so only the title remains.
            Card("Последний подарок", null);
            Button("ИГРАТЬ СНОВА", green, () =>
            {
                day = 1;
                coins = 0;
                reputation = 0;
                order = 1;
                currentOrder = null;
                placedGiftCount = 0;
                placedGiftNames.Clear();
                MainMenu();
            }, 0, -250, 340, 70);
        }

        public void FinalScreen()
        {
            FinalScreen(null);
        }

        private void SetStatus(string message, bool success)
        {
            if (feedback == null)
                return;

            feedback.text = LastGiftLocalization.Tr(message);
            feedback.color = success ? green : red;
        }

        private RectTransform FestivePanel(
            Transform parent,
            string objectName,
            Vector2 min,
            Vector2 max,
            Color surface)
        {
            Color shadow = new Color32(43, 29, 23, 105);
            Vector2 shadowOffset = new Vector2(8f, -7f);
            Panel(parent, objectName + " — мягкая тень",
                min, max, shadowOffset, shadowOffset, shadow);
            Panel(parent, objectName + " — деревянная основа", min, max, wood);

            Vector2 goldInset = new Vector2(0.005f, 0.005f);
            Panel(parent, objectName + " — золотая окантовка",
                min + goldInset, max - goldInset, gold);

            Vector2 surfaceInset = new Vector2(0.012f, 0.012f);
            return Panel(parent, objectName + " — внутренняя поверхность",
                min + surfaceInset, max - surfaceInset, surface);
        }

        private RectTransform FestiveHeader(
            Transform parent,
            string objectName,
            string title,
            Vector2 min,
            Vector2 max,
            Color ribbonColor,
            int fontSize,
            bool showStars = true)
        {
            Panel(parent, objectName + " — золотая основа", min, max, gold);

            Vector2 inset = new Vector2(0.006f, 0.006f);
            RectTransform ribbon = Panel(parent, objectName + " — цветная лента",
                min + inset, max - inset, ribbonColor);

            Panel(parent, objectName + " — верхний золотой кант",
                new Vector2(min.x + 0.018f, max.y - 0.014f),
                new Vector2(max.x - 0.018f, max.y - 0.008f), gold);
            Panel(parent, objectName + " — нижний золотой кант",
                new Vector2(min.x + 0.018f, min.y + 0.008f),
                new Vector2(max.x - 0.018f, min.y + 0.014f), gold);

            float sideInset = showStars ? 0.075f : 0.018f;
            if (showStars)
            {
                ChildLabel(parent, "✦", Mathf.Max(12, fontSize - 3), gold,
                    new Vector2(min.x + 0.012f, min.y + 0.012f),
                    new Vector2(min.x + 0.072f, max.y - 0.012f), TextAnchor.MiddleCenter);
                ChildLabel(parent, "✦", Mathf.Max(12, fontSize - 3), gold,
                    new Vector2(max.x - 0.072f, min.y + 0.012f),
                    new Vector2(max.x - 0.012f, max.y - 0.012f), TextAnchor.MiddleCenter);
            }

            Text heading = ChildLabel(parent, title, fontSize, paper,
                new Vector2(min.x + sideInset, min.y + 0.015f),
                new Vector2(max.x - sideInset, max.y - 0.015f),
                TextAnchor.MiddleCenter);
            LastGiftGlobalUIAnimator animator =
                parent.GetComponentInParent<LastGiftGlobalUIAnimator>();
            if (animator != null)
                animator.RegisterHeading(heading);

            return ribbon;
        }

        private void AddGoldOutline(GameObject target, float distance)
        {
            if (target == null) return;

            Outline outline = target.GetComponent<Outline>();
            if (outline == null)
                outline = target.AddComponent<Outline>();

            outline.effectColor = gold;
            outline.effectDistance = new Vector2(distance, -distance);
            outline.useGraphicAlpha = false;
        }

        private RectTransform Card(string title, string body, bool isMainMenu = false)
        {
            bool isTutorial = title == "Как играть";
            bool isOrderSuccess = title == "Заказ выполнен!";
            bool isFinalGift = title == "Последний подарок";
            // The tutorial spans almost the full screen, while leaving a clear
            // strip below for its separate start button.
            Vector2 cardMin = isTutorial
                ? new Vector2(0.025f, 0.21f)
                : isOrderSuccess ? new Vector2(0.12f, 0.26f) : new Vector2(0.12f, 0.36f);
            Vector2 cardMax = isTutorial
                ? new Vector2(0.975f, 0.91f)
                : isOrderSuccess ? new Vector2(0.88f, 0.92f) : new Vector2(0.88f, 0.88f);

            if (isMainMenu)
            {
                RectTransform festiveCard = FestivePanel(
                    root.transform, "Праздничная карточка главного меню",
                    cardMin, cardMax, paper);

                Panel(festiveCard, "Золотая основа заголовка",
                    new Vector2(0.035f, 0.785f), new Vector2(0.965f, 0.975f), gold);
                Panel(festiveCard, "Бордовая праздничная лента",
                    new Vector2(0.045f, 0.800f), new Vector2(0.955f, 0.960f), red);
                Panel(festiveCard, "Золотая линия ленты сверху",
                    new Vector2(0.045f, 0.948f), new Vector2(0.955f, 0.960f), gold);
                Panel(festiveCard, "Золотая линия ленты снизу",
                    new Vector2(0.045f, 0.800f), new Vector2(0.955f, 0.812f), gold);

                ChildLabel(festiveCard, "✦", 23, gold,
                    new Vector2(0.055f, 0.825f), new Vector2(0.155f, 0.935f), TextAnchor.MiddleCenter);
                ChildLabel(festiveCard, "✦", 23, gold,
                    new Vector2(0.845f, 0.825f), new Vector2(0.945f, 0.935f), TextAnchor.MiddleCenter);
                CreateText(festiveCard, title, 34, paper,
                    new Vector2(0.15f, 0.815f), new Vector2(0.85f, 0.95f),
                    TextAnchor.MiddleCenter, Vector2.zero);

                Panel(festiveCard, "Золотая рамка приветственного текста",
                    new Vector2(0.065f, 0.105f), new Vector2(0.935f, 0.755f), gold);
                Panel(festiveCard, "Кремовая подложка приветственного текста",
                    new Vector2(0.075f, 0.120f), new Vector2(0.925f, 0.740f), cream);
                CreateText(festiveCard, body, 25, brown,
                    new Vector2(0.105f, 0.16f), new Vector2(0.895f, 0.70f),
                    TextAnchor.MiddleCenter, Vector2.zero);

                return festiveCard;
            }

            RectTransform card = FestivePanel(root.transform, "Праздничная карточка — " + title,
                cardMin, cardMax, paper);

            FestiveHeader(card, "Заголовок карточки — " + title, title,
                new Vector2(0.04f, 0.83f), new Vector2(0.96f, 0.975f),
                isOrderSuccess ? red : green, isTutorial ? 32 : 30);

            Vector2 bodyMin = isOrderSuccess
                ? new Vector2(0.075f, 0.44f)
                : new Vector2(isTutorial ? 0.035f : 0.075f, 0.10f);
            Vector2 bodyMax = isOrderSuccess
                ? new Vector2(0.925f, 0.79f)
                : new Vector2(isTutorial ? 0.965f : 0.925f, isTutorial ? 0.82f : 0.70f);
            // Create the text backing only when the card actually contains body copy.
            // The final-gift screen intentionally has no body text; leaving its old
            // cream text panel in place creates an empty white rectangle behind the
            // ending artwork.
            if (!string.IsNullOrEmpty(body))
            {
                Vector2 insetMin = isFinalGift
                    ? new Vector2(0.018f, 0.018f)
                    : bodyMin - new Vector2(0.018f, 0.015f);
                Vector2 insetMax = isFinalGift
                    ? new Vector2(0.982f, 0.81f)
                    : bodyMax + new Vector2(0.018f, 0.012f);
                FestivePanel(card, "Светлая область текста — " + title,
                    insetMin, insetMax, cream);

                CreateText(card, body, isTutorial ? 24 : 27, brown,
                    bodyMin, bodyMax, TextAnchor.MiddleCenter, Vector2.zero);
            }

            return card;
        }

        private RectTransform Panel(Transform parent, string objectName, Vector2 min, Vector2 max, Color color)
        {
            return Panel(parent, objectName, min, max, Vector2.zero, Vector2.zero, color);
        }

        private RectTransform Panel(Transform parent, string objectName, Vector2 min, Vector2 max, Vector2 size, Vector2 position, Color color)
        {
            GameObject panel = new GameObject(objectName, typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(parent, false);

            RectTransform rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.sizeDelta = size;
            rect.anchoredPosition = position;

            Image image = panel.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return rect;
        }

        private Text Label(string value, int size, Color color, Vector2 min, Vector2 max, TextAnchor alignment)
        {
            Text label = CreateText(root.transform, value, size, color, min, max, alignment, Vector2.zero);
            if (size >= 24 && value != null && value.Length <= 54
                && value.IndexOf('\n') < 0 && root != null)
            {
                LastGiftGlobalUIAnimator animator =
                    root.GetComponent<LastGiftGlobalUIAnimator>();
                if (animator != null)
                    animator.RegisterHeading(label);
            }

            return label;
        }

        private Text ChildLabel(Transform parent, string value, int size, Color color, Vector2 min, Vector2 max, TextAnchor alignment)
        {
            return CreateText(parent, value, size, color, min, max, alignment, Vector2.zero);
        }

        private float GetUiCanvasScaleFactor()
        {
            if (canvas == null)
                return 1f;

            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler == null || scaler.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize)
                return Mathf.Max(0.01f, canvas.scaleFactor);

            float referenceWidth = Mathf.Max(1f, scaler.referenceResolution.x);
            float referenceHeight = Mathf.Max(1f, scaler.referenceResolution.y);
            float widthScale = Mathf.Max(0.01f, Screen.width / referenceWidth);
            float heightScale = Mathf.Max(0.01f, Screen.height / referenceHeight);

            if (scaler.screenMatchMode == CanvasScaler.ScreenMatchMode.Expand)
                return Mathf.Min(widthScale, heightScale);
            if (scaler.screenMatchMode == CanvasScaler.ScreenMatchMode.Shrink)
                return Mathf.Max(widthScale, heightScale);

            float match = Mathf.Clamp01(scaler.matchWidthOrHeight);
            return Mathf.Max(0.01f, Mathf.Pow(widthScale, 1f - match) * Mathf.Pow(heightScale, match));
        }

        private Text CreateText(Transform parent, string value, int size, Color color, Vector2 min, Vector2 max, TextAnchor alignment, Vector2 sizeDelta)
        {
            GameObject textObject = new GameObject("Текст", typeof(RectTransform), typeof(Text));
            textObject.transform.SetParent(parent, false);

            RectTransform rect = textObject.GetComponent<RectTransform>();
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.sizeDelta = sizeDelta;

            Text text = textObject.GetComponent<Text>();
            text.font = font;
            text.text = LastGiftLocalization.Tr(value);
            float canvasScaleFactor = GetUiCanvasScaleFactor();
            int minimumPixelSize = Mathf.Max(25,
                Mathf.RoundToInt(size * Mathf.Max(1.2f, minimumFontScale)));
            int minimumCanvasSize = Mathf.CeilToInt(25f / canvasScaleFactor);
            int readableSize = Mathf.Max(minimumCanvasSize,
                Mathf.RoundToInt(size * Mathf.Max(1.6f, uiFontScale)));
            int minimumReadableSize = Mathf.Min(readableSize,
                Mathf.Max(minimumCanvasSize, minimumPixelSize));
            text.fontSize = readableSize;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = minimumReadableSize;
            text.resizeTextMaxSize = readableSize;
            text.color = color;
            text.alignment = alignment;
            text.fontStyle = FontStyle.Bold;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.raycastTarget = false;
            return text;
        }

        private Image ImageAt(Transform parent, string objectName, Vector2 min, Vector2 max, Sprite sprite, Color color)
        {
            if (sprite == null)
                return null;

            GameObject imageObject = new GameObject(objectName, typeof(RectTransform), typeof(Image));
            imageObject.transform.SetParent(parent, false);

            RectTransform rect = imageObject.GetComponent<RectTransform>();
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            Image image = imageObject.GetComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        private void CreateVolumeControl(
            Transform parent,
            string caption,
            float initialValue,
            float top,
            Action<float> onValueChanged)
        {
            // Keep the captions visually closer to their corresponding sliders.
            ChildLabel(parent, caption, 23, brown,
                new Vector2(0.16f, top - 0.025f),
                new Vector2(0.70f, top + 0.065f),
                TextAnchor.MiddleLeft);

            Text valueLabel = ChildLabel(parent,
                Mathf.RoundToInt(initialValue * 100f) + "%", 21, brown,
                new Vector2(0.72f, top - 0.025f),
                new Vector2(0.84f, top + 0.065f),
                TextAnchor.MiddleRight);

            Slider slider = CreateVolumeSlider(parent, caption, top);
            slider.SetValueWithoutNotify(Mathf.Clamp01(initialValue));
            slider.onValueChanged.AddListener(value =>
            {
                valueLabel.text = Mathf.RoundToInt(value * 100f) + "%";
                onValueChanged?.Invoke(value);
            });
        }

        private Slider CreateVolumeSlider(Transform parent, string sliderName, float top)
        {
            GameObject sliderObject = new GameObject(
                "Ползунок " + sliderName,
                typeof(RectTransform),
                typeof(Slider));
            sliderObject.transform.SetParent(parent, false);

            RectTransform sliderRect = sliderObject.GetComponent<RectTransform>();
            sliderRect.anchorMin = new Vector2(0.16f, top - 0.09f);
            sliderRect.anchorMax = new Vector2(0.84f, top - 0.02f);
            sliderRect.offsetMin = Vector2.zero;
            sliderRect.offsetMax = Vector2.zero;

            GameObject backgroundObject = new GameObject(
                "Дорожка", typeof(RectTransform), typeof(Image));
            backgroundObject.transform.SetParent(sliderObject.transform, false);
            RectTransform backgroundRect = backgroundObject.GetComponent<RectTransform>();
            backgroundRect.anchorMin = Vector2.zero;
            backgroundRect.anchorMax = Vector2.one;
            backgroundRect.offsetMin = Vector2.zero;
            backgroundRect.offsetMax = Vector2.zero;

            Image backgroundImage = backgroundObject.GetComponent<Image>();
            backgroundImage.color = new Color32(117, 86, 62, 255);
            backgroundImage.raycastTarget = true;

            GameObject fillAreaObject = new GameObject("Область заполнения", typeof(RectTransform));
            fillAreaObject.transform.SetParent(sliderObject.transform, false);
            RectTransform fillAreaRect = fillAreaObject.GetComponent<RectTransform>();
            fillAreaRect.anchorMin = Vector2.zero;
            fillAreaRect.anchorMax = Vector2.one;
            fillAreaRect.offsetMin = new Vector2(12f, 0f);
            fillAreaRect.offsetMax = new Vector2(-12f, 0f);

            GameObject fillObject = new GameObject("Заполнение", typeof(RectTransform), typeof(Image));
            fillObject.transform.SetParent(fillAreaObject.transform, false);
            RectTransform fillRect = fillObject.GetComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;
            Image fillImage = fillObject.GetComponent<Image>();
            fillImage.color = gold;
            fillImage.raycastTarget = false;

            GameObject handleAreaObject = new GameObject("Область бегунка", typeof(RectTransform));
            handleAreaObject.transform.SetParent(sliderObject.transform, false);
            RectTransform handleAreaRect = handleAreaObject.GetComponent<RectTransform>();
            handleAreaRect.anchorMin = Vector2.zero;
            handleAreaRect.anchorMax = Vector2.one;
            handleAreaRect.offsetMin = new Vector2(12f, 0f);
            handleAreaRect.offsetMax = new Vector2(-12f, 0f);

            GameObject handleObject = new GameObject("Бегунок", typeof(RectTransform), typeof(Image));
            handleObject.transform.SetParent(handleAreaObject.transform, false);
            RectTransform handleRect = handleObject.GetComponent<RectTransform>();
            handleRect.anchorMin = new Vector2(0f, 0.5f);
            handleRect.anchorMax = new Vector2(0f, 0.5f);
            handleRect.pivot = new Vector2(0.5f, 0.5f);
            handleRect.sizeDelta = new Vector2(26f, 26f);

            Image handleImage = handleObject.GetComponent<Image>();
            handleImage.color = paper;
            handleImage.raycastTarget = true;
            AddGoldOutline(handleObject, 1.5f);

            Slider slider = sliderObject.GetComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;
            slider.direction = Slider.Direction.LeftToRight;
            slider.fillRect = fillRect;
            slider.handleRect = handleRect;
            slider.targetGraphic = handleImage;

            return slider;
        }

        private void Button(string caption, Color color, Action action, float x, float y, float width, float height)
        {
            GameObject buttonObject = new GameObject("Кнопка " + caption, typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(root.transform, false);

            RectTransform rect = buttonObject.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(x, y);

            Image background = buttonObject.GetComponent<Image>();
            background.color = color;

            Button button = buttonObject.GetComponent<Button>();
            LastGiftButtonHover.Attach(button);
            ColorBlock colors = button.colors;
            colors.normalColor = color;
            colors.highlightedColor = Color.Lerp(color, Color.white, 0.18f);
            colors.pressedColor = Color.Lerp(color, Color.black, 0.18f);
            colors.selectedColor = Color.Lerp(color, Color.white, 0.12f);
            button.colors = colors;
            button.onClick.AddListener(() => action?.Invoke());
            AddGoldOutline(buttonObject, 2f);

            Text label = ChildLabel(buttonObject.transform, caption, 18, paper,
                Vector2.zero, Vector2.one, TextAnchor.MiddleCenter);
            label.raycastTarget = false;
        }

        private void ButtonAt(string caption, Color color, Action action, Vector2 min, Vector2 max)
        {
            GameObject buttonObject = new GameObject("Кнопка " + caption, typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(root.transform, false);

            RectTransform rect = buttonObject.GetComponent<RectTransform>();
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            Image background = buttonObject.GetComponent<Image>();
            background.color = color;

            Button button = buttonObject.GetComponent<Button>();
            LastGiftButtonHover.Attach(button);
            ColorBlock colors = button.colors;
            colors.normalColor = color;
            colors.highlightedColor = Color.Lerp(color, Color.white, 0.18f);
            colors.pressedColor = Color.Lerp(color, Color.black, 0.18f);
            colors.selectedColor = Color.Lerp(color, Color.white, 0.12f);
            button.colors = colors;
            button.onClick.AddListener(() => action?.Invoke());
            AddGoldOutline(buttonObject, 2f);

            Text label = ChildLabel(buttonObject.transform, caption, 18, paper,
                Vector2.zero, Vector2.one, TextAnchor.MiddleCenter);
            label.raycastTarget = false;
        }

        private IEnumerator Pop(Transform target)
        {
            target.localScale = Vector3.one * 0.85f;
            float elapsed = 0f;

            while (elapsed < 0.2f)
            {
                elapsed += Time.deltaTime;
                if (target != null)
                    target.localScale = Vector3.Lerp(Vector3.one * 0.85f, Vector3.one, elapsed / 0.2f);
                yield return null;
            }

            if (target != null)
                target.localScale = Vector3.one;
        }
    }
}