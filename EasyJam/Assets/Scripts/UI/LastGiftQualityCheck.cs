using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TheLastGift.Audio;

namespace TheLastGift.UI
{
    /// <summary>
    /// Short, optional finishing check shown once per order. The base order reward is
    /// still awarded by OrderProgressionManager even when the player skips or times out.
    /// </summary>
    public sealed partial class LastGiftUIController
    {
        // Each task gets a full window, and the clock only starts on the player's first action.
        private const float QualityCheckDuration = 18f;

        private enum GiftQualityTask
        {
            Ribbon,
            Postcard,
            Seal
        }

        private readonly List<GiftQualityTask> qualityTaskSequence = new List<GiftQualityTask>();
        private GameObject qualityCheckRoot;
        private GameObject qualityTaskPromptPanel;
        private GameObject qualityTaskStatusPanel;
        private bool qualityCompactLayout;
        private bool qualitySmallScreen;
        private RectTransform qualityTaskTarget;
        private RectTransform qualityTaskItem;
        private LastGiftQualityDragHandle qualityTaskHandle;
        private Image qualityTaskTargetImage;
        private Image qualityTimerBackground;
        private Image qualityTimerFill;
        private Image qualityCelebrationGlow;
        private GiftWrappingAnimationController qualityAnimator;
        private Text qualityTaskHint;
        private Text qualityTaskDescription;
        private Text qualityTaskStatus;
        private Text qualityTaskProgress;
        private Text qualityTimerLabel;
        private Action<int> qualityCheckCallback;
        private float qualityTimeRemaining;
        private float qualityCelebrationRemaining;
        private bool qualityTaskTimerRunning;
        private int qualityTaskIndex;
        private int qualityCompletedCount;
        private int qualityMistakeCount;
        private int qualityBonusForSession;
        private int lastQualityTask = -1;
        private bool qualityCheckCelebrating;
        private bool qualityCheckClosing;
        private bool qualityCheckQueuedFromPackingMiniGame;
        private bool qualityCheckCompletedForOrder;
        private int qualityCheckBonusCoins;

        /// <summary>
        /// Called by the optional 4x4 packing scene only after its board is complete.
        /// The check is shown when that scene returns to the active order UI.
        /// </summary>
        public static void QueueQualityCheckFromPackingMiniGame()
        {
            if (activeInstance == null || !activeInstance.packingMiniGameOpen)
                return;

            if (activeInstance.IsQualityCheckContextValid()
                && !activeInstance.qualityCheckCompletedForOrder)
                activeInstance.qualityCheckQueuedFromPackingMiniGame = true;
        }

        public static void CancelQueuedQualityCheckFromPackingMiniGame()
        {
            if (activeInstance != null)
                activeInstance.qualityCheckQueuedFromPackingMiniGame = false;
        }

        /// <summary>Starts the quality check after the wrapping choices have been submitted.</summary>
        public void BeginQualityCheckFromWrapping(Action<int> onCompleted)
        {
            StartQualityCheck(onCompleted, false);
        }

        /// <summary>
        /// Returns a previously earned quality bonus from the 4x4 route, so the same order
        /// never asks the player to complete the check twice.
        /// </summary>
        public bool TryConsumeQualityCheckBonus(out int bonusCoins)
        {
            if (!qualityCheckCompletedForOrder)
            {
                bonusCoins = 0;
                return false;
            }

            bonusCoins = qualityCheckBonusCoins;
            qualityCheckCompletedForOrder = false;
            qualityCheckBonusCoins = 0;
            return true;
        }

        private bool IsQualityCheckContextValid()
        {
            return canvas != null
                && root != null
                && root.name == "Игровой экран"
                && currentOrder != null
                && !LastGiftIntroController.IsPlaying;
        }

        private void StartQueuedQualityCheckAfterPuzzle()
        {
            if (!qualityCheckQueuedFromPackingMiniGame)
                return;

            qualityCheckQueuedFromPackingMiniGame = false;
            if (qualityCheckCompletedForOrder || !IsQualityCheckContextValid())
                return;

            // Store the result until the order is submitted. The main reward remains
            // untouched and is still granted by the existing progression manager.
            StartQualityCheck(null, true);
        }

        private void StartQualityCheck(Action<int> onCompleted, bool storeResultForOrder)
        {
            if (!IsQualityCheckContextValid())
            {
                if (storeResultForOrder)
                {
                    qualityCheckCompletedForOrder = true;
                    qualityCheckBonusCoins = 0;
                }

                onCompleted?.Invoke(0);
                return;
            }

            if (qualityCheckRoot != null)
            {
                qualityCheckRoot.SetActive(false);
                Destroy(qualityCheckRoot);
            }

            GameObject outgoingRoot = wrappingRoot != null ? wrappingRoot : root;
            bool deactivateOutgoingRoot = outgoingRoot != null && outgoingRoot == root;
            wrappingRoot = null;

            qualityCheckCallback = onCompleted;
            qualityTimeRemaining = QualityCheckDuration;
            qualityTaskTimerRunning = false;
            qualityCelebrationRemaining = 0f;
            qualityTaskIndex = 0;
            qualityCompletedCount = 0;
            qualityMistakeCount = 0;
            qualityBonusForSession = 0;
            qualityCheckCelebrating = false;
            qualityAnimator = null;
            qualityTaskSequence.Clear();
            qualityCompactLayout = Screen.width < Screen.height
                || (float)Screen.width / Mathf.Max(1f, Screen.height) < 1.35f;
            qualitySmallScreen = Screen.width < 700 || Screen.height < 500;
            BuildQualityTaskSequence();

            qualityCheckRoot = new GameObject("Проверка качества подарка", typeof(RectTransform));
            qualityCheckRoot.transform.SetParent(canvas.transform, false);
            qualityCheckRoot.transform.SetAsLastSibling();

            RectTransform rootRect = qualityCheckRoot.GetComponent<RectTransform>();
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = Vector2.zero;
            rootRect.offsetMax = Vector2.zero;

            LastGiftGlobalUIAnimator.Attach(qualityCheckRoot).PlayScreenTransition(
                outgoingRoot,
                !deactivateOutgoingRoot,
                deactivateOutgoingRoot);

            BuildQualityScreenLayout();
            ShowCurrentQualityTask();
            RefreshQualityTimer();
        }

        private GiftWrappingAnimationController GetQualityAnimator()
        {
            if (qualityCheckRoot == null)
                return null;

            if (qualityAnimator == null)
                qualityAnimator = qualityCheckRoot.GetComponent<GiftWrappingAnimationController>()
                    ?? qualityCheckRoot.AddComponent<GiftWrappingAnimationController>();
            return qualityAnimator;
        }

        /// <summary>Builds a responsive, separated layout for wide and portrait screens.</summary>
        private void BuildQualityScreenLayout()
        {
            Panel(qualityCheckRoot.transform, "Затемнение проверки качества",
                Vector2.zero, Vector2.one, new Color(0.025f, 0.055f, 0.045f, 0.94f));
            FestivePanel(qualityCheckRoot.transform, "Праздничная панель проверки качества",
                new Vector2(0.025f, 0.025f), new Vector2(0.975f, 0.975f), paper);

            Vector2 headerMin = qualityCompactLayout ? new Vector2(0.08f, 0.895f) : new Vector2(0.075f, 0.875f);
            Vector2 headerMax = qualityCompactLayout ? new Vector2(0.92f, 0.955f) : new Vector2(0.72f, 0.955f);
            FestiveHeader(qualityCheckRoot.transform, "Заголовок проверки качества",
                "ПОСЛЕДНИЙ ШТРИХ", headerMin, headerMax, red, qualityCompactLayout ? 23 : 27);

            Vector2 hintMin = qualityCompactLayout ? new Vector2(0.10f, 0.765f) : new Vector2(0.105f, 0.735f);
            Vector2 hintMax = qualityCompactLayout ? new Vector2(0.90f, 0.835f) : new Vector2(0.425f, 0.825f);
            Vector2 descriptionMin = qualityCompactLayout ? new Vector2(0.11f, 0.710f) : new Vector2(0.105f, 0.635f);
            Vector2 descriptionMax = qualityCompactLayout ? new Vector2(0.89f, 0.765f) : new Vector2(0.425f, 0.735f);
            Vector2 progressMin = qualityCompactLayout ? new Vector2(0.12f, 0.675f) : new Vector2(0.105f, 0.575f);
            Vector2 progressMax = qualityCompactLayout ? new Vector2(0.43f, 0.710f) : new Vector2(0.34f, 0.625f);

            qualityTaskPromptPanel = FestivePanel(qualityCheckRoot.transform, "Карточка задания",
                qualityCompactLayout ? new Vector2(0.075f, 0.665f) : new Vector2(0.075f, 0.555f),
                qualityCompactLayout ? new Vector2(0.925f, 0.865f) : new Vector2(0.455f, 0.855f),
                cream).gameObject;

            qualityTaskHint = ChildLabel(qualityCheckRoot.transform, "", qualityCompactLayout ? 20 : 23,
                red, hintMin, hintMax, TextAnchor.MiddleCenter);
            qualityTaskDescription = ChildLabel(qualityCheckRoot.transform, "", 20,
                brown, descriptionMin, descriptionMax, TextAnchor.MiddleCenter);
            qualityTaskProgress = ChildLabel(qualityCheckRoot.transform, "", 20,
                green, progressMin, progressMax, TextAnchor.MiddleCenter);

            Vector2 timerLabelMin = qualityCompactLayout ? new Vector2(0.61f, 0.675f) : new Vector2(0.765f, 0.875f);
            Vector2 timerLabelMax = qualityCompactLayout ? new Vector2(0.89f, 0.710f) : new Vector2(0.90f, 0.945f);
            qualityTimerLabel = ChildLabel(qualityCheckRoot.transform, "", 20, red,
                timerLabelMin, timerLabelMax, TextAnchor.MiddleCenter);

            qualityTaskStatusPanel = FestivePanel(qualityCheckRoot.transform, "Карточка отклика",
                qualityCompactLayout ? new Vector2(0.12f, 0.165f) : new Vector2(0.075f, 0.295f),
                qualityCompactLayout ? new Vector2(0.88f, 0.235f) : new Vector2(0.455f, 0.445f),
                cream).gameObject;
            qualityTaskStatus = ChildLabel(qualityCheckRoot.transform,
                "Подарок почти готов — осталось немного!", qualityCompactLayout ? 20 : 21, brown,
                qualityCompactLayout ? new Vector2(0.15f, 0.175f) : new Vector2(0.105f, 0.325f),
                qualityCompactLayout ? new Vector2(0.85f, 0.225f) : new Vector2(0.425f, 0.415f),
                TextAnchor.MiddleCenter);

            BuildQualityGiftPreview();

            Vector2 timerMin = qualityCompactLayout ? new Vector2(0.12f, 0.115f) : new Vector2(0.12f, 0.135f);
            Vector2 timerMax = qualityCompactLayout ? new Vector2(0.88f, 0.137f) : new Vector2(0.88f, 0.16f);
            qualityTimerBackground = Panel(qualityCheckRoot.transform, "Фон полосы таймера",
                timerMin, timerMax, new Color32(222, 209, 178, 255)).GetComponent<Image>();
            qualityTimerFill = Panel(qualityCheckRoot.transform, "Заполнение таймера",
                timerMin, timerMax, gold).GetComponent<Image>();
            qualityTimerFill.type = Image.Type.Filled;
            qualityTimerFill.fillMethod = Image.FillMethod.Horizontal;
            qualityTimerFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            qualityTimerFill.fillAmount = 1f;

            Vector2 skipMin = qualityCompactLayout ? new Vector2(0.34f, 0.045f) : new Vector2(0.73f, 0.055f);
            Vector2 skipMax = qualityCompactLayout ? new Vector2(0.66f, 0.105f) : new Vector2(0.91f, 0.115f);
            ButtonAtOnParent(qualityCheckRoot.transform, "ПРОПУСТИТЬ",
                new Color32(126, 53, 49, 255), BeginQualityCelebration, skipMin, skipMax);
        }

        private void BuildQualityTaskSequence()
        {
            qualityTaskSequence.Clear();
            List<GiftQualityTask> available = new List<GiftQualityTask>
            {
                GiftQualityTask.Ribbon,
                GiftQualityTask.Postcard,
                GiftQualityTask.Seal
            };

            if (lastQualityTask >= 0)
                available.Remove((GiftQualityTask)lastQualityTask);

            // One or two tasks keep this interlude within the intended 5–10 seconds.
            int taskCount = UnityEngine.Random.Range(1, 3);
            if (available.Count < taskCount)
            {
                available.Clear();
                available.Add(GiftQualityTask.Ribbon);
                available.Add(GiftQualityTask.Postcard);
                available.Add(GiftQualityTask.Seal);
            }

            while (qualityTaskSequence.Count < taskCount && available.Count > 0)
            {
                int index = UnityEngine.Random.Range(0, available.Count);
                qualityTaskSequence.Add(available[index]);
                available.RemoveAt(index);
            }

            if (qualityTaskSequence.Count > 0)
                lastQualityTask = (int)qualityTaskSequence[qualityTaskSequence.Count - 1];
        }

        private void BuildQualityGiftPreview()
        {
            FestivePanel(qualityCheckRoot.transform, "Сцена подарка",
                qualityCompactLayout ? new Vector2(0.075f, 0.245f) : new Vector2(0.49f, 0.235f),
                qualityCompactLayout ? new Vector2(0.925f, 0.635f) : new Vector2(0.925f, 0.835f),
                cream);

            Color giftPaper = GetWrappingPaperColor(selectedPaper);
            Color ribbon = GetWrappingRibbonColor(selectedRibbon);
            Color side = Color.Lerp(giftPaper, new Color(0.20f, 0.12f, 0.08f, 1f), 0.24f);
            Color front = Color.Lerp(giftPaper, Color.white, 0.05f);
            Color top = Color.Lerp(giftPaper, Color.white, 0.18f);
            Color edge = Color.Lerp(giftPaper, new Color(0.22f, 0.14f, 0.09f, 1f), 0.18f);
            Color ribbonShadow = Color.Lerp(ribbon, Color.black, 0.18f);
            Color ribbonHighlight = Color.Lerp(ribbon, Color.white, 0.26f);
            float ribbonWidth = GetWrappingRibbonWidthFactor(selectedRibbon);
            float ribbonHalfWidth = 0.015f * ribbonWidth;
            float horizontalFrontHalfHeight = 0.0175f * ribbonWidth;
            float horizontalTopHalfHeight = (qualityCompactLayout ? 0.015f : 0.0175f) * ribbonWidth;
            float ribbonCenterX = qualityCompactLayout ? 0.50f : 0.70f;
            float frontRibbonCenterY = qualityCompactLayout ? 0.4425f : 0.4525f;
            float topRibbonCenterY = qualityCompactLayout ? 0.60f : 0.6325f;

            Vector2 frontMin = qualityCompactLayout ? new Vector2(0.34f, 0.315f) : new Vector2(0.59f, 0.325f);
            Vector2 frontMax = qualityCompactLayout ? new Vector2(0.63f, 0.555f) : new Vector2(0.79f, 0.575f);
            Vector2 sideMin = qualityCompactLayout ? new Vector2(0.61f, 0.335f) : new Vector2(0.775f, 0.345f);
            Vector2 sideMax = qualityCompactLayout ? new Vector2(0.69f, 0.565f) : new Vector2(0.845f, 0.59f);
            Vector2 topMin = qualityCompactLayout ? new Vector2(0.32f, 0.535f) : new Vector2(0.57f, 0.56f);
            Vector2 topMax = qualityCompactLayout ? new Vector2(0.69f, 0.635f) : new Vector2(0.85f, 0.70f);

            // The same three-plane construction used by the wrapping preview:
            // a shaded side, a broad front face and a lighter lid/top plane.
            Panel(qualityCheckRoot.transform, "Мягкая тень под коробкой",
                qualityCompactLayout ? new Vector2(0.33f, 0.30f) : new Vector2(0.575f, 0.305f),
                qualityCompactLayout ? new Vector2(0.70f, 0.35f) : new Vector2(0.86f, 0.355f),
                new Color(0.18f, 0.10f, 0.07f, 0.20f));
            Panel(qualityCheckRoot.transform, "Правая объёмная грань подарка",
                sideMin, sideMax, side);
            Panel(qualityCheckRoot.transform, "Передняя объёмная грань подарка",
                frontMin, frontMax, front);
            Panel(qualityCheckRoot.transform, "Верхняя грань крышки подарка",
                topMin, topMax, top);

            // A slim darker lip makes the lid read as a separate, fitted piece.
            Panel(qualityCheckRoot.transform, "Передний торец крышки",
                qualityCompactLayout ? new Vector2(0.34f, 0.525f) : new Vector2(0.59f, 0.55f),
                qualityCompactLayout ? new Vector2(0.63f, 0.555f) : new Vector2(0.80f, 0.582f),
                edge);
            Panel(qualityCheckRoot.transform, "Боковой торец крышки",
                qualityCompactLayout ? new Vector2(0.62f, 0.54f) : new Vector2(0.785f, 0.565f),
                qualityCompactLayout ? new Vector2(0.69f, 0.57f) : new Vector2(0.845f, 0.60f),
                side);

            // Subtle paper highlights and a couple of printed stars add depth
            // without competing with the ribbon or the quality-check task.
            Panel(qualityCheckRoot.transform, "Блик на верхней грани",
                qualityCompactLayout ? new Vector2(0.34f, 0.615f) : new Vector2(0.59f, 0.68f),
                qualityCompactLayout ? new Vector2(0.66f, 0.625f) : new Vector2(0.82f, 0.69f),
                new Color(1f, 1f, 1f, 0.16f));
            ChildLabel(qualityCheckRoot.transform, "✦", 15,
                new Color(1f, 0.94f, 0.79f, 0.72f),
                qualityCompactLayout ? new Vector2(0.36f, 0.37f) : new Vector2(0.61f, 0.38f),
                qualityCompactLayout ? new Vector2(0.42f, 0.44f) : new Vector2(0.66f, 0.44f),
                TextAnchor.MiddleCenter);
            ChildLabel(qualityCheckRoot.transform, "✦", 12,
                new Color(1f, 0.94f, 0.79f, 0.66f),
                qualityCompactLayout ? new Vector2(0.56f, 0.46f) : new Vector2(0.74f, 0.47f),
                qualityCompactLayout ? new Vector2(0.61f, 0.51f) : new Vector2(0.78f, 0.52f),
                TextAnchor.MiddleCenter);

            // The ribbon follows the front face and continues over the lid,
            // so the bow can be placed at the actual crossing on the top.
            float ribbonFrontMinY = qualityCompactLayout ? 0.315f : 0.325f;
            float ribbonFrontMaxY = qualityCompactLayout ? 0.555f : 0.575f;
            float ribbonTopMinY = qualityCompactLayout ? 0.555f : 0.58f;
            float ribbonTopMaxY = qualityCompactLayout ? 0.635f : 0.70f;
            Panel(qualityCheckRoot.transform, "Вертикальная лента на передней грани",
                new Vector2(ribbonCenterX - ribbonHalfWidth, ribbonFrontMinY),
                new Vector2(ribbonCenterX + ribbonHalfWidth, ribbonFrontMaxY), ribbon);
            Panel(qualityCheckRoot.transform, "Вертикальная лента на крышке",
                new Vector2(ribbonCenterX - ribbonHalfWidth, ribbonTopMinY),
                new Vector2(ribbonCenterX + ribbonHalfWidth, ribbonTopMaxY), ribbon);
            Panel(qualityCheckRoot.transform, "Горизонтальная лента на передней грани",
                qualityCompactLayout ? new Vector2(0.34f, frontRibbonCenterY - horizontalFrontHalfHeight)
                    : new Vector2(0.59f, frontRibbonCenterY - horizontalFrontHalfHeight),
                qualityCompactLayout ? new Vector2(0.63f, frontRibbonCenterY + horizontalFrontHalfHeight)
                    : new Vector2(0.79f, frontRibbonCenterY + horizontalFrontHalfHeight), ribbonShadow);
            Panel(qualityCheckRoot.transform, "Горизонтальная лента на крышке",
                qualityCompactLayout ? new Vector2(0.32f, topRibbonCenterY - horizontalTopHalfHeight)
                    : new Vector2(0.57f, topRibbonCenterY - horizontalTopHalfHeight),
                qualityCompactLayout ? new Vector2(0.69f, topRibbonCenterY + horizontalTopHalfHeight)
                    : new Vector2(0.85f, topRibbonCenterY + horizontalTopHalfHeight), ribbonHighlight);
            Panel(qualityCheckRoot.transform, "Блик на вертикальной ленте",
                new Vector2(ribbonCenterX - ribbonHalfWidth * 0.72f, ribbonFrontMinY),
                new Vector2(ribbonCenterX - ribbonHalfWidth * 0.52f, ribbonFrontMaxY),
                new Color(1f, 1f, 1f, 0.20f));

            Vector2 giftLabelMin = qualityCompactLayout ? new Vector2(0.31f, 0.255f) : new Vector2(0.57f, 0.255f);
            Vector2 giftLabelMax = qualityCompactLayout ? new Vector2(0.69f, 0.295f) : new Vector2(0.84f, 0.295f);
            ChildLabel(qualityCheckRoot.transform, "РОЖДЕСТВЕНСКИЙ ПОДАРОК", 20, brown,
                giftLabelMin, giftLabelMax, TextAnchor.MiddleCenter);
        }

        private void ShowCurrentQualityTask()
        {
            if (qualityCheckRoot == null || qualityTaskIndex >= qualityTaskSequence.Count)
                return;

            // Reading the instruction never consumes the task's time allowance.
            qualityTimeRemaining = QualityCheckDuration;
            qualityTaskTimerRunning = false;
            RefreshQualityTimer();

            if (qualityTaskItem != null)
                Destroy(qualityTaskItem.gameObject);
            if (qualityTaskTarget != null
                && (qualityTaskItem == null || qualityTaskTarget.gameObject != qualityTaskItem.gameObject))
                Destroy(qualityTaskTarget.gameObject);

            qualityTaskItem = null;
            qualityTaskTarget = null;
            qualityTaskHandle = null;
            qualityTaskTargetImage = null;

            GiftQualityTask task = qualityTaskSequence[qualityTaskIndex];
            qualityTaskProgress.text = string.Format(LastGiftLocalization.Tr("ШАГ {0} ИЗ {1}"),
                qualityTaskIndex + 1, qualityTaskSequence.Count);

            switch (task)
            {
                case GiftQualityTask.Ribbon:
                {
                    qualityTaskHint.text = LastGiftLocalization.Tr("ПОПРАВЬ БАНТИК");
                    qualityTaskDescription.text = LastGiftLocalization.Tr("Перетащи бантик на пересечение лент сверху крышки.");
                    Vector2 targetMin = qualityCompactLayout
                        ? new Vector2(0.465f, 0.57f)
                        : new Vector2(0.675f, 0.60f);
                    Vector2 targetMax = qualityCompactLayout
                        ? new Vector2(0.535f, 0.64f)
                        : new Vector2(0.745f, 0.67f);
                    qualityTaskTarget = Panel(qualityCheckRoot.transform, "Место для бантика на крышке",
                        targetMin, targetMax, new Color(1f, 0.86f, 0.45f, 0.18f));
                    qualityTaskTargetImage = qualityTaskTarget.GetComponent<Image>();

                    qualityTaskHandle = CreateQualityDragItem("Бантик для подарка", "БАНТИК",
                        GiftQualityTask.Ribbon,
                        qualityCompactLayout ? new Vector2(0.22f, 0.43f) : new Vector2(0.525f, 0.46f),
                        qualityCompactLayout ? new Vector2(120f, 92f) : new Vector2(134f, 104f),
                        GetWrappingRibbonColor(selectedRibbon));
                    qualityTaskItem = qualityTaskHandle.transform as RectTransform;
                    break;
                }

                case GiftQualityTask.Postcard:
                {
                    qualityTaskHint.text = LastGiftLocalization.Tr("ПРИКРЕПИ ОТКРЫТКУ");
                    qualityTaskDescription.text = LastGiftLocalization.Tr("Перетащи открытку на золотую отметку у крышки.");
                    Vector2 targetMin = qualityCompactLayout
                        ? new Vector2(0.60f, 0.54f) : new Vector2(0.79f, 0.625f);
                    Vector2 targetMax = qualityCompactLayout
                        ? new Vector2(0.73f, 0.62f) : new Vector2(0.875f, 0.735f);
                    qualityTaskTarget = Panel(qualityCheckRoot.transform, "Место для открытки",
                        targetMin, targetMax, new Color(1f, 0.91f, 0.70f, 0.60f));
                    qualityTaskTargetImage = qualityTaskTarget.GetComponent<Image>();

                    qualityTaskHandle = CreateQualityDragItem("Открытка для подарка", "С ТЕПЛОМ",
                        GiftQualityTask.Postcard,
                        qualityCompactLayout ? new Vector2(0.22f, 0.32f) : new Vector2(0.535f, 0.34f),
                        qualityCompactLayout ? new Vector2(142f, 82f) : new Vector2(170f, 100f),
                        new Color32(236, 218, 180, 255));
                    qualityTaskItem = qualityTaskHandle.transform as RectTransform;
                    break;
                }

                case GiftQualityTask.Seal:
                {
                    qualityTaskHint.text = LastGiftLocalization.Tr("ЗАКЛЕЙ СТЫК КРЫШКИ");
                    qualityTaskDescription.text = LastGiftLocalization.Tr("Нажми на отметку, чтобы закрепить скотч на ребре коробки.");
                    Vector2 targetMin = qualityCompactLayout
                        ? new Vector2(0.465f, 0.50f)
                        : new Vector2(0.665f, 0.53f);
                    Vector2 targetMax = qualityCompactLayout
                        ? new Vector2(0.535f, 0.57f)
                        : new Vector2(0.755f, 0.60f);
                    qualityTaskTarget = Panel(qualityCheckRoot.transform, "Место скотча на стыке крышки",
                        targetMin, targetMax, new Color(1f, 0.86f, 0.48f, 0.20f));
                    qualityTaskTargetImage = qualityTaskTarget.GetComponent<Image>();
                    qualityTaskTargetImage.raycastTarget = true;
                    qualityTaskHandle = qualityTaskTarget.gameObject.AddComponent<LastGiftQualityDragHandle>();
                    qualityTaskHandle.Initialize(this, GiftQualityTask.Seal, true);
                    qualityTaskItem = qualityTaskTarget;
                    GetQualityAnimator()?.PlayTapeApplication(qualityTaskTarget, qualityCompactLayout);
                    break;
                }
            }

            qualityTaskStatus.text = LastGiftLocalization.Tr("Прочитай подсказку — отсчёт начнётся с первого действия!");
        }

        private LastGiftQualityDragHandle CreateQualityDragItem(
            string objectName, string caption, GiftQualityTask task, Vector2 anchor, Vector2 size, Color color)
        {
            GameObject item = new GameObject(objectName,
                typeof(RectTransform), typeof(Image), typeof(LastGiftQualityDragHandle));
            item.transform.SetParent(qualityCheckRoot.transform, false);

            RectTransform rect = item.GetComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            float canvasScale = canvas != null ? Mathf.Max(0.1f, canvas.scaleFactor) : 1f;
            float minimumTouchSize = 64f / canvasScale;
            size.x = Mathf.Max(size.x, minimumTouchSize);
            size.y = Mathf.Max(size.y, minimumTouchSize);
            rect.sizeDelta = size;
            rect.anchoredPosition = Vector2.zero;

            Image image = item.GetComponent<Image>();
            // Keep the hit surface transparent; the visible ribbon/card is drawn by
            // child graphics so the player sees an object instead of a plain skin-tone bar.
            image.color = task == GiftQualityTask.Ribbon
                ? new Color(1f, 1f, 1f, 0.015f)
                : color;
            image.raycastTarget = true;

            if (task == GiftQualityTask.Ribbon)
            {
                BuildDraggableRibbonIllustration(item.transform, color);
            }
            else if (task == GiftQualityTask.Postcard)
            {
                BuildDraggablePostcardIllustration(item.transform, GetWrappingCardText(selectedCard));
            }
            else
            {
                ChildLabel(item.transform, caption, 18, paper,
                    Vector2.zero, Vector2.one, TextAnchor.MiddleCenter).raycastTarget = false;
            }

            LastGiftQualityDragHandle handle = item.GetComponent<LastGiftQualityDragHandle>();
            handle.Initialize(this, task, false);
            return handle;
        }

        private void BuildDraggableRibbonIllustration(Transform parent, Color ribbonColor)
        {
            Color outline = new Color(0.22f, 0.12f, 0.09f, 0.95f);
            Color highlight = Color.Lerp(ribbonColor, Color.white, 0.36f);
            Color shadow = Color.Lerp(ribbonColor, Color.black, 0.25f);

            RectTransform leftTail = Panel(parent, "Хвост ленты слева",
                new Vector2(0.16f, 0.08f), new Vector2(0.45f, 0.58f), shadow);
            leftTail.localRotation = Quaternion.Euler(0f, 0f, 24f);
            AddQualityShapeOutline(leftTail, outline, new Vector2(1.6f, -1.6f));

            RectTransform rightTail = Panel(parent, "Хвост ленты справа",
                new Vector2(0.55f, 0.08f), new Vector2(0.84f, 0.58f), ribbonColor);
            rightTail.localRotation = Quaternion.Euler(0f, 0f, -24f);
            AddQualityShapeOutline(rightTail, outline, new Vector2(1.6f, -1.6f));

            RectTransform band = Panel(parent, "Лента поперёк банта",
                new Vector2(0.10f, 0.40f), new Vector2(0.90f, 0.58f), ribbonColor);
            AddQualityShapeOutline(band, outline, new Vector2(1.5f, -1.5f));

            RectTransform leftLoop = Panel(parent, "Петля банта слева",
                new Vector2(0.20f, 0.53f), new Vector2(0.51f, 0.91f), highlight);
            leftLoop.localRotation = Quaternion.Euler(0f, 0f, 28f);
            AddQualityShapeOutline(leftLoop, outline, new Vector2(1.6f, -1.6f));

            RectTransform rightLoop = Panel(parent, "Петля банта справа",
                new Vector2(0.49f, 0.53f), new Vector2(0.80f, 0.91f), ribbonColor);
            rightLoop.localRotation = Quaternion.Euler(0f, 0f, -28f);
            AddQualityShapeOutline(rightLoop, outline, new Vector2(1.6f, -1.6f));

            RectTransform knot = Panel(parent, "Узел банта",
                new Vector2(0.43f, 0.56f), new Vector2(0.57f, 0.75f),
                new Color32(246, 202, 111, 255));
            AddQualityShapeOutline(knot, outline, new Vector2(1.8f, -1.8f));

            // Ribbon presets differ in material width as well as color.
            float styleWidth = GetWrappingRibbonWidthFactor(selectedRibbon);
            RectTransform[] ribbonParts = { leftTail, rightTail, band, leftLoop, rightLoop, knot };
            for (int i = 0; i < ribbonParts.Length; i++)
                ribbonParts[i].localScale = new Vector3(styleWidth, 1f, 1f);
        }

        private void BuildDraggablePostcardIllustration(Transform parent, string message)
        {
            Image background = parent.GetComponent<Image>();
            background.color = new Color32(251, 239, 213, 255);

            Outline border = parent.gameObject.AddComponent<Outline>();
            border.effectColor = new Color32(185, 132, 65, 255);
            border.effectDistance = new Vector2(3f, -3f);
            border.useGraphicAlpha = false;

            Panel(parent, "Золотая полоса открытки сверху",
                new Vector2(0.08f, 0.84f), new Vector2(0.92f, 0.89f),
                new Color32(218, 166, 74, 255));
            Panel(parent, "Золотая полоса открытки снизу",
                new Vector2(0.08f, 0.11f), new Vector2(0.92f, 0.16f),
                new Color32(218, 166, 74, 255));

            Text greeting = ChildLabel(parent, string.IsNullOrWhiteSpace(message) ? "С теплом!" : message,
                14, brown, new Vector2(0.10f, 0.29f), new Vector2(0.90f, 0.78f),
                TextAnchor.MiddleCenter);
            greeting.resizeTextForBestFit = true;
            greeting.resizeTextMinSize = 10;
            greeting.resizeTextMaxSize = 14;
            greeting.raycastTarget = false;

            Text seal = ChildLabel(parent, "✦", 15, red,
                new Vector2(0.78f, 0.15f), new Vector2(0.92f, 0.34f),
                TextAnchor.MiddleCenter);
            seal.raycastTarget = false;
        }

        private static void AddQualityShapeOutline(RectTransform shape, Color color, Vector2 distance)
        {
            if (shape == null)
                return;
            Outline outline = shape.gameObject.AddComponent<Outline>();
            outline.effectColor = color;
            outline.effectDistance = distance;
            outline.useGraphicAlpha = false;
        }

        private void LateUpdate()
        {
            if (qualityCheckRoot == null || !qualityCheckRoot.activeInHierarchy || Time.timeScale <= 0f)
                return;

            if (qualityCheckCelebrating)
            {
                qualityCelebrationRemaining -= Time.deltaTime;
                if (qualityCelebrationGlow != null)
                {
                    float pulse = 1f + Mathf.Sin(Time.time * 6f) * 0.035f;
                    qualityCelebrationGlow.rectTransform.localScale = Vector3.one * pulse;
                    Color glowColor = qualityCelebrationGlow.color;
                    glowColor.a = 0.20f + (Mathf.Sin(Time.time * 5f) + 1f) * 0.08f;
                    qualityCelebrationGlow.color = glowColor;
                }

                if (qualityCelebrationRemaining <= 0f)
                    FinishQualityCheckPresentation();
                return;
            }

            if (!qualityTaskTimerRunning)
                return;

            qualityTimeRemaining -= Time.deltaTime;
            RefreshQualityTimer();
            if (qualityTimeRemaining <= 0f)
                BeginQualityCelebration();
        }

        private void RefreshQualityTimer()
        {
            if (qualityTimerLabel != null)
                qualityTimerLabel.text = LastGiftLocalization.Tr(qualityTaskTimerRunning
                    ? Mathf.CeilToInt(Mathf.Max(0f, qualityTimeRemaining)).ToString("00") + " СЕК"
                    : "ПОСЛЕ СТАРТА");
            if (qualityTimerFill != null)
                qualityTimerFill.fillAmount = Mathf.Clamp01(qualityTimeRemaining / QualityCheckDuration);
        }

        /// <summary>Starts the current task's timer on the player's first drag or tape tap.</summary>
        public void BeginQualityTaskAttempt(LastGiftQualityDragHandle handle)
        {
            if (qualityCheckCelebrating || handle == null || handle != qualityTaskHandle
                || qualityTaskTimerRunning)
                return;

            qualityTaskTimerRunning = true;
            RefreshQualityTimer();
            if (qualityTaskStatus != null)
                qualityTaskStatus.text = LastGiftLocalization.Tr("Время пошло! Последний штрих — у тебя получится.");
        }

        /// <summary>Called by the UI drag handle for mouse and touch input.</summary>
        public void HandleQualityDragEnd(LastGiftQualityDragHandle handle, PointerEventData eventData)
        {
            if (qualityCheckCelebrating || handle == null || handle != qualityTaskHandle
                || qualityTaskTarget == null || qualityCheckRoot == null)
                return;

            bool insideTarget = RectTransformUtility.RectangleContainsScreenPoint(
                qualityTaskTarget, eventData.position, eventData.pressEventCamera);
            if (!insideTarget)
            {
                RegisterQualityMistake(handle);
                return;
            }

            StartCoroutine(AnimateQualitySnap(handle.transform as RectTransform));
        }

        /// <summary>Called for a tap or swipe on the marked tape area.</summary>
        public void HandleQualitySealInteraction(LastGiftQualityDragHandle handle, PointerEventData eventData)
        {
            if (qualityCheckCelebrating || handle == null || handle != qualityTaskHandle
                || qualityTaskTarget == null || qualityCheckRoot == null)
                return;

            BeginQualityTaskAttempt(handle);
            bool insideTarget = RectTransformUtility.RectangleContainsScreenPoint(
                qualityTaskTarget, eventData.position, eventData.pressEventCamera);
            if (insideTarget)
                CompleteCurrentQualityTask();
            else
                RegisterQualityMistake(handle);
        }

        private void RegisterQualityMistake(LastGiftQualityDragHandle handle)
        {
            qualityMistakeCount++;
            handle.ReturnToStartPosition();
            qualityTaskStatus.text = LastGiftLocalization.Tr("ЧУТЬ МИМО — попробуй ещё раз!");
            LastGiftAudioManager.PlaySfx(LastGiftSoundEffect.Error);
        }

        private IEnumerator AnimateQualitySnap(RectTransform draggedRect)
        {
            if (draggedRect == null || qualityTaskTarget == null)
                yield break;

            Vector3 start = draggedRect.position;
            Vector3 end = qualityTaskTarget.position;
            float elapsed = 0f;
            const float duration = 0.18f;

            while (elapsed < duration && draggedRect != null && qualityTaskTarget != null)
            {
                elapsed += Time.deltaTime;
                draggedRect.position = Vector3.Lerp(start, end, Mathf.Clamp01(elapsed / duration));
                yield return null;
            }

            if (draggedRect != null)
                draggedRect.position = end;
            CompleteCurrentQualityTask();
        }

        private void CompleteCurrentQualityTask()
        {
            if (qualityCheckCelebrating || qualityCheckRoot == null)
                return;

            qualityTaskTimerRunning = false;
            qualityCompletedCount++;
            qualityTaskStatus.text = LastGiftLocalization.Tr("ОТЛИЧНО! Последний штрих на месте.");
            LastGiftAudioManager.PlaySfx(LastGiftSoundEffect.GiftPacked);

            GiftQualityTask completedTask = qualityTaskSequence[qualityTaskIndex];
            if (completedTask == GiftQualityTask.Postcard)
            {
                // Keep the postcard snapped to the gift as a permanent finishing detail.
                if (qualityTaskItem != null)
                    GetQualityAnimator()?.PlayPostcardAttach(qualityTaskItem);
                if (qualityTaskTarget != null)
                    Destroy(qualityTaskTarget.gameObject);
                qualityTaskTarget = null;
                qualityTaskItem = null;
            }
            else if (completedTask == GiftQualityTask.Seal)
            {
                // The adhesive remains, while the temporary interaction marker disappears.
                GetQualityAnimator()?.PlayTapePress();
                if (qualityTaskTarget != null)
                    Destroy(qualityTaskTarget.gameObject);
                qualityTaskTarget = null;
                qualityTaskItem = null;
            }
            else
            {
                // Dock the actual draggable bow on the ribbon crossing, rather than
                // leaving a generic target tile or hiding the bow after the snap.
                if (qualityTaskItem != null && qualityTaskTarget != null)
                {
                    qualityTaskItem.anchorMin = qualityTaskTarget.anchorMin;
                    qualityTaskItem.anchorMax = qualityTaskTarget.anchorMax;
                    qualityTaskItem.offsetMin = Vector2.zero;
                    qualityTaskItem.offsetMax = Vector2.zero;
                    qualityTaskItem.sizeDelta = Vector2.zero;
                    qualityTaskItem.anchoredPosition = Vector2.zero;
                    qualityTaskItem.SetAsLastSibling();
                    GetQualityAnimator()?.PlayRibbonFinish(qualityTaskItem);
                }
                if (qualityTaskTarget != null)
                    Destroy(qualityTaskTarget.gameObject);
                qualityTaskTarget = null;
                qualityTaskItem = null;
            }

            qualityTaskHandle = null;

            qualityTaskIndex++;
            if (qualityTaskIndex >= qualityTaskSequence.Count)
            {
                BeginQualityCelebration();
                return;
            }

            StartCoroutine(ShowNextQualityTask());
        }

        private IEnumerator ShowNextQualityTask()
        {
            yield return new WaitForSeconds(0.22f);
            if (qualityCheckRoot != null && !qualityCheckCelebrating)
                ShowCurrentQualityTask();
        }

        private void BeginQualityCelebration()
        {
            if (qualityCheckRoot == null || qualityCheckCelebrating)
                return;

            qualityCheckCelebrating = true;
            qualityCelebrationRemaining = 1.15f;
            qualityBonusForSession = qualityCompletedCount > 0 ? 2 : 0;

            bool perfect = qualityCompletedCount == qualityTaskSequence.Count
                && qualityMistakeCount == 0
                && qualityTimeRemaining > 0f;
            if (perfect)
                qualityBonusForSession += 2;

            Transform existingBow = qualityCheckRoot.transform.Find("Бантик для подарка");
            bool placedBowIsValid = existingBow != null
                && (qualityTaskItem == null || qualityTaskItem.gameObject != existingBow.gameObject);

            if (qualityTaskItem != null)
                qualityTaskItem.gameObject.SetActive(false);
            if (!placedBowIsValid)
                CreateFinalCelebrationBow();

            if (qualityTaskPromptPanel != null)
                qualityTaskPromptPanel.SetActive(false);
            if (qualityTaskStatusPanel != null)
                qualityTaskStatusPanel.SetActive(false);
            if (qualityTaskHint != null) qualityTaskHint.gameObject.SetActive(false);
            if (qualityTaskDescription != null) qualityTaskDescription.gameObject.SetActive(false);
            if (qualityTaskProgress != null) qualityTaskProgress.gameObject.SetActive(false);
            if (qualityTimerLabel != null) qualityTimerLabel.gameObject.SetActive(false);
            if (qualityTimerFill != null) qualityTimerFill.gameObject.SetActive(false);
            if (qualityTimerBackground != null) qualityTimerBackground.gameObject.SetActive(false);
            foreach (Button previousButton in qualityCheckRoot.GetComponentsInChildren<Button>(true))
                previousButton.gameObject.SetActive(false);
            if (qualityTaskTarget != null && qualityTaskTargetImage != null)
            {
                Color finalColor = qualityTaskTargetImage.color;
                finalColor.a = 1f;
                qualityTaskTargetImage.color = finalColor;
            }

            LastGiftAudioManager.PlaySfx(LastGiftSoundEffect.OrderComplete);
            qualityCelebrationGlow = Panel(qualityCheckRoot.transform, "Золотое сияние готового подарка",
                qualityCompactLayout ? new Vector2(0.12f, 0.34f) : new Vector2(0.25f, 0.36f),
                qualityCompactLayout ? new Vector2(0.88f, 0.64f) : new Vector2(0.77f, 0.70f),
                new Color(1f, 0.82f, 0.34f, 0.30f)).GetComponent<Image>();

            ChildLabel(qualityCheckRoot.transform, "ПОДАРОК ГОТОВ!", 30, red,
                new Vector2(0.20f, 0.49f), new Vector2(0.80f, 0.62f), TextAnchor.MiddleCenter);
            string reward = perfect
                ? "Идеально упаковано! " + (qualityBonusForSession > 0
                    ? "Аккуратность: +" + qualityBonusForSession + " монеты ✦"
                    : "Основная награда за заказ сохранена.")
                : qualityBonusForSession > 0
                    ? "Аккуратность: +" + qualityBonusForSession + " монеты ✦"
                    : "Основная награда за заказ сохранена.";
            ChildLabel(qualityCheckRoot.transform, reward, 21, brown,
                new Vector2(0.20f, 0.405f), new Vector2(0.80f, 0.49f), TextAnchor.MiddleCenter);

            ButtonAtOnParent(qualityCheckRoot.transform, "ПРОДОЛЖИТЬ", green,
                FinishQualityCheckPresentation,
                qualityCompactLayout ? new Vector2(0.31f, 0.22f) : new Vector2(0.34f, 0.245f),
                qualityCompactLayout ? new Vector2(0.69f, 0.30f) : new Vector2(0.66f, 0.325f));
            GetQualityAnimator()?.PlayFinale(qualityCheckRoot.transform, qualityCompactLayout);
        }

        private void CreateFinalCelebrationBow()
        {
            if (qualityCheckRoot == null)
                return;

            GameObject bowObject = new GameObject(
                "Бантик финального подарка",
                typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            bowObject.transform.SetParent(qualityCheckRoot.transform, false);

            RectTransform bowRect = bowObject.GetComponent<RectTransform>();
            Vector2 anchor = qualityCompactLayout
                ? new Vector2(0.50f, 0.60f)
                : new Vector2(0.70f, 0.635f);
            bowRect.anchorMin = anchor;
            bowRect.anchorMax = anchor;
            bowRect.sizeDelta = qualityCompactLayout
                ? new Vector2(112f, 86f)
                : new Vector2(128f, 96f);
            bowRect.anchoredPosition = Vector2.zero;

            Image hitSurface = bowObject.GetComponent<Image>();
            hitSurface.color = new Color(1f, 1f, 1f, 0f);
            hitSurface.raycastTarget = false;

            CanvasGroup visualGroup = bowObject.GetComponent<CanvasGroup>();
            visualGroup.interactable = false;
            visualGroup.blocksRaycasts = false;
            BuildDraggableRibbonIllustration(bowObject.transform, GetWrappingRibbonColor(selectedRibbon));
            bowRect.SetAsLastSibling();
        }

        private void FinishQualityCheckPresentation()
        {
            if (qualityCheckRoot == null || qualityCheckClosing)
                return;

            qualityCheckClosing = true;
            int bonus = qualityBonusForSession;
            Action<int> callback = qualityCheckCallback;
            qualityCheckCallback = null;

            if (callback == null)
            {
                qualityCheckCompletedForOrder = true;
                qualityCheckBonusCoins = bonus;
                RestoreGameplayScreenBehindQualityCheck();
            }
            else
            {
                qualityCheckCompletedForOrder = false;
                qualityCheckBonusCoins = 0;

                // Let progression build the next screen while the quality modal is
                // still covering the canvas. Its new root is layered above this one,
                // so the quality modal can fade away without revealing the camera.
                GameObject previousRoot = root;
                callback.Invoke(bonus);

                // A defensive fallback for callbacks that do not advance to another
                // screen (for example, if the active order disappeared unexpectedly).
                if (root == previousRoot)
                    RestoreGameplayScreenBehindQualityCheck();
            }

            LastGiftGlobalUIAnimator animator =
                qualityCheckRoot.GetComponent<LastGiftGlobalUIAnimator>();
            if (animator != null)
            {
                animator.TransitionOut(FinishQualityCheckPresentationAfterFade);
                return;
            }

            FinishQualityCheckPresentationAfterFade();
        }

        private void RestoreGameplayScreenBehindQualityCheck()
        {
            if (root == null)
                return;

            root.SetActive(true);
            CanvasGroup gameplayGroup = root.GetComponent<CanvasGroup>();
            if (gameplayGroup != null)
            {
                gameplayGroup.alpha = 1f;
                gameplayGroup.interactable = true;
                gameplayGroup.blocksRaycasts = true;
            }
        }

        private void FinishQualityCheckPresentationAfterFade()
        {
            if (qualityCheckRoot == null)
                return;

            qualityCheckRoot.SetActive(false);
            Destroy(qualityCheckRoot);
            qualityCheckRoot = null;
            qualityTaskTarget = null;
            qualityTaskItem = null;
            qualityTaskHandle = null;
            qualityTimerFill = null;
            qualityCelebrationGlow = null;
            qualityAnimator = null;
            qualityCheckCelebrating = false;
            qualityCheckClosing = false;
        }

        private void ResetQualityCheckForNewOrder()
        {
            qualityCheckQueuedFromPackingMiniGame = false;
            qualityCheckCompletedForOrder = false;
            qualityCheckBonusCoins = 0;
            qualityCheckCallback = null;
            qualityCheckCelebrating = false;
            qualityCheckClosing = false;
            qualityAnimator = null;

            if (qualityCheckRoot != null)
            {
                qualityCheckRoot.SetActive(false);
                Destroy(qualityCheckRoot);
                qualityCheckRoot = null;
            }
        }

        private void CancelQualityCheckForMainMenu()
        {
            ResetQualityCheckForNewOrder();
        }
    }
}
