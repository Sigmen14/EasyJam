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
        private Image portraitCoat;
        private Image portraitScarf;
        private Image portraitFace;
        private Image portraitHair;
        private Image portraitBeard;

        private Sprite whiteSprite;
        private Sprite circleSprite;
        private Texture2D whiteTexture;
        private Texture2D circleTexture;

        private Vector2 panelTargetPosition;
        private Vector2 promptTargetPosition;
        private string currentSpeaker;
        private string pendingText = string.Empty;
        private Coroutine typingRoutine;
        private Coroutine lineRoutine;
        private Coroutine entranceRoutine;
        private Coroutine revealRoutine;
        private Coroutine hideRoutine;
        private Coroutine pulseRoutine;

        public bool IsTyping { get; private set; }
        public bool IsVisible { get; private set; }
        private bool completeAfterTransition;

        /// <summary>
        /// Connects the controller-owned UI objects to the shared animation.
        /// The portrait is built at runtime in the supplied, already laid-out area.
        /// </summary>
        public void Initialize(
            RectTransform panelRoot,
            Text nameLabel,
            Text dialogueLabel,
            RectTransform continuePrompt,
            RectTransform portraitArea)
        {
            panel = panelRoot;
            speakerLabel = nameLabel;
            bodyLabel = dialogueLabel;
            prompt = continuePrompt;

            if (panel == null || speakerLabel == null || bodyLabel == null || prompt == null)
            {
                Debug.LogError("LastGiftDialogueAnimator: required dialogue UI references are missing.", this);
                enabled = false;
                return;
            }

            panelGroup = GetOrAddCanvasGroup(panel.gameObject);
            speakerGroup = GetOrAddCanvasGroup(speakerLabel.gameObject);
            bodyGroup = GetOrAddCanvasGroup(bodyLabel.gameObject);
            promptGroup = GetOrAddCanvasGroup(prompt.gameObject);
            promptTargetPosition = prompt.anchoredPosition;

            if (portraitArea != null)
                BuildPortrait(portraitArea);

            panelTargetPosition = panel.anchoredPosition;
            panelGroup.alpha = 0f;
            panelGroup.interactable = false;
            panelGroup.blocksRaycasts = false;
            speakerGroup.alpha = 0f;
            bodyGroup.alpha = 1f;
            promptGroup.alpha = 0f;
            prompt.gameObject.SetActive(false);
            panel.gameObject.SetActive(false);
        }

        /// <summary>Shows a new dialogue panel with a short bottom-up, soft-scale entrance.</summary>
        public void Show(string speaker, string message)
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
            pendingText = message ?? string.Empty;

            panel.gameObject.SetActive(true);
            panel.anchoredPosition = panelTargetPosition + Vector2.down * Mathf.Max(92f, panel.rect.height * 0.46f);
            panel.localScale = Vector3.one * 0.965f;
            panelGroup.alpha = 0f;
            panelGroup.interactable = true;
            panelGroup.blocksRaycasts = true;

            speakerLabel.text = currentSpeaker.ToUpperInvariant();
            speakerGroup.alpha = 0f;
            bodyLabel.text = string.Empty;
            bodyGroup.alpha = 1f;

            ApplyPortraitPalette(currentSpeaker);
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
        public void SetLine(string speaker, string message)
        {
            if (!IsVisible || panel == null)
            {
                Show(speaker, message);
                return;
            }

            StopRoutine(ref lineRoutine);
            StopRoutine(ref typingRoutine);

            bool speakerChanged = !string.Equals(
                currentSpeaker,
                speaker ?? string.Empty,
                StringComparison.Ordinal);
            if (speakerChanged)
                StopRoutine(ref revealRoutine);

            completeAfterTransition = false;
            pendingText = message ?? string.Empty;
            IsTyping = true;
            lineRoutine = StartCoroutine(SwapLine(speaker ?? string.Empty, speakerChanged));
        }

        /// <summary>
        /// Completes the current typewriter line. Returns true only when a line was typing.
        /// The caller can then treat the next Space/click as the next dialogue advance.
        /// </summary>
        public bool CompleteTyping()
        {
            if (!IsTyping)
                return false;

            if (lineRoutine != null)
            {
                // A Space during the speaker cross-fade is remembered and applied
                // after the new speaker and text have finished transitioning.
                completeAfterTransition = true;
                return true;
            }

            StopRoutine(ref typingRoutine);
            bodyLabel.text = pendingText;
            IsTyping = false;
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
                if (portraitGroup != null)
                    yield return Fade(portraitGroup, portraitGroup.alpha, 0f, fadeDuration);

                currentSpeaker = speaker;
                speakerLabel.text = currentSpeaker.ToUpperInvariant();
                ApplyPortraitPalette(currentSpeaker);
                if (portrait != null)
                {
                    portrait.localScale = Vector3.one * 0.94f;
                    portrait.localRotation = Quaternion.Euler(0f, 0f, -3f);
                }

                yield return Fade(speakerGroup, 0f, 1f, 0.18f);
                if (portraitGroup != null)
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
            typingRoutine = null;
        }

        private IEnumerator HidePanel(float duration, Action onHidden)
        {
            IsTyping = false;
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
            Vector2 endPosition = panelTargetPosition + Vector2.down * Mathf.Max(92f, panel.rect.height * 0.46f);

            float elapsed = 0f;
            while (elapsed < duration && panel != null)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Smooth01(elapsed / Mathf.Max(0.01f, duration));
                panel.anchoredPosition = Vector2.Lerp(startPosition, endPosition, t);
                panel.localScale = Vector3.Lerp(startScale, Vector3.one * 0.965f, t);
                panelGroup.alpha = Mathf.Lerp(startAlpha, 0f, t);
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
            AddPortraitImage(portrait, "Золотая внутренняя рамка",
                new Vector2(0.035f, 0.035f), new Vector2(0.965f, 0.965f),
                whiteSprite, new Color32(221, 177, 95, 255));
            AddPortraitImage(portrait, "Подложка портрета",
                new Vector2(0.065f, 0.065f), new Vector2(0.935f, 0.935f),
                whiteSprite, new Color32(67, 87, 74, 255));

            portraitCoat = AddPortraitImage(portrait, "Плечи и пальто",
                new Vector2(0.10f, 0.02f), new Vector2(0.90f, 0.48f),
                whiteSprite, new Color32(48, 91, 67, 255));
            portraitScarf = AddPortraitImage(portrait, "Рождественский шарф",
                new Vector2(0.20f, 0.37f), new Vector2(0.80f, 0.51f),
                whiteSprite, new Color32(164, 52, 48, 255));
            AddPortraitImage(portrait, "Шея",
                new Vector2(0.38f, 0.39f), new Vector2(0.62f, 0.63f),
                circleSprite, new Color32(230, 177, 139, 255));
            portraitFace = AddPortraitImage(portrait, "Лицо",
                new Vector2(0.22f, 0.43f), new Vector2(0.78f, 0.94f),
                circleSprite, new Color32(236, 184, 145, 255));
            portraitHair = AddPortraitImage(portrait, "Причёска",
                new Vector2(0.18f, 0.72f), new Vector2(0.82f, 1.00f),
                circleSprite, new Color32(86, 59, 46, 255));
            portraitBeard = AddPortraitImage(portrait, "Борода",
                new Vector2(0.31f, 0.40f), new Vector2(0.69f, 0.58f),
                circleSprite, new Color32(105, 91, 78, 0));
            AddPortraitImage(portrait, "Левый глаз",
                new Vector2(0.37f, 0.62f), new Vector2(0.42f, 0.68f),
                circleSprite, new Color32(55, 42, 37, 255));
            AddPortraitImage(portrait, "Правый глаз",
                new Vector2(0.58f, 0.62f), new Vector2(0.63f, 0.68f),
                circleSprite, new Color32(55, 42, 37, 255));
        }

        private void ApplyPortraitPalette(string speaker)
        {
            if (portraitFace == null)
                return;

            string normalized = (speaker ?? string.Empty).ToLowerInvariant();
            bool isBoy = normalized.Contains("миша") || normalized.Contains("мальчик");
            bool isShopkeeper = normalized.Contains("хозяин") || normalized.Contains("лавки");

            if (isBoy)
            {
                portraitBackdrop.color = new Color32(72, 102, 91, 255);
                portraitCoat.color = new Color32(49, 91, 75, 255);
                portraitScarf.color = new Color32(170, 53, 49, 255);
                portraitFace.color = new Color32(236, 184, 145, 255);
                portraitHair.color = new Color32(88, 59, 45, 255);
                portraitBeard.color = new Color32(105, 91, 78, 0);
            }
            else if (isShopkeeper)
            {
                portraitBackdrop.color = new Color32(77, 89, 73, 255);
                portraitCoat.color = new Color32(45, 76, 57, 255);
                portraitScarf.color = new Color32(220, 205, 174, 255);
                portraitFace.color = new Color32(222, 169, 132, 255);
                portraitHair.color = new Color32(168, 164, 148, 255);
                portraitBeard.color = new Color32(133, 129, 116, 255);
            }
            else
            {
                portraitBackdrop.color = new Color32(71, 89, 97, 255);
                portraitCoat.color = new Color32(63, 83, 91, 255);
                portraitScarf.color = new Color32(210, 170, 92, 255);
                portraitFace.color = new Color32(236, 184, 145, 255);
                portraitHair.color = new Color32(104, 79, 57, 255);
                portraitBeard.color = new Color32(105, 91, 78, 0);
            }
        }

        private Image AddPortraitImage(Transform parent, string objectName,
            Vector2 anchorMin, Vector2 anchorMax, Sprite sprite, Color color)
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
            if (whiteSprite != null && circleSprite != null)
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
            if (whiteSprite != null)
                Destroy(whiteSprite);
            if (circleSprite != null)
                Destroy(circleSprite);
            if (whiteTexture != null)
                Destroy(whiteTexture);
            if (circleTexture != null)
                Destroy(circleTexture);
        }
    }
}