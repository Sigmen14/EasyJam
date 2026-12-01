using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastGift.UI
{
    /// <summary>
    /// Shared, lightweight presentation for story dialogue across the intro,
    /// campaign dialogue screens and the ending cinematic.
    /// Uses unscaled time so dialogue transitions never pause gameplay time.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LastGiftDialogueAnimator : MonoBehaviour
    {
        private const float CharactersPerSecond = 48f;
        private const float PanelEnterDuration = 0.36f;
        private const float PanelExitDuration = 0.28f;

        private RectTransform panel;
        private CanvasGroup panelGroup;
        private CanvasGroup speakerGroup;
        private CanvasGroup bodyGroup;
        private CanvasGroup promptGroup;
        private CanvasGroup portraitGroup;
        private RectTransform prompt;
        private RectTransform portrait;
        private Text speakerLabel;
        private Text bodyLabel;

        private Image portraitBackdrop;
        private Image portraitGoldFrame;
        private Image portraitInnerBackdrop;
        private Image portraitCoat;
        private Image portraitApron;
        private Image portraitScarf;
        private Image portraitNeck;
        private Image portraitFace;
        private Image portraitHair;
        private Image portraitSideHairLeft;
        private Image portraitSideHairRight;
        private Image portraitHat;
        private Image portraitBeard;
        private Image portraitLeftEye;
        private Image portraitRightEye;
        private Text portraitNarratorMark;

        private sealed class CharacterRig
        {
            public RectTransform Root;
            public RectTransform Torso;
            public RectTransform Head;
            public RectTransform LeftArm;
            public RectTransform RightArm;
            public RectTransform LeftHand;
            public RectTransform RightHand;
            public RectTransform LeftEye;
            public RectTransform RightEye;
            public RectTransform LeftBrow;
            public RectTransform RightBrow;
            public RectTransform Mouth;
            public CanvasGroup Group;
            public Vector2 BasePosition;
            public Vector2 HeadBasePosition;
            public Vector3 BaseScale;
            public float Phase;
            public float NextBlinkAt;
            public float BlinkUntil;
            public float HeadTilt;
            public float LeftGestureAngle;
            public float RightGestureAngle;
            public float GestureStartedAt;
            public float GestureDuration;
            public float LeftArmBaseAngle;
            public float RightArmBaseAngle;
            public bool IsBoy;
            public bool AnimateRoot;
            public bool IsSpeaking;
        }

        private CharacterRig boyCharacter;
        private CharacterRig shopkeeperCharacter;
        private Coroutine characterMotionRoutine;
        private bool externalCharacters;

        private Sprite whiteSprite;
        private Sprite circleSprite;
        private Sprite neckSprite;
        private Texture2D whiteTexture;
        private Texture2D circleTexture;
        private Texture2D neckTexture;

        private Vector2 panelTargetPosition;
        private Vector2 promptTargetPosition;
        private string currentSpeaker;
        private string currentPortraitSpeaker;
        private string pendingText = string.Empty;
        private string pendingSpeaker = string.Empty;
        private string pendingPortraitSpeaker;
        private Coroutine typingRoutine;
        private Coroutine lineRoutine;
        private Coroutine entranceRoutine;
        private Coroutine revealRoutine;
        private Coroutine hideRoutine;
        private Coroutine pulseRoutine;

        public bool IsTyping { get; private set; }
        public bool IsVisible { get; private set; }
        private bool completeAfterTransition;
        private bool characterActingEnabled = true;

        /// <summary>
        /// Connects the controller-owned UI objects to the shared animation.
        /// The portrait is built at runtime in the supplied, already laid-out area.
        /// </summary>
        public void Initialize(
            RectTransform panelRoot,
            Text nameLabel,
            Text dialogueLabel,
            RectTransform continuePrompt,
            RectTransform portraitArea,
            bool enableCharacterActing = true,
            RectTransform existingBoy = null,
            RectTransform existingShopkeeper = null)
        {
            panel = panelRoot;
            speakerLabel = nameLabel;
            bodyLabel = dialogueLabel;
            prompt = continuePrompt;
            characterActingEnabled = enableCharacterActing;
            LastGiftLocalization.LanguageChanged -= HandleLanguageChanged;
            LastGiftLocalization.LanguageChanged += HandleLanguageChanged;

            if (panel == null || speakerLabel == null || bodyLabel == null)
            {
                Debug.LogError("LastGiftDialogueAnimator: required dialogue UI references are missing.", this);
                enabled = false;
                return;
            }

            panelGroup = GetOrAddCanvasGroup(panel.gameObject);
            speakerGroup = GetOrAddCanvasGroup(speakerLabel.gameObject);
            bodyGroup = GetOrAddCanvasGroup(bodyLabel.gameObject);
            promptGroup = prompt != null ? GetOrAddCanvasGroup(prompt.gameObject) : null;
            if (prompt != null)
                promptTargetPosition = prompt.anchoredPosition;

            if (!characterActingEnabled)
            {
                if (portraitArea != null)
                    BuildStaticPortrait(portraitArea);
            }
            else if (existingBoy != null || existingShopkeeper != null)
            {
                EnsurePortraitSprites();
                externalCharacters = true;
                boyCharacter = BindExistingCharacter(existingBoy, true);
                shopkeeperCharacter = BindExistingCharacter(existingShopkeeper, false);
                characterMotionRoutine = StartCoroutine(AnimateCharacters());
            }
            else if (portraitArea != null)
            {
                BuildPortrait(portraitArea);
            }

            panelTargetPosition = panel.anchoredPosition;
            panelGroup.alpha = 0f;
            panelGroup.interactable = false;
            panelGroup.blocksRaycasts = false;
            speakerGroup.alpha = 0f;
            bodyGroup.alpha = 1f;
            if (promptGroup != null)
            {
                promptGroup.alpha = 0f;
                prompt.gameObject.SetActive(false);
            }
            panel.gameObject.SetActive(false);
        }

        /// <summary>Shows a new dialogue panel with a short bottom-up, soft-scale entrance.</summary>
        private void HandleLanguageChanged()
        {
            if (!IsVisible || bodyLabel == null)
                return;

            bool wasTyping = IsTyping;
            StopRoutine(ref typingRoutine);
            pendingText = LastGiftLocalization.Tr(pendingText);
            if (speakerLabel != null)
                speakerLabel.text = LastGiftLocalization.Tr(currentSpeaker).ToUpperInvariant();

            if (wasTyping)
            {
                IsTyping = true;
                bodyLabel.text = string.Empty;
                typingRoutine = StartCoroutine(TypeLine());
            }
            else
            {
                bodyLabel.text = pendingText;
            }
        }

        public void Show(string speaker, string message, string portraitSpeaker = null)
        {
            if (!enabled || panel == null)
                return;

            StopRoutine(ref hideRoutine);
            StopRoutine(ref entranceRoutine);
            StopRoutine(ref lineRoutine);
            StopRoutine(ref typingRoutine);
            StopRoutine(ref revealRoutine);

            completeAfterTransition = false;
            IsVisible = true;
            IsTyping = true;
            currentSpeaker = speaker ?? string.Empty;
            currentPortraitSpeaker = ResolvePortraitSpeaker(speaker, portraitSpeaker);
            pendingText = LastGiftLocalization.Tr(message ?? string.Empty);
            pendingSpeaker = speaker ?? string.Empty;
            pendingPortraitSpeaker = currentPortraitSpeaker;

            panel.gameObject.SetActive(true);
            panel.anchoredPosition = panelTargetPosition + Vector2.down * Mathf.Max(92f, panel.rect.height * 0.46f);
            panel.localScale = Vector3.one * 0.965f;
            panelGroup.alpha = 0f;
            panelGroup.interactable = true;
            panelGroup.blocksRaycasts = true;

            speakerLabel.text = LastGiftLocalization.Tr(currentSpeaker).ToUpperInvariant();
            speakerGroup.alpha = 0f;
            bodyLabel.text = string.Empty;
            bodyGroup.alpha = 1f;

            ApplyPortraitPalette(currentPortraitSpeaker);
            SetCharacterFocus(currentSpeaker, true);
            if (portrait != null)
            {
                portrait.gameObject.SetActive(true);
                portrait.localScale = Vector3.one * 0.82f;
                portrait.localRotation = Quaternion.Euler(0f, 0f, 5f);
                portraitGroup.alpha = 0f;
            }

            SetHintVisible(true);
            entranceRoutine = StartCoroutine(AnimatePanelIn());
            revealRoutine = StartCoroutine(RevealSpeakerAndPortrait());
            typingRoutine = StartCoroutine(TypeLine());
        }

        /// <summary>
        /// Changes the current speaker and line without rebuilding the dialogue screen.
        /// The old line fades before the new text starts typing.
        /// </summary>
        public void SetLine(string speaker, string message, string portraitSpeaker = null)
        {
            if (!IsVisible || panel == null)
            {
                Show(speaker, message, portraitSpeaker);
                return;
            }

            StopRoutine(ref lineRoutine);
            StopRoutine(ref typingRoutine);
            SetActorsTalking(false);

            string nextSpeaker = speaker ?? string.Empty;
            string nextPortraitSpeaker = ResolvePortraitSpeaker(nextSpeaker, portraitSpeaker);
            bool speakerChanged = !string.Equals(
                currentSpeaker, nextSpeaker, StringComparison.Ordinal);
            bool portraitChanged = !string.Equals(
                currentPortraitSpeaker, nextPortraitSpeaker, StringComparison.Ordinal);
            bool presentationChanged = speakerChanged || portraitChanged;
            if (presentationChanged)
                StopRoutine(ref revealRoutine);

            completeAfterTransition = false;
            pendingText = LastGiftLocalization.Tr(message ?? string.Empty);
            pendingSpeaker = nextSpeaker;
            pendingPortraitSpeaker = nextPortraitSpeaker;
            ApplyPortraitPalette(pendingPortraitSpeaker);
            IsTyping = true;
            lineRoutine = StartCoroutine(SwapLine(nextSpeaker, presentationChanged));
        }

        /// <summary>
        /// Completes the current typewriter line. Returns true only when a line was typing.
        /// The caller can then treat the next Space/click as the next dialogue advance.
        /// </summary>
        public bool CompleteTyping()
        {
            if (!IsTyping)
                return false;

            // Do not make the player wait for speaker/portrait cross-fades.
            // A single Space resolves the pending line immediately.
            StopRoutine(ref lineRoutine);
            StopRoutine(ref typingRoutine);
            completeAfterTransition = false;
            currentSpeaker = pendingSpeaker;
            currentPortraitSpeaker = pendingPortraitSpeaker;
            speakerLabel.text = LastGiftLocalization.Tr(currentSpeaker).ToUpperInvariant();
            ApplyPortraitPalette(currentPortraitSpeaker);
            speakerGroup.alpha = 1f;
            bodyLabel.text = pendingText;
            bodyGroup.alpha = 1f;
            if (portraitGroup != null)
                portraitGroup.alpha = 1f;
            IsTyping = false;
            SetActorsTalking(false);
            return true;
        }

        /// <summary>Starts a soft pulse for the continue hint, or hides it when not needed.</summary>
        public void SetHintVisible(bool visible)
        {
            if (prompt == null)
                return;

            if (visible)
            {
                prompt.gameObject.SetActive(true);
                if (pulseRoutine == null)
                    pulseRoutine = StartCoroutine(PulseHint());
            }
            else
            {
                StopRoutine(ref pulseRoutine);
                prompt.anchoredPosition = promptTargetPosition;
                prompt.localScale = Vector3.one;
                if (promptGroup != null)
                    promptGroup.alpha = 0f;
                prompt.gameObject.SetActive(false);
            }
        }

        /// <summary>Animates the panel away before the controller continues its flow.</summary>
        public void Hide(Action onHidden = null)
        {
            StopRoutine(ref hideRoutine);
            hideRoutine = StartCoroutine(HidePanel(PanelExitDuration, onHidden));
        }

        /// <summary>Coroutine variant for cinematic controllers that sequence their ending.</summary>
        public IEnumerator HideAndWait(float duration = PanelExitDuration)
        {
            yield return HidePanel(duration, null);
        }

        private IEnumerator AnimatePanelIn()
        {
            float elapsed = 0f;
            Vector2 startPosition = panelTargetPosition + Vector2.down * Mathf.Max(92f, panel.rect.height * 0.46f);
            Vector3 startScale = Vector3.one * 0.965f;

            while (elapsed < PanelEnterDuration && panel != null)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Smooth01(elapsed / PanelEnterDuration);
                float eased = 1f - Mathf.Pow(1f - t, 3f);
                panel.anchoredPosition = Vector2.LerpUnclamped(startPosition, panelTargetPosition, eased);
                panel.localScale = Vector3.LerpUnclamped(startScale, Vector3.one, eased);
                panelGroup.alpha = t;
                yield return null;
            }

            if (panel != null)
            {
                panel.anchoredPosition = panelTargetPosition;
                panel.localScale = Vector3.one;
                panelGroup.alpha = 1f;
            }

            entranceRoutine = null;
        }

        private IEnumerator RevealSpeakerAndPortrait()
        {
            const float duration = 0.34f;
            float elapsed = 0f;
            while (elapsed < duration && panel != null)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Smooth01(elapsed / duration);
                speakerGroup.alpha = t;
                if (portraitGroup != null)
                    portraitGroup.alpha = t;

                if (portrait != null)
                {
                    float scale = Mathf.Lerp(0.82f, 1.035f, EaseOutBack(t));
                    portrait.localScale = Vector3.one * scale;
                    portrait.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(5f, 0f, t));
                    if (t > 0.72f)
                        portrait.localScale = Vector3.one * Mathf.Lerp(1.035f, 1f, (t - 0.72f) / 0.28f);
                }
                yield return null;
            }

            speakerGroup.alpha = 1f;
            if (portraitGroup != null)
                portraitGroup.alpha = 1f;
            if (portrait != null)
            {
                portrait.localScale = Vector3.one;
                portrait.localRotation = Quaternion.identity;
            }

            revealRoutine = null;
        }

        private IEnumerator SwapLine(string speaker, bool speakerChanged)
        {
            const float fadeDuration = 0.12f;
            yield return Fade(bodyGroup, bodyGroup.alpha, 0f, fadeDuration);

            if (speakerChanged)
            {
                yield return Fade(speakerGroup, speakerGroup.alpha, 0f, fadeDuration);
                if (!characterActingEnabled && portraitGroup != null)
                    yield return Fade(portraitGroup, portraitGroup.alpha, 0f, fadeDuration);

                currentSpeaker = speaker;
                currentPortraitSpeaker = pendingPortraitSpeaker;
                speakerLabel.text = LastGiftLocalization.Tr(currentSpeaker).ToUpperInvariant();
                ApplyPortraitPalette(currentPortraitSpeaker);

                if (characterActingEnabled)
                {
                    yield return AnimateCharacterFocus(currentSpeaker, 0.26f);
                }
                else if (portrait != null)
                {
                    portrait.localScale = Vector3.one * 0.94f;
                    portrait.localRotation = Quaternion.Euler(0f, 0f, -3f);
                }

                yield return Fade(speakerGroup, 0f, 1f, 0.18f);
                if (!characterActingEnabled && portraitGroup != null)
                {
                    portraitGroup.alpha = 0f;
                    yield return RevealPortraitSwap();
                }
            }

            bodyLabel.text = string.Empty;
            bodyGroup.alpha = 0f;
            yield return Fade(bodyGroup, 0f, 1f, 0.12f);

            if (completeAfterTransition)
            {
                bodyLabel.text = pendingText;
                IsTyping = false;
                SetActorsTalking(false);
                completeAfterTransition = false;
            }
            else if (IsTyping && bodyLabel != null)
            {
                typingRoutine = StartCoroutine(TypeLine());
            }

            lineRoutine = null;
        }

        private IEnumerator RevealPortraitSwap()
        {
            const float duration = 0.24f;
            float elapsed = 0f;
            while (elapsed < duration && portrait != null)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Smooth01(elapsed / duration);
                portraitGroup.alpha = t;
                portrait.localScale = Vector3.one * Mathf.Lerp(0.94f, 1.025f, t);
                portrait.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-3f, 0f, t));
                yield return null;
            }

            if (portrait != null)
                portrait.localScale = Vector3.one;
            if (portraitGroup != null)
                portraitGroup.alpha = 1f;
        }

        private IEnumerator TypeLine()
        {
            if (bodyLabel == null)
                yield break;

            float progress = 0f;
            int visibleCharacters = 0;
            IsTyping = true;
            SetActorsTalking(true);
            bodyLabel.text = string.Empty;

            while (visibleCharacters < pendingText.Length && IsTyping)
            {
                progress += Time.unscaledDeltaTime * CharactersPerSecond;
                int nextVisible = Mathf.Clamp(Mathf.FloorToInt(progress), 0, pendingText.Length);
                if (nextVisible > visibleCharacters)
                {
                    visibleCharacters = nextVisible;
                    bodyLabel.text = pendingText.Substring(0, visibleCharacters);
                }
                yield return null;
            }

            if (IsTyping)
                bodyLabel.text = pendingText;

            IsTyping = false;
            SetActorsTalking(false);
            typingRoutine = null;
        }

        private IEnumerator HidePanel(float duration, Action onHidden)
        {
            IsTyping = false;
            SetActorsTalking(false);
            StopRoutine(ref typingRoutine);
            StopRoutine(ref lineRoutine);
            StopRoutine(ref entranceRoutine);
            StopRoutine(ref revealRoutine);
            completeAfterTransition = false;
            SetHintVisible(false);

            if (panel == null || !IsVisible)
            {
                onHidden?.Invoke();
                yield break;
            }

            IsVisible = false;
            Vector2 startPosition = panel.anchoredPosition;
            Vector3 startScale = panel.localScale;
            float startAlpha = panelGroup.alpha;
            float startPortraitAlpha = portraitGroup != null ? portraitGroup.alpha : 0f;
            Vector2 endPosition = panelTargetPosition + Vector2.down * Mathf.Max(92f, panel.rect.height * 0.46f);

            float elapsed = 0f;
            while (elapsed < duration && panel != null)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Smooth01(elapsed / Mathf.Max(0.01f, duration));
                panel.anchoredPosition = Vector2.Lerp(startPosition, endPosition, t);
                panel.localScale = Vector3.Lerp(startScale, Vector3.one * 0.965f, t);
                panelGroup.alpha = Mathf.Lerp(startAlpha, 0f, t);
                if (portraitGroup != null && !externalCharacters)
                    portraitGroup.alpha = Mathf.Lerp(startPortraitAlpha, 0f, t);
                yield return null;
            }

            if (panel != null)
            {
                panel.gameObject.SetActive(false);
                panel.anchoredPosition = panelTargetPosition;
                panel.localScale = Vector3.one;
                panelGroup.alpha = 0f;
                panelGroup.interactable = false;
                panelGroup.blocksRaycasts = false;
            }

            if (externalCharacters)
                SetCharacterFocus(string.Empty, true);

            hideRoutine = null;
            onHidden?.Invoke();
        }

        private IEnumerator PulseHint()
        {
            float elapsed = 0f;
            while (prompt != null && prompt.gameObject.activeInHierarchy && IsVisible)
            {
                elapsed += Time.unscaledDeltaTime;
                float wave = (Mathf.Sin(elapsed * 2.8f) + 1f) * 0.5f;
                prompt.anchoredPosition = promptTargetPosition + Vector2.up * Mathf.Lerp(0f, 3.5f, wave);
                prompt.localScale = Vector3.one * Mathf.Lerp(0.985f, 1.015f, wave);
                promptGroup.alpha = Mathf.Lerp(0.62f, 0.9f, wave);
                yield return null;
            }

            pulseRoutine = null;
        }

        private IEnumerator Fade(CanvasGroup target, float from, float to, float duration)
        {
            if (target == null)
                yield break;

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                target.alpha = Mathf.Lerp(from, to, Smooth01(elapsed / Mathf.Max(0.01f, duration)));
                yield return null;
            }

            target.alpha = to;
        }

        private void BuildPortrait(RectTransform portraitArea)
        {
            EnsurePortraitSprites();

            GameObject stageObject = new GameObject("Живые персонажи диалога",
                typeof(RectTransform), typeof(CanvasGroup));
            stageObject.transform.SetParent(portraitArea, false);
            portrait = stageObject.GetComponent<RectTransform>();
            portrait.anchorMin = Vector2.zero;
            portrait.anchorMax = Vector2.one;
            portrait.offsetMin = Vector2.zero;
            portrait.offsetMax = Vector2.zero;
            portraitGroup = stageObject.GetComponent<CanvasGroup>();
            portraitGroup.alpha = 0f;

            bool portraitLayout = Screen.height > Screen.width;
            float characterScale = portraitLayout ? 1.12f : 1f;
            Vector2 boyAnchor = portraitLayout
                ? new Vector2(0.30f, 0.31f)
                : new Vector2(0.36f, 0.31f);
            Vector2 shopkeeperAnchor = portraitLayout
                ? new Vector2(0.70f, 0.31f)
                : new Vector2(0.64f, 0.31f);
            boyCharacter = CreateDialogueCharacter(portrait, "Миша", true,
                boyAnchor, characterScale);
            shopkeeperCharacter = CreateDialogueCharacter(portrait, "Хозяин лавки", false,
                shopkeeperAnchor, characterScale);
            characterMotionRoutine = StartCoroutine(AnimateCharacters());
        }

        private CharacterRig CreateDialogueCharacter(
            RectTransform parent,
            string name,
            bool isBoy,
            Vector2 anchor,
            float scale)
        {
            GameObject actorObject = new GameObject(name, typeof(RectTransform), typeof(CanvasGroup));
            actorObject.transform.SetParent(parent, false);
            RectTransform actor = actorObject.GetComponent<RectTransform>();
            actor.anchorMin = anchor;
            actor.anchorMax = anchor;
            actor.pivot = new Vector2(0.5f, 0.5f);
            actor.anchoredPosition = Vector2.zero;
            actor.sizeDelta = new Vector2(260f, 340f);
            actor.localScale = Vector3.one * scale;

            Color coat = isBoy
                ? new Color32(47, 64, 87, 255)
                : new Color32(43, 91, 65, 255);
            Color scarf = isBoy
                ? new Color32(151, 48, 47, 255)
                : new Color32(225, 180, 91, 255);
            Color skin = new Color32(237, 190, 151, 255);
            Color hair = isBoy
                ? new Color32(64, 43, 34, 255)
                : new Color32(79, 50, 37, 255);

            AddCharacterPart(actor, "Левый ботинок", new Vector2(-34f, -111f),
                new Vector2(50f, 28f), new Color32(62, 43, 34, 255), true);
            AddCharacterPart(actor, "Правый ботинок", new Vector2(34f, -111f),
                new Vector2(50f, 28f), new Color32(62, 43, 34, 255), true);

            RectTransform leftArm = CreateArmPivot(actor, "Левый рукав",
                new Vector2(-72f, 72f), coat, skin);
            RectTransform rightArm = CreateArmPivot(actor, "Правый рукав",
                new Vector2(72f, 72f), coat, skin);

            RectTransform torso = AddCharacterPart(actor, "Пальто",
                new Vector2(0f, -23f), new Vector2(122f, 164f), coat);
            if (!isBoy)
                AddCharacterPart(actor, "Фартук лавочника", new Vector2(0f, -26f),
                    new Vector2(72f, 111f), new Color32(66, 111, 76, 255));

            AddCharacterPart(actor, "Шарф", new Vector2(0f, 54f),
                new Vector2(104f, 22f), scarf);
            AddCharacterPart(actor, "Свисающий конец шарфа", new Vector2(30f, 20f),
                new Vector2(23f, 64f), scarf);

            RectTransform head = CreateCharacterGroup(actor, "Голова",
                new Vector2(0f, 112f), new Vector2(112f, 112f));
            AddCharacterPart(head, "Лицо", Vector2.zero, new Vector2(91f, 91f), skin, true);
            AddCharacterPart(head, "Волосы", new Vector2(0f, 34f),
                new Vector2(96f, 37f), hair, true);
            AddCharacterPart(head, "Левая прядь", new Vector2(-38f, 14f),
                new Vector2(20f, 43f), hair, true);
            AddCharacterPart(head, "Правая прядь", new Vector2(37f, 14f),
                new Vector2(20f, 43f), hair, true);

            if (!isBoy)
            {
                AddCharacterPart(head, "Борода", new Vector2(0f, -28f),
                    new Vector2(51f, 21f), new Color32(174, 169, 153, 255), true);
                AddCharacterPart(head, "Усы слева", new Vector2(-10f, -17f),
                    new Vector2(19f, 8f), new Color32(174, 169, 153, 255), true);
                AddCharacterPart(head, "Усы справа", new Vector2(10f, -17f),
                    new Vector2(19f, 8f), new Color32(174, 169, 153, 255), true);
                RectTransform smileLeft = AddCharacterPart(head, "Уголок улыбки слева",
                    new Vector2(-7f, -22f), new Vector2(9f, 3f),
                    new Color32(103, 53, 49, 255));
                RectTransform smileRight = AddCharacterPart(head, "Уголок улыбки справа",
                    new Vector2(7f, -22f), new Vector2(9f, 3f),
                    new Color32(103, 53, 49, 255));
                smileLeft.localRotation = Quaternion.Euler(0f, 0f, -18f);
                smileRight.localRotation = Quaternion.Euler(0f, 0f, 18f);
            }

            RectTransform leftEye = AddCharacterPart(head, "Левый глаз",
                new Vector2(-17f, 5f), new Vector2(7f, 8f),
                new Color32(53, 43, 37, 255), true);
            RectTransform rightEye = AddCharacterPart(head, "Правый глаз",
                new Vector2(17f, 5f), new Vector2(7f, 8f),
                new Color32(53, 43, 37, 255), true);
            RectTransform leftBrow = AddCharacterPart(head, "Левая бровь",
                new Vector2(-17f, 19f), new Vector2(17f, 4f),
                new Color32(75, 50, 39, 255), true);
            RectTransform rightBrow = AddCharacterPart(head, "Правая бровь",
                new Vector2(17f, 19f), new Vector2(17f, 4f),
                new Color32(75, 50, 39, 255), true);
            RectTransform mouth = AddCharacterPart(head, "Рот",
                new Vector2(0f, -24f), new Vector2(19f, 7f),
                new Color32(103, 53, 49, 255), true);

            CharacterRig rig = new CharacterRig();
            rig.Root = actor;
            rig.Torso = torso;
            rig.Head = head;
            rig.LeftArm = leftArm;
            rig.RightArm = rightArm;
            rig.LeftEye = leftEye;
            rig.RightEye = rightEye;
            rig.LeftBrow = leftBrow;
            rig.RightBrow = rightBrow;
            rig.Mouth = mouth;
            rig.Group = actorObject.GetComponent<CanvasGroup>();
            rig.BasePosition = actor.anchoredPosition;
            rig.HeadBasePosition = head.anchoredPosition;
            rig.BaseScale = actor.localScale;
            rig.Phase = isBoy ? 0.4f : 2.1f;
            rig.NextBlinkAt = Time.unscaledTime + UnityEngine.Random.Range(2.2f, 4.1f);
            rig.LeftArmBaseAngle = 0f;
            rig.RightArmBaseAngle = 0f;
            rig.IsBoy = isBoy;
            rig.AnimateRoot = true;
            rig.LeftGestureAngle = isBoy ? -13f : -10f;
            rig.RightGestureAngle = isBoy ? 13f : 10f;
            rig.GestureStartedAt = Time.unscaledTime;
            rig.GestureDuration = 0.7f;
            rig.Group.alpha = 0.55f;
            return rig;
        }

        private CharacterRig BindExistingCharacter(RectTransform actor, bool isBoy)
        {
            if (actor == null)
                return null;

            CanvasGroup group = GetOrAddCanvasGroup(actor.gameObject);
            RectTransform head = FindActorPart(actor, "Голова", 0);
            RectTransform torso = FindActorPart(actor, "Пальто", 0);
            RectTransform leftArm = FindActorPart(actor, "Левый рукав", 0);
            RectTransform rightArm = FindActorPart(actor, "Правый рукав", 0);
            RectTransform leftHand = FindActorPart(actor, "Левая рука", 0);
            RectTransform rightHand = FindActorPart(actor, "Правая рука", 0);

            RectTransform leftEye = FindActorPart(actor, "Глаз", 0);
            RectTransform rightEye = FindActorPart(actor, "Глаз", 1);
            if (head != null)
            {
                MoveActorPartToHead(actor, head, "Волосы", new Vector2(0f, 35f));
                MoveActorPartToHead(actor, head, "Левая прядь", new Vector2(-38f, 16f));
                MoveActorPartToHead(actor, head, "Правая прядь", new Vector2(37f, 16f));
                if (leftEye != null)
                {
                    leftEye.SetParent(head, false);
                    leftEye.anchoredPosition = new Vector2(-17f, 0f);
                }
                if (rightEye != null)
                {
                    rightEye.SetParent(head, false);
                    rightEye.anchoredPosition = new Vector2(17f, 0f);
                }
            }

            if (head != null && leftEye == null)
                leftEye = AddCharacterPart(head, "Левый глаз", new Vector2(-17f, 5f),
                    new Vector2(7f, 8f), new Color32(53, 43, 37, 255), true);
            if (head != null && rightEye == null)
                rightEye = AddCharacterPart(head, "Правый глаз", new Vector2(17f, 5f),
                    new Vector2(7f, 8f), new Color32(53, 43, 37, 255), true);

            RectTransform leftBrow = head != null
                ? AddCharacterPart(head, "Левая бровь", new Vector2(-17f, 16f),
                    new Vector2(17f, 4f), new Color32(75, 50, 39, 255), true)
                : null;
            RectTransform rightBrow = head != null
                ? AddCharacterPart(head, "Правая бровь", new Vector2(17f, 16f),
                    new Vector2(17f, 4f), new Color32(75, 50, 39, 255), true)
                : null;

            RectTransform mouth = null;
            if (head != null)
            {
                if (!isBoy)
                {
                    AddCharacterPart(head, "Борода диалога", new Vector2(0f, -27f),
                        new Vector2(45f, 18f), new Color32(174, 169, 153, 255), true);
                    AddCharacterPart(head, "Усы диалога", new Vector2(0f, -16f),
                        new Vector2(25f, 7f), new Color32(174, 169, 153, 255), true);
                    RectTransform smileLeft = AddCharacterPart(head, "Уголок улыбки слева",
                        new Vector2(-7f, -23f), new Vector2(9f, 3f),
                        new Color32(103, 53, 49, 255));
                    RectTransform smileRight = AddCharacterPart(head, "Уголок улыбки справа",
                        new Vector2(7f, -23f), new Vector2(9f, 3f),
                        new Color32(103, 53, 49, 255));
                    smileLeft.localRotation = Quaternion.Euler(0f, 0f, -18f);
                    smileRight.localRotation = Quaternion.Euler(0f, 0f, 18f);
                }
                mouth = AddCharacterPart(head, "Рот диалога", new Vector2(0f, -25f),
                    new Vector2(18f, 7f), new Color32(103, 53, 49, 255), true);
            }

            CharacterRig rig = new CharacterRig();
            rig.Root = actor;
            rig.Torso = torso;
            rig.Head = head;
            rig.LeftArm = leftArm;
            rig.RightArm = rightArm;
            rig.LeftHand = leftHand;
            rig.RightHand = rightHand;
            rig.LeftEye = leftEye;
            rig.RightEye = rightEye;
            rig.LeftBrow = leftBrow;
            rig.RightBrow = rightBrow;
            rig.Mouth = mouth;
            rig.Group = group;
            rig.BasePosition = actor.anchoredPosition;
            rig.HeadBasePosition = head != null ? head.anchoredPosition : Vector2.zero;
            rig.BaseScale = actor.localScale;
            rig.Phase = isBoy ? 0.4f : 2.1f;
            rig.NextBlinkAt = Time.unscaledTime + UnityEngine.Random.Range(2.2f, 4.1f);
            rig.LeftArmBaseAngle = leftArm != null ? leftArm.localEulerAngles.z : 0f;
            rig.RightArmBaseAngle = rightArm != null ? rightArm.localEulerAngles.z : 0f;
            rig.IsBoy = isBoy;
            rig.AnimateRoot = false;
            rig.LeftGestureAngle = isBoy ? -11f : -9f;
            rig.RightGestureAngle = isBoy ? 11f : 9f;
            return rig;
        }

        private void MoveActorPartToHead(
            RectTransform actor,
            RectTransform head,
            string name,
            Vector2 localPosition)
        {
            RectTransform part = FindActorPart(actor, name, 0);
            if (part == null)
                return;
            part.SetParent(head, false);
            part.anchoredPosition = localPosition;
        }

        private RectTransform FindActorPart(RectTransform parent, string name, int occurrence)
        {
            if (parent == null)
                return null;
            int found = 0;
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = parent.GetChild(i);
                if (child.name != name)
                    continue;
                if (found == occurrence)
                    return child as RectTransform;
                found++;
            }
            return null;
        }

        private RectTransform CreateArmPivot(
            RectTransform actor,
            string name,
            Vector2 shoulderPosition,
            Color coat,
            Color skin)
        {
            RectTransform pivot = CreateCharacterGroup(actor, name,
                shoulderPosition, new Vector2(48f, 126f));
            pivot.pivot = new Vector2(0.5f, 1f);
            AddCharacterPart(pivot, "Рукав", Vector2.zero,
                new Vector2(48f, 126f), coat);
            AddCharacterPart(pivot, "Ладонь", new Vector2(0f, -54f),
                new Vector2(31f, 34f), skin, true);
            return pivot;
        }

        private RectTransform CreateCharacterGroup(
            Transform parent,
            string name,
            Vector2 position,
            Vector2 size)
        {
            GameObject partObject = new GameObject(name, typeof(RectTransform));
            partObject.transform.SetParent(parent, false);
            RectTransform rect = partObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        private RectTransform AddCharacterPart(
            Transform parent,
            string name,
            Vector2 position,
            Vector2 size,
            Color color,
            bool round = false)
        {
            RectTransform rect = CreateCharacterGroup(parent, name, position, size);
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = round ? circleSprite : whiteSprite;
            image.color = color;
            image.raycastTarget = false;
            return rect;
        }

        private CharacterRig GetSpeakingCharacter(string speaker)
        {
            string normalized = (speaker ?? string.Empty).ToLowerInvariant();
            if (normalized.Contains("миша") || normalized.Contains("мальчик"))
                return boyCharacter;
            if (normalized.Contains("хозяин") || normalized.Contains("лавки"))
                return shopkeeperCharacter;
            return null;
        }

        private void SetCharacterFocus(string speaker, bool immediate)
        {
            CharacterRig active = GetSpeakingCharacter(speaker);
            SetRigFocus(boyCharacter, active == null || active == boyCharacter ? 1f : 0.48f,
                active == null || active == boyCharacter ? 1f : 0.91f, immediate);
            SetRigFocus(shopkeeperCharacter, active == null || active == shopkeeperCharacter ? 1f : 0.48f,
                active == null || active == shopkeeperCharacter ? 1f : 0.91f, immediate);
        }

        private void SetRigFocus(CharacterRig rig, float alpha, float scale, bool immediate)
        {
            if (rig == null)
                return;
            if (immediate)
            {
                rig.Group.alpha = alpha;
                rig.Root.localScale = rig.BaseScale * scale;
            }
        }

        private IEnumerator AnimateCharacterFocus(string speaker, float duration)
        {
            CharacterRig active = GetSpeakingCharacter(speaker);
            float boyAlpha = boyCharacter != null ? boyCharacter.Group.alpha : 0f;
            float keeperAlpha = shopkeeperCharacter != null ? shopkeeperCharacter.Group.alpha : 0f;
            Vector3 boyScale = boyCharacter != null ? boyCharacter.Root.localScale : Vector3.one;
            Vector3 keeperScale = shopkeeperCharacter != null ? shopkeeperCharacter.Root.localScale : Vector3.one;
            float boyTargetAlpha = active == null || active == boyCharacter ? 1f : 0.48f;
            float keeperTargetAlpha = active == null || active == shopkeeperCharacter ? 1f : 0.48f;
            Vector3 boyTargetScale = boyCharacter != null
                ? boyCharacter.BaseScale * (active == null || active == boyCharacter ? 1f : 0.91f)
                : Vector3.one;
            Vector3 keeperTargetScale = shopkeeperCharacter != null
                ? shopkeeperCharacter.BaseScale * (active == null || active == shopkeeperCharacter ? 1f : 0.91f)
                : Vector3.one;

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Smooth01(elapsed / Mathf.Max(0.01f, duration));
                if (boyCharacter != null)
                {
                    boyCharacter.Group.alpha = Mathf.Lerp(boyAlpha, boyTargetAlpha, t);
                    boyCharacter.Root.localScale = Vector3.Lerp(boyScale, boyTargetScale, t);
                }
                if (shopkeeperCharacter != null)
                {
                    shopkeeperCharacter.Group.alpha = Mathf.Lerp(keeperAlpha, keeperTargetAlpha, t);
                    shopkeeperCharacter.Root.localScale = Vector3.Lerp(keeperScale, keeperTargetScale, t);
                }
                yield return null;
            }

            SetRigFocus(boyCharacter, boyTargetAlpha,
                active == null || active == boyCharacter ? 1f : 0.91f, true);
            SetRigFocus(shopkeeperCharacter, keeperTargetAlpha,
                active == null || active == shopkeeperCharacter ? 1f : 0.91f, true);
        }



        private void SetActorsTalking(bool talking)
        {
            if (boyCharacter != null)
                boyCharacter.IsSpeaking = talking && GetSpeakingCharacter(currentSpeaker) == boyCharacter;
            if (shopkeeperCharacter != null)
                shopkeeperCharacter.IsSpeaking = talking && GetSpeakingCharacter(currentSpeaker) == shopkeeperCharacter;
        }

        private IEnumerator AnimateCharacters()
        {
            while (true)
            {
                float now = Time.unscaledTime;
                UpdateCharacterPose(boyCharacter, now);
                UpdateCharacterPose(shopkeeperCharacter, now);
                yield return null;
            }
        }

        private void UpdateCharacterPose(CharacterRig rig, float now)
        {
            if (rig == null || rig.Root == null)
                return;

            float breath = Mathf.Sin(now * 2.05f + rig.Phase);
            if (rig.AnimateRoot)
                rig.Root.anchoredPosition = rig.BasePosition + Vector2.up * (1.8f + breath * 1.6f);

            if (rig.Torso != null)
                rig.Torso.localRotation = Quaternion.Euler(0f, 0f, breath * 0.65f);
            if (rig.Head != null)
            {
                rig.Head.anchoredPosition = rig.HeadBasePosition + Vector2.up * (breath * 1.1f);
                rig.Head.localRotation = Quaternion.Euler(0f, 0f,
                    rig.HeadTilt + Mathf.Sin(now * 1.3f + rig.Phase) * 1.6f);
            }

            float gesture = rig.GestureDuration <= 0f ? 0f
                : Mathf.Clamp01(1f - (now - rig.GestureStartedAt) / rig.GestureDuration);
            float idleWave = Mathf.Sin(now * 1.7f + rig.Phase) * 1.4f;
            float speechGesture = rig.IsSpeaking
                ? Mathf.Sin(now * 4.2f + rig.Phase) * 5.2f
                : 0f;
            if (rig.LeftArm != null)
                rig.LeftArm.localRotation = Quaternion.Euler(0f, 0f,
                    rig.LeftArmBaseAngle + rig.LeftGestureAngle * gesture + idleWave + speechGesture);
            if (rig.RightArm != null)
                rig.RightArm.localRotation = Quaternion.Euler(0f, 0f,
                    rig.RightArmBaseAngle + rig.RightGestureAngle * gesture - idleWave - speechGesture * 0.82f);
            if (rig.LeftHand != null)
                rig.LeftHand.localRotation = rig.LeftArm != null ? rig.LeftArm.localRotation : Quaternion.identity;
            if (rig.RightHand != null)
                rig.RightHand.localRotation = rig.RightArm != null ? rig.RightArm.localRotation : Quaternion.identity;

            if (now >= rig.NextBlinkAt)
            {
                rig.BlinkUntil = now + 0.13f;
                rig.NextBlinkAt = now + UnityEngine.Random.Range(2.8f, 4.6f);
            }
            float eyeHeight = now < rig.BlinkUntil ? 0.08f : 1f;
            if (rig.LeftEye != null)
                rig.LeftEye.localScale = new Vector3(1f, eyeHeight, 1f);
            if (rig.RightEye != null)
                rig.RightEye.localScale = new Vector3(1f, eyeHeight, 1f);

            if (rig.Mouth != null)
            {
                float mouthOpen = rig.IsSpeaking
                    ? 0.22f + Mathf.Abs(Mathf.Sin(now * 17f + rig.Phase)) * 0.92f
                    : 0.20f;
                rig.Mouth.localScale = new Vector3(1f, mouthOpen, 1f);
            }

            if (rig.LeftBrow != null)
                rig.LeftBrow.localRotation = Quaternion.Euler(0f, 0f, rig.HeadTilt * -0.16f);
            if (rig.RightBrow != null)
                rig.RightBrow.localRotation = Quaternion.Euler(0f, 0f, rig.HeadTilt * 0.16f);
        }

        private void BuildStaticPortrait(RectTransform portraitArea)
        {
            EnsurePortraitSprites();

            GameObject portraitObject = new GameObject("Портрет говорящего",
                typeof(RectTransform), typeof(CanvasGroup));
            portraitObject.transform.SetParent(portraitArea, false);
            portrait = portraitObject.GetComponent<RectTransform>();
            portrait.anchorMin = Vector2.zero;
            portrait.anchorMax = Vector2.one;
            portrait.offsetMin = Vector2.zero;
            portrait.offsetMax = Vector2.zero;
            AspectRatioFitter portraitAspect = portraitObject.AddComponent<AspectRatioFitter>();
            portraitAspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            portraitAspect.aspectRatio = 1f;
            portraitGroup = portraitObject.GetComponent<CanvasGroup>();
            portraitGroup.alpha = 0f;

            portraitBackdrop = AddPortraitImage(portrait, "Фон портрета",
                Vector2.zero, Vector2.one, whiteSprite, new Color32(43, 74, 59, 255));
            portraitGoldFrame = AddPortraitImage(portrait, "Золотая внутренняя рамка",
                new Vector2(0.035f, 0.035f), new Vector2(0.965f, 0.965f),
                whiteSprite, new Color32(221, 177, 95, 255));
            portraitInnerBackdrop = AddPortraitImage(portrait, "Подложка портрета",
                new Vector2(0.065f, 0.065f), new Vector2(0.935f, 0.935f),
                whiteSprite, new Color32(67, 87, 74, 255));

            portraitCoat = AddPortraitImage(portrait, "Плечи и пальто",
                new Vector2(0.10f, 0.02f), new Vector2(0.90f, 0.48f),
                whiteSprite, new Color32(48, 91, 67, 255));
            portraitScarf = AddPortraitImage(portrait, "Рождественский шарф",
                new Vector2(0.20f, 0.37f), new Vector2(0.80f, 0.51f),
                whiteSprite, new Color32(164, 52, 48, 255));
            portraitNeck = AddPortraitImage(portrait, "Шея",
                new Vector2(0.38f, 0.45f), new Vector2(0.62f, 0.69f),
                neckSprite, new Color32(230, 177, 139, 255));
            portraitApron = AddPortraitImage(portrait, "Фартук лавочника",
                new Vector2(0.31f, 0.02f), new Vector2(0.69f, 0.43f),
                whiteSprite, new Color32(66, 111, 76, 255));
            portraitApron.gameObject.SetActive(false);

            portraitSideHairLeft = AddPortraitImage(portrait, "Левая длинная прядь",
                new Vector2(0.15f, 0.42f), new Vector2(0.35f, 0.83f),
                circleSprite, new Color32(103, 63, 48, 255));
            portraitSideHairRight = AddPortraitImage(portrait, "Правая длинная прядь",
                new Vector2(0.65f, 0.42f), new Vector2(0.85f, 0.83f),
                circleSprite, new Color32(103, 63, 48, 255));
            portraitSideHairLeft.gameObject.SetActive(false);
            portraitSideHairRight.gameObject.SetActive(false);

            portraitFace = AddPortraitImage(portrait, "Лицо",
                new Vector2(0.22f, 0.43f), new Vector2(0.78f, 0.94f),
                circleSprite, new Color32(236, 184, 145, 255));
            portraitHair = AddPortraitImage(portrait, "Причёска",
                new Vector2(0.18f, 0.72f), new Vector2(0.82f, 1.00f),
                circleSprite, new Color32(86, 59, 46, 255));
            portraitHat = AddPortraitImage(portrait, "Мягкая шапка мамы",
                new Vector2(0.22f, 0.82f), new Vector2(0.78f, 0.97f),
                circleSprite, new Color32(133, 61, 58, 255));
            portraitHat.gameObject.SetActive(false);
            portraitBeard = AddPortraitImage(portrait, "Борода",
                new Vector2(0.31f, 0.40f), new Vector2(0.69f, 0.58f),
                circleSprite, new Color32(105, 91, 78, 0));
            portraitLeftEye = AddPortraitImage(portrait, "Левый глаз",
                new Vector2(0.37f, 0.62f), new Vector2(0.42f, 0.68f),
                circleSprite, new Color32(55, 42, 37, 255));
            portraitRightEye = AddPortraitImage(portrait, "Правый глаз",
                new Vector2(0.58f, 0.62f), new Vector2(0.63f, 0.68f),
                circleSprite, new Color32(55, 42, 37, 255));

            GameObject narratorMarkObject = new GameObject(
                "Знак рассказчика", typeof(RectTransform), typeof(Text));
            narratorMarkObject.transform.SetParent(portrait, false);
            RectTransform narratorMarkRect = narratorMarkObject.GetComponent<RectTransform>();
            narratorMarkRect.anchorMin = new Vector2(0.08f, 0.08f);
            narratorMarkRect.anchorMax = new Vector2(0.92f, 0.92f);
            narratorMarkRect.offsetMin = Vector2.zero;
            narratorMarkRect.offsetMax = Vector2.zero;
            portraitNarratorMark = narratorMarkObject.GetComponent<Text>();
            portraitNarratorMark.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            portraitNarratorMark.text = "✦";
            portraitNarratorMark.fontSize = 64;
            portraitNarratorMark.alignment = TextAnchor.MiddleCenter;
            portraitNarratorMark.color = new Color32(245, 220, 167, 255);
            portraitNarratorMark.raycastTarget = false;
            narratorMarkObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.25f);
            narratorMarkObject.SetActive(false);
        }

        private static string ResolvePortraitSpeaker(string speaker, string portraitSpeaker)
        {
            return string.IsNullOrWhiteSpace(portraitSpeaker)
                ? (speaker ?? string.Empty)
                : portraitSpeaker;
        }

        private void ApplyPortraitPalette(string speaker)
        {
            if (characterActingEnabled)
            {
                CharacterRig actor = GetSpeakingCharacter(speaker);
                if (actor == null)
                    return;

                string message = (pendingText ?? string.Empty).ToLowerInvariant();
                bool positive = message.Contains("подар") || message.Contains("шарф")
                    || message.Contains("успею") || message.Contains("рада")
                    || message.Contains("спасибо") || message.Contains("скидк");
                bool worried = message.Contains("мама") || message.Contains("мам")
                    || message.Contains("холод") || message.Contains("смен")
                    || message.Contains("не хватает") || message.Contains("не по карману");

                if (actor.IsBoy)
                {
                    actor.HeadTilt = positive ? 5f : worried ? -10f : 1f;
                    actor.LeftGestureAngle = positive ? -25f : worried ? -3f : -12f;
                    actor.RightGestureAngle = positive ? 25f : worried ? 3f : 12f;
                    actor.GestureDuration = positive ? 1.55f : worried ? 0.8f : 0.95f;
                }
                else
                {
                    actor.HeadTilt = 2.5f;
                    actor.LeftGestureAngle = message.Contains("скидк") || message.Contains("давай") ? -30f : -13f;
                    actor.RightGestureAngle = message.Contains("скидк") || message.Contains("давай") ? 16f : 13f;
                    actor.GestureDuration = 1.7f;
                }

                actor.GestureStartedAt = Time.unscaledTime;
                return;
            }

            if (portraitFace == null)
                return;

            string normalized = (speaker ?? string.Empty).ToLowerInvariant();
            string messageText = (pendingText ?? string.Empty).ToLowerInvariant();
            bool isBoy = normalized.Contains("миша") || normalized.Contains("мальчик");
            bool isShopkeeper = normalized.Contains("хозяин") || normalized.Contains("лавки");
            bool isMother = normalized.Contains("мама") || normalized.Contains("мать");

            // Intro and ending captions are mostly narrated. In those lines, show
            // the character being described instead of leaving the star emblem.
            if (!isBoy && !isShopkeeper && !isMother
                && (normalized.Contains("рассказчик") || normalized.Contains("narrator")))
            {
                int boyMention = FindFirstMention(messageText,
                    "миш", "мальчик", "boy", "misha");
                int shopkeeperMention = FindFirstMention(messageText,
                    "хозяин", "продав", "лавочник", "shopkeeper", "seller", "store owner");

                // These captions continue the established story focus on Misha,
                // even when Russian naturally omits his name.
                if (messageText.StartsWith("он ") || messageText.StartsWith("ему ")
                    || messageText.StartsWith("его ") || messageText.StartsWith("но ему ")
                    || messageText.Contains("его мама") || messageText.Contains("его ждёт")
                    || messageText.Contains("с подарком в руках"))
                {
                    boyMention = 0;
                }

                if (shopkeeperMention >= 0 && (boyMention < 0 || shopkeeperMention < boyMention))
                    isShopkeeper = true;
                else if (boyMention >= 0)
                    isBoy = true;
            }

            bool hasCharacterPortrait = isBoy || isShopkeeper || isMother;

            // Narration should not reuse the previous speaker's face. Use a simple
            // festive emblem instead of displaying an unrelated character portrait.
            if (portraitNarratorMark != null)
                portraitNarratorMark.gameObject.SetActive(!hasCharacterPortrait);

            SetPortraitPartVisible(portraitCoat, hasCharacterPortrait);
            SetPortraitPartVisible(portraitApron, isShopkeeper);
            SetPortraitPartVisible(portraitScarf, hasCharacterPortrait);
            SetPortraitPartVisible(portraitNeck, hasCharacterPortrait);
            SetPortraitPartVisible(portraitFace, hasCharacterPortrait);
            SetPortraitPartVisible(portraitHair, hasCharacterPortrait);
            SetPortraitPartVisible(portraitSideHairLeft, isMother);
            SetPortraitPartVisible(portraitSideHairRight, isMother);
            SetPortraitPartVisible(portraitHat, isMother);
            SetPortraitPartVisible(portraitBeard, false);
            SetPortraitPartVisible(portraitLeftEye, hasCharacterPortrait);
            SetPortraitPartVisible(portraitRightEye, hasCharacterPortrait);

            // The narrator gets only the green field and the star: hide the two
            // inset square layers that are part of the character portrait frame.
            if (portraitGoldFrame != null)
                portraitGoldFrame.gameObject.SetActive(hasCharacterPortrait);
            if (portraitInnerBackdrop != null)
                portraitInnerBackdrop.gameObject.SetActive(hasCharacterPortrait);

            if (!hasCharacterPortrait)
            {
                portraitBackdrop.color = new Color32(43, 74, 59, 255);
                portraitCoat.color = new Color32(43, 74, 59, 0);
                return;
            }

            if (isBoy)
            {
                // Match Misha's navy coat, burgundy scarf and short brown hair.
                portraitBackdrop.color = new Color32(72, 102, 91, 255);
                portraitCoat.color = new Color32(47, 64, 87, 255);
                portraitScarf.color = new Color32(151, 48, 47, 255);
                portraitFace.color = new Color32(237, 190, 151, 255);
                portraitHair.color = new Color32(64, 43, 34, 255);
            }
            else if (isShopkeeper)
            {
                // Match the shopkeeper's evergreen coat, gold scarf and apron.
                portraitBackdrop.color = new Color32(67, 87, 74, 255);
                portraitCoat.color = new Color32(43, 91, 65, 255);
                portraitApron.color = new Color32(66, 111, 76, 255);
                portraitScarf.color = new Color32(225, 180, 91, 255);
                portraitFace.color = new Color32(237, 190, 151, 255);
                portraitHair.color = new Color32(79, 50, 37, 255);
            }
            else
            {
                // Match Misha's mother's red uniform, muted scarf and longer brown hair.
                portraitBackdrop.color = new Color32(104, 71, 76, 255);
                portraitCoat.color = new Color32(133, 61, 58, 255);
                portraitScarf.color = new Color32(91, 105, 118, 255);
                portraitFace.color = new Color32(237, 190, 151, 255);
                portraitHair.color = new Color32(103, 63, 48, 255);
                portraitSideHairLeft.color = new Color32(103, 63, 48, 255);
                portraitSideHairRight.color = new Color32(103, 63, 48, 255);
                portraitHat.color = new Color32(133, 61, 58, 255);
            }
        }

        private static int FindFirstMention(string message, params string[] terms)
        {
            if (string.IsNullOrEmpty(message) || terms == null)
                return -1;

            int firstIndex = -1;
            for (int i = 0; i < terms.Length; i++)
            {
                if (string.IsNullOrEmpty(terms[i]))
                    continue;

                int index = message.IndexOf(terms[i], StringComparison.Ordinal);
                if (index >= 0 && (firstIndex < 0 || index < firstIndex))
                    firstIndex = index;
            }

            return firstIndex;
        }

        private static void SetPortraitPartVisible(Image image, bool visible)
        {
            if (image == null)
                return;

            image.gameObject.SetActive(visible);
            Color color = image.color;
            color.a = visible ? 1f : 0f;
            image.color = color;
        }

        private Image AddPortraitImage(
            Transform parent,
            string objectName,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Sprite sprite,
            Color color)
        {
            GameObject imageObject = new GameObject(objectName, typeof(RectTransform), typeof(Image));
            imageObject.transform.SetParent(parent, false);

            RectTransform rect = imageObject.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            Image image = imageObject.GetComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private void EnsurePortraitSprites()
        {
            if (whiteSprite != null && circleSprite != null && neckSprite != null)
                return;

            whiteTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            whiteTexture.name = "Last Gift dialogue portrait white pixel";
            whiteTexture.SetPixel(0, 0, Color.white);
            whiteTexture.Apply(false, true);
            whiteSprite = Sprite.Create(whiteTexture, new Rect(0f, 0f, 1f, 1f),
                new Vector2(0.5f, 0.5f), 100f);

            const int size = 64;
            circleTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            circleTexture.name = "Last Gift dialogue portrait circle";
            circleTexture.filterMode = FilterMode.Bilinear;
            circleTexture.wrapMode = TextureWrapMode.Clamp;

            Color32[] pixels = new Color32[size * size];
            Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            float radius = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x, y), center) / radius;
                    float alpha = Mathf.Clamp01((1f - distance) * 5f);
                    pixels[y * size + x] = new Color32(255, 255, 255,
                        (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }

            circleTexture.SetPixels32(pixels);
            circleTexture.Apply(false, true);
            circleSprite = Sprite.Create(circleTexture, new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f), 100f);

            const int neckSize = 64;
            const float neckHalfWidth = 26f;
            const float neckHalfHeight = 30f;
            const float neckCornerRadius = 6f;
            neckTexture = new Texture2D(neckSize, neckSize, TextureFormat.RGBA32, false);
            neckTexture.name = "Last Gift dialogue portrait soft rounded neck";
            neckTexture.filterMode = FilterMode.Bilinear;
            neckTexture.wrapMode = TextureWrapMode.Clamp;

            Color32[] neckPixels = new Color32[neckSize * neckSize];
            float neckCenter = (neckSize - 1) * 0.5f;
            const float neckEdgeSoftness = 7f;
            for (int y = 0; y < neckSize; y++)
            {
                float py = Mathf.Abs(y + 0.5f - neckCenter);
                for (int x = 0; x < neckSize; x++)
                {
                    float px = Mathf.Abs(x + 0.5f - neckCenter);
                    float qx = px - (neckHalfWidth - neckCornerRadius);
                    float qy = py - (neckHalfHeight - neckCornerRadius);
                    float outsideX = Mathf.Max(qx, 0f);
                    float outsideY = Mathf.Max(qy, 0f);
                    float outside = Mathf.Sqrt(outsideX * outsideX + outsideY * outsideY);
                    float inside = Mathf.Min(Mathf.Max(qx, qy), 0f);
                    float signedDistance = outside + inside - neckCornerRadius;
                    float alpha = Mathf.Clamp01(0.5f - signedDistance / neckEdgeSoftness);
                    neckPixels[y * neckSize + x] = new Color32(
                        255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }

            neckTexture.SetPixels32(neckPixels);
            neckTexture.Apply(false, true);
            neckSprite = Sprite.Create(neckTexture, new Rect(0f, 0f, neckSize, neckSize),
                new Vector2(0.5f, 0.5f), 100f);
        }

        private CanvasGroup GetOrAddCanvasGroup(GameObject target)
        {
            CanvasGroup group = target.GetComponent<CanvasGroup>();
            return group != null ? group : target.AddComponent<CanvasGroup>();
        }

        private void StopRoutine(ref Coroutine routine)
        {
            if (routine == null)
                return;

            StopCoroutine(routine);
            routine = null;
        }

        private static float Smooth01(float value)
        {
            value = Mathf.Clamp01(value);
            return value * value * (3f - 2f * value);
        }

        private static float EaseOutBack(float value)
        {
            const float overshoot = 1.35f;
            float t = Mathf.Clamp01(value) - 1f;
            return 1f + (overshoot + 1f) * t * t * t + overshoot * t * t;
        }

        private void OnDestroy()
        {
            LastGiftLocalization.LanguageChanged -= HandleLanguageChanged;

            if (characterMotionRoutine != null)
            {
                StopCoroutine(characterMotionRoutine);
                characterMotionRoutine = null;
            }

            if (whiteSprite != null)
                Destroy(whiteSprite);
            if (circleSprite != null)
                Destroy(circleSprite);
            if (neckSprite != null)
                Destroy(neckSprite);
            if (whiteTexture != null)
                Destroy(whiteTexture);
            if (circleTexture != null)
                Destroy(circleTexture);
            if (neckTexture != null)
                Destroy(neckTexture);
        }
    }
}