using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TheLastGift.Audio;

namespace TheLastGift.UI
{
    /// <summary>
    /// Plays the story ending as a lightweight, procedural uGUI sequence.
    /// The controller is attached by OrderProgressionUIAdapter only when the campaign ends.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LastGiftEndingController : MonoBehaviour
    {
        private static readonly Color32 WarmCream = new Color32(248, 235, 205, 255);
        private static readonly Color32 Wood = new Color32(105, 64, 43, 255);
        private static readonly Color32 Gold = new Color32(225, 180, 91, 255);
        private static readonly Color32 Evergreen = new Color32(38, 83, 61, 255);
        private static readonly Color32 Burgundy = new Color32(151, 48, 47, 255);

        private sealed class SnowParticle
        {
            public RectTransform Rect;
            public float FallSpeed;
            public float Drift;
            public float Phase;
        }

        private readonly List<SnowParticle> snowParticles = new List<SnowParticle>();
        private readonly System.Random random = new System.Random(2412);
        private readonly List<Image> badGarlandLights = new List<Image>();

        private LastGiftUIController ui;
        private GameSummaryData campaignSummary;
        private bool goodEnding = true;
        private CanvasGroup campaignSummaryGroup;
        private RectTransform streetMother;
        private RectTransform streetShopkeeper;
        private RectTransform streetGift;
        private RectTransform badDisplayScarf;
        private RectTransform badShopDoor;
        private Image badShopAmbient;
        private Image badStreetShopGlow;
        private Canvas canvas;
        private GameObject overlayRoot;
        private CanvasGroup overlayGroup;
        private RectTransform interiorGroup;
        private RectTransform shopBoy;
        private RectTransform shopkeeper;
        private RectTransform streetGroup;
        private RectTransform streetBackground;
        private RectTransform streetBoy;
        private LastGiftSnowFootprintTrail streetFootprintTrail;
        private LastGiftSnowFootprintTrailSettings footprintTrailSettings;
        private RectTransform gift;
        private RectTransform safeAreaRoot;
        private RectTransform captionUiRoot;
        private RectTransform captionPanel;
        private RectTransform captionPortraitArea;
        private Text captionSpeakerText;
        private Text captionText;
        private LastGiftDialogueAnimator dialogueAnimator;
        private GameObject skipButton;
        private CanvasGroup finalCardGroup;
        private CanvasGroup quoteGroup;
        private CanvasGroup endGroup;
        private Sprite whiteSprite;
        private Sprite circleSprite;
        private Texture2D whiteTexture;
        private Texture2D circleTexture;
        private Texture2D interiorTexture;
        private Texture2D streetTexture;
        private Sprite interiorSprite;
        private Sprite streetSprite;
        private Coroutine sequence;
        private bool skipRequested;
        private bool finalCardShown;
        private bool restarting;
        private bool waitingForCaption;
        private bool captionAdvanceRequested;

        /// <summary>Compatibility entry point for callers that still request the original positive ending.</summary>
        public void Play(LastGiftUIController uiController)
        {
            Play(uiController, null, true);
        }

        /// <summary>Starts one of the two campaign endings after the shared recap.</summary>
        public void Play(LastGiftUIController uiController, GameSummaryData summary, bool showGoodEnding)
        {
            Play(uiController, summary, showGoodEnding, null);
        }

        public void Play(
            LastGiftUIController uiController,
            GameSummaryData summary,
            bool showGoodEnding,
            LastGiftSnowFootprintTrailSettings trailSettings)
        {
            if (overlayRoot != null || uiController == null)
                return;

            ui = uiController;
            campaignSummary = summary;
            goodEnding = showGoodEnding;
            footprintTrailSettings = trailSettings ?? (goodEnding
                ? LastGiftSnowFootprintTrailSettings.CreateGoodEndingDefaults()
                : LastGiftSnowFootprintTrailSettings.CreateBadEndingDefaults());
            LastGiftShopAtmosphere.ApplyEndingMood(showGoodEnding);
            LastGiftAudioManager.PlayMusic(LastGiftMusicTheme.Ending, 1.8f);
            canvas = ui.GetComponentInChildren<Canvas>(true);
            if (canvas == null)
            {
                Debug.LogError("LastGiftEndingController: UI Canvas was not found.", this);
                return;
            }

            CreateRuntimeSprites();
            BuildEndingScene();
            BuildCampaignSummaryCard();

            // The ending is a full-screen cinematic above the ordinary UI. Keep its
            // root above the "Финал" screen and any delayed screen-transition roots.
            overlayRoot.transform.SetAsLastSibling();
            LastGiftGlobalUIAnimator.Attach(overlayRoot).AttachContentOnly();
            sequence = StartCoroutine(PlaySequence());
        }

        private void LateUpdate()
        {
            if (overlayRoot != null && canvas != null
                && overlayRoot.transform.parent == canvas.transform
                && overlayRoot.transform.GetSiblingIndex() != canvas.transform.childCount - 1)
            {
                overlayRoot.transform.SetAsLastSibling();
            }
        }

        private void Update()
        {
            if (restarting || overlayRoot == null)
                return;

            // Space is the only dialogue control: first press completes typing,
            // second press advances to the next line.
            if (!finalCardShown && !skipRequested && waitingForCaption
                && Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
            {
                // One Space always advances immediately. Finish any active
                // typewriter/transition first so it cannot consume extra key presses.
                if (dialogueAnimator != null && dialogueAnimator.IsTyping)
                    dialogueAnimator.CompleteTyping();
                captionAdvanceRequested = true;
            }

            // Freeze the scene and snow while a caption is waiting for the player.
            if (skipRequested || finalCardShown || waitingForCaption || snowParticles.Count == 0)
                return;

            RectTransform rootRect = overlayRoot.GetComponent<RectTransform>();
            float halfWidth = rootRect.rect.width * 0.5f;
            float halfHeight = rootRect.rect.height * 0.5f;
            float delta = Time.unscaledDeltaTime;

            for (int i = 0; i < snowParticles.Count; i++)
            {
                SnowParticle particle = snowParticles[i];
                Vector2 position = particle.Rect.anchoredPosition;
                position.y -= particle.FallSpeed * delta;
                position.x += Mathf.Sin(Time.unscaledTime * 0.65f + particle.Phase)
                    * particle.Drift * delta;

                if (position.y < -halfHeight - 18f)
                {
                    position.y = halfHeight + 18f;
                    position.x = (float)(random.NextDouble() * 2.0 - 1.0) * halfWidth;
                }

                particle.Rect.anchoredPosition = position;
            }
        }

        private IEnumerator PlaySequence()
        {
            yield return Fade(overlayGroup, 0f, 1f, 1.0f);

            // The previous shop UI remains a live Canvas underneath the cinematic.
            // Hide its root objects after the transition has covered the screen so
            // no old button, label or hit target can peek through the house artwork.
            HideUnderlyingCanvasRoots();

            if (!skipRequested && goodEnding)
            {
                // The boy is already visible as the good-ending shop scene fades in.
                LastGiftAudioManager.PlaySfx(LastGiftSoundEffect.CustomerDoorbell);
                if (ui != null)
                    ui.NotifyShopCatCustomerArrived();
            }

            if (!skipRequested && campaignSummaryGroup != null)
                yield return ShowCampaignSummary();

            if (!goodEnding)
            {
                if (!skipRequested)
                    yield return PlayBadEndingSequence();
                yield return ShowFinalCard();
                sequence = null;
                yield break;
            }

            if (!skipRequested)
                yield return WaitForCaption("Рассказчик", "Вечер 24 декабря. Покупатели остались довольны, а лавка благополучно пережила праздничный день.", "Хозяин лавки");

            if (!skipRequested)
                yield return WaitForCaption("Рассказчик", "Шарф для мамы Миши наконец готов. Осталось вручить подарок мальчику, чтобы он успел встретить маму после её ночной смены.", "Миша");

            if (!skipRequested)
                yield return WaitForCaption("Рассказчик", "Хозяин лавки бережно протягивает мальчику красиво упакованный шарф для мамы.", "Хозяин лавки");

            if (!skipRequested)
            {
                if (dialogueAnimator != null && dialogueAnimator.IsVisible)
                    yield return dialogueAnimator.HideAndWait(0.22f);
                yield return HandOverGift();
                yield return ThankShopkeeper();
                ui.NotifyShopCatEndingMoment();
            }

            if (!skipRequested)
                yield return WaitForCaption("Миша", "Спасибо! Мама будет очень рада.");

            if (!skipRequested)
            {
                yield return WaitForCaption("Рассказчик", "С подарком в руках он выходит в рождественскую ночь.", "Миша");
                if (dialogueAnimator != null && dialogueAnimator.IsVisible)
                    yield return dialogueAnimator.HideAndWait(0.22f);
                yield return CrossToStreet();
            }

            if (!skipRequested)
            {
                yield return WaitForCaption("Рассказчик", "Он спешит встретить маму-медсестру после её ночной рождественской смены.", "Миша");
                if (dialogueAnimator != null && dialogueAnimator.IsVisible)
                    yield return dialogueAnimator.HideAndWait(0.22f);
                yield return WalkIntoNight();
                if (!skipRequested)
                {
                    yield return WaitForCaption("Рассказчик", "У фонаря его ждёт мама, которая только что закончила рождественскую смену.", "Миша");
                    if (dialogueAnimator != null && dialogueAnimator.IsVisible)
                        yield return dialogueAnimator.HideAndWait(0.22f);
                    yield return MeetMotherAndHug();
                    yield return WaitForCaption("Мама", "Как же он мне идёт. Спасибо, мой родной!");
                    yield return WaitForCaption("Рассказчик", "Мама крепко обнимает Мишу. Хозяин лавки смотрит на них издалека и улыбается.", "Миша");
                }
            }

            yield return ShowFinalCard();
            sequence = null;
        }

        private void ConfigureOverlayCanvas()
        {
            if (overlayRoot == null || canvas == null)
                return;

            // A nested, high-order canvas keeps stray controls from other UI layers
            // from appearing through gaps in the cinematic artwork.
            Canvas endingCanvas = overlayRoot.GetComponent<Canvas>();
            if (endingCanvas == null)
                endingCanvas = overlayRoot.AddComponent<Canvas>();
            endingCanvas.renderMode = canvas.renderMode;
            endingCanvas.overrideSorting = true;
            endingCanvas.sortingOrder = Mathf.Max(2000, canvas.sortingOrder + 100);
            endingCanvas.worldCamera = canvas.worldCamera;
            endingCanvas.planeDistance = canvas.planeDistance;

            CanvasScaler sourceScaler = canvas.GetComponent<CanvasScaler>();
            CanvasScaler endingScaler = overlayRoot.GetComponent<CanvasScaler>();
            if (endingScaler == null)
                endingScaler = overlayRoot.AddComponent<CanvasScaler>();
            if (sourceScaler != null)
            {
                endingScaler.uiScaleMode = sourceScaler.uiScaleMode;
                endingScaler.referenceResolution = sourceScaler.referenceResolution;
                endingScaler.screenMatchMode = sourceScaler.screenMatchMode;
                endingScaler.matchWidthOrHeight = sourceScaler.matchWidthOrHeight;
                endingScaler.referencePixelsPerUnit = sourceScaler.referencePixelsPerUnit;
                endingScaler.fallbackScreenDPI = sourceScaler.fallbackScreenDPI;
                endingScaler.defaultSpriteDPI = sourceScaler.defaultSpriteDPI;
            }
            else
            {
                endingScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                endingScaler.referenceResolution = new Vector2(1920f, 1080f);
                endingScaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                endingScaler.matchWidthOrHeight = 0.5f;
            }

            if (overlayRoot.GetComponent<GraphicRaycaster>() == null)
                overlayRoot.AddComponent<GraphicRaycaster>();

            Image inputBlocker = AddImage(
                overlayRoot.transform,
                "Блокировка скрытого интерфейса",
                whiteSprite,
                new Color(0f, 0f, 0f, 0.001f),
                true);
            inputBlocker.raycastTarget = true;
            inputBlocker.transform.SetAsFirstSibling();
        }

        private void HideUnderlyingCanvasRoots()
        {
            if (canvas == null || overlayRoot == null)
                return;

            Transform canvasTransform = canvas.transform;
            for (int i = canvasTransform.childCount - 1; i >= 0; i--)
            {
                Transform child = canvasTransform.GetChild(i);
                if (child == overlayRoot.transform)
                    continue;

                // Disable entire previous screen roots, not just their raycasters:
                // this removes the stray graphic and prevents any hidden UI control
                // from responding to clicks in the ending scene.
                child.gameObject.SetActive(false);
            }
        }

        private void BuildGoodEndingScene()
        {
            overlayRoot = new GameObject("The Last Gift — финальная заставка", typeof(RectTransform), typeof(CanvasGroup));
            overlayRoot.transform.SetParent(canvas.transform, false);
            overlayRoot.transform.SetAsLastSibling();

            RectTransform rootRect = overlayRoot.GetComponent<RectTransform>();
            Stretch(rootRect);
            overlayGroup = overlayRoot.GetComponent<CanvasGroup>();
            overlayGroup.alpha = 0f;
            overlayGroup.interactable = true;
            overlayGroup.blocksRaycasts = true;
            ConfigureOverlayCanvas();

            interiorGroup = CreateLayer(overlayRoot.transform, "Тёплая рождественская лавка");
            interiorTexture = LastGiftChristmasBackground.CreateTexture();
            interiorSprite = Sprite.Create(
                interiorTexture,
                new Rect(0f, 0f, interiorTexture.width, interiorTexture.height),
                new Vector2(0.5f, 0.5f),
                100f);
            AddImage(interiorGroup, "Знакомый интерьер лавки", interiorSprite, Color.white, true);
            // No entrance bell in either cinematic ending.
            LastGiftShopAtmosphere.AttachToScreen(interiorGroup, false);
            // Preserve the animated shop cat in the illustrated finale, not on the hidden menu canvas.
            ui.SetShopCatEndingPresentation(true, interiorGroup);

            AddShape(interiorGroup, "Стойка из тёплого дерева",
                new Vector2(0.5f, 0.155f), new Vector2(1120f, 78f), Wood);
            AddShape(interiorGroup, "Золотой край стойки",
                new Vector2(0.5f, 0.193f), new Vector2(1120f, 7f), Gold);

            shopBoy = CreateCharacter(interiorGroup, "Мальчик", new Vector2(0.355f, 0.36f), 0.92f, false);
            shopkeeper = CreateCharacter(interiorGroup, "Хозяин лавки", new Vector2(0.69f, 0.36f), 0.92f, true);
            gift = CreateGift(interiorGroup, new Vector2(0.505f, 0.315f), 1f, "Шарф для мамы");

            streetGroup = CreateLayer(overlayRoot.transform, "Снежная улица");
            streetGroup.gameObject.AddComponent<CanvasGroup>().alpha = 0f;
            // Scale the complete street composition as one camera layer. Scaling only
            // the background makes foreground characters appear to slide across it.
            streetGroup.localScale = Vector3.one * 1.12f;
            streetTexture = CreateStreetTexture();
            streetSprite = Sprite.Create(
                streetTexture,
                new Rect(0f, 0f, streetTexture.width, streetTexture.height),
                new Vector2(0.5f, 0.5f),
                100f);
            Image streetImage = AddImage(streetGroup, "Заснеженная рождественская улица", streetSprite, Color.white, true);
            streetBackground = streetImage.rectTransform;
            streetBackground.localScale = Vector3.one;

            // Begin with an empty layer; the character's movement creates each print.
            streetFootprintTrail = new LastGiftSnowFootprintTrail(
                LastGiftSnowFootprints.CreateTrailRoot(
                    streetGroup, "Следы, которые Миша оставляет по пути к маме"),
                footprintTrailSettings);

            RectTransform warmPool = CreateCenteredRect(streetGroup, "Тёплый свет фонаря",
                new Vector2(0.86f, 0.42f), new Vector2(360f, 360f));
            AddImage(warmPool, "Золотое сияние фонаря", circleSprite,
                new Color(1f, 0.72f, 0.34f, 0.16f), true);
            streetBoy = CreateCharacter(streetGroup, "Миша с подарком", new Vector2(0.56f, 0.31f), 0.62f, false);
            streetGift = CreateGift(streetBoy, new Vector2(0.82f, 0.42f), 0.52f, "Упакованный шарф");
            streetMother = CreateMotherCharacter(streetGroup, new Vector2(0.87f, 0.31f));
            streetMother.gameObject.SetActive(false);
            streetShopkeeper = CreateCharacter(streetGroup, "Хозяин лавки вдали",
                new Vector2(0.18f, 0.29f), 0.38f, true);
            AddActorPart(streetShopkeeper, "Улыбка — левая часть",
                new Vector2(-5f, 96f), new Vector2(8f, 3f), new Color32(112, 55, 48, 255));
            AddActorPart(streetShopkeeper, "Улыбка — центр",
                new Vector2(0f, 94f), new Vector2(7f, 3f), new Color32(112, 55, 48, 255));
            AddActorPart(streetShopkeeper, "Улыбка — правая часть",
                new Vector2(5f, 96f), new Vector2(8f, 3f), new Color32(112, 55, 48, 255));

            CreateSnow();
            BuildCaption();

            // Dialogue is advanced with Space only; keep no clickable skip control.
        }

        private void BuildEndingScene()
        {
            if (!goodEnding)
            {
                BuildBadEndingScene();
                return;
            }

            BuildGoodEndingScene();
        }

        private void BuildBadEndingScene()
        {
            overlayRoot = new GameObject("The Last Gift — последнее Рождество", typeof(RectTransform), typeof(CanvasGroup));
            overlayRoot.transform.SetParent(canvas.transform, false);
            overlayRoot.transform.SetAsLastSibling();
            Stretch(overlayRoot.GetComponent<RectTransform>());
            overlayGroup = overlayRoot.GetComponent<CanvasGroup>();
            overlayGroup.alpha = 0f;
            overlayGroup.interactable = true;
            overlayGroup.blocksRaycasts = true;
            ConfigureOverlayCanvas();

            // Reuse the exact Christmas shop artwork already used by the main game.
            // This keeps the location immediately recognizable and avoids the dark,
            // hand-built shelf/counter shapes that looked like unrelated horizontal bars.
            interiorGroup = CreateLayer(overlayRoot.transform, "Рождественская лавка — плохая концовка");
            interiorTexture = LastGiftChristmasBackground.CreateTexture();
            interiorSprite = Sprite.Create(interiorTexture,
                new Rect(0f, 0f, interiorTexture.width, interiorTexture.height),
                new Vector2(0.5f, 0.5f), 100f);
            AddImage(interiorGroup, "Знакомый интерьер рождественской лавки", interiorSprite, Color.white, true);
            // The bell belongs to the active shop entrance, not the quiet closed-shop scene.
            LastGiftShopAtmosphere.AttachToScreen(interiorGroup, false);
            ui.SetShopCatEndingPresentation(false, interiorGroup);

            // No floating location/closed label is placed over the shop interior.

            shopkeeper = CreateCharacter(interiorGroup, "Усталый хозяин лавки",
                new Vector2(0.68f, 0.34f), 0.88f, true);
            AddActorPart(shopkeeper, "Усталое выражение хозяина",
                new Vector2(0f, 94f), new Vector2(20f, 4f), new Color32(110, 53, 48, 255));
            RectTransform ownerFrown = shopkeeper.Find("Усталое выражение хозяина") as RectTransform;
            if (ownerFrown != null)
                ownerFrown.localRotation = Quaternion.Euler(0f, 0f, -7f);

            shopBoy = CreateCharacter(interiorGroup, "Миша без подарка",
                new Vector2(0.15f, 0.34f), 0.84f, false);
            SetCharacterSmile(shopBoy, false);
            shopBoy.gameObject.SetActive(false);
            AddActorPart(shopBoy, "Грустная линия рта",
                new Vector2(0f, 94f), new Vector2(18f, 4f), new Color32(107, 54, 50, 255));
            Transform sadMouth = shopBoy.Find("Грустная линия рта");
            if (sadMouth != null)
                sadMouth.gameObject.SetActive(false);

            // The bad ending is subdued, but the picture must remain clearly visible.
            badShopAmbient = AddImage(interiorGroup, "Лёгкое вечернее затемнение",
                whiteSprite, new Color(0.025f, 0.04f, 0.07f, 0.035f), true);
            Stretch(badShopAmbient.rectTransform);
            BuildBadEndingDisplayScarf();

            streetGroup = CreateLayer(overlayRoot.transform, "Заснеженная улица у лавки");
            CanvasGroup streetCanvas = streetGroup.gameObject.AddComponent<CanvasGroup>();
            streetCanvas.alpha = 0f;
            streetTexture = CreateStreetTexture();
            streetSprite = Sprite.Create(streetTexture,
                new Rect(0f, 0f, streetTexture.width, streetTexture.height),
                new Vector2(0.5f, 0.5f), 100f);
            Image streetImage = AddImage(streetGroup, "Рождественская улица с фасадом лавки",
                streetSprite, Color.white, true);
            streetBackground = streetImage.rectTransform;
            streetBackground.localScale = Vector3.one * 1.06f;

            // This trail remains empty until Misha starts walking away.
            streetFootprintTrail = new LastGiftSnowFootprintTrail(
                LastGiftSnowFootprints.CreateTrailRoot(
                    streetGroup, "Следы, которые Миша оставляет, уходя от лавки"),
                footprintTrailSettings);

            // A real hanging plaque is mounted directly above the shop door,
            // not over the window. Its wooden frame and inset face are separate shapes.
            CreateClosedShopPlaque(streetBackground);
            RectTransform shopGlow = CreateCenteredRect(streetGroup, "Последний свет в окне лавки",
                new Vector2(0.40f, 0.53f), new Vector2(210f, 155f));
            badStreetShopGlow = AddImage(shopGlow, "Тёплый свет окна",
                circleSprite, new Color(1f, 0.66f, 0.32f, 0.24f), true);

            streetBoy = CreateCharacter(streetGroup, "Миша уходит по заснеженной улице",
                new Vector2(0.55f, 0.30f), 0.62f, false);
            SetCharacterSmile(streetBoy, false);
            AddActorPart(streetBoy, "Печальная линия рта",
                new Vector2(0f, 94f), new Vector2(18f, 4f), new Color32(107, 54, 50, 255));

            badGarlandLights.Clear();
            badShopDoor = null;

            CreateSnow();
            BuildCaption();

            // Dialogue is advanced with Space only; keep no clickable skip control.
        }

        private void CreateClosedShopPlaque(RectTransform facade)
        {
            // Parent the sign to the actual facade image, not to the screen-sized
            // street layer. The facade is the object animated by the camera zoom,
            // so the plaque now keeps its exact position and scale relative to the door.
            Transform signParent = facade != null ? facade : streetGroup;
            RectTransform plaque = CreateCenteredRect(signParent,
                "Настоящая деревянная вывеска ЗАКРЫТО над дверью",
                new Vector2(0.615f, 0.645f), new Vector2(190f, 66f));
            plaque.localRotation = Quaternion.Euler(0f, 0f, -0.8f);

            // Soft cast shadow separates the board from the shop wall.
            RectTransform shadow = CreateCenteredRect(plaque, "Тень от деревянной вывески",
                new Vector2(0.5f, 0.5f), new Vector2(190f, 64f));
            shadow.anchoredPosition = new Vector2(3f, -5f);
            AddImage(shadow, "Мягкая тень вывески", whiteSprite,
                new Color32(25, 18, 15, 145), false);

            // Two short dark-iron hangers remain visible above the top edge of the board.
            RectTransform leftHanger = CreateCenteredRect(plaque, "Левое железное крепление",
                new Vector2(0.5f, 0.5f), new Vector2(7f, 20f));
            leftHanger.anchoredPosition = new Vector2(-59f, 29f);
            AddImage(leftHanger, "Левое крепление — железо", whiteSprite,
                new Color32(49, 49, 43, 255), false);

            RectTransform rightHanger = CreateCenteredRect(plaque, "Правое железное крепление",
                new Vector2(0.5f, 0.5f), new Vector2(7f, 20f));
            rightHanger.anchoredPosition = new Vector2(59f, 29f);
            AddImage(rightHanger, "Правое крепление — железо", whiteSprite,
                new Color32(49, 49, 43, 255), false);

            // Thick dark backing, bevelled wood rim and inset face give the sign
            // physical depth instead of the appearance of a flat UI label.
            RectTransform backing = CreateCenteredRect(plaque, "Толстая основа из тёмного дерева",
                new Vector2(0.5f, 0.5f), new Vector2(184f, 56f));
            AddImage(backing, "Основа из тёмного ореха", whiteSprite,
                new Color32(54, 33, 25, 255), false);

            RectTransform rim = CreateCenteredRect(plaque, "Широкая деревянная рамка",
                new Vector2(0.5f, 0.5f), new Vector2(176f, 48f));
            AddImage(rim, "Тёплая деревянная кромка", whiteSprite,
                new Color32(139, 87, 52, 255), false);

            RectTransform bevel = CreateCenteredRect(plaque, "Внутренний тёмный скос",
                new Vector2(0.5f, 0.5f), new Vector2(168f, 40f));
            AddImage(bevel, "Тёмный деревянный скос", whiteSprite,
                new Color32(70, 40, 29, 255), false);

            RectTransform brass = CreateCenteredRect(plaque, "Латунная внутренняя окантовка",
                new Vector2(0.5f, 0.5f), new Vector2(162f, 34f));
            AddImage(brass, "Старая латунная окантовка", whiteSprite,
                new Color32(181, 132, 68, 255), false);

            RectTransform face = CreateCenteredRect(plaque, "Вдавленная деревянная лицевая панель",
                new Vector2(0.5f, 0.5f), new Vector2(154f, 26f));
            AddImage(face, "Тёмно-вишнёвая поверхность", whiteSprite,
                new Color32(91, 43, 34, 255), false);

            // Subtle wood grain lines keep the face from looking like a flat colour card.
            RectTransform grainTop = CreateCenteredRect(face, "Верхняя линия древесного волокна",
                new Vector2(0.5f, 0.5f), new Vector2(112f, 1f));
            grainTop.anchoredPosition = new Vector2(0f, 9f);
            AddImage(grainTop, "Тонкая верхняя текстура дерева", whiteSprite,
                new Color32(205, 151, 95, 65), false);

            RectTransform grainBottom = CreateCenteredRect(face, "Нижняя линия древесного волокна",
                new Vector2(0.5f, 0.5f), new Vector2(92f, 1f));
            grainBottom.anchoredPosition = new Vector2(0f, -9f);
            AddImage(grainBottom, "Тонкая нижняя текстура дерева", whiteSprite,
                new Color32(29, 17, 14, 95), false);

            // Four small brass nails visibly fasten the face to the wooden frame.
            Vector2[] nailPositions =
            {
                new Vector2(-77f, 16f),
                new Vector2(77f, 16f),
                new Vector2(-77f, -16f),
                new Vector2(77f, -16f)
            };
            for (int i = 0; i < nailPositions.Length; i++)
            {
                RectTransform nail = CreateCenteredRect(plaque, "Латунная заклёпка " + (i + 1),
                    new Vector2(0.5f, 0.5f), new Vector2(6f, 6f));
                nail.anchoredPosition = nailPositions[i];
                AddImage(nail, "Шляпка заклёпки", circleSprite,
                    new Color32(231, 190, 112, 255), false);

                RectTransform nailCenter = CreateCenteredRect(nail, "Тёмный центр заклёпки",
                    new Vector2(0.5f, 0.5f), new Vector2(2f, 2f));
                AddImage(nailCenter, "Отверстие в заклёпке", circleSprite,
                    new Color32(76, 48, 32, 255), false);
            }

            CreateText(face, "Надпись на деревянной вывеске", "ЗАКРЫТО",
                20, WarmCream, Vector2.zero, Vector2.one, TextAnchor.MiddleCenter);
        }

        private void BuildBadEndingDisplayScarf()
        {
            // The bad-ending dialogue refers to a scarf on the shop display, so
            // make that prop visible in the reused shop illustration instead of
            // leaving an empty counter.
            badDisplayScarf = CreateGroup(interiorGroup, "Недовязанный шарф на витрине",
                new Vector2(0.49f, 0.40f));
            badDisplayScarf.sizeDelta = new Vector2(310f, 130f);
            badDisplayScarf.localRotation = Quaternion.Euler(0f, 0f, -1.5f);

            AddActorPart(badDisplayScarf, "Небольшая деревянная полка",
                new Vector2(0f, -43f), new Vector2(258f, 14f),
                new Color32(105, 64, 43, 255));
            AddActorPart(badDisplayScarf, "Золотистая кромка полки",
                new Vector2(0f, -34f), new Vector2(246f, 3f),
                new Color32(203, 157, 83, 255));

            AddActorPart(badDisplayScarf, "Бордовое полотно шарфа",
                new Vector2(-13f, -3f), new Vector2(194f, 30f),
                new Color32(119, 39, 49, 255));
            AddActorPart(badDisplayScarf, "Верхняя нить вязки",
                new Vector2(-13f, 8f), new Vector2(184f, 3f),
                new Color32(204, 132, 117, 255));
            AddActorPart(badDisplayScarf, "Нижняя нить вязки",
                new Vector2(-13f, -14f), new Vector2(184f, 3f),
                new Color32(204, 132, 117, 255));

            for (int i = 0; i < 9; i++)
            {
                float x = -95f + i * 20.5f;
                AddActorPart(badDisplayScarf, "Петля вязки " + i,
                    new Vector2(x, -3f), new Vector2(3f, 17f),
                    new Color32(183, 91, 91, 255));
            }

            for (int i = 0; i < 5; i++)
            {
                AddActorPart(badDisplayScarf, "Нити бахромы " + i,
                    new Vector2(-112f + i * 6f, -20f), new Vector2(3f, 12f),
                    new Color32(119, 39, 49, 255));
            }

            // A loose strand still connects the unfinished scarf to its yarn ball.
            RectTransform looseThread = CreateCenteredRect(badDisplayScarf,
                "Свободная нить от клубка", new Vector2(0.5f, 0.5f),
                new Vector2(48f, 3f));
            looseThread.anchoredPosition = new Vector2(105f, 4f);
            looseThread.localRotation = Quaternion.Euler(0f, 0f, -16f);
            AddImage(looseThread, "Изображение свободной нити", whiteSprite,
                new Color32(204, 132, 117, 255), false);

            AddActorPart(badDisplayScarf, "Клубок бордовой пряжи",
                new Vector2(126f, -17f), new Vector2(38f, 38f),
                new Color32(164, 62, 70, 255), true);
            AddActorPart(badDisplayScarf, "Нить на клубке",
                new Vector2(126f, -17f), new Vector2(28f, 3f),
                new Color32(218, 145, 130, 255));
        }

        private RectTransform CreateMotherCharacter(Transform parent, Vector2 anchor)
        {
            RectTransform mother = CreateCharacter(parent, "Мама Миши после смены", anchor, 0.64f, false);
            TintActorPart(mother, "Пальто", new Color32(133, 61, 58, 255));
            TintActorPart(mother, "Левый рукав", new Color32(133, 61, 58, 255));
            TintActorPart(mother, "Правый рукав", new Color32(133, 61, 58, 255));
            // The mother arrives in her old muted scarf. The golden scarf is put on
            // only after Misha hands her the gift during the ending animation.
            TintActorPart(mother, "Шарф", new Color32(91, 105, 118, 255));
            TintActorPart(mother, "Свисающий конец шарфа", new Color32(91, 105, 118, 255));
            TintActorPart(mother, "Волосы", new Color32(103, 63, 48, 255));
            TintActorPart(mother, "Левая прядь", new Color32(103, 63, 48, 255));
            TintActorPart(mother, "Правая прядь", new Color32(103, 63, 48, 255));

            RectTransform hair = mother.Find("Волосы") as RectTransform;
            if (hair != null)
                hair.sizeDelta = new Vector2(112f, 48f);
            RectTransform leftLock = mother.Find("Левая прядь") as RectTransform;
            if (leftLock != null)
            {
                leftLock.sizeDelta = new Vector2(25f, 92f);
                leftLock.anchoredPosition = new Vector2(-40f, 91f);
            }
            RectTransform rightLock = mother.Find("Правая прядь") as RectTransform;
            if (rightLock != null)
            {
                rightLock.sizeDelta = new Vector2(25f, 92f);
                rightLock.anchoredPosition = new Vector2(40f, 91f);
            }
            mother.Find("Фартук лавочника")?.gameObject.SetActive(false);
            AddActorPart(mother, "Мягкая шапка мамы", new Vector2(0f, 166f),
                new Vector2(110f, 24f), new Color32(133, 61, 58, 255));
            SetCharacterSmile(mother, true);
            return mother;
        }

        private void TintActorPart(Transform actor, string partName, Color color)
        {
            if (actor == null)
                return;
            Transform part = actor.Find(partName);
            Transform imageTransform = part == null ? null : part.Find(partName + " изображение");
            Image image = imageTransform == null ? null : imageTransform.GetComponent<Image>();
            if (image != null)
                image.color = color;
        }

        private string BuildBadEndingRecapLine()
        {
            if (campaignSummary == null)
                return "Ошибки в заказах и недовольство покупателей лишили лавку доверия и выручки. Хозяин больше не может продолжать работу.";

            int totalOrders = Mathf.Max(0, campaignSummary.OrdersTotal);
            int completedOrders = Mathf.Clamp(campaignSummary.OrdersCompleted, 0, totalOrders);
            int totalCustomers = Mathf.Max(0,
                campaignSummary.SatisfiedCustomers + campaignSummary.DissatisfiedCustomers);
            return "Итоги смены:\n"
                + "Заказы выполнены: " + completedOrders + " из " + totalOrders + ". "
                + "Покупатели довольны: " + campaignSummary.SatisfiedCustomers + " из " + totalCustomers + ".\n"
                + "Неудачных попыток упаковки: " + campaignSummary.FailedOrderAttempts + ". "
                + "Плохо выполненных заказов: " + campaignSummary.PoorlyExecutedOrders + ". "
                + "Репутация лавки: " + campaignSummary.ReputationEarned + ".";
        }

        private IEnumerator PlayBadEndingSequence()
        {
            yield return WaitForCaption("Рассказчик",
                "Вечер 24 декабря. Лавка почти опустела. На витрине лежит незаконченный шарф, который хозяин обещал Мише к Рождеству.", "Хозяин лавки");
            yield return WaitForCaption("Рассказчик",
                "Ошибки в упаковке и незаконченные заказы подорвали доверие к лавке. Теперь касса почти пуста.", "Хозяин лавки");
            yield return OwnerLooksAtRegister();
            yield return WaitForCaption("Рассказчик", BuildBadEndingRecapLine(), "Хозяин лавки");

            yield return WalkMishaIntoShop();
            yield return WaitForCaption("Миша",
                "Здравствуйте. Вы обещали, что шарф для мамы будет готов сегодня. Она скоро заканчивает смену. Можно его забрать?");
            yield return Hold(0.55f);
            yield return WaitForCaption("Хозяин лавки",
                "Миша, прости. Из-за ошибок с заказами и возвратов лавка потеряла выручку. Я не успел закончить твой шарф.");
            yield return MishaLooksAtScarf();
            yield return WaitForCaption("Рассказчик",
                "На витрине остался только недовязанный шарф и клубок ниток рядом. До подарка, который можно вручить маме, ещё далеко.", "Миша");
            yield return WaitForCaption("Миша",
                "Я так долго ждал этот шарф... Хотел, чтобы мама надела его после смены.");
            yield return WaitForCaption("Хозяин лавки",
                "Мне нечем закончить работу и нечего тебе вручить. Сегодня лавка закрывается. Я подвёл тебя.");
            yield return WaitForCaption("Миша",
                "Понимаю... Жаль, что не успели. С Рождеством.");
            yield return LeaveEmptyHanded();

            if (shopBoy != null)
                shopBoy.gameObject.SetActive(false);
            yield return WaitForCaption("Рассказчик",
                "Миша уходит без подарка. Хозяин остаётся один в пустой лавке.", "Миша");
            yield return OwnerClosesShop();
            yield return WaitForCaption("Рассказчик",
                "Хозяин гасит гирлянды, гасит свет и закрывает дверь в последний раз.", "Хозяин лавки");
            yield return CrossToStreet();
            yield return WaitForCaption("Рассказчик",
                "На улице Миша останавливается и оглядывается на тёмное окно лавки.", "Миша");
            if (dialogueAnimator != null && dialogueAnimator.IsVisible)
                yield return dialogueAnimator.HideAndWait(0.22f);
            yield return WalkAwayAlone();
            yield return WaitForCaption("Рассказчик",
                "Подарок для мамы так и остался незавершённым. Лавка, потерявшая доверие покупателей, больше не откроется.", "Хозяин лавки");
        }

        private IEnumerator OwnerLooksAtRegister()
        {
            if (shopkeeper == null)
                yield break;
            RectTransform head = shopkeeper.Find("Голова") as RectTransform;
            Vector3 startRotation = shopkeeper.localEulerAngles;
            Vector3 headRotation = head == null ? Vector3.zero : head.localEulerAngles;
            float elapsed = 0f;
            const float duration = 1.1f;
            while (elapsed < duration && !skipRequested)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.SmoothStep(0f, 1f, elapsed / duration);
                shopkeeper.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(0f, 4f, t));
                if (head != null)
                    head.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(0f, -12f, t));
                yield return null;
            }
            if (shopkeeper != null) shopkeeper.localEulerAngles = startRotation;
            if (head != null) head.localEulerAngles = headRotation;
        }

        private IEnumerator WalkMishaIntoShop()
        {
            if (shopBoy == null)
                yield break;
            shopBoy.gameObject.SetActive(true);
            SetCharacterSmile(shopBoy, true);
            // Misha enters the shop in the bad-ending story branch.
            LastGiftAudioManager.PlaySfx(LastGiftSoundEffect.CustomerDoorbell);
            if (ui != null)
                ui.NotifyShopCatCustomerArrived();
            float elapsed = 0f;
            const float duration = 1.9f;
            while (elapsed < duration && !skipRequested)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
                Vector2 position = new Vector2(Mathf.Lerp(0.12f, 0.36f, t),
                    0.34f + Mathf.Sin(t * Mathf.PI * 6f) * 0.009f);
                shopBoy.anchorMin = shopBoy.anchorMax = position;
                shopBoy.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * Mathf.PI * 6f) * -2f);
                yield return null;
            }
            shopBoy.localRotation = Quaternion.identity;
        }

        private IEnumerator MishaLooksAtScarf()
        {
            if (shopBoy == null)
                yield break;
            SetCharacterSmile(shopBoy, false);
            Transform sadMouth = shopBoy.Find("Грустная линия рта");
            if (sadMouth != null)
                sadMouth.gameObject.SetActive(true);
            RectTransform head = shopBoy.Find("Голова") as RectTransform;
            if (head != null)
                head.localRotation = Quaternion.Euler(0f, 0f, -11f);
            yield return Hold(1.0f);
            if (head != null)
                head.localRotation = Quaternion.identity;
        }

        private IEnumerator LeaveEmptyHanded()
        {
            if (shopBoy == null)
                yield break;
            RectTransform head = shopBoy.Find("Голова") as RectTransform;
            float elapsed = 0f;
            const float duration = 2.8f;
            Vector2 start = shopBoy.anchorMin;
            while (elapsed < duration && !skipRequested)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
                Vector2 position = Vector2.Lerp(start, new Vector2(0.09f, 0.30f), t);
                shopBoy.anchorMin = shopBoy.anchorMax = position;
                shopBoy.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * Mathf.PI * 9f) * -1.3f);
                if (head != null)
                    head.localRotation = Quaternion.Euler(0f, 0f, -8f * t);
                yield return null;
            }
            shopBoy.localRotation = Quaternion.identity;
            if (head != null) head.localRotation = Quaternion.identity;
        }

        private IEnumerator OwnerClosesShop()
        {
            if (shopkeeper != null)
            {
                RectTransform head = shopkeeper.Find("Голова") as RectTransform;
                if (head != null)
                    head.localRotation = Quaternion.Euler(0f, 0f, -9f);
            }

            // Each bulb dims in sequence instead of disappearing all at once.
            for (int i = 0; i < badGarlandLights.Count && !skipRequested; i++)
            {
                Image light = badGarlandLights[i];
                if (light == null)
                    continue;
                Color original = light.color;
                float elapsed = 0f;
                const float duration = 0.22f;
                while (elapsed < duration && !skipRequested)
                {
                    elapsed += Time.unscaledDeltaTime;
                    Color current = original;
                    current.a = Mathf.Lerp(original.a, 0f, Mathf.Clamp01(elapsed / duration));
                    light.color = current;
                    yield return null;
                }
                light.color = new Color(original.r, original.g, original.b, 0f);
            }

            float closeElapsed = 0f;
            const float closeDuration = 1.25f;
            while (closeElapsed < closeDuration && !skipRequested)
            {
                closeElapsed += Time.unscaledDeltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(closeElapsed / closeDuration));
                if (badShopDoor != null)
                    badShopDoor.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(0f, -76f, t));
                if (badShopAmbient != null)
                {
                    Color tint = badShopAmbient.color;
                    tint.a = Mathf.Lerp(0.035f, 0.18f, t);
                    badShopAmbient.color = tint;
                }
                yield return null;
            }
            yield return Hold(0.5f);
        }

        private IEnumerator WalkAwayAlone()
        {
            if (streetBoy == null)
                yield break;
            SetCharacterSmile(streetBoy, false);
            float elapsed = 0f;
            const float duration = 7.0f;
            while (elapsed < duration && !skipRequested)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
                Vector2 position = new Vector2(Mathf.Lerp(0.49f, 0.23f, t),
                    0.30f + Mathf.Sin(t * Mathf.PI * 8f) * 0.006f);
                streetBoy.anchorMin = streetBoy.anchorMax = position;
                streetBoy.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * Mathf.PI * 12f) * -1.3f);
                streetBackground.localScale = Vector3.one * Mathf.Lerp(1.10f, 1f, t);
                RecordStreetFootstepAtMisha();
                if (badStreetShopGlow != null)
                {
                    Color glow = badStreetShopGlow.color;
                    glow.a = Mathf.Lerp(0.24f, 0f, t);
                    badStreetShopGlow.color = glow;
                }
                yield return null;
            }
            streetBackground.localScale = Vector3.one;
            if (streetBoy != null)
                streetBoy.localRotation = Quaternion.identity;
        }

        private void BuildCaption()
        {
            // Anchor all ending controls to the device safe area rather than fixed pixel sizes.
            Rect safePixels = Screen.safeArea;
            float screenWidth = Mathf.Max(1f, Screen.width);
            float screenHeight = Mathf.Max(1f, Screen.height);
            Vector2 safeMin = new Vector2(
                Mathf.Clamp01(safePixels.xMin / screenWidth),
                Mathf.Clamp01(safePixels.yMin / screenHeight));
            Vector2 safeMax = new Vector2(
                Mathf.Clamp01(safePixels.xMax / screenWidth),
                Mathf.Clamp01(safePixels.yMax / screenHeight));

            safeAreaRoot = CreateRect(
                overlayRoot.transform,
                "Безопасная область финальной заставки",
                safeMin,
                safeMax);
            captionUiRoot = CreateRect(
                safeAreaRoot,
                "Сюжетный текст и подсказка",
                Vector2.zero,
                Vector2.one);
            CanvasGroup captionUiGroup = captionUiRoot.gameObject.AddComponent<CanvasGroup>();
            captionUiGroup.alpha = 1f;
            captionUiGroup.interactable = false;
            captionUiGroup.blocksRaycasts = false;

            // Use a compact lower-third caption so the animated shop/street remains
            // visible. Portrait layouts get a little extra height for wrapped text.
            bool portrait = safePixels.height > safePixels.width;
            Vector2 storyMin = new Vector2(0.035f, 0.05f);
            Vector2 storyMax = portrait
                ? new Vector2(0.965f, 0.26f)
                : new Vector2(0.965f, 0.24f);

            captionPanel = CreateRect(
                captionUiRoot,
                "Область сюжетной реплики",
                storyMin,
                storyMax);
            Image backing = captionPanel.gameObject.AddComponent<Image>();
            backing.sprite = whiteSprite;
            backing.color = new Color32(29, 42, 42, 255);
            backing.raycastTarget = false;

            // Clip the portrait, name and story line to the backing panel.
            captionPanel.gameObject.AddComponent<RectMask2D>();

            RectTransform storyAccent = CreateRect(
                captionPanel,
                "Золотой акцент сюжетного текста",
                new Vector2(0.025f, 0.965f),
                new Vector2(0.975f, 0.99f));
            AddImage(storyAccent, "Золотая линия сюжетного текста", whiteSprite, Gold, true);

            captionPortraitArea = CreateRect(
                captionPanel,
                "Область портрета говорящего",
                new Vector2(0.035f, 0.13f),
                new Vector2(0.175f, 0.88f));

            captionSpeakerText = CreateText(
                captionPanel,
                "Имя говорящего",
                string.Empty,
                25,
                Gold,
                new Vector2(0.205f, 0.67f),
                new Vector2(0.97f, 0.91f),
                TextAnchor.MiddleLeft);
            captionSpeakerText.fontStyle = FontStyle.Bold;

            captionText = CreateText(
                captionPanel,
                "Текст сюжетной реплики",
                string.Empty,
                27,
                WarmCream,
                new Vector2(0.205f, 0.22f),
                new Vector2(0.97f, 0.64f),
                TextAnchor.MiddleLeft);
            captionText.resizeTextForBestFit = false;
            captionText.resizeTextMinSize = captionText.fontSize;
            captionText.resizeTextMaxSize = captionText.fontSize;
            captionText.verticalOverflow = VerticalWrapMode.Truncate;

            // Keep the input instruction visible without a panel or touch wording.
            RectTransform spacePrompt = CreateRect(
                captionUiRoot,
                "Подсказка продолжения — пробел",
                new Vector2(0.32f, 0.004f),
                new Vector2(0.68f, 0.045f));
            CreateText(spacePrompt, "Надпись подсказки пробела", "ПРОБЕЛ — ДАЛЕЕ",
                21, WarmCream, Vector2.zero, Vector2.one, TextAnchor.MiddleCenter);

            // The bad ending can be skipped directly from its cinematic. The intro
            // already has its own skip control, so this button is only added here.
            if (!goodEnding)
            {
                skipButton = CreateSkipButton();
                skipButton.transform.SetAsLastSibling();
            }

            // Keep the ending presenter on its own UI root. The progression object
            // already owns the campaign dialogue presenter, and the animator disallows
            // multiple instances on the same GameObject.
            dialogueAnimator = captionUiRoot.gameObject.AddComponent<LastGiftDialogueAnimator>();
            dialogueAnimator.Initialize(captionPanel, captionSpeakerText, captionText,
                spacePrompt, captionPortraitArea, false);
        }

        private void CreateSnow()
        {
            RectTransform layer = CreateLayer(overlayRoot.transform, "Мягкий снегопад");
            RectTransform rootRect = overlayRoot.GetComponent<RectTransform>();
            float width = Mathf.Max(1f, rootRect.rect.width);
            float height = Mathf.Max(1f, rootRect.rect.height);

            for (int i = 0; i < 76; i++)
            {
                float x = (float)(random.NextDouble() - 0.5) * width;
                float y = (float)(random.NextDouble() - 0.5) * height;
                float size = 3f + (float)random.NextDouble() * 7f;
                Image flake = AddImage(layer, "Снежинка " + i, circleSprite,
                    new Color(1f, 0.97f, 0.88f, 0.28f + (float)random.NextDouble() * 0.58f), false);
                flake.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
                flake.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                flake.rectTransform.sizeDelta = new Vector2(size, size);
                flake.rectTransform.anchoredPosition = new Vector2(x, y);

                snowParticles.Add(new SnowParticle
                {
                    Rect = flake.rectTransform,
                    FallSpeed = 24f + (float)random.NextDouble() * 62f,
                    Drift = 8f + (float)random.NextDouble() * 24f,
                    Phase = (float)random.NextDouble() * Mathf.PI * 2f
                });
            }
        }

        private IEnumerator HandOverGift()
        {
            if (gift == null)
                yield break;

            Vector2 start = new Vector2(0.505f, 0.315f);
            Vector2 end = new Vector2(0.405f, 0.315f);
            float elapsed = 0f;
            const float duration = 1.8f;

            while (elapsed < duration && !skipRequested)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
                gift.anchorMin = Vector2.Lerp(start, end, t);
                gift.anchorMax = gift.anchorMin;
                gift.anchoredPosition = new Vector2(0f, Mathf.Sin(t * Mathf.PI) * 55f);
                gift.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * Mathf.PI) * -7f);
                yield return null;
            }

            gift.anchorMin = end;
            gift.anchorMax = end;
            gift.anchoredPosition = Vector2.zero;
            gift.localRotation = Quaternion.identity;
        }

        private IEnumerator ThankShopkeeper()
        {
            if (shopBoy == null || shopkeeper == null)
                yield break;

            // This short beat belongs to Misha's scarf hand-off. The existing dialogue
            // immediately after it remains unchanged and is not replayed here.
            SetCharacterSmile(shopBoy, true);

            RectTransform boyHead = shopBoy.Find("Голова") as RectTransform;
            RectTransform leftHand = shopBoy.Find("Левая рука") as RectTransform;
            RectTransform rightHand = shopBoy.Find("Правая рука") as RectTransform;
            List<RectTransform> boyEyes = new List<RectTransform>();
            for (int i = 0; i < shopBoy.childCount; i++)
            {
                Transform child = shopBoy.GetChild(i);
                if (child.name == "Глаз" && child is RectTransform)
                    boyEyes.Add((RectTransform)child);
            }

            Vector3 boyRotation = shopBoy.localEulerAngles;
            Vector2 boyPosition = shopBoy.anchoredPosition;
            Vector3 headRotation = boyHead == null ? Vector3.zero : boyHead.localEulerAngles;
            Vector3 leftHandRotation = leftHand == null ? Vector3.zero : leftHand.localEulerAngles;
            Vector3 rightHandRotation = rightHand == null ? Vector3.zero : rightHand.localEulerAngles;
            Vector3 ownerRotation = shopkeeper.localEulerAngles;
            Vector2 ownerPosition = shopkeeper.anchoredPosition;

            List<Text> sparkles = new List<Text>();
            List<CanvasGroup> sparkleGroups = new List<CanvasGroup>();
            Vector2[] sparkleCenters =
            {
                new Vector2(0.14f, 0.78f),
                new Vector2(0.34f, 0.96f),
                new Vector2(0.72f, 0.88f),
                new Vector2(0.88f, 0.62f),
                new Vector2(0.53f, 0.99f)
            };
            for (int i = 0; i < sparkleCenters.Length; i++)
            {
                Vector2 center = sparkleCenters[i];
                Text sparkle = CreateText(gift, "Золотая искра Миши " + (i + 1), "✦",
                    18 + (i % 2) * 5, Gold,
                    center - new Vector2(0.09f, 0.10f),
                    center + new Vector2(0.09f, 0.10f),
                    TextAnchor.MiddleCenter);
                CanvasGroup group = sparkle.gameObject.AddComponent<CanvasGroup>();
                group.alpha = 0f;
                sparkle.rectTransform.localScale = Vector3.one * 0.65f;
                sparkles.Add(sparkle);
                sparkleGroups.Add(group);
            }

            float elapsed = 0f;
            const float duration = 1.35f;
            while (elapsed < duration && !skipRequested)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float joy = Mathf.Sin(t * Mathf.PI);
                float bounce = Mathf.Sin(t * Mathf.PI * 2f);

                shopBoy.localRotation = Quaternion.Euler(0f, 0f,
                    -Mathf.Sin(t * Mathf.PI) * 4.5f + bounce * 1.2f);
                shopBoy.anchoredPosition = boyPosition + new Vector2(0f, bounce * 3.5f);
                if (boyHead != null)
                    boyHead.localRotation = Quaternion.Euler(0f, 0f, -5.5f * joy);
                if (leftHand != null)
                    leftHand.localRotation = Quaternion.Euler(0f, 0f, -13f * joy);
                if (rightHand != null)
                    rightHand.localRotation = Quaternion.Euler(0f, 0f, 13f * joy);

                bool blink = t > 0.40f && t < 0.48f;
                for (int i = 0; i < boyEyes.Count; i++)
                {
                    RectTransform eye = boyEyes[i];
                    if (eye != null)
                        eye.localScale = new Vector3(1f, blink ? 0.12f : 1f, 1f);
                }

                float bow = joy * 4.5f;
                shopkeeper.localRotation = Quaternion.Euler(0f, 0f, bow * 0.55f);
                shopkeeper.anchoredPosition = ownerPosition + new Vector2(0f, joy * 4f);

                for (int i = 0; i < sparkles.Count; i++)
                {
                    float phase = Mathf.Repeat(t * 1.55f + i * 0.18f, 1f);
                    float pulse = Mathf.Sin(phase * Mathf.PI);
                    sparkleGroups[i].alpha = pulse;
                    sparkles[i].rectTransform.localScale = Vector3.one * (0.65f + pulse * 0.55f);
                    sparkles[i].rectTransform.localRotation =
                        Quaternion.Euler(0f, 0f, Mathf.Sin(elapsed * 4f + i) * 12f);
                }

                yield return null;
            }

            shopBoy.localEulerAngles = boyRotation;
            shopBoy.anchoredPosition = boyPosition;
            if (boyHead != null) boyHead.localEulerAngles = headRotation;
            if (leftHand != null) leftHand.localEulerAngles = leftHandRotation;
            if (rightHand != null) rightHand.localEulerAngles = rightHandRotation;
            for (int i = 0; i < boyEyes.Count; i++)
            {
                if (boyEyes[i] != null) boyEyes[i].localScale = Vector3.one;
            }

            shopkeeper.localEulerAngles = ownerRotation;
            shopkeeper.anchoredPosition = ownerPosition;

            for (int i = 0; i < sparkles.Count; i++)
            {
                if (sparkles[i] != null)
                    Destroy(sparkles[i].gameObject);
            }
        }

        private static void SetCharacterSmile(Transform character, bool visible)
        {
            if (character == null) return;
            string[] smileParts =
            {
                "Улыбка — левая часть",
                "Улыбка — центр",
                "Улыбка — правая часть"
            };
            for (int i = 0; i < smileParts.Length; i++)
            {
                Transform part = character.Find(smileParts[i]);
                if (part != null)
                    part.gameObject.SetActive(visible);
            }
        }

        private void RecordStreetFootstepAtMisha()
        {
            if (streetFootprintTrail == null || streetBoy == null || streetGroup == null)
                return;

            float width = Mathf.Max(1f, streetGroup.rect.width);
            float height = Mathf.Max(1f, streetGroup.rect.height);
            Vector2 actorCenter = new Vector2(
                (streetBoy.anchorMin.x - 0.5f) * width + streetBoy.anchoredPosition.x,
                (streetBoy.anchorMin.y - 0.5f) * height + streetBoy.anchoredPosition.y);

            // The foreground snow starts near y=-310 in the street artwork.
            // Move the print centre down far enough that the entire sole remains
            // inside that snow strip, including the scaled background in the bad ending.
            float groundOffset = 240f * streetBoy.localScale.x;
            Vector2 groundPosition = actorCenter + Vector2.down * groundOffset;
            float progress = goodEnding
                ? Mathf.InverseLerp(0.56f, 0.79f, streetBoy.anchorMin.x)
                : Mathf.InverseLerp(0.55f, 0.23f, streetBoy.anchorMin.x);
            streetFootprintTrail.RecordPosition(groundPosition, progress);
        }

        private IEnumerator CrossToStreet()
        {
            CanvasGroup interiorCanvas = interiorGroup.GetComponent<CanvasGroup>();
            CanvasGroup streetCanvas = streetGroup.GetComponent<CanvasGroup>();
            if (interiorCanvas == null)
                interiorCanvas = interiorGroup.gameObject.AddComponent<CanvasGroup>();

            yield return CrossFade(interiorCanvas, streetCanvas, 1.35f);
        }

        private IEnumerator WalkIntoNight()
        {
            SetCharacterSmile(streetBoy, true);
            float elapsed = 0f;
            const float duration = 4.8f;
            while (elapsed < duration && !skipRequested)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
                Vector2 position = new Vector2(Mathf.Lerp(0.56f, 0.72f, t), 0.31f + Mathf.Sin(t * Mathf.PI * 5f) * 0.008f);
                streetBoy.anchorMin = position;
                streetBoy.anchorMax = position;
                streetBoy.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * Mathf.PI * 10f) * -2.2f);
                streetGroup.localScale = Vector3.one * Mathf.Lerp(1.12f, 1f, t);
                RecordStreetFootstepAtMisha();
                yield return null;
            }

            streetGroup.localScale = Vector3.one;
            if (streetBoy != null)
                streetBoy.localRotation = Quaternion.identity;
        }

        private IEnumerator MeetMotherAndHug()
        {
            if (streetBoy == null || streetMother == null || streetGift == null)
                yield break;

            streetMother.gameObject.SetActive(true);
            SetCharacterSmile(streetBoy, true);
            SetCharacterSmile(streetMother, true);

            float elapsed = 0f;
            const float approachDuration = 1.65f;
            Vector2 boyStart = streetBoy.anchorMin;
            Vector2 motherStart = streetMother.anchorMin;
            while (elapsed < approachDuration && !skipRequested)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / approachDuration));
                Vector2 boy = Vector2.Lerp(boyStart, new Vector2(0.79f, 0.31f), t);
                Vector2 mother = Vector2.Lerp(motherStart, new Vector2(0.84f, 0.31f), t);
                streetBoy.anchorMin = streetBoy.anchorMax = boy;
                streetMother.anchorMin = streetMother.anchorMax = mother;
                streetBoy.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * Mathf.PI * 5f) * -1.7f);
                RecordStreetFootstepAtMisha();
                yield return null;
            }

            if (skipRequested)
                yield break;

            yield return MotherReactsWithSurprise();
            yield return WaitForCaption("Мама", "Миша? Ты принёс мне подарок?");

            RectTransform motherLeftHand = streetMother.Find("Левая рука") as RectTransform;
            RectTransform motherRightHand = streetMother.Find("Правая рука") as RectTransform;
            Vector2 motherLeftHandStart = motherLeftHand == null
                ? new Vector2(-74f, -49f) : motherLeftHand.anchoredPosition;
            Vector2 motherRightHandStart = motherRightHand == null
                ? new Vector2(74f, -49f) : motherRightHand.anchoredPosition;
            Vector2 motherLeftHandTarget = new Vector2(-42f, -52f);
            Vector2 motherRightHandTarget = new Vector2(42f, -52f);

            // Move the gift from Misha's hands to the space between his mother's hands.
            // Use the mother's local hand position instead of a fixed screen anchor so the
            // present stays aligned with her body at every canvas resolution.
            Vector3 giftStartWorld = streetGift.position;
            Vector3 giftTargetWorld = streetMother.TransformPoint(new Vector3(0f, -52f, 0f));
            streetGift.SetParent(streetGroup, true);
            streetGift.position = giftStartWorld;
            streetGift.localScale = Vector3.one * 0.34f;

            elapsed = 0f;
            const float handoverDuration = 1.2f;
            while (elapsed < handoverDuration && !skipRequested)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / handoverDuration));
                streetGift.position = Vector3.Lerp(giftStartWorld, giftTargetWorld, t);
                streetGift.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * Mathf.PI) * -8f);
                if (motherLeftHand != null)
                    motherLeftHand.anchoredPosition = Vector2.Lerp(motherLeftHandStart, motherLeftHandTarget, t);
                if (motherRightHand != null)
                    motherRightHand.anchoredPosition = Vector2.Lerp(motherRightHandStart, motherRightHandTarget, t);
                yield return null;
            }

            // Parent the present to the mother once it reaches her hands. Her hands
            // close around the box and render in front of it while she holds it.
            streetGift.SetParent(streetMother, false);
            streetGift.anchorMin = streetGift.anchorMax = new Vector2(0.5f, 0.5f);
            streetGift.anchoredPosition = new Vector2(0f, -52f);
            streetGift.localScale = Vector3.one * 0.53f;
            streetGift.localRotation = Quaternion.identity;
            if (motherLeftHand != null)
                motherLeftHand.SetAsLastSibling();
            if (motherRightHand != null)
                motherRightHand.SetAsLastSibling();

            yield return WaitForCaption("Мама", "Какой красивый шарф! Я сейчас его надену...");
            SetCharacterSmile(streetMother, true);
            yield return MotherPutsOnScarf();

            // The wrapped gift is only a prop during the handover. Hide the box
            // after the scarf is put on so it cannot appear on the mother's head.
            if (streetGift != null)
                streetGift.gameObject.SetActive(false);

            RectTransform boyLeftHand = streetBoy.Find("Левая рука") as RectTransform;
            RectTransform boyRightHand = streetBoy.Find("Правая рука") as RectTransform;
            if (motherLeftHand != null)
            {
                motherLeftHand.anchoredPosition = motherLeftHandStart;
                motherLeftHand.localRotation = Quaternion.Euler(0f, 0f, -28f);
            }
            if (motherRightHand != null)
            {
                motherRightHand.anchoredPosition = motherRightHandStart;
                motherRightHand.localRotation = Quaternion.Euler(0f, 0f, 28f);
            }
            if (boyLeftHand != null) boyLeftHand.localRotation = Quaternion.Euler(0f, 0f, 32f);
            if (boyRightHand != null) boyRightHand.localRotation = Quaternion.Euler(0f, 0f, -32f);

            elapsed = 0f;
            const float hugDuration = 2.0f;
            Vector2 hugBoy = streetBoy.anchoredPosition;
            Vector2 hugMother = streetMother.anchoredPosition;
            while (elapsed < hugDuration && !skipRequested)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = elapsed / hugDuration;
                float squeeze = Mathf.Sin(t * Mathf.PI * 4f) * 2f;
                streetBoy.anchoredPosition = hugBoy + new Vector2(0f, squeeze);
                streetMother.anchoredPosition = hugMother + new Vector2(0f, -squeeze * 0.5f);
                streetBoy.localRotation = Quaternion.Euler(0f, 0f, -2f - squeeze * 0.25f);
                streetMother.localRotation = Quaternion.Euler(0f, 0f, 2f + squeeze * 0.25f);
                yield return null;
            }

            streetBoy.localRotation = Quaternion.identity;
            streetMother.localRotation = Quaternion.identity;

            // The shopkeeper watches the reunion from the edge of the street and
            // gives a small wave, keeping him distant from the mother and Misha.
            if (streetShopkeeper != null)
            {
                RectTransform ownerHand = streetShopkeeper.Find("Правая рука") as RectTransform;
                Vector2 ownerPosition = streetShopkeeper.anchoredPosition;
                elapsed = 0f;
                const float waveDuration = 1.35f;
                while (elapsed < waveDuration && !skipRequested)
                {
                    elapsed += Time.unscaledDeltaTime;
                    float t = Mathf.Clamp01(elapsed / waveDuration);
                    float wave = Mathf.Sin(t * Mathf.PI * 5f) * 18f;
                    if (ownerHand != null)
                        ownerHand.localRotation = Quaternion.Euler(0f, 0f, wave);
                    streetShopkeeper.anchoredPosition = ownerPosition
                        + new Vector2(0f, Mathf.Sin(t * Mathf.PI * 2f) * 2.5f);
                    yield return null;
                }
                streetShopkeeper.anchoredPosition = ownerPosition;
                if (ownerHand != null)
                    ownerHand.localRotation = Quaternion.identity;
            }
        }

        private IEnumerator MotherReactsWithSurprise()
        {
            if (streetMother == null)
                yield break;

            SetCharacterSmile(streetMother, false);
            RectTransform head = streetMother.Find("Голова") as RectTransform;
            List<RectTransform> eyes = new List<RectTransform>();
            for (int i = 0; i < streetMother.childCount; i++)
            {
                Transform child = streetMother.GetChild(i);
                if (child.name == "Глаз" && child is RectTransform)
                    eyes.Add((RectTransform)child);
            }

            Vector3 headRotation = head == null ? Vector3.zero : head.localEulerAngles;
            float elapsed = 0f;
            const float duration = 0.72f;
            while (elapsed < duration && !skipRequested)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float surprise = Mathf.Sin(t * Mathf.PI);
                if (head != null)
                    head.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-4f, 7f, surprise));
                for (int i = 0; i < eyes.Count; i++)
                    eyes[i].localScale = new Vector3(1f, 1f + surprise * 0.28f, 1f);
                yield return null;
            }

            if (head != null)
                head.localEulerAngles = headRotation;
            for (int i = 0; i < eyes.Count; i++)
                eyes[i].localScale = Vector3.one;
        }

        private IEnumerator MotherPutsOnScarf()
        {
            if (streetMother == null)
                yield break;

            Transform scarfPart = streetMother.Find("Шарф");
            Transform scarfTailPart = streetMother.Find("Свисающий конец шарфа");
            Image scarfImage = scarfPart == null ? null
                : scarfPart.Find("Шарф изображение")?.GetComponent<Image>();
            Image scarfTailImage = scarfTailPart == null ? null
                : scarfTailPart.Find("Свисающий конец шарфа изображение")?.GetComponent<Image>();
            if (scarfImage == null || scarfTailImage == null)
                yield break;

            Color oldScarf = scarfImage.color;
            Color oldTail = scarfTailImage.color;
            Color newScarf = new Color32(219, 180, 103, 255);
            Color newTail = new Color32(219, 180, 103, 255);
            RectTransform scarfRect = scarfPart as RectTransform;
            Vector3 oldRotation = scarfRect == null ? Vector3.zero : scarfRect.localEulerAngles;

            float elapsed = 0f;
            const float duration = 1.15f;
            while (elapsed < duration && !skipRequested)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
                scarfImage.color = Color.Lerp(oldScarf, newScarf, t);
                scarfTailImage.color = Color.Lerp(oldTail, newTail, t);
                if (scarfRect != null)
                {
                    float settling = Mathf.Sin(t * Mathf.PI * 3f) * 5f * (1f - t);
                    scarfRect.localRotation = Quaternion.Euler(0f, 0f, settling);
                }
                yield return null;
            }

            scarfImage.color = newScarf;
            scarfTailImage.color = newTail;
            if (scarfRect != null)
                scarfRect.localEulerAngles = oldRotation;
        }

        private IEnumerator ShowCampaignSummary()
        {
            if (campaignSummaryGroup == null)
                yield break;

            yield return Fade(campaignSummaryGroup, 0f, 1f, 0.55f);
            yield return Hold(2.8f);
            yield return Fade(campaignSummaryGroup, 1f, 0f, 0.55f);
            campaignSummaryGroup.gameObject.SetActive(false);
        }

        private void BuildCampaignSummaryCard()
        {
            if (campaignSummary == null)
                return;

            RectTransform summaryRoot = CreateLayer(overlayRoot.transform, "Итоги рождественской кампании");
            campaignSummaryGroup = summaryRoot.gameObject.AddComponent<CanvasGroup>();
            campaignSummaryGroup.alpha = 0f;

            Image shade = AddImage(summaryRoot, "Затемнение перед итогами", whiteSprite,
                new Color(8f / 255f, 17f / 255f, 30f / 255f, 0.72f), true);
            Stretch(shade.rectTransform);
            AddShape(summaryRoot, "Золотая рамка итогов", new Vector2(0.5f, 0.52f),
                new Vector2(980f, 600f), Gold);
            AddShape(summaryRoot, "Тёплая карточка итогов", new Vector2(0.5f, 0.52f),
                new Vector2(950f, 570f), WarmCream);
            CreateText(summaryRoot, "Заголовок итогов", "ИТОГИ РОЖДЕСТВЕНСКОЙ СМЕНЫ",
                34, Wood, new Vector2(0.12f, 0.78f), new Vector2(0.88f, 0.90f), TextAnchor.MiddleCenter);

            int customers = campaignSummary.SatisfiedCustomers + campaignSummary.DissatisfiedCustomers;
            string recap =
                "Покупателей обслужено: " + customers + "\n" +
                "Довольны покупатели: " + campaignSummary.SatisfiedCustomers + " из " + customers + "\n" +
                "Выполнено заказов: " + campaignSummary.OrdersCompleted + " из " + campaignSummary.OrdersTotal + "\n" +
                "Репутация лавки: " + campaignSummary.ReputationEarned;
            CreateText(summaryRoot, "Показатели кампании", recap,
                31, Wood, new Vector2(0.14f, 0.29f), new Vector2(0.86f, 0.75f), TextAnchor.MiddleCenter);
            CreateText(summaryRoot, "Подсказка итогов", "Каждый заказ и каждая улыбка имели значение",
                21, Evergreen, new Vector2(0.13f, 0.13f), new Vector2(0.87f, 0.23f), TextAnchor.MiddleCenter);
            if (skipButton != null)
                skipButton.transform.SetAsLastSibling();
        }

        private IEnumerator ShowFinalCard()
        {
            if (finalCardShown)
                yield break;

            finalCardShown = true;
            waitingForCaption = false;
            captionAdvanceRequested = false;
            if (skipButton != null)
                skipButton.SetActive(false);

            if (dialogueAnimator != null && dialogueAnimator.IsVisible)
                yield return dialogueAnimator.HideAndWait(skipRequested ? 0.18f : 0.30f);

            if (captionUiRoot != null)
            {
                CanvasGroup captionCanvas = captionUiRoot.GetComponent<CanvasGroup>();
                if (captionCanvas == null)
                    captionCanvas = captionUiRoot.gameObject.AddComponent<CanvasGroup>();
                yield return Fade(captionCanvas, captionCanvas.alpha, 0f,
                    skipRequested ? 0.18f : 0.28f, skipRequested);
                captionUiRoot.gameObject.SetActive(false);
            }

            finalCardGroup = CreateFinalCard();
            yield return Fade(finalCardGroup, 0f, 1f,
                skipRequested ? 0.40f : 0.75f, skipRequested);

            if (quoteGroup != null)
                yield return Fade(quoteGroup, 0f, 1f,
                    skipRequested ? 0.25f : 0.45f, skipRequested);

            if (!skipRequested)
                yield return Hold(0.55f);

            if (endGroup != null)
            {
                yield return Fade(endGroup, 0f, 1f,
                    skipRequested ? 0.20f : 0.35f, skipRequested);
                endGroup.interactable = true;
                endGroup.blocksRaycasts = true;
            }
        }

        private CanvasGroup CreateFinalCard()
        {
            RectTransform card = CreateLayer(overlayRoot.transform, "Финальная карточка");
            CanvasGroup group = card.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;

            Image shade = AddImage(card, "Затемнение ночного города", whiteSprite,
                new Color(8f / 255f, 17f / 255f, 30f / 255f, 0.68f), false);
            Stretch(shade.rectTransform);

            AddShape(card, "Деревянная рамка финала",
                new Vector2(0.5f, 0.515f), new Vector2(1450f, 710f),
                goodEnding ? Wood : new Color32(55, 61, 68, 255));
            AddShape(card, "Золотая окантовка",
                new Vector2(0.5f, 0.515f), new Vector2(1418f, 678f),
                goodEnding ? Gold : new Color32(112, 124, 137, 255));
            AddShape(card, "Хвойно-зелёная подложка",
                new Vector2(0.5f, 0.515f), new Vector2(1398f, 658f),
                goodEnding ? Evergreen : new Color32(47, 65, 81, 255));
            AddShape(card, "Кремовая карточка",
                new Vector2(0.5f, 0.515f), new Vector2(1332f, 592f),
                goodEnding ? WarmCream : new Color32(205, 211, 216, 255));

            // Keep the ending title and decorative row in separate, readable bands.
            // The ornament sits above the quote and immediately above the bad-ending tag.
            // Keep the game title fully inside the cream panel, away from the top frame.
            CreateText(card, "Название игры", "THE LAST GIFT",
                38, Burgundy, new Vector2(0.22f, 0.72f), new Vector2(0.78f, 0.77f),
                TextAnchor.MiddleCenter);
            CreateText(card, "Название концовки", goodEnding ? "A CHRISTMAS MIRACLE" : "ПОСЛЕДНЕЕ РОЖДЕСТВО",
                26, Evergreen, new Vector2(0.20f, 0.665f), new Vector2(0.80f, 0.715f),
                TextAnchor.MiddleCenter);
            if (!goodEnding)
                CreateText(card, "Метка плохой концовки", "ПЛОХАЯ КОНЦОВКА",
                    22, Burgundy, new Vector2(0.30f, 0.58f), new Vector2(0.70f, 0.62f),
                    TextAnchor.MiddleCenter);
            CreateText(card, "Рождественский орнамент",
                "✦     ❄     ✧     ❄     ✦",
                20, Burgundy, new Vector2(0.28f, 0.63f), new Vector2(0.72f, 0.66f),
                TextAnchor.MiddleCenter);

            RectTransform quoteRoot = CreateGroup(card, "Главная мысль", new Vector2(0.5f, 0.51f));
            quoteRoot.sizeDelta = new Vector2(1180f, 225f);
            quoteGroup = quoteRoot.gameObject.AddComponent<CanvasGroup>();
            quoteGroup.alpha = 0f;
            string finalMessage = goodEnding
                ? "«Иногда самый дорогой подарок — не тот, который стоит больше всего.\nА тот, в который вложили любовь»."
                : "Ошибки и недовольные покупатели лишили лавку выручки и доверия.\nШарф для мамы остался незавершённым: Миша ушёл без подарка,\nа маленькая рождественская лавка закрылась навсегда.";
            CreateText(quoteRoot.transform, goodEnding ? "Финальная цитата" : "Текст плохой концовки",
                finalMessage, goodEnding ? 34 : 29,
                goodEnding ? new Color32(74, 49, 37, 255) : new Color32(43, 53, 65, 255),
                new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f),
                TextAnchor.MiddleCenter);

            RectTransform endRoot = CreateGroup(card, "Завершение и повторная игра", new Vector2(0.5f, 0.38f));
            endRoot.sizeDelta = new Vector2(760f, 158f);
            endGroup = endRoot.gameObject.AddComponent<CanvasGroup>();
            endGroup.alpha = 0f;
            endGroup.interactable = false;
            endGroup.blocksRaycasts = false;
            CreateText(endRoot.transform, "Надпись конец",
                goodEnding ? "КОНЕЦ" : "КОНЕЦ", 42, Burgundy,
                new Vector2(0.20f, 0.48f), new Vector2(0.80f, 1f),
                TextAnchor.MiddleCenter);
            CreateButton(endRoot.transform, "ИГРАТЬ СНОВА",
                new Vector2(0.27f, 0.0f), new Vector2(0.73f, 0.45f),
                goodEnding ? Evergreen : new Color32(47, 65, 81, 255), RestartCampaign);
            return group;
        }

        private void SetCaption(string message)
        {
            if (captionText != null)
                captionText.text = LastGiftLocalization.Tr(message);
        }

        private IEnumerator WaitForCaption(string speaker, string message, string portraitSpeaker = null)
        {
            if (skipRequested || finalCardShown)
                yield break;

            captionAdvanceRequested = false;
            LastGiftAudioManager.PlaySfx(LastGiftSoundEffect.DialogueAdvance);
            if (dialogueAnimator != null)
            {
                if (dialogueAnimator.IsVisible)
                    dialogueAnimator.SetLine(speaker, message, portraitSpeaker);
                else
                    dialogueAnimator.Show(speaker, message, portraitSpeaker);
            }
            else
            {
                SetCaption(message);
            }

            waitingForCaption = true;

            // The scene and snow remain paused until Space advances this line.
            while (!captionAdvanceRequested && !skipRequested && !finalCardShown)
                yield return null;

            waitingForCaption = false;
            captionAdvanceRequested = false;
        }

        private void Skip()
        {
            if (restarting || finalCardShown || skipRequested)
                return;

            skipRequested = true;
            waitingForCaption = false;
            captionAdvanceRequested = false;
            if (skipButton != null)
                skipButton.SetActive(false);

            // Stop the currently running nested animation coroutine before starting
            // the one and only transition to the final card.
            if (sequence != null)
            {
                StopCoroutine(sequence);
                sequence = null;
            }

            sequence = StartCoroutine(ShowFinalCardAfterSkip());
        }

        private IEnumerator ShowFinalCardAfterSkip()
        {
            yield return ShowFinalCard();
            sequence = null;
        }

        private GameObject CreateSkipButton()
        {
            // Parent the control to the safe-area container so it stays clear
            // of notches, rounded corners and screen edges on every aspect ratio.
            float left = Screen.safeArea.height > Screen.safeArea.width ? 0.70f : 0.82f;
            RectTransform frame = CreateRect(
                safeAreaRoot,
                "Кнопка пропустить заставку",
                new Vector2(left, 0.93f),
                new Vector2(0.99f, 0.99f));

            // A separate gold image remains visible as a real border,
            // while the inset burgundy face is the button's hit target.
            Image frameImage = frame.gameObject.AddComponent<Image>();
            frameImage.sprite = whiteSprite;
            frameImage.color = Gold;
            frameImage.raycastTarget = true;

            Button button = frame.gameObject.AddComponent<Button>();
            LastGiftButtonHover.Attach(button);
            button.transition = Selectable.Transition.ColorTint;
            button.onClick.AddListener(() => LastGiftAudioManager.PlaySfx(LastGiftSoundEffect.UiClick));
            button.onClick.AddListener(Skip);

            RectTransform face = CreateRect(
                frame,
                "Бордовая поверхность кнопки",
                new Vector2(0.025f, 0.12f),
                new Vector2(0.975f, 0.88f));
            Image faceImage = face.gameObject.AddComponent<Image>();
            faceImage.sprite = whiteSprite;
            faceImage.color = new Color32(76, 35, 34, 255);
            faceImage.raycastTarget = false;

            button.targetGraphic = faceImage;
            ColorBlock colors = button.colors;
            colors.normalColor = new Color32(76, 35, 34, 255);
            colors.highlightedColor = new Color32(111, 48, 43, 255);
            colors.pressedColor = new Color32(56, 27, 29, 255);
            colors.selectedColor = colors.highlightedColor;
            button.colors = colors;

            Text label = CreateText(
                face,
                "Текст кнопки пропуска",
                "ПРОПУСТИТЬ",
                22,
                WarmCream,
                Vector2.zero,
                Vector2.one,
                TextAnchor.MiddleCenter);
            label.resizeTextMinSize = GetEndingMinimumFontSize();

            return frame.gameObject;
        }

        private void RestartCampaign()
        {
            if (restarting)
                return;

            restarting = true;
            LastGiftUIController controller = ui;

            // The cat is owned by the UI controller but currently parented to this
            // temporary ending overlay. Reparent it before destroying the overlay,
            // otherwise the next campaign would lose the persistent shop companion.
            if (controller != null)
                controller.RestoreShopCatToShop();

            if (sequence != null)
            {
                StopCoroutine(sequence);
                sequence = null;
            }

            if (overlayRoot != null)
            {
                overlayRoot.SetActive(false);
                Destroy(overlayRoot);
                overlayRoot = null;
            }

            // The ending presenter lives under the overlay, so destroying the
            // overlay also removes it. Release generated art before returning to UI.
            dialogueAnimator = null;
            ReleaseRuntimeSprites();
            snowParticles.Clear();

            if (controller != null)
            {
                // Use the same return-to-menu route as the pause/menu flow. It resets
                // progression without starting a new campaign behind the title screen.
                if (controller.LeaveGameplay != null)
                    controller.LeaveGameplay.Invoke();
                else
                    controller.MainMenu();
            }

            // A fresh component is created by the progression adapter for the next run.
            // This clears the ending's one-shot flags so a replay can show all captions.
            Destroy(this);
        }

        private IEnumerator Hold(float seconds)
        {
            float elapsed = 0f;
            while (elapsed < seconds && !skipRequested)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        private IEnumerator Fade(
            CanvasGroup target,
            float from,
            float to,
            float duration,
            bool continueDuringSkip = false)
        {
            if (target == null)
                yield break;

            if (duration <= 0f || (skipRequested && !continueDuringSkip))
            {
                target.alpha = to;
                yield break;
            }

            float elapsed = 0f;
            target.alpha = from;
            while (elapsed < duration && (!skipRequested || continueDuringSkip))
            {
                elapsed += Time.unscaledDeltaTime;
                target.alpha = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, elapsed / duration));
                yield return null;
            }

            target.alpha = to;
        }

        private IEnumerator CrossFade(CanvasGroup from, CanvasGroup to, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration && !skipRequested)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.SmoothStep(0f, 1f, elapsed / duration);
                from.alpha = 1f - t;
                to.alpha = t;
                yield return null;
            }

            from.alpha = 0f;
            to.alpha = 1f;
        }

        private RectTransform CreateCharacter(
            Transform parent,
            string name,
            Vector2 anchor,
            float scale,
            bool shopkeeper)
        {
            RectTransform actor = CreateGroup(parent, name, anchor);
            actor.localScale = Vector3.one * scale;

            Color32 coat = shopkeeper
                ? new Color32(43, 91, 65, 255)
                : new Color32(47, 64, 87, 255);
            Color32 scarf = shopkeeper ? Gold : Burgundy;
            Color32 skin = new Color32(237, 190, 151, 255);
            Color32 hair = shopkeeper
                ? new Color32(79, 50, 37, 255)
                : new Color32(64, 43, 34, 255);

            AddActorPart(actor, "Пальто", new Vector2(0f, -23f), new Vector2(122f, 164f), coat);
            AddActorPart(actor, "Левый рукав", new Vector2(-72f, 9f), new Vector2(47f, 126f), coat, true);
            AddActorPart(actor, "Правый рукав", new Vector2(72f, 9f), new Vector2(47f, 126f), coat, true);
            AddActorPart(actor, "Левая рука", new Vector2(-74f, -49f), new Vector2(29f, 55f), skin, true);
            AddActorPart(actor, "Правая рука", new Vector2(74f, -49f), new Vector2(29f, 55f), skin, true);
            AddActorPart(actor, "Шарф", new Vector2(0f, 54f), new Vector2(104f, 22f), scarf);
            AddActorPart(actor, "Свисающий конец шарфа", new Vector2(30f, 20f), new Vector2(23f, 64f), scarf);
            AddActorPart(actor, "Голова", new Vector2(0f, 112f), new Vector2(91f, 91f), skin, true);
            AddActorPart(actor, "Волосы", new Vector2(0f, 147f), new Vector2(95f, 36f), hair);
            AddActorPart(actor, "Левая прядь", new Vector2(-38f, 128f), new Vector2(20f, 43f), hair, true);
            AddActorPart(actor, "Правая прядь", new Vector2(37f, 128f), new Vector2(20f, 43f), hair, true);
            AddActorPart(actor, "Левый ботинок", new Vector2(-34f, -111f), new Vector2(50f, 28f), new Color32(62, 43, 34, 255), true);
            AddActorPart(actor, "Правый ботинок", new Vector2(34f, -111f), new Vector2(50f, 28f), new Color32(62, 43, 34, 255), true);
            AddActorPart(actor, "Глаз", new Vector2(-17f, 112f), new Vector2(7f, 7f), new Color32(53, 43, 37, 255), true);
            AddActorPart(actor, "Глаз", new Vector2(17f, 112f), new Vector2(7f, 7f), new Color32(53, 43, 37, 255), true);

            if (shopkeeper)
            {
                AddActorPart(actor, "Фартук лавочника", new Vector2(0f, -26f), new Vector2(72f, 111f), new Color32(66, 111, 76, 255));
                AddActorPart(actor, "Пуговица", new Vector2(0f, -11f), new Vector2(8f, 8f), Gold, true);
            }
            else
            {
                Color32 smileColor = new Color32(112, 55, 48, 255);
                AddActorPart(actor, "Улыбка — левая часть", new Vector2(-5f, 96f),
                    new Vector2(8f, 3f), smileColor);
                AddActorPart(actor, "Улыбка — центр", new Vector2(0f, 94f),
                    new Vector2(7f, 3f), smileColor);
                AddActorPart(actor, "Улыбка — правая часть", new Vector2(5f, 96f),
                    new Vector2(8f, 3f), smileColor);

                RectTransform leftSmile = actor.Find("Улыбка — левая часть") as RectTransform;
                RectTransform rightSmile = actor.Find("Улыбка — правая часть") as RectTransform;
                if (leftSmile != null) leftSmile.localRotation = Quaternion.Euler(0f, 0f, -18f);
                if (rightSmile != null) rightSmile.localRotation = Quaternion.Euler(0f, 0f, 18f);
                SetCharacterSmile(actor, false);
            }

            return actor;
        }

        private void AddActorPart(
            Transform parent,
            string name,
            Vector2 position,
            Vector2 size,
            Color color,
            bool round = false)
        {
            RectTransform rect = CreateCenteredRect(parent, name, new Vector2(0.5f, 0.5f), size);
            rect.anchoredPosition = position;
            AddImage(rect, name + " изображение", round ? circleSprite : whiteSprite, color, false);
        }

        private RectTransform CreateGift(Transform parent, Vector2 anchor, float scale, string name)
        {
            RectTransform giftRoot = CreateGroup(parent, name, anchor);
            giftRoot.sizeDelta = new Vector2(150f, 135f);
            giftRoot.localScale = Vector3.one * scale;
            AddActorPart(giftRoot, "Коробка", new Vector2(0f, -8f), new Vector2(104f, 78f), Burgundy);
            AddActorPart(giftRoot, "Золотая лента — вертикаль", new Vector2(0f, -8f), new Vector2(18f, 78f), Gold);
            AddActorPart(giftRoot, "Золотая лента — горизонталь", new Vector2(0f, -8f), new Vector2(104f, 16f), Gold);
            AddActorPart(giftRoot, "Крышка", new Vector2(0f, 36f), new Vector2(120f, 19f), new Color32(178, 59, 52, 255));
            AddActorPart(giftRoot, "Бант слева", new Vector2(-15f, 57f), new Vector2(34f, 20f), Gold, true);
            AddActorPart(giftRoot, "Бант справа", new Vector2(15f, 57f), new Vector2(34f, 20f), Gold, true);
            AddActorPart(giftRoot, "Узел банта", new Vector2(0f, 57f), new Vector2(19f, 19f), WarmCream, true);
            return giftRoot;
        }

        private void CreateRuntimeSprites()
        {
            whiteTexture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            whiteTexture.SetPixels32(new[]
            {
                new Color32(255, 255, 255, 255),
                new Color32(255, 255, 255, 255),
                new Color32(255, 255, 255, 255),
                new Color32(255, 255, 255, 255)
            });
            whiteTexture.Apply(false, true);
            whiteSprite = Sprite.Create(whiteTexture, new Rect(0f, 0f, 2f, 2f), new Vector2(0.5f, 0.5f), 100f);

            const int diameter = 64;
            circleTexture = new Texture2D(diameter, diameter, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[diameter * diameter];
            Vector2 center = new Vector2(diameter * 0.5f, diameter * 0.5f);
            float radius = diameter * 0.5f - 1f;
            for (int y = 0; y < diameter; y++)
            {
                for (int x = 0; x < diameter; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);
                    byte alpha = (byte)(Mathf.Clamp01(radius + 0.5f - distance) * 255f);
                    pixels[y * diameter + x] = new Color32(255, 255, 255, alpha);
                }
            }

            circleTexture.SetPixels32(pixels);
            circleTexture.Apply(false, true);
            circleSprite = Sprite.Create(
                circleTexture,
                new Rect(0f, 0f, diameter, diameter),
                new Vector2(0.5f, 0.5f),
                100f);
        }

        private void ReleaseRuntimeSprites()
        {
            DestroySprite(interiorSprite);
            DestroySprite(streetSprite);
            DestroySprite(whiteSprite);
            DestroySprite(circleSprite);
            DestroyTexture(interiorTexture);
            DestroyTexture(streetTexture);
            DestroyTexture(whiteTexture);
            DestroyTexture(circleTexture);

            interiorSprite = null;
            streetSprite = null;
            whiteSprite = null;
            circleSprite = null;
            interiorTexture = null;
            streetTexture = null;
            whiteTexture = null;
            circleTexture = null;
        }

        private void DestroySprite(Sprite sprite)
        {
            if (sprite != null)
                Destroy(sprite);
        }

        private void DestroyTexture(Texture2D texture)
        {
            if (texture != null)
                Destroy(texture);
        }

        private RectTransform CreateLayer(Transform parent, string name)
        {
            RectTransform rect = CreateCenteredRect(parent, name, new Vector2(0.5f, 0.5f), Vector2.zero);
            Stretch(rect);
            return rect;
        }

        private RectTransform CreateGroup(Transform parent, string name, Vector2 anchor)
        {
            GameObject gameObject = new GameObject(name, typeof(RectTransform));
            gameObject.transform.SetParent(parent, false);
            RectTransform rect = gameObject.GetComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(260f, 340f);
            return rect;
        }

        private RectTransform CreateCenteredRect(Transform parent, string name, Vector2 anchor, Vector2 size)
        {
            GameObject gameObject = new GameObject(name, typeof(RectTransform));
            gameObject.transform.SetParent(parent, false);
            RectTransform rect = gameObject.GetComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = size;
            return rect;
        }

        private RectTransform AddShape(
            Transform parent,
            string name,
            Vector2 anchor,
            Vector2 size,
            Color color)
        {
            RectTransform rect = CreateCenteredRect(parent, name, anchor, size);
            AddImage(rect, name + " изображение", whiteSprite, color, false);
            return rect;
        }

        private Image AddImage(Transform parent, string name, Sprite sprite, Color color, bool stretch)
        {
            GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(Image));
            gameObject.transform.SetParent(parent, false);
            Image image = gameObject.GetComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            if (stretch)
                Stretch(image.rectTransform);
            else
            {
                image.rectTransform.anchorMin = Vector2.zero;
                image.rectTransform.anchorMax = Vector2.one;
                image.rectTransform.offsetMin = Vector2.zero;
                image.rectTransform.offsetMax = Vector2.zero;
            }

            return image;
        }

        private float GetEndingCanvasScaleFactor()
        {
            if (canvas == null)
                return 1f;

            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler == null || scaler.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize)
                return Mathf.Max(0.01f, canvas.scaleFactor);

            float widthScale = Mathf.Max(0.01f, Screen.width / Mathf.Max(1f, scaler.referenceResolution.x));
            float heightScale = Mathf.Max(0.01f, Screen.height / Mathf.Max(1f, scaler.referenceResolution.y));

            if (scaler.screenMatchMode == CanvasScaler.ScreenMatchMode.Expand)
                return Mathf.Min(widthScale, heightScale);
            if (scaler.screenMatchMode == CanvasScaler.ScreenMatchMode.Shrink)
                return Mathf.Max(widthScale, heightScale);

            float match = Mathf.Clamp01(scaler.matchWidthOrHeight);
            return Mathf.Max(0.01f, Mathf.Pow(widthScale, 1f - match) * Mathf.Pow(heightScale, match));
        }

        private int GetEndingMinimumFontSize()
        {
            return Mathf.CeilToInt(25f / GetEndingCanvasScaleFactor());
        }

        private Text CreateText(
            Transform parent,
            string objectName,
            string value,
            int fontSize,
            Color color,
            Vector2 min,
            Vector2 max,
            TextAnchor alignment)
        {
            RectTransform rect = CreateRect(parent, objectName, min, max);
            Text text = rect.gameObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = LastGiftLocalization.Tr(value);
            float canvasScaleFactor = GetEndingCanvasScaleFactor();
            int minimumCanvasSize = Mathf.CeilToInt(25f / canvasScaleFactor);
            int readableFontSize = Mathf.Max(minimumCanvasSize, Mathf.Max(25, fontSize));
            text.fontSize = readableFontSize;
            text.color = color;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = Mathf.Min(readableFontSize, minimumCanvasSize);
            text.resizeTextMaxSize = readableFontSize;
            text.raycastTarget = false;
            text.supportRichText = true;
            Outline outline = rect.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.30f);
            outline.effectDistance = new Vector2(1.4f, -1.4f);
            return text;
        }

        private GameObject CreateButton(
            Transform parent,
            string label,
            Vector2 min,
            Vector2 max,
            Color color,
            UnityEngine.Events.UnityAction action)
        {
            RectTransform rect = CreateRect(parent, label, min, max);
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = whiteSprite;
            image.color = color;

            Button button = rect.gameObject.AddComponent<Button>();
            LastGiftButtonHover.Attach(button);
            button.targetGraphic = image;
            button.onClick.AddListener(() => LastGiftAudioManager.PlaySfx(LastGiftSoundEffect.UiClick));
            button.onClick.AddListener(action);

            ColorBlock colors = button.colors;
            colors.normalColor = color;
            colors.highlightedColor = Color.Lerp(color, Color.white, 0.16f);
            colors.pressedColor = Color.Lerp(color, Color.black, 0.15f);
            colors.selectedColor = colors.highlightedColor;
            button.colors = colors;

            Text text = CreateText(rect, "Надпись кнопки", label, 22, WarmCream,
                Vector2.zero, Vector2.one, TextAnchor.MiddleCenter);
            text.resizeTextMinSize = 21;
            return rect.gameObject;
        }

        private RectTransform CreateRect(Transform parent, string name, Vector2 min, Vector2 max)
        {
            GameObject gameObject = new GameObject(name, typeof(RectTransform));
            gameObject.transform.SetParent(parent, false);
            RectTransform rect = gameObject.GetComponent<RectTransform>();
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return rect;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private Texture2D CreateStreetTexture()
        {
            const int width = 960;
            const int height = 540;
            Color32[] pixels = new Color32[width * height];

            Color top = new Color32(17, 30, 52, 255);
            Color bottom = new Color32(71, 86, 107, 255);
            for (int y = 0; y < height; y++)
            {
                Color32 row = Color.Lerp(bottom, top, y / (float)(height - 1));
                int offset = y * width;
                for (int x = 0; x < width; x++)
                    pixels[offset + x] = row;
            }

            FillCircle(pixels, width, height, 784, 427, 75, new Color32(235, 209, 157, 35));
            FillCircle(pixels, width, height, 784, 427, 37, new Color32(255, 230, 184, 255));
            FillCircle(pixels, width, height, 796, 435, 34, new Color32(24, 39, 61, 255));

            for (int i = 0; i < 90; i++)
            {
                int x = random.Next(0, width);
                int y = random.Next(200, 520);
                FillCircle(pixels, width, height, x, y, i % 9 == 0 ? 2 : 1,
                    new Color32(255, 240, 207, 220));
            }

            DrawDistantHouse(pixels, width, height, 0, 170, 210, 240);
            DrawDistantHouse(pixels, width, height, 765, 164, 195, 234);

            // The main shop: layered timber, a steep snowy roof and glowing windows.
            FillRect(pixels, width, height, 235, 128, 725, 418, new Color32(110, 67, 48, 255));
            FillTriangle(pixels, width, height, 480, 505, 195, 395, 765, 395,
                new Color32(39, 68, 57, 255));
            FillTriangle(pixels, width, height, 480, 518, 203, 402, 757, 402,
                new Color32(239, 239, 220, 255));
            FillRect(pixels, width, height, 245, 139, 715, 390, new Color32(135, 83, 56, 255));

            for (int y = 170; y < 388; y += 38)
                DrawLine(pixels, width, height, 248, y, 712, y, 4, new Color32(104, 61, 43, 180));

            // Window on the left of the door.
            FillRect(pixels, width, height, 286, 196, 450, 354, new Color32(74, 43, 34, 255));
            FillRect(pixels, width, height, 299, 209, 437, 341, new Color32(252, 202, 117, 255));
            FillRect(pixels, width, height, 314, 224, 422, 329, new Color32(255, 226, 164, 255));
            FillRect(pixels, width, height, 358, 209, 368, 341, new Color32(117, 76, 49, 255));
            FillRect(pixels, width, height, 299, 269, 437, 280, new Color32(117, 76, 49, 255));

            // Door and brass details.
            FillRect(pixels, width, height, 523, 139, 654, 335, new Color32(67, 54, 43, 255));
            FillRect(pixels, width, height, 536, 153, 641, 324, new Color32(47, 83, 67, 255));
            FillRect(pixels, width, height, 551, 173, 626, 305, new Color32(255, 206, 119, 255));
            FillRect(pixels, width, height, 559, 181, 618, 296, new Color32(245, 224, 177, 255));
            FillRect(pixels, width, height, 584, 181, 593, 296, new Color32(111, 77, 52, 255));
            FillCircle(pixels, width, height, 620, 230, 5, new Color32(230, 182, 91, 255));

            // Shop awning, garland and snow cap.
            FillRect(pixels, width, height, 264, 365, 696, 392, new Color32(133, 45, 45, 255));
            for (int x = 270; x < 696; x += 54)
            {
                FillTriangle(pixels, width, height, x + 24, 365, x, 391, x + 48, 391,
                    new Color32(211, 170, 105, 255));
                FillCircle(pixels, width, height, x + 24, 370, 5, Gold);
            }
            DrawLine(pixels, width, height, 224, 400, 735, 400, 12, new Color32(245, 240, 221, 255));

            // Fir trees and the snow-covered street foreground.
            DrawFirTree(pixels, width, height, 90, 130, 212);
            DrawFirTree(pixels, width, height, 860, 119, 230);
            FillRect(pixels, width, height, 0, 0, width, 115, new Color32(224, 231, 229, 255));
            FillTriangle(pixels, width, height, 510, 155, 340, 0, 710, 0,
                new Color32(238, 241, 234, 255));
            DrawLine(pixels, width, height, 0, 116, width, 116, 5, new Color32(246, 245, 229, 255));

            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.name = "Заснеженная рождественская улица";
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private static void DrawDistantHouse(Color32[] pixels, int width, int height, int x, int y, int w, int h)
        {
            FillRect(pixels, width, height, x, y, x + w, y + h, new Color32(54, 63, 76, 255));
            FillTriangle(pixels, width, height, x + w / 2, y + h + 62, x - 24, y + h - 8,
                x + w + 24, y + h - 8, new Color32(49, 64, 75, 255));
            FillRect(pixels, width, height, x + 22, y + 50, x + 74, y + 113, new Color32(248, 192, 106, 255));
            FillRect(pixels, width, height, x + 112, y + 50, x + 164, y + 113, new Color32(248, 192, 106, 255));
            FillRect(pixels, width, height, x + 41, y + 50, x + 52, y + 113, new Color32(126, 87, 58, 255));
            FillRect(pixels, width, height, x + 22, y + 78, x + 74, y + 88, new Color32(126, 87, 58, 255));
            FillRect(pixels, width, height, x + 132, y + 50, x + 143, y + 113, new Color32(126, 87, 58, 255));
            FillRect(pixels, width, height, x + 112, y + 78, x + 164, y + 88, new Color32(126, 87, 58, 255));
            DrawLine(pixels, width, height, x - 14, y + h - 6, x + w + 14, y + h - 6,
                8, new Color32(237, 239, 226, 255));
        }

        private static void DrawFirTree(Color32[] pixels, int width, int height, int centerX, int baseY, int treeHeight)
        {
            FillRect(pixels, width, height, centerX - 9, baseY - 28, centerX + 9, baseY + 10,
                new Color32(91, 60, 42, 255));
            FillTriangle(pixels, width, height, centerX, baseY + treeHeight,
                centerX - 76, baseY, centerX + 76, baseY, new Color32(23, 71, 57, 255));
            FillTriangle(pixels, width, height, centerX, baseY + treeHeight - 47,
                centerX - 58, baseY + 48, centerX + 58, baseY + 48, new Color32(34, 94, 68, 255));
            DrawLine(pixels, width, height, centerX - 60, baseY + 50, centerX - 8, baseY + 68,
                6, new Color32(237, 240, 226, 255));
            DrawLine(pixels, width, height, centerX + 8, baseY + 68, centerX + 60, baseY + 50,
                6, new Color32(237, 240, 226, 255));

            for (int i = 0; i < 8; i++)
            {
                int y = baseY + 28 + i * 19;
                int spread = 12 + i * 7;
                Color32 bulb = i % 3 == 0
                    ? new Color32(244, 191, 89, 255)
                    : i % 3 == 1
                        ? new Color32(174, 60, 54, 255)
                        : new Color32(240, 222, 174, 255);
                FillCircle(pixels, width, height, centerX + (i % 2 == 0 ? -spread : spread), y, 4, bulb);
            }
        }

        private static void FillRect(Color32[] pixels, int width, int height,
            int xMin, int yMin, int xMax, int yMax, Color32 color)
        {
            xMin = Mathf.Clamp(xMin, 0, width);
            xMax = Mathf.Clamp(xMax, 0, width);
            yMin = Mathf.Clamp(yMin, 0, height);
            yMax = Mathf.Clamp(yMax, 0, height);

            for (int y = yMin; y < yMax; y++)
            {
                int offset = y * width;
                for (int x = xMin; x < xMax; x++)
                    pixels[offset + x] = color;
            }
        }

        private static void FillCircle(Color32[] pixels, int width, int height,
            int centerX, int centerY, int radius, Color32 color)
        {
            int minX = Mathf.Max(0, centerX - radius);
            int maxX = Mathf.Min(width - 1, centerX + radius);
            int minY = Mathf.Max(0, centerY - radius);
            int maxY = Mathf.Min(height - 1, centerY + radius);
            int squaredRadius = radius * radius;

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    int dx = x - centerX;
                    int dy = y - centerY;
                    if (dx * dx + dy * dy <= squaredRadius)
                        pixels[y * width + x] = color;
                }
            }
        }

        private static void FillTriangle(Color32[] pixels, int width, int height,
            int x1, int y1, int x2, int y2, int x3, int y3, Color32 color)
        {
            int minX = Mathf.Clamp(Mathf.Min(x1, Mathf.Min(x2, x3)), 0, width - 1);
            int maxX = Mathf.Clamp(Mathf.Max(x1, Mathf.Max(x2, x3)), 0, width - 1);
            int minY = Mathf.Clamp(Mathf.Min(y1, Mathf.Min(y2, y3)), 0, height - 1);
            int maxY = Mathf.Clamp(Mathf.Max(y1, Mathf.Max(y2, y3)), 0, height - 1);
            float area = Edge(x1, y1, x2, y2, x3, y3);
            if (Mathf.Abs(area) < 0.001f)
                return;

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    float a = Edge(x2, y2, x3, y3, x, y) / area;
                    float b = Edge(x3, y3, x1, y1, x, y) / area;
                    float c = Edge(x1, y1, x2, y2, x, y) / area;
                    if (a >= 0f && b >= 0f && c >= 0f)
                        pixels[y * width + x] = color;
                }
            }
        }

        private static float Edge(int ax, int ay, int bx, int by, int px, int py)
        {
            return (px - ax) * (by - ay) - (py - ay) * (bx - ax);
        }

        private static void DrawLine(Color32[] pixels, int width, int height,
            int x1, int y1, int x2, int y2, int thickness, Color32 color)
        {
            int steps = Mathf.Max(Mathf.Abs(x2 - x1), Mathf.Abs(y2 - y1));
            if (steps <= 0)
            {
                FillCircle(pixels, width, height, x1, y1, Mathf.Max(1, thickness / 2), color);
                return;
            }

            int radius = Mathf.Max(1, thickness / 2);
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                int x = Mathf.RoundToInt(Mathf.Lerp(x1, x2, t));
                int y = Mathf.RoundToInt(Mathf.Lerp(y1, y2, t));
                FillCircle(pixels, width, height, x, y, radius, color);
            }
        }
    }
}