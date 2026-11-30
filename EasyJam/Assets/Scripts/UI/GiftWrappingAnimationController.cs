using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastGift.UI
{
    /// <summary>
    /// Small, event-driven UI animation rig for the wrapping preview and the optional
    /// tape/finish moments. It never changes wrapping selections or gameplay results.
    /// </summary>
    public sealed class GiftWrappingAnimationController : MonoBehaviour
    {
        public enum AnimationStage
        {
            Opening,
            Paper,
            Ribbon,
            Postcard
        }

        private RectTransform previewRoot;
        private CanvasGroup paperGroup;
        private CanvasGroup ribbonGroup;
        private CanvasGroup postcardGroup;

        private RectTransform paperSheet;
        private RectTransform paperLeftFold;
        private RectTransform paperRightFold;
        private RectTransform paperFrontFold;

        private RectTransform ribbonHorizontal;
        private RectTransform ribbonVertical;
        private RectTransform ribbonCross;
        private RectTransform bowLeft;
        private RectTransform bowRight;
        private RectTransform bowKnot;
        private RectTransform bowTailLeft;
        private RectTransform bowTailRight;

        private RectTransform postcard;
        private Text postcardMessage;
        private string postcardFullMessage;

        private RectTransform tapeStrip;
        private RectTransform tapeBacking;
        private RectTransform tapeRoll;
        private RectTransform tapeGlint;
        private Coroutine tapeRoutine;
        private Coroutine tapePressRoutine;
        private Coroutine activeRoutine;
        private AnimationStage activeStage;
        private bool hasActiveStage;

        private static Sprite roundedSprite;
        private static Sprite ellipseSprite;
        private static Sprite ringSprite;

        public void BuildWrappingPreview(
            Transform parent,
            Color paperColor,
            Color ribbonColor,
            GiftWrappingRibbon ribbonStyle,
            string cardText,
            AnimationStage stage)
        {
            if (parent == null)
                return;

            previewRoot = CreateRect(
                parent,
                "Анимированная сцена подарка",
                new Vector2(0.69f, 0.32f),
                new Vector2(0.92f, 0.685f));

            BuildBox(paperColor);
            BuildPaperLayer(paperColor);
            BuildRibbonLayer(ribbonColor, ribbonStyle);
            BuildPostcardLayer(cardText);

            if (stage == AnimationStage.Opening)
            {
                // Animate the complete wrapping reveal when the screen first opens:
                // paper folds around the box, the ribbon is drawn and tied, then
                // the postcard flips into place and writes its message.
                ResetPaperStage();
                ResetRibbonStage();
                ResetPostcardStage();
                activeStage = AnimationStage.Paper;
                hasActiveStage = true;
                activeRoutine = StartCoroutine(PlayOpeningSequence());
                return;
            }

            paperGroup.alpha = 1f;
            ribbonGroup.alpha = 1f;
            postcardGroup.alpha = 1f;

            switch (stage)
            {
                case AnimationStage.Paper:
                    ResetPaperStage();
                    break;
                case AnimationStage.Ribbon:
                    ResetRibbonStage();
                    break;
                case AnimationStage.Postcard:
                    ResetPostcardStage();
                    break;
            }

            if (activeRoutine != null)
                StopCoroutine(activeRoutine);
            activeStage = stage;
            hasActiveStage = true;
            activeRoutine = StartCoroutine(PlayStage(stage));
        }

        /// <summary>
        /// Updates the selected materials and plays only the corresponding wrapping
        /// action without rebuilding the screen or replacing this controller.
        /// </summary>
        public void PlaySelectedStage(
            Color paperColor,
            Color ribbonColor,
            GiftWrappingRibbon ribbonStyle,
            string cardText,
            AnimationStage stage)
        {
            if (previewRoot == null || stage == AnimationStage.Opening)
                return;

            if (activeRoutine != null)
            {
                StopCoroutine(activeRoutine);
                CompleteActiveStage();
                activeRoutine = null;
            }

            ApplyPaperColors(paperColor);
            ApplyRibbonColorsAndStyle(ribbonColor, ribbonStyle);
            postcardFullMessage = LastGiftLocalization.Tr(cardText ?? string.Empty);

            if (postcardMessage != null && stage != AnimationStage.Postcard)
                postcardMessage.text = postcardFullMessage;

            switch (stage)
            {
                case AnimationStage.Paper:
                    ResetPaperStage();
                    break;
                case AnimationStage.Ribbon:
                    ResetRibbonStage();
                    break;
                case AnimationStage.Postcard:
                    ResetPostcardStage();
                    break;
            }

            activeStage = stage;
            hasActiveStage = true;
            activeRoutine = StartCoroutine(PlayStage(stage));
        }

        public void SetPostcardMessage(string cardText)
        {
            postcardFullMessage = cardText ?? string.Empty;

            // Finish an in-progress postcard reveal before replacing its language,
            // so the old text cannot continue typing over the translated message.
            if (activeRoutine != null && activeStage == AnimationStage.Postcard)
            {
                StopCoroutine(activeRoutine);
                activeRoutine = null;
                CompleteActiveStage();
            }

            if (postcardMessage != null)
                postcardMessage.text = postcardFullMessage;
        }

        private void CompleteActiveStage()
        {
            if (!hasActiveStage)
                return;

            // If the player chooses another option while the opening sequence is
            // still running, finish every visual layer before starting the new one.
            // This prevents a half-revealed ribbon or postcard from being left hidden.
            paperGroup.alpha = 1f;
            paperSheet.anchoredPosition = Vector2.zero;
            paperSheet.localScale = Vector3.one;
            paperLeftFold.localRotation = Quaternion.identity;
            paperRightFold.localRotation = Quaternion.identity;
            paperFrontFold.localScale = Vector3.one;

            ribbonGroup.alpha = 1f;
            ribbonHorizontal.localScale = Vector3.one;
            ribbonVertical.localScale = Vector3.one;
            ribbonCross.localScale = Vector3.one;
            bowTailLeft.localScale = Vector3.one;
            bowTailRight.localScale = Vector3.one;
            bowLeft.localScale = Vector3.one;
            bowRight.localScale = Vector3.one;
            bowKnot.localScale = Vector3.one;
            bowTailLeft.localRotation = Quaternion.Euler(0f, 0f, 18f);
            bowTailRight.localRotation = Quaternion.Euler(0f, 0f, -18f);
            bowLeft.localRotation = Quaternion.Euler(0f, 0f, 34f);
            bowRight.localRotation = Quaternion.Euler(0f, 0f, -34f);

            postcardGroup.alpha = 1f;
            postcard.anchoredPosition = Vector2.zero;
            postcard.localScale = Vector3.one;
            postcard.localRotation = Quaternion.Euler(0f, 0f, -10f);
            if (postcardMessage != null)
                postcardMessage.text = postcardFullMessage;

            hasActiveStage = false;
        }

        private void ApplyPaperColors(Color paperColor)
        {
            Color light = Color.Lerp(paperColor, Color.white, 0.12f);
            Color fold = Color.Lerp(paperColor, new Color(0.18f, 0.12f, 0.10f, 1f), 0.16f);
            paperSheet.GetComponent<Image>().color = light;
            paperLeftFold.GetComponent<Image>().color = paperColor;
            paperRightFold.GetComponent<Image>().color = fold;
            paperFrontFold.GetComponent<Image>().color = light;
        }

        private void ApplyRibbonColorsAndStyle(Color ribbonColor, GiftWrappingRibbon ribbonStyle)
        {
            Color highlight = Color.Lerp(ribbonColor, Color.white, 0.27f);
            Color shadow = Color.Lerp(ribbonColor, Color.black, 0.16f);
            ribbonVertical.GetComponent<Image>().color = ribbonColor;
            ribbonHorizontal.GetComponent<Image>().color = ribbonColor;
            ribbonCross.GetComponent<Image>().color = highlight;
            bowTailLeft.GetComponent<Image>().color = shadow;
            bowTailRight.GetComponent<Image>().color = shadow;
            bowLeft.GetComponent<Image>().color = highlight;
            bowRight.GetComponent<Image>().color = ribbonColor;
            ApplyRibbonGeometry(ribbonStyle);
        }

        private void ApplyRibbonGeometry(GiftWrappingRibbon ribbonStyle)
        {
            float width = GetRibbonWidthScale(ribbonStyle);
            float verticalHalfWidth = 0.055f * width;
            float horizontalHalfWidth = 0.0475f * width;
            float crossHalfWidth = 0.0375f * width;
            float bowLoopHalfWidth = 0.065f * width;
            float bowTailHalfWidth = 0.045f * width;

            SetAnchors(ribbonVertical, new Vector2(0.5f - verticalHalfWidth, 0.18f),
                new Vector2(0.5f + verticalHalfWidth, 0.81f));
            SetAnchors(ribbonHorizontal, new Vector2(0.17f, 0.4875f - horizontalHalfWidth),
                new Vector2(0.83f, 0.4875f + horizontalHalfWidth));
            SetAnchors(ribbonCross, new Vector2(0.19f, 0.6375f - crossHalfWidth),
                new Vector2(0.81f, 0.6375f + crossHalfWidth));
            SetAnchors(bowTailLeft, new Vector2(0.435f - bowTailHalfWidth, 0.655f),
                new Vector2(0.435f + bowTailHalfWidth, 0.80f));
            SetAnchors(bowTailRight, new Vector2(0.565f - bowTailHalfWidth, 0.655f),
                new Vector2(0.565f + bowTailHalfWidth, 0.80f));
            SetAnchors(bowLeft, new Vector2(0.45f - bowLoopHalfWidth, 0.70f),
                new Vector2(0.45f + bowLoopHalfWidth, 0.835f));
            SetAnchors(bowRight, new Vector2(0.55f - bowLoopHalfWidth, 0.70f),
                new Vector2(0.55f + bowLoopHalfWidth, 0.835f));
        }

        private static void SetAnchors(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private void BuildBox(Color paperColor)
        {
            Color kraft = new Color32(178, 131, 84, 255);
            AddImage(previewRoot, "Мягкая тень коробки",
                new Vector2(0.13f, 0.055f), new Vector2(0.88f, 0.18f),
                new Color(0.18f, 0.10f, 0.07f, 0.22f), GetEllipseSprite());

            Color side = Color.Lerp(kraft, new Color(0.24f, 0.12f, 0.08f, 1f), 0.25f);
            Color front = Color.Lerp(kraft, Color.white, 0.06f);
            Color top = Color.Lerp(kraft, Color.white, 0.18f);

            AddImage(previewRoot, "Правая грань подарка",
                new Vector2(0.68f, 0.22f), new Vector2(0.84f, 0.62f), side);
            AddImage(previewRoot, "Передняя грань подарка",
                new Vector2(0.20f, 0.20f), new Vector2(0.72f, 0.61f), front);
            AddImage(previewRoot, "Верхняя грань подарка",
                new Vector2(0.16f, 0.57f), new Vector2(0.84f, 0.82f), top);

            AddImage(previewRoot, "Тонкий кант передней грани",
                new Vector2(0.205f, 0.205f), new Vector2(0.715f, 0.225f),
                new Color(0.26f, 0.15f, 0.10f, 0.20f));
            AddText(previewRoot, "Узор на бумаге — звезда 1", "✦", 13,
                new Color(1f, 0.94f, 0.79f, 0.72f),
                new Vector2(0.28f, 0.39f), new Vector2(0.38f, 0.49f));
            AddText(previewRoot, "Узор на бумаге — звезда 2", "✦", 11,
                new Color(1f, 0.94f, 0.79f, 0.65f),
                new Vector2(0.56f, 0.30f), new Vector2(0.65f, 0.40f));
        }

        private void BuildPaperLayer(Color paperColor)
        {
            paperGroup = CreateGroup(previewRoot, "Слой упаковочной бумаги");

            Color light = Color.Lerp(paperColor, Color.white, 0.12f);
            Color fold = Color.Lerp(paperColor, new Color(0.18f, 0.12f, 0.10f, 1f), 0.16f);
            Color crease = new Color(0.24f, 0.14f, 0.10f, 0.18f);

            paperSheet = AddImage(paperGroup.transform, "Лист бумаги",
                new Vector2(0.15f, 0.18f), new Vector2(0.85f, 0.83f), light).rectTransform;
            paperLeftFold = AddImage(paperGroup.transform, "Левый загиб бумаги",
                new Vector2(0.12f, 0.22f), new Vector2(0.30f, 0.70f), paperColor).rectTransform;
            paperRightFold = AddImage(paperGroup.transform, "Правый загиб бумаги",
                new Vector2(0.70f, 0.22f), new Vector2(0.88f, 0.70f), fold).rectTransform;
            paperFrontFold = AddImage(paperGroup.transform, "Передний клапан бумаги",
                new Vector2(0.20f, 0.18f), new Vector2(0.80f, 0.39f), light).rectTransform;

            AddImage(paperGroup.transform, "Линия левой складки",
                new Vector2(0.285f, 0.25f), new Vector2(0.298f, 0.68f), crease);
            AddImage(paperGroup.transform, "Линия правой складки",
                new Vector2(0.702f, 0.25f), new Vector2(0.715f, 0.68f), crease);
            AddImage(paperGroup.transform, "Кромка переднего клапана",
                new Vector2(0.22f, 0.37f), new Vector2(0.78f, 0.39f), crease);
        }

        private void BuildRibbonLayer(Color ribbonColor, GiftWrappingRibbon ribbonStyle)
        {
            ribbonGroup = CreateGroup(previewRoot, "Слой праздничной ленты");
            Color highlight = Color.Lerp(ribbonColor, Color.white, 0.27f);
            Color shadow = Color.Lerp(ribbonColor, Color.black, 0.16f);
            float width = GetRibbonWidthScale(ribbonStyle);
            float verticalHalfWidth = 0.055f * width;
            float horizontalHalfWidth = 0.0475f * width;
            float crossHalfWidth = 0.0375f * width;
            float bowLoopHalfWidth = 0.065f * width;
            float bowTailHalfWidth = 0.045f * width;

            ribbonVertical = AddImage(ribbonGroup.transform, "Лента поперёк коробки",
                new Vector2(0.5f - verticalHalfWidth, 0.18f),
                new Vector2(0.5f + verticalHalfWidth, 0.81f), ribbonColor).rectTransform;
            ribbonHorizontal = AddImage(ribbonGroup.transform, "Лента вдоль коробки",
                new Vector2(0.17f, 0.4875f - horizontalHalfWidth),
                new Vector2(0.83f, 0.4875f + horizontalHalfWidth), ribbonColor).rectTransform;
            ribbonCross = AddImage(ribbonGroup.transform, "Перекрёстная лента",
                new Vector2(0.19f, 0.6375f - crossHalfWidth),
                new Vector2(0.81f, 0.6375f + crossHalfWidth), highlight).rectTransform;
            ribbonCross.localRotation = Quaternion.Euler(0f, 0f, -7f);

            bowTailLeft = AddImage(ribbonGroup.transform, "Левый хвост банта",
                new Vector2(0.435f - bowTailHalfWidth, 0.655f),
                new Vector2(0.435f + bowTailHalfWidth, 0.80f), shadow).rectTransform;
            bowTailRight = AddImage(ribbonGroup.transform, "Правый хвост банта",
                new Vector2(0.565f - bowTailHalfWidth, 0.655f),
                new Vector2(0.565f + bowTailHalfWidth, 0.80f), shadow).rectTransform;
            bowTailLeft.localRotation = Quaternion.Euler(0f, 0f, 18f);
            bowTailRight.localRotation = Quaternion.Euler(0f, 0f, -18f);

            bowLeft = AddImage(ribbonGroup.transform, "Левая петля банта",
                new Vector2(0.45f - bowLoopHalfWidth, 0.70f),
                new Vector2(0.45f + bowLoopHalfWidth, 0.835f),
                highlight, GetRingSprite()).rectTransform;
            bowRight = AddImage(ribbonGroup.transform, "Правая петля банта",
                new Vector2(0.55f - bowLoopHalfWidth, 0.70f),
                new Vector2(0.55f + bowLoopHalfWidth, 0.835f),
                ribbonColor, GetRingSprite()).rectTransform;
            bowLeft.localRotation = Quaternion.Euler(0f, 0f, 34f);
            bowRight.localRotation = Quaternion.Euler(0f, 0f, -34f);
            bowKnot = AddImage(ribbonGroup.transform, "Узел банта",
                new Vector2(0.46f, 0.735f), new Vector2(0.54f, 0.815f),
                new Color(1f, 0.83f, 0.45f, 1f)).rectTransform;
            ApplyRibbonColorsAndStyle(ribbonColor, ribbonStyle);
        }

        private static float GetRibbonWidthScale(GiftWrappingRibbon style)
        {
            switch (style)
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

        private void BuildPostcardLayer(string cardText)
        {
            postcardGroup = CreateGroup(previewRoot, "Слой открытки");
            postcard = AddImage(postcardGroup.transform, "Открытка на ленте",
                new Vector2(0.68f, 0.55f), new Vector2(0.97f, 0.80f),
                new Color32(252, 239, 211, 255)).rectTransform;
            postcard.localRotation = Quaternion.Euler(0f, 0f, -10f);

            // Keep the frame, seal and message inside the card transform so every
            // child follows the same flip, slide and final attachment sway.
            AddImage(postcard, "Золотая рамка открытки",
                new Vector2(0.05f, 0.06f), new Vector2(0.95f, 0.94f),
                new Color(0.88f, 0.64f, 0.29f, 0.45f));
            postcardMessage = AddText(postcard, "Послание на открытке",
                string.Empty, 14, new Color32(82, 52, 36, 255),
                new Vector2(0.10f, 0.14f), new Vector2(0.90f, 0.82f));
            AddText(postcard, "Печать на открытке", "✦", 12,
                new Color32(159, 52, 48, 255),
                new Vector2(0.76f, 0.06f), new Vector2(0.94f, 0.38f));
            postcardFullMessage = LastGiftLocalization.Tr(cardText ?? string.Empty);
            if (postcardMessage != null)
                postcardMessage.text = postcardFullMessage;
        }

        private IEnumerator PlayOpeningSequence()
        {
            activeStage = AnimationStage.Paper;
            hasActiveStage = true;
            yield return PaperRoutine();

            yield return new WaitForSecondsRealtime(0.08f);

            activeStage = AnimationStage.Ribbon;
            hasActiveStage = true;
            yield return RibbonRoutine();

            yield return new WaitForSecondsRealtime(0.08f);

            activeStage = AnimationStage.Postcard;
            hasActiveStage = true;
            yield return PostcardRoutine();

            activeRoutine = null;
            hasActiveStage = false;
        }

        private IEnumerator PlayStage(AnimationStage stage)
        {
            switch (stage)
            {
                case AnimationStage.Paper:
                    yield return PaperRoutine();
                    break;
                case AnimationStage.Ribbon:
                    yield return RibbonRoutine();
                    break;
                case AnimationStage.Postcard:
                    yield return PostcardRoutine();
                    break;
            }

            activeRoutine = null;
            hasActiveStage = false;
        }

        private void ResetPaperStage()
        {
            paperGroup.alpha = 0f;
            paperSheet.anchoredPosition = new Vector2(0f, 76f);
            paperSheet.localScale = Vector3.one * 0.84f;
            paperLeftFold.localRotation = Quaternion.Euler(0f, 0f, 26f);
            paperRightFold.localRotation = Quaternion.Euler(0f, 0f, -26f);
            paperFrontFold.localScale = new Vector3(0.82f, 0.7f, 1f);
        }

        private void ResetRibbonStage()
        {
            ribbonGroup.alpha = 0f;
            ribbonHorizontal.pivot = new Vector2(0f, 0.5f);
            ribbonVertical.pivot = new Vector2(0.5f, 0f);
            ribbonCross.pivot = new Vector2(0f, 0.5f);
            ribbonHorizontal.localScale = new Vector3(0.01f, 1f, 1f);
            ribbonVertical.localScale = new Vector3(1f, 0.01f, 1f);
            ribbonCross.localScale = new Vector3(0.01f, 1f, 1f);
            bowTailLeft.localScale = Vector3.one * 0.05f;
            bowTailRight.localScale = Vector3.one * 0.05f;
            bowLeft.localScale = Vector3.one * 0.05f;
            bowRight.localScale = Vector3.one * 0.05f;
            bowKnot.localScale = Vector3.one * 0.05f;
        }

        private void ResetPostcardStage()
        {
            postcardGroup.alpha = 0f;
            postcard.anchoredPosition = new Vector2(40f, 42f);
            postcard.localScale = Vector3.one * 0.74f;
            postcard.localRotation = Quaternion.Euler(0f, 90f, -25f);
            if (postcardMessage != null)
                postcardMessage.text = string.Empty;
        }

        private IEnumerator PaperRoutine()
        {
            paperGroup.alpha = 0f;
            paperSheet.anchoredPosition = new Vector2(0f, 76f);
            paperSheet.localScale = Vector3.one * 0.84f;

            yield return Tween(0.55f, t =>
            {
                paperGroup.alpha = t;
                paperSheet.anchoredPosition = new Vector2(0f, Mathf.Lerp(76f, 0f, t));
                paperSheet.localScale = Vector3.one * Mathf.Lerp(0.84f, 1f, t);
            });

            yield return Tween(0.34f, t =>
            {
                paperLeftFold.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(26f, 0f, t));
                paperRightFold.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-26f, 0f, t));
                paperFrontFold.localScale = Vector3.Lerp(
                    new Vector3(0.82f, 0.7f, 1f), Vector3.one, t);
            });

            yield return Tween(0.22f, t =>
            {
                float press = Mathf.Sin(t * Mathf.PI);
                paperSheet.localScale = Vector3.one * (1f - press * 0.035f);
                paperFrontFold.localScale = Vector3.one * (1f - press * 0.025f);
            });

            paperSheet.localScale = Vector3.one;
            paperFrontFold.localScale = Vector3.one;
        }

        private IEnumerator RibbonRoutine()
        {
            ribbonGroup.alpha = 1f;
            ribbonHorizontal.localScale = new Vector3(0.01f, 1f, 1f);
            ribbonVertical.localScale = new Vector3(1f, 0.01f, 1f);
            ribbonCross.localScale = new Vector3(0.01f, 1f, 1f);

            yield return Tween(0.34f, t =>
            {
                ribbonHorizontal.localScale = new Vector3(Mathf.Lerp(0.01f, 1f, t), 1f, 1f);
            });

            yield return Tween(0.32f, t =>
            {
                ribbonVertical.localScale = new Vector3(1f, Mathf.Lerp(0.01f, 1f, t), 1f);
                ribbonCross.localScale = new Vector3(Mathf.Lerp(0.01f, 1f, t), 1f, 1f);
            });

            yield return Tween(0.27f, t =>
            {
                float scale = Mathf.Lerp(0.08f, 1f, Mathf.Sin(t * Mathf.PI * 0.5f));
                bowTailLeft.localScale = Vector3.one * scale;
                bowTailRight.localScale = Vector3.one * scale;
                bowLeft.localScale = Vector3.one * scale;
                bowRight.localScale = Vector3.one * scale;
                bowKnot.localScale = Vector3.one * scale;
                bowLeft.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(58f, 34f, t));
                bowRight.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-58f, -34f, t));
            });

            yield return Tween(0.52f, t =>
            {
                float damping = 1f - t;
                float sway = Mathf.Sin(t * Mathf.PI * 3f) * 10f * damping;
                bowLeft.localRotation = Quaternion.Euler(0f, 0f, 34f + sway);
                bowRight.localRotation = Quaternion.Euler(0f, 0f, -34f - sway);
                float bounce = Mathf.Sin(t * Mathf.PI * 2f) * 0.045f * damping;
                bowLeft.localScale = Vector3.one * (1f + bounce);
                bowRight.localScale = Vector3.one * (1f + bounce);
            });

            bowLeft.localRotation = Quaternion.Euler(0f, 0f, 34f);
            bowRight.localRotation = Quaternion.Euler(0f, 0f, -34f);
            bowLeft.localScale = Vector3.one;
            bowRight.localScale = Vector3.one;
        }

        private IEnumerator PostcardRoutine()
        {
            postcardGroup.alpha = 1f;
            postcard.anchoredPosition = new Vector2(40f, 42f);
            postcard.localScale = Vector3.one * 0.74f;
            postcard.localRotation = Quaternion.Euler(0f, 90f, -25f);

            string fullMessage = postcardFullMessage;
            if (postcardMessage != null)
                postcardMessage.text = string.Empty;

            yield return Tween(0.42f, t =>
            {
                postcard.localRotation = Quaternion.Euler(
                    0f, Mathf.Lerp(90f, 0f, t), Mathf.Lerp(-25f, -10f, t));
                postcard.anchoredPosition = Vector2.Lerp(new Vector2(40f, 42f), Vector2.zero, t);
                postcard.localScale = Vector3.one * Mathf.Lerp(0.74f, 1f, t);
            });

            if (postcardMessage != null && !string.IsNullOrEmpty(fullMessage))
            {
                for (int i = 1; i <= fullMessage.Length; i++)
                {
                    postcardMessage.text = fullMessage.Substring(0, i);
                    yield return new WaitForSecondsRealtime(0.025f);
                }
            }

            yield return Tween(0.28f, t =>
            {
                postcard.localRotation = Quaternion.Euler(
                    0f, 0f, -10f + Mathf.Sin(t * Mathf.PI * 2f) * 5f * (1f - t));
            });
            postcard.localRotation = Quaternion.Euler(0f, 0f, -10f);
        }

        private static RectTransform CreateRect(
            Transform parent, string objectName, Vector2 min, Vector2 max)
        {
            GameObject item = new GameObject(objectName, typeof(RectTransform));
            item.transform.SetParent(parent, false);
            RectTransform rect = item.GetComponent<RectTransform>();
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return rect;
        }

        private static CanvasGroup CreateGroup(Transform parent, string objectName)
        {
            GameObject item = new GameObject(objectName, typeof(RectTransform), typeof(CanvasGroup));
            item.transform.SetParent(parent, false);
            RectTransform rect = item.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            CanvasGroup group = item.GetComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;
            return group;
        }

        private static Image AddImage(
            Transform parent, string objectName, Vector2 min, Vector2 max,
            Color color, Sprite sprite = null)
        {
            GameObject item = new GameObject(objectName, typeof(RectTransform), typeof(Image));
            item.transform.SetParent(parent, false);
            RectTransform rect = item.GetComponent<RectTransform>();
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            Image image = item.GetComponent<Image>();
            image.sprite = sprite != null ? sprite : GetRoundedSprite();
            image.color = color;
            image.raycastTarget = false;
            image.preserveAspect = false;
            return image;
        }

        private static Text AddText(
            Transform parent, string objectName, string value, int fontSize, Color color,
            Vector2 min, Vector2 max)
        {
            GameObject item = new GameObject(objectName, typeof(RectTransform), typeof(Text));
            item.transform.SetParent(parent, false);
            RectTransform rect = item.GetComponent<RectTransform>();
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            Text text = item.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = LastGiftLocalization.Tr(value);
            text.fontSize = fontSize;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = Mathf.Max(8, fontSize - 3);
            text.resizeTextMaxSize = fontSize;
            text.color = color;
            text.raycastTarget = false;
            return text;
        }

        private static IEnumerator Tween(float duration, Action<float> update)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float normalized = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));
                update?.Invoke(Mathf.SmoothStep(0f, 1f, normalized));
                yield return null;
            }

            update?.Invoke(1f);
        }

        public void PlayTapeApplication(RectTransform target, bool compactLayout)
        {
            if (target == null || target.parent == null)
                return;

            if (tapeRoutine != null)
                StopCoroutine(tapeRoutine);
            tapeRoutine = null;
            if (tapePressRoutine != null)
                StopCoroutine(tapePressRoutine);
            tapePressRoutine = null;
            if (tapeRoll != null)
                Destroy(tapeRoll.gameObject);
            if (tapeBacking != null)
                Destroy(tapeBacking.gameObject);
            if (tapeStrip != null)
                Destroy(tapeStrip.gameObject);

            Transform parent = target.parent;
            Vector2 center = (target.anchorMin + target.anchorMax) * 0.5f;
            float stripWidth = compactLayout ? 72f : 84f;
            float stripHeight = compactLayout ? 27f : 30f;

            // A short, clear adhesive patch bridges the lid seam. It is centred
            // on the marked edge and tilted to follow the box's perspective.
            tapeBacking = AddImage(parent, "Тонкая тень под скотчем",
                center, center, new Color(0.30f, 0.22f, 0.15f, 0.22f)).rectTransform;
            tapeBacking.sizeDelta = new Vector2(stripWidth + 3f, stripHeight + 3f);
            tapeBacking.pivot = new Vector2(0.5f, 0.5f);
            tapeBacking.localRotation = Quaternion.Euler(0f, 0f, -18f);
            tapeBacking.localScale = new Vector3(0.01f, 1f, 1f);

            tapeStrip = AddImage(parent, "Прозрачный скотч на стыке крышки",
                center, center, new Color(0.92f, 0.96f, 0.94f, 0.76f)).rectTransform;
            tapeStrip.sizeDelta = new Vector2(stripWidth, stripHeight);
            tapeStrip.pivot = new Vector2(0.5f, 0.5f);
            tapeStrip.localRotation = Quaternion.Euler(0f, 0f, -18f);
            tapeStrip.localScale = new Vector3(0.01f, 1f, 1f);

            // Thin cool highlights and a soft lower edge make the adhesive
            // look glossy and transparent, not like a wide beige ribbon.
            AddImage(tapeStrip.transform, "Светлая кромка скотча",
                new Vector2(0.05f, 0.78f), new Vector2(0.95f, 0.88f),
                new Color(1f, 1f, 1f, 0.82f));
            AddImage(tapeStrip.transform, "Мягкая нижняя кромка скотча",
                new Vector2(0.05f, 0.12f), new Vector2(0.95f, 0.20f),
                new Color(0.49f, 0.58f, 0.57f, 0.30f));
            AddImage(tapeStrip.transform, "Складка скотча на ребре крышки",
                new Vector2(0.485f, 0.08f), new Vector2(0.515f, 0.92f),
                new Color(0.56f, 0.62f, 0.60f, 0.28f));

            tapeGlint = AddImage(tapeStrip.transform, "Блик на скотче",
                new Vector2(0.22f, 0.12f), new Vector2(0.34f, 0.88f),
                new Color(1f, 1f, 1f, 0f)).rectTransform;

            // The dispenser roll starts at one end of the adhesive patch and
            // travels across its short length while the tape is laid down.
            tapeRoll = AddImage(parent, "Рулон прозрачного скотча",
                center, center, new Color32(190, 151, 94, 255), GetRingSprite()).rectTransform;
            tapeRoll.sizeDelta = compactLayout ? new Vector2(32f, 32f) : new Vector2(36f, 36f);
            tapeRoll.pivot = new Vector2(0.5f, 0.5f);
            AddImage(tapeRoll, "Картонная сердцевина рулона",
                new Vector2(0.27f, 0.27f), new Vector2(0.73f, 0.73f),
                new Color32(239, 224, 193, 255), GetEllipseSprite());
            AddImage(tapeRoll, "Тёмное отверстие рулона",
                new Vector2(0.40f, 0.40f), new Vector2(0.60f, 0.60f),
                new Color32(111, 83, 58, 255), GetEllipseSprite());

            tapeRoll.anchoredPosition = new Vector2(stripWidth * 0.5f, stripHeight * 0.16f);
            tapeRoutine = StartCoroutine(TapeApplicationRoutine());
        }

        private IEnumerator TapeApplicationRoutine()
        {
            float halfWidth = tapeStrip != null ? tapeStrip.sizeDelta.x * 0.5f : 36f;
            float edgeOffset = tapeStrip != null ? tapeStrip.sizeDelta.y * 0.16f : 4f;
            Vector2 rollRest = new Vector2(halfWidth, edgeOffset);
            Vector2 rollEnd = new Vector2(-halfWidth, -edgeOffset);

            yield return Tween(0.46f, t =>
            {
                float width = Mathf.Lerp(0.01f, 1f, t);
                tapeBacking.localScale = new Vector3(width, 1f, 1f);
                tapeStrip.localScale = new Vector3(width, 1f, 1f);
                tapeRoll.anchoredPosition = Vector2.Lerp(rollRest, rollEnd, t);
                tapeRoll.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(0f, 360f, t));
            });

            yield return Tween(0.16f, t =>
            {
                tapeRoll.anchoredPosition = Vector2.Lerp(rollEnd, new Vector2(0f, 0f), t);
                tapeRoll.localScale = Vector3.one * Mathf.Lerp(1f, 0.90f, t);
            });

            tapeRoll.gameObject.SetActive(false);
            tapeRoutine = null;
        }

        public void PlayTapePress()
        {
            if (tapeStrip == null)
                return;

            if (tapePressRoutine != null)
                StopCoroutine(tapePressRoutine);
            tapePressRoutine = StartCoroutine(TapePressAfterApplicationRoutine());
        }

        private IEnumerator TapePressAfterApplicationRoutine()
        {
            // The player can tap the gold target while the roll is still moving.
            // Wait for the tape to finish unrolling before pressing and highlighting it.
            while (tapeRoutine != null)
                yield return null;

            yield return TapePressRoutine();
            tapePressRoutine = null;
        }

        private IEnumerator TapePressRoutine()
        {
            Vector3 baseScale = tapeStrip.localScale;
            Vector3 backingScale = tapeBacking != null ? tapeBacking.localScale : baseScale;
            yield return Tween(0.20f, t =>
            {
                float pulse = Mathf.Sin(t * Mathf.PI);
                float pressed = 1f - pulse * 0.14f;
                tapeStrip.localScale = new Vector3(baseScale.x, pressed, 1f);
                if (tapeBacking != null)
                    tapeBacking.localScale = new Vector3(backingScale.x, pressed, 1f);
            });
            tapeStrip.localScale = new Vector3(baseScale.x, 1f, 1f);
            if (tapeBacking != null)
                tapeBacking.localScale = new Vector3(backingScale.x, 1f, 1f);

            if (tapeGlint != null)
            {
                Color glintColor = tapeGlint.GetComponent<Image>().color;
                yield return Tween(0.28f, t =>
                {
                    RectTransform glintRect = tapeGlint.GetComponent<RectTransform>();
                    glintRect.anchoredPosition = new Vector2(
                        Mathf.Lerp(-25f, 25f, t), 0f);
                    glintColor.a = Mathf.Sin(t * Mathf.PI) * 0.82f;
                    tapeGlint.GetComponent<Image>().color = glintColor;
                });
                glintColor.a = 0f;
                tapeGlint.GetComponent<Image>().color = glintColor;
            }
        }

        public void PlayPostcardAttach(RectTransform target)
        {
            if (target == null)
                return;
            StartCoroutine(PostcardAttachRoutine(target));
        }

        private IEnumerator PostcardAttachRoutine(RectTransform target)
        {
            Quaternion finalRotation = target.localRotation;
            Vector3 finalScale = target.localScale;
            target.localScale = finalScale * 0.82f;
            target.localRotation = finalRotation * Quaternion.Euler(0f, 0f, -10f);

            yield return Tween(0.32f, t =>
            {
                float bounce = Mathf.Sin(t * Mathf.PI) * 0.08f;
                target.localScale = finalScale * (1f + bounce);
                target.localRotation = Quaternion.Slerp(
                    finalRotation * Quaternion.Euler(0f, 0f, -10f),
                    finalRotation,
                    t);
            });

            target.localScale = finalScale;
            target.localRotation = finalRotation;

            yield return Tween(0.40f, t =>
            {
                float sway = Mathf.Sin(t * Mathf.PI * 3f) * 5f * (1f - t);
                target.localRotation = finalRotation * Quaternion.Euler(0f, 0f, sway);
                target.localScale = finalScale * (1f + Mathf.Sin(t * Mathf.PI * 2f) * 0.025f * (1f - t));
            });

            target.localScale = finalScale;
            target.localRotation = finalRotation;
        }

        public void PlayRibbonFinish(RectTransform target)
        {
            if (target == null)
                return;
            StartCoroutine(RibbonFinishRoutine(target));
        }

        private IEnumerator RibbonFinishRoutine(RectTransform target)
        {
            Vector3 baseScale = target.localScale;
            yield return Tween(0.22f, t =>
            {
                target.localScale = baseScale * (1f + Mathf.Sin(t * Mathf.PI) * 0.10f);
            });
            target.localScale = baseScale;
        }

        public void PlayFinale(Transform qualityRoot, bool compactLayout)
        {
            if (qualityRoot == null)
                return;
            StartCoroutine(FinaleRoutine(qualityRoot, compactLayout));
        }

        private IEnumerator FinaleRoutine(Transform qualityRoot, bool compactLayout)
        {
            // Use the actual names created by BuildQualityGiftPreview and keep
            // the placed or fallback bow in the finale's lift/bounce.
            string[] giftParts =
            {
                "Передняя объёмная грань подарка",
                "Правая объёмная грань подарка",
                "Верхняя грань крышки подарка",
                "Передний торец крышки",
                "Боковой торец крышки",
                "Горизонтальная лента на передней грани",
                "Вертикальная лента на передней грани",
                "Горизонтальная лента на крышке",
                "Вертикальная лента на крышке",
                "Бантик для подарка",
                "Бантик финального подарка"
            };

            RectTransform[] transforms = new RectTransform[giftParts.Length];
            Vector3[] basePositions = new Vector3[giftParts.Length];
            Vector3[] baseScales = new Vector3[giftParts.Length];
            int bowIndex = -1;
            for (int i = 0; i < giftParts.Length; i++)
            {
                Transform part = qualityRoot.Find(giftParts[i]);
                if (part == null)
                    continue;
                transforms[i] = part as RectTransform;
                if (transforms[i] == null)
                    continue;
                basePositions[i] = transforms[i].anchoredPosition3D;
                baseScales[i] = transforms[i].localScale;
                if (giftParts[i] == "Бантик для подарка"
                    || giftParts[i] == "Бантик финального подарка")
                    bowIndex = i;
            }

            Text[] sparkles = new Text[10];
            Vector2[] positions = new Vector2[10];
            Transform glow = qualityRoot.Find("Золотое сияние готового подарка");
            int sparkleStartIndex = glow != null ? glow.GetSiblingIndex() + 1 : qualityRoot.childCount;
            float giftCenterX = compactLayout ? 0.5f : 0.705f;
            float giftCenterY = compactLayout ? 0.45f : 0.46f;
            for (int i = 0; i < sparkles.Length; i++)
            {
                float angle = (i / (float)sparkles.Length) * Mathf.PI * 2f;
                float radiusX = compactLayout ? 0.25f : 0.145f;
                float radiusY = compactLayout ? 0.14f : 0.15f;
                Vector2 anchor = new Vector2(
                    giftCenterX + Mathf.Cos(angle) * radiusX,
                    giftCenterY + Mathf.Sin(angle) * radiusY);
                positions[i] = anchor;
                sparkles[i] = AddText(
                    qualityRoot,
                    "Золотая искорка " + (i + 1),
                    "✦",
                    compactLayout ? 21 : 26,
                    new Color32(238, 178, 67, 0),
                    anchor - new Vector2(0.025f, 0.035f),
                    anchor + new Vector2(0.025f, 0.035f));
                sparkles[i].transform.SetSiblingIndex(
                    Mathf.Min(qualityRoot.childCount - 1, sparkleStartIndex + i));
            }

            yield return Tween(0.50f, t =>
            {
                for (int i = 0; i < transforms.Length; i++)
                {
                    if (transforms[i] == null)
                        continue;
                    transforms[i].anchoredPosition3D = basePositions[i]
                        + new Vector3(0f, Mathf.Lerp(0f, 16f, t), 0f);
                    transforms[i].localScale = baseScales[i] * Mathf.Lerp(1f, 1.055f, t);
                }

                if (bowIndex >= 0 && transforms[bowIndex] != null)
                {
                    float bowBounce = Mathf.Sin(t * Mathf.PI * 3f) * 6f * (1f - t)
                        + Mathf.Sin(t * Mathf.PI) * 3f;
                    transforms[bowIndex].anchoredPosition3D = basePositions[bowIndex]
                        + new Vector3(0f, 16f * t + bowBounce, 0f);
                }

                for (int i = 0; i < sparkles.Length; i++)
                {
                    if (sparkles[i] == null)
                        continue;
                    Color c = sparkles[i].color;
                    c.a = Mathf.Sin(t * Mathf.PI) * 0.95f;
                    sparkles[i].color = c;
                    RectTransform rect = sparkles[i].rectTransform;
                    rect.anchorMin = positions[i] - new Vector2(0.025f, 0.035f);
                    rect.anchorMax = positions[i] + new Vector2(0.025f, 0.035f);
                    rect.anchoredPosition = new Vector2(0f, t * 18f);
                    rect.localScale = Vector3.one * Mathf.Lerp(0.6f, 1.25f, t);
                }
            });

            yield return Tween(0.34f, t =>
            {
                for (int i = 0; i < transforms.Length; i++)
                {
                    if (transforms[i] == null)
                        continue;
                    transforms[i].anchoredPosition3D = Vector3.Lerp(
                        basePositions[i] + new Vector3(0f, 16f, 0f),
                        basePositions[i] + new Vector3(0f, 8f, 0f), t);
                    transforms[i].localScale = baseScales[i] * Mathf.Lerp(1.055f, 1.015f, t);
                }
            });

            for (int i = 0; i < transforms.Length; i++)
            {
                if (transforms[i] == null)
                    continue;
                transforms[i].anchoredPosition3D = basePositions[i] + new Vector3(0f, 8f, 0f);
                transforms[i].localScale = baseScales[i];
            }

            yield return new WaitForSecondsRealtime(0.25f);
            for (int i = 0; i < sparkles.Length; i++)
            {
                if (sparkles[i] != null)
                    Destroy(sparkles[i].gameObject);
            }
        }

        private static Sprite GetRoundedSprite()
        {
            if (roundedSprite != null)
                return roundedSprite;

            const int size = 64;
            const int radius = 13;
            Texture2D texture = NewShapeTexture(size, size, "GiftUI_RoundedShape");
            Color32[] pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int nx = Mathf.Clamp(x, radius, size - radius - 1);
                int ny = Mathf.Clamp(y, radius, size - radius - 1);
                int dx = x - nx;
                int dy = y - ny;
                if (dx * dx + dy * dy <= radius * radius)
                    pixels[y * size + x] = Color.white;
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            roundedSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f), 100f);
            return roundedSprite;
        }

        private static Sprite GetEllipseSprite()
        {
            if (ellipseSprite != null)
                return ellipseSprite;

            const int size = 64;
            Texture2D texture = NewShapeTexture(size, size, "GiftUI_EllipseShape");
            Color32[] pixels = new Color32[size * size];
            float center = (size - 1) * 0.5f;
            float radius = size * 0.48f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x - center) / radius;
                float dy = (y - center) / radius;
                if (dx * dx + dy * dy <= 1f)
                    pixels[y * size + x] = Color.white;
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            ellipseSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f), 100f);
            return ellipseSprite;
        }

        private static Sprite GetRingSprite()
        {
            if (ringSprite != null)
                return ringSprite;

            const int size = 64;
            Texture2D texture = NewShapeTexture(size, size, "GiftUI_RibbonLoop");
            Color32[] pixels = new Color32[size * size];
            float center = (size - 1) * 0.5f;
            float outer = size * 0.47f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x - center) / outer;
                float dy = (y - center) / outer;
                float distance = dx * dx + dy * dy;
                if (distance <= 1f && distance >= 0.53f)
                    pixels[y * size + x] = Color.white;
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            ringSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f), 100f);
            return ringSprite;
        }

        private static Texture2D NewShapeTexture(int width, int height, string objectName)
        {
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.name = objectName;
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.hideFlags = HideFlags.HideAndDontSave;
            texture.SetPixels32(new Color32[width * height]);
            return texture;
        }
    }
}