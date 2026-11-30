using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TheLastGift.Audio;

namespace TheLastGift.UI
{
    /// <summary>
    /// Persistent, procedural shop cat. The rig is moved between rebuilt UI roots,
    /// so changing shop screens never recreates the character or resets its idle loop.
    /// All artwork is generated at runtime and released with this component.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform), typeof(CanvasGroup), typeof(Image))]
    public sealed class LastGiftShopCatController : MonoBehaviour, IPointerClickHandler
    {
        private enum CatPose
        {
            Sitting,
            Sleeping,
            BoxNap,
            Washing,
            Stretching,
            Alert,
            Interested,
            Happy,
            Petted,
            Quiet
        }

        private enum MischiefAction
        {
            None,
            StealRibbon,
            ChaseBow,
            TapOrnament
        }

        private enum EndingMode
        {
            None,
            Good,
            Bad
        }

        private readonly List<Sprite> runtimeSprites = new List<Sprite>();
        private readonly List<Texture2D> runtimeTextures = new List<Texture2D>();

        private RectTransform rootRect;
        private CanvasGroup rootGroup;
        private Image hitTarget;
        private CanvasGroup napBoxGroup;
        private RectTransform mischiefPropsRect;
        private CanvasGroup mischiefPropsGroup;
        private RectTransform looseRibbonRect;
        private RectTransform littleBowRect;
        private RectTransform hangingOrnamentRect;
        private RectTransform bodyRect;
        private RectTransform headRect;
        private RectTransform tailRect;
        private RectTransform washingPawRect;
        private RectTransform leftEyeRect;
        private RectTransform rightEyeRect;
        private RectTransform leftEarRect;
        private RectTransform rightEarRect;
        private Sprite circleSprite;
        private Sprite squareSprite;
        private Sprite triangleSprite;
        private Sprite tailSprite;
        private AudioClip purrClip;

        private CatPose pose = CatPose.Sitting;
        private EndingMode endingMode;
        private MischiefAction mischiefAction;
        private float mischiefElapsed;
        private float mischiefDuration;
        private float mischiefCooldown = 42f;
        private bool mischiefAllowedOnCurrentScreen;
        private bool mischiefPaused;
        private float clock;
        private float idleTimer = 7f;
        private float poseLockTimer;
        private float blinkTimer = 3.2f;
        private float blinkAmount;
        private float blinkDirection;
        private float petCooldownUntil;
        private float endingElapsed;
        private float endingStartX;
        private bool initialized;

        private Vector2 bodyTargetPosition;
        private Vector2 headTargetPosition;
        private Vector2 washingPawTargetPosition;
        private Vector3 bodyTargetScale = Vector3.one;
        private float headTargetAngle;
        private float tailBaseAngle;
        private float washingPawBaseAngle;
        private float eyeOpenScale = 1f;

        private static readonly Vector2 LooseRibbonRestPosition = new Vector2(-62f, -49f);
        private static readonly Vector2 LittleBowRestPosition = new Vector2(-62f, -25f);
        private static readonly Vector2 HangingOrnamentRestPosition = new Vector2(-70f, 57f);

        public string CurrentAnimation => pose.ToString();
        public string CurrentMischiefAction => mischiefAction.ToString();
        public bool IsInitialized => initialized;
        public bool CanPlayMischief => initialized && mischiefAllowedOnCurrentScreen
            && !mischiefPaused && endingMode == EndingMode.None;
        public bool HasMischiefDecorations => mischiefPropsRect != null
            && looseRibbonRect != null && littleBowRect != null && hangingOrnamentRect != null;
        public bool AreMischiefDecorationsAtRest =>
            looseRibbonRect == null || littleBowRect == null || hangingOrnamentRect == null
                ? false
                : Vector2.Distance(looseRibbonRect.anchoredPosition, LooseRibbonRestPosition) < 0.1f
                    && Vector2.Distance(littleBowRect.anchoredPosition, LittleBowRestPosition) < 0.1f
                    && Vector3.Distance(littleBowRect.localScale, Vector3.one) < 0.001f
                    && Quaternion.Angle(looseRibbonRect.localRotation, Quaternion.identity) < 0.1f
                    && Quaternion.Angle(littleBowRect.localRotation, Quaternion.identity) < 0.1f
                    && Quaternion.Angle(hangingOrnamentRect.localRotation, Quaternion.identity) < 0.1f;

        /// <summary>Builds the original transparent sprite parts once for this cat instance.</summary>
        public void Initialize()
        {
            if (initialized)
                return;

            rootRect = GetComponent<RectTransform>();
            rootGroup = GetComponent<CanvasGroup>();
            hitTarget = GetComponent<Image>();
            hitTarget.sprite = CreateCircleSprite();
            hitTarget.color = new Color(1f, 1f, 1f, 0.001f);
            hitTarget.raycastTarget = true;
            hitTarget.type = Image.Type.Simple;
            hitTarget.alphaHitTestMinimumThreshold = 0.12f;

            circleSprite = runtimeSprites[0];
            squareSprite = CreateSquareSprite();
            triangleSprite = CreateTriangleSprite();
            tailSprite = CreateTailSprite();
            mischiefCooldown = Random.Range(34f, 48f);

            BuildCatRig();
            purrClip = CreatePurrClip();
            rootGroup.alpha = 1f;
            rootGroup.interactable = true;
            rootGroup.blocksRaycasts = true;
            initialized = true;
        }

        /// <summary>
        /// Reparents the same cat under the newly-built screen. Anchors are relative
        /// to the Canvas, so the position scales cleanly across aspect ratios.
        /// </summary>
        public void SetScreenRoot(Transform parent, string screenName)
        {
            if (!initialized)
                Initialize();
            if (parent == null)
                return;

            endingMode = EndingMode.None;
            mischiefAllowedOnCurrentScreen = screenName == "Главное меню"
                || screenName == "Игровой экран";
            if (!mischiefAllowedOnCurrentScreen)
                CancelMischief(true);
            SetMischiefPropsVisible(CanPlayMischief);

            hitTarget.raycastTarget = true;
            rootGroup.alpha = 1f;
            rootGroup.interactable = true;
            rootGroup.blocksRaycasts = true;

            rootRect.SetParent(parent, false);
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.zero;
            rootRect.pivot = new Vector2(0.5f, 0.5f);

            Vector2 anchor = new Vector2(0.91f, 0.23f);
            Vector2 size = new Vector2(180f, 130f);
            float characterScale = 1f;

            if (screenName == "Игровой экран")
            {
                // The alpha-shaped hit area fits in the unused strip below the gift tiles
                // and above the action buttons; it cannot steal clicks from either.
                anchor = new Vector2(0.835f, 0.205f);
                size = new Vector2(184f, 128f);
            }
            else if (screenName == "Обучение")
            {
                // The tutorial card spans almost the full screen; keep the small cat
                // entirely in the empty footer at the lower right.
                anchor = new Vector2(0.91f, 0.105f);
                size = new Vector2(146f, 84f);
                characterScale = 0.72f;
            }

            rootRect.anchorMin = anchor;
            rootRect.anchorMax = anchor;
            rootRect.sizeDelta = size;
            rootRect.anchoredPosition = Vector2.zero;
            rootRect.localScale = Vector3.one * characterScale;
            rootRect.localRotation = Quaternion.identity;
            // Keep the cat behind every subsequently-created panel, label and button.
            // The background is explicitly inserted at index zero by the screen builder.
            rootRect.SetAsFirstSibling();
        }

        /// <summary>Customer arrival: the cat looks up and turns its ears toward the door.</summary>
        public void ReactToCustomerArrival()
        {
            CancelMischief(false);
            SetPose(CatPose.Alert, 2.3f, true);
        }

        /// <summary>Completed gifts attract the cat; perfect work gets a brief happy tail flick.</summary>
        public void ReactToCompletedOrder(bool particularlyGood)
        {
            CancelMischief(false);
            SetPose(particularlyGood ? CatPose.Happy : CatPose.Interested,
                particularlyGood ? 2.5f : 1.9f, true);
        }

        /// <summary>Called by the existing warm ending after the customer and shopkeeper reunite.</summary>
        public void ReactToHappyEndingMoment()
        {
            if (endingMode == EndingMode.Good)
                SetPose(CatPose.Alert, 2.2f, true);
        }

        /// <summary>
        /// Adds the cat to the ending illustration. The current campaign has a warm ending;
        /// the subdued branch is exposed here for a future bad-ending route.
        /// </summary>
        public void SetEndingPresentation(bool goodEnding, Transform endingParent)
        {
            if (!initialized)
                Initialize();
            if (endingParent == null)
                return;

            mischiefAllowedOnCurrentScreen = false;
            CancelMischief(true);
            SetMischiefPropsVisible(false);
            endingMode = goodEnding ? EndingMode.Good : EndingMode.Bad;
            hitTarget.raycastTarget = false;
            rootGroup.interactable = false;
            rootGroup.blocksRaycasts = false;
            rootGroup.alpha = 1f;
            rootRect.SetParent(endingParent, false);
            rootRect.anchorMin = goodEnding
                ? new Vector2(0.875f, 0.145f)
                : new Vector2(0.86f, 0.15f);
            rootRect.anchorMax = rootRect.anchorMin;
            rootRect.sizeDelta = new Vector2(230f, 176f);
            rootRect.anchoredPosition = Vector2.zero;
            rootRect.localScale = Vector3.one;
            endingElapsed = 0f;
            endingStartX = rootRect.anchorMin.x;

            if (goodEnding)
            {
                SetPose(CatPose.Sleeping, 0f, false);
            }
            else
            {
                SetPose(CatPose.Quiet, 0f, false);
            }
        }

        /// <summary>Returns the character from an ending overlay before that overlay is destroyed.</summary>
        public void RestoreToShop(Transform screenRoot, string screenName)
        {
            CancelMischief(false);
            endingMode = EndingMode.None;
            if (screenRoot != null)
                SetScreenRoot(screenRoot, screenName);
            SetPose(CatPose.Sitting, 0f, false);
            idleTimer = 6f;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!initialized || endingMode != EndingMode.None
                || eventData == null || eventData.button != PointerEventData.InputButton.Left
                || Time.unscaledTime < petCooldownUntil)
                return;

            CancelMischief(false);
            petCooldownUntil = Time.unscaledTime + 1.35f;
            SetPose(CatPose.Petted, 1.8f, true);
            if (purrClip != null)
                LastGiftAudioManager.PlaySfx(purrClip);
        }

        /// <summary>
        /// Temporarily pauses the decorative idle interactions while the additive
        /// 4x4 packing puzzle is open. It never pauses customer or order logic.
        /// </summary>
        public void SetMischiefPaused(bool paused)
        {
            mischiefPaused = paused;
            if (paused)
                CancelMischief(true);
            else if (mischiefAllowedOnCurrentScreen)
                mischiefCooldown = Mathf.Max(mischiefCooldown, Random.Range(20f, 30f));

            SetMischiefPropsVisible(CanPlayMischief);
        }

        private void Update()
        {
            if (!initialized)
                return;

            float delta = Mathf.Max(0f, Time.unscaledDeltaTime);
            clock += delta;

            if (endingMode == EndingMode.Bad)
                UpdateBadEnding(delta);
            else if (endingMode == EndingMode.Good)
                endingElapsed += delta;
            else
                UpdateIdleSchedule(delta);

            UpdateRig(delta);
            UpdateBlink(delta);
        }

        private void UpdateIdleSchedule(float delta)
        {
            if (mischiefAction != MischiefAction.None)
            {
                UpdateMischief(delta);
                return;
            }

            if (mischiefPaused)
                return;

            if (poseLockTimer > 0f)
            {
                poseLockTimer -= delta;
                return;
            }

            if (CanPlayMischief)
                mischiefCooldown = Mathf.Max(0f, mischiefCooldown - delta);

            idleTimer -= delta;
            if (idleTimer > 0f)
                return;

            // Start a rare prop interaction only after the cat has returned to a calm sit.
            // Long cooldowns and the screen allowlist keep these moments occasional.
            if (CanPlayMischief && mischiefCooldown <= 0f && pose == CatPose.Sitting)
            {
                StartMischief((MischiefAction)Random.Range(1, 4));
                return;
            }

            float roll = Random.value;
            if (roll < 0.18f)
                SetPose(CatPose.Washing, Random.Range(2.2f, 3.3f), false);
            else if (roll < 0.33f)
                SetPose(CatPose.Stretching, Random.Range(1.8f, 2.6f), false);
            else if (roll < 0.40f)
                SetPose(CatPose.BoxNap, Random.Range(6f, 8.5f), false);
            else if (roll < 0.73f)
                SetPose(CatPose.Sleeping, Random.Range(7f, 11f), false);
            else
                SetPose(CatPose.Sitting, Random.Range(5f, 9f), false);

            // Very occasional soft purr; it is deliberately not a constant loop.
            if (roll > 0.91f && purrClip != null)
                LastGiftAudioManager.PlaySfx(purrClip);
        }


        private void StartMischief(MischiefAction action)
        {
            if (!CanPlayMischief || action == MischiefAction.None)
                return;

            mischiefAction = action;
            mischiefElapsed = 0f;

            switch (action)
            {
                case MischiefAction.StealRibbon:
                    mischiefDuration = 5.6f;
                    SetPose(CatPose.Interested, mischiefDuration, false);
                    break;

                case MischiefAction.ChaseBow:
                    mischiefDuration = 6.4f;
                    SetPose(CatPose.Alert, mischiefDuration, false);
                    break;

                case MischiefAction.TapOrnament:
                    mischiefDuration = 5.8f;
                    SetPose(CatPose.Alert, mischiefDuration, false);
                    break;

                default:
                    mischiefAction = MischiefAction.None;
                    return;
            }
        }

        private void UpdateMischief(float delta)
        {
            if (mischiefAction == MischiefAction.None)
                return;

            mischiefElapsed += delta;

            switch (mischiefAction)
            {
                case MischiefAction.StealRibbon:
                    UpdateRibbonMischief();
                    break;

                case MischiefAction.ChaseBow:
                    UpdateBowMischief();
                    break;

                case MischiefAction.TapOrnament:
                    UpdateOrnamentMischief(delta);
                    break;
            }

            if (mischiefElapsed >= mischiefDuration)
                FinishMischief();
        }

        private void UpdateRibbonMischief()
        {
            float reach = Mathf.SmoothStep(0f, 1f, mischiefElapsed / 0.9f);
            float grab = Mathf.SmoothStep(0f, 1f, (mischiefElapsed - 0.65f) / 0.85f);
            float release = Mathf.SmoothStep(0f, 1f,
                (mischiefElapsed - (mischiefDuration - 0.8f)) / 0.8f);
            float playTime = Mathf.Max(0f, mischiefElapsed - 1.5f);

            bodyTargetPosition = Vector2.Lerp(new Vector2(-3f, -23f),
                new Vector2(-9f, -22f), reach);
            bodyTargetScale = new Vector3(1.04f, 0.96f, 1f);
            headTargetPosition = Vector2.Lerp(new Vector2(34f, 33f),
                new Vector2(1f, 23f), reach);
            headTargetAngle = Mathf.Lerp(12f, -16f, reach);
            washingPawTargetPosition = Vector2.Lerp(new Vector2(40f, -55f),
                new Vector2(-26f, -43f), reach);
            washingPawBaseAngle = Mathf.Lerp(-5f, 31f, reach);
            tailBaseAngle = -8f + Mathf.Sin(playTime * 4f) * 5f;

            Vector2 pulledPosition = Vector2.Lerp(LooseRibbonRestPosition,
                new Vector2(-27f, -42f), grab);
            Vector2 playfulWiggle = new Vector2(
                Mathf.Sin(playTime * 7.5f) * 3.5f,
                Mathf.Sin(playTime * 11f) * 2.2f);
            looseRibbonRect.anchoredPosition = Vector2.Lerp(
                pulledPosition + playfulWiggle, LooseRibbonRestPosition, release);
            float ribbonAngle = -12f + Mathf.Sin(playTime * 8f) * 27f;
            looseRibbonRect.localRotation = Quaternion.Euler(0f, 0f,
                Mathf.LerpAngle(-12f, ribbonAngle, grab) * (1f - release));
        }

        private void UpdateBowMischief()
        {
            float wave = (1f - Mathf.Cos(mischiefElapsed * 3.05f)) * 0.5f;
            float hop = Mathf.Abs(Mathf.Sin(mischiefElapsed * 6.3f)) * 5.5f;
            Vector2 runningPosition = new Vector2(Mathf.Lerp(-56f, 55f, wave), -43f + hop);
            float catchBlend = Mathf.SmoothStep(0f, 1f,
                (mischiefElapsed - (mischiefDuration - 1.55f)) / 1.15f);
            Vector2 caughtPosition = Vector2.Lerp(runningPosition,
                new Vector2(35f, -43f), catchBlend);
            float returnBlend = Mathf.SmoothStep(0f, 1f,
                (mischiefElapsed - (mischiefDuration - 0.48f)) / 0.48f);
            littleBowRect.anchoredPosition = Vector2.Lerp(
                caughtPosition, LittleBowRestPosition, returnBlend);
            float bowAngle = Mathf.Sin(mischiefElapsed * 8f) * 22f;
            littleBowRect.localRotation = Quaternion.Euler(0f, 0f, bowAngle * (1f - returnBlend));

            float look = Mathf.Clamp01((runningPosition.x + 56f) / 111f);
            bodyTargetPosition = new Vector2(-3f + (look - 0.5f) * 13f, -23f);
            bodyTargetScale = Vector3.one;
            headTargetPosition = new Vector2(14f + runningPosition.x * 0.21f,
                32f + hop * 0.25f);
            headTargetAngle = Mathf.Lerp(-15f, 15f, look);
            washingPawTargetPosition = new Vector2(
                Mathf.Clamp(8f + runningPosition.x * 0.55f, -22f, 53f),
                -51f + hop * 0.5f);
            washingPawBaseAngle = Mathf.Lerp(16f, -22f, look);
            tailBaseAngle = 19f + Mathf.Sin(mischiefElapsed * 9f) * 9f;
        }

        private void UpdateOrnamentMischief(float delta)
        {
            float reach = Mathf.SmoothStep(0f, 1f, mischiefElapsed / 1.05f);
            bodyTargetPosition = Vector2.Lerp(new Vector2(-3f, -23f),
                new Vector2(-8f, -20f), reach);
            bodyTargetScale = new Vector3(1.03f, 0.98f, 1f);
            headTargetPosition = Vector2.Lerp(new Vector2(25f, 34f),
                new Vector2(7f, 49f), reach);
            headTargetAngle = Mathf.Lerp(0f, -17f, reach);
            washingPawTargetPosition = Vector2.Lerp(new Vector2(40f, -55f),
                new Vector2(-39f, 19f), reach);
            washingPawBaseAngle = Mathf.Lerp(-5f, 58f, reach);
            tailBaseAngle = 15f;

            float timeSinceTouch = mischiefElapsed - 1.05f;
            float swingAngle = timeSinceTouch > 0f
                ? Mathf.Sin(timeSinceTouch * 8f) * 25f * Mathf.Exp(-timeSinceTouch * 0.82f)
                : Mathf.Sin(mischiefElapsed * 3f) * 1.5f;
            Quaternion targetRotation = Quaternion.Euler(0f, 0f, swingAngle);
            float blend = 1f - Mathf.Exp(-delta * 12f);
            hangingOrnamentRect.localRotation = Quaternion.Slerp(
                hangingOrnamentRect.localRotation, targetRotation, blend);
        }

        private void FinishMischief()
        {
            mischiefAction = MischiefAction.None;
            mischiefElapsed = 0f;
            poseLockTimer = 0f;
            ResetMischiefProps();
            mischiefCooldown = Random.Range(68f, 96f);
            SetPose(CatPose.Sitting, Random.Range(6f, 9f), false);
        }

        private void CancelMischief(bool returnToIdle)
        {
            if (mischiefAction == MischiefAction.None)
                return;

            mischiefAction = MischiefAction.None;
            mischiefElapsed = 0f;
            poseLockTimer = 0f;
            ResetMischiefProps();

            if (returnToIdle)
                SetPose(CatPose.Sitting, Random.Range(3f, 5f), false);
        }

        private void SetMischiefPropsVisible(bool visible)
        {
            if (mischiefPropsGroup == null)
                return;

            mischiefPropsGroup.alpha = visible ? 1f : 0f;
            mischiefPropsGroup.interactable = false;
            mischiefPropsGroup.blocksRaycasts = false;
        }

        private void ResetMischiefProps()
        {
            if (looseRibbonRect != null)
            {
                looseRibbonRect.anchoredPosition = LooseRibbonRestPosition;
                looseRibbonRect.localRotation = Quaternion.identity;
            }

            if (littleBowRect != null)
            {
                littleBowRect.anchoredPosition = LittleBowRestPosition;
                littleBowRect.localRotation = Quaternion.identity;
                littleBowRect.localScale = Vector3.one;
            }

            if (hangingOrnamentRect != null)
                hangingOrnamentRect.localRotation = Quaternion.identity;
        }

        private void UpdateBadEnding(float delta)
        {
            endingElapsed += delta;
            if (endingElapsed < 2.2f)
                return;

            float walk = Mathf.Clamp01((endingElapsed - 2.2f) / 5.2f);
            Vector2 anchor = rootRect.anchorMin;
            anchor.x = Mathf.Lerp(endingStartX, 0.985f, walk);
            rootRect.anchorMin = anchor;
            rootRect.anchorMax = anchor;
            rootGroup.alpha = 1f - Mathf.SmoothStep(0f, 0.72f, walk);
        }

        private void SetPose(CatPose nextPose, float duration, bool isReaction)
        {
            pose = nextPose;
            poseLockTimer = isReaction ? duration : 0f;
            idleTimer = isReaction ? duration + Random.Range(2.5f, 4.5f) : duration;

            bodyTargetPosition = new Vector2(-3f, -23f);
            bodyTargetScale = Vector3.one;
            headTargetPosition = new Vector2(25f, 34f);
            headTargetAngle = 0f;
            washingPawTargetPosition = new Vector2(40f, -55f);
            washingPawBaseAngle = -5f;
            tailBaseAngle = 0f;
            eyeOpenScale = 1f;
            if (napBoxGroup != null)
                napBoxGroup.alpha = nextPose == CatPose.BoxNap ? 1f : 0f;

            switch (nextPose)
            {
                case CatPose.Sleeping:
                    bodyTargetPosition = new Vector2(-4f, -30f);
                    bodyTargetScale = new Vector3(1.26f, 0.78f, 1f);
                    headTargetPosition = new Vector2(41f, 3f);
                    headTargetAngle = -20f;
                    tailBaseAngle = 15f;
                    eyeOpenScale = 0.08f;
                    break;

                case CatPose.BoxNap:
                    bodyTargetPosition = new Vector2(-2f, -23f);
                    bodyTargetScale = new Vector3(1.32f, 0.72f, 1f);
                    headTargetPosition = new Vector2(39f, -1f);
                    headTargetAngle = -18f;
                    tailBaseAngle = 13f;
                    eyeOpenScale = 0.08f;
                    break;

                case CatPose.Washing:
                    headTargetPosition = new Vector2(24f, 36f);
                    headTargetAngle = -5f;
                    washingPawTargetPosition = new Vector2(50f, 9f);
                    washingPawBaseAngle = 46f;
                    tailBaseAngle = -7f;
                    break;

                case CatPose.Stretching:
                    bodyTargetPosition = new Vector2(-3f, -29f);
                    bodyTargetScale = new Vector3(1.38f, 0.72f, 1f);
                    headTargetPosition = new Vector2(28f, 16f);
                    headTargetAngle = -13f;
                    washingPawTargetPosition = new Vector2(56f, -52f);
                    washingPawBaseAngle = -28f;
                    tailBaseAngle = -34f;
                    break;

                case CatPose.Alert:
                    headTargetPosition = new Vector2(29f, 45f);
                    headTargetAngle = 4f;
                    tailBaseAngle = 12f;
                    break;

                case CatPose.Interested:
                    headTargetPosition = new Vector2(34f, 33f);
                    headTargetAngle = 12f;
                    tailBaseAngle = -8f;
                    break;

                case CatPose.Happy:
                    headTargetPosition = new Vector2(29f, 47f);
                    headTargetAngle = 2f;
                    washingPawTargetPosition = new Vector2(49f, -49f);
                    washingPawBaseAngle = -18f;
                    tailBaseAngle = 28f;
                    break;

                case CatPose.Petted:
                    headTargetPosition = new Vector2(20f, 30f);
                    headTargetAngle = -12f;
                    tailBaseAngle = 19f;
                    eyeOpenScale = 0.32f;
                    break;

                case CatPose.Quiet:
                    bodyTargetPosition = new Vector2(-3f, -25f);
                    bodyTargetScale = new Vector3(1.04f, 0.96f, 1f);
                    headTargetPosition = new Vector2(18f, 23f);
                    headTargetAngle = -9f;
                    tailBaseAngle = -8f;
                    eyeOpenScale = 0.62f;
                    break;
            }
        }

        private void UpdateRig(float delta)
        {
            if (bodyRect == null)
                return;

            float blend = 1f - Mathf.Exp(-delta * 7.5f);
            bodyRect.anchoredPosition = Vector2.Lerp(bodyRect.anchoredPosition, bodyTargetPosition, blend);
            Vector3 breathing = bodyTargetScale;
            float breath = Mathf.Sin(clock * (pose == CatPose.Sleeping ? 2.0f : 2.8f));
            breathing.y *= 1f + breath * (pose == CatPose.Sleeping ? 0.022f : 0.012f);
            bodyRect.localScale = Vector3.Lerp(bodyRect.localScale, breathing, blend);

            headRect.anchoredPosition = Vector2.Lerp(headRect.anchoredPosition, headTargetPosition, blend);
            Quaternion headRotation = Quaternion.Euler(0f, 0f, headTargetAngle
                + (pose == CatPose.Sleeping ? Mathf.Sin(clock * 0.8f) * 1.3f : 0f));
            headRect.localRotation = Quaternion.Slerp(headRect.localRotation, headRotation, blend);

            float tailWiggle = pose == CatPose.Sleeping
                ? Mathf.Sin(clock * 1.05f) * 5f
                : Mathf.Sin(clock * (pose == CatPose.Happy ? 5.2f : 1.7f)) * (pose == CatPose.Happy ? 13f : 6f);
            tailRect.localRotation = Quaternion.Euler(0f, 0f, tailBaseAngle + tailWiggle);

            washingPawRect.anchoredPosition = Vector2.Lerp(
                washingPawRect.anchoredPosition, washingPawTargetPosition, blend);
            float pawWiggle = pose == CatPose.Washing
                ? Mathf.Sin(clock * 11f) * 12f
                : pose == CatPose.Stretching ? Mathf.Sin(clock * 2.5f) * 2f : 0f;
            washingPawRect.localRotation = Quaternion.Euler(0f, 0f, washingPawBaseAngle + pawWiggle);

            float blinkScale = Mathf.Lerp(eyeOpenScale, eyeOpenScale * 0.08f, blinkAmount);
            leftEyeRect.localScale = new Vector3(1f, blinkScale, 1f);
            rightEyeRect.localScale = new Vector3(1f, blinkScale, 1f);

            float earWiggle = pose == CatPose.Sleeping
                ? Mathf.Sin(clock * 1.15f) * 2.3f
                : Mathf.Sin(clock * 1.65f) * 1.8f;
            leftEarRect.localRotation = Quaternion.Euler(0f, 0f, -12f + earWiggle);
            rightEarRect.localRotation = Quaternion.Euler(0f, 0f, 12f - earWiggle * 0.8f);

            if (pose == CatPose.Interested)
                headRect.anchoredPosition += new Vector2(Mathf.Sin(clock * 8f) * 1.6f, 0f);
        }

        private void UpdateBlink(float delta)
        {
            if (pose == CatPose.Sleeping || pose == CatPose.Petted || pose == CatPose.Quiet)
            {
                blinkAmount = Mathf.MoveTowards(blinkAmount, 0f, delta * 8f);
                return;
            }

            if (blinkDirection == 0f)
            {
                blinkTimer -= delta;
                if (blinkTimer <= 0f)
                    blinkDirection = 1f;
            }

            blinkAmount = Mathf.Clamp01(blinkAmount + blinkDirection * delta * 13f);
            if (blinkAmount >= 1f)
                blinkDirection = -1f;
            else if (blinkAmount <= 0f && blinkDirection < 0f)
            {
                blinkDirection = 0f;
                blinkTimer = Random.Range(2.1f, 5.4f);
            }
        }

        private void BuildCatRig()
        {
            tailRect = AddImage(transform, "Пушистый хвост", tailSprite,
                new Color32(211, 105, 43, 255), new Vector2(-62f, -20f),
                new Vector2(108f, 80f), 0f).rectTransform;
            tailRect.pivot = new Vector2(0.18f, 0.24f);

            GameObject napBox = new GameObject("Подарочная коробка для редкой дремоты", typeof(RectTransform), typeof(CanvasGroup));
            napBox.transform.SetParent(transform, false);
            RectTransform napBoxRect = napBox.GetComponent<RectTransform>();
            napBoxRect.anchorMin = new Vector2(0.5f, 0.5f);
            napBoxRect.anchorMax = new Vector2(0.5f, 0.5f);
            napBoxRect.anchoredPosition = new Vector2(-5f, -57f);
            napBoxRect.sizeDelta = new Vector2(112f, 42f);
            napBoxGroup = napBox.GetComponent<CanvasGroup>();
            napBoxGroup.alpha = 0f;
            napBoxGroup.interactable = false;
            napBoxGroup.blocksRaycasts = false;
            AddImage(napBoxRect, "Коробка с золотой лентой", squareSprite,
                new Color32(164, 54, 48, 255), Vector2.zero, new Vector2(108f, 36f), 0f);
            AddImage(napBoxRect, "Лента на коробке", squareSprite,
                new Color32(238, 197, 117, 255), Vector2.zero, new Vector2(9f, 40f), 0f);
            AddImage(napBoxRect, "Бант на коробке", circleSprite,
                new Color32(238, 197, 117, 255), new Vector2(0f, 18f), new Vector2(23f, 10f), 0f);

            bodyRect = AddImage(transform, "Тельце", circleSprite,
                new Color32(224, 123, 51, 255), new Vector2(-3f, -23f),
                new Vector2(122f, 80f), 0f).rectTransform;

            AddImage(transform, "Тень на шерсти", circleSprite,
                new Color32(190, 88, 39, 255), new Vector2(-22f, -2f),
                new Vector2(38f, 25f), -20f);

            AddImage(bodyRect, "Светлое пузико", circleSprite,
                new Color32(255, 218, 172, 255), new Vector2(5f, -11f),
                new Vector2(67f, 45f), -4f);
            AddImage(bodyRect, "Полоска на спинке 1", circleSprite,
                new Color32(183, 83, 39, 255), new Vector2(-33f, 20f),
                new Vector2(13f, 23f), -28f);
            AddImage(bodyRect, "Полоска на спинке 2", circleSprite,
                new Color32(183, 83, 39, 255), new Vector2(-12f, 29f),
                new Vector2(12f, 19f), -12f);
            AddImage(bodyRect, "Задняя лапка", circleSprite,
                new Color32(250, 190, 132, 255), new Vector2(-39f, -32f),
                new Vector2(39f, 22f), -12f);
            AddImage(bodyRect, "Вторая задняя лапка", circleSprite,
                new Color32(250, 190, 132, 255), new Vector2(36f, -32f),
                new Vector2(39f, 22f), 12f);

            AddImage(transform, "Передняя лапка слева", circleSprite,
                new Color32(255, 211, 161, 255), new Vector2(21f, -55f),
                new Vector2(33f, 21f), -8f);
            AddImage(transform, "Передняя лапка справа", circleSprite,
                new Color32(255, 211, 161, 255), new Vector2(48f, -52f),
                new Vector2(34f, 22f), 8f);

            headRect = new GameObject("Подвижная голова", typeof(RectTransform)).GetComponent<RectTransform>();
            headRect.SetParent(transform, false);
            headRect.sizeDelta = new Vector2(112f, 104f);
            headRect.anchoredPosition = new Vector2(25f, 34f);

            leftEarRect = AddImage(headRect, "Левое ушко", triangleSprite,
                new Color32(210, 105, 53, 255), new Vector2(-32f, 38f),
                new Vector2(39f, 49f), -12f).rectTransform;
            AddImage(leftEarRect, "Внутренняя часть левого ушка", triangleSprite,
                new Color32(241, 154, 142, 255), new Vector2(0f, -2f),
                new Vector2(20f, 28f), 0f);
            rightEarRect = AddImage(headRect, "Правое ушко", triangleSprite,
                new Color32(210, 105, 53, 255), new Vector2(32f, 38f),
                new Vector2(39f, 49f), 12f).rectTransform;
            AddImage(rightEarRect, "Внутренняя часть правого ушка", triangleSprite,
                new Color32(241, 154, 142, 255), new Vector2(0f, -2f),
                new Vector2(20f, 28f), 0f);

            AddImage(headRect, "Мордочка", circleSprite,
                new Color32(238, 143, 67, 255), Vector2.zero,
                new Vector2(100f, 85f), 0f);

            AddImage(headRect, "Светлая щёчка слева", circleSprite,
                new Color32(255, 226, 190, 255), new Vector2(-16f, -17f),
                new Vector2(39f, 28f), -7f);
            AddImage(headRect, "Светлая щёчка справа", circleSprite,
                new Color32(255, 226, 190, 255), new Vector2(16f, -17f),
                new Vector2(39f, 28f), 7f);

            leftEyeRect = CreateEye(headRect, new Vector2(-22f, 10f), "Левый глаз");
            rightEyeRect = CreateEye(headRect, new Vector2(22f, 10f), "Правый глаз");

            AddImage(headRect, "Носик", triangleSprite,
                new Color32(128, 62, 53, 255), new Vector2(0f, -12f),
                new Vector2(16f, 12f), 180f);
            AddImage(headRect, "Улыбка слева", circleSprite,
                new Color32(112, 62, 48, 255), new Vector2(-5f, -22f),
                new Vector2(3f, 8f), -18f);
            AddImage(headRect, "Улыбка справа", circleSprite,
                new Color32(112, 62, 48, 255), new Vector2(5f, -22f),
                new Vector2(3f, 8f), 18f);

            AddWhisker(headRect, new Vector2(-48f, -11f), -8f);
            AddWhisker(headRect, new Vector2(-48f, -20f), 4f);
            AddWhisker(headRect, new Vector2(48f, -11f), 8f);
            AddWhisker(headRect, new Vector2(48f, -20f), -4f);

            AddImage(transform, "Красный рождественский шарфик",
                circleSprite, new Color32(170, 45, 48, 255),
                new Vector2(8f, 1f), new Vector2(82f, 17f), -8f);
            AddImage(transform, "Хвостик шарфика", circleSprite,
                new Color32(181, 54, 51, 255), new Vector2(43f, -17f),
                new Vector2(20f, 35f), -24f);
            AddImage(transform, "Золотая кисточка шарфика", circleSprite,
                new Color32(229, 184, 104, 255), new Vector2(49f, -31f),
                new Vector2(7f, 9f), 0f);

            washingPawRect = AddImage(transform, "Лапка для умывания", circleSprite,
                new Color32(255, 217, 174, 255), new Vector2(40f, -55f),
                new Vector2(27f, 35f), -5f).rectTransform;
            AddImage(washingPawRect, "Подушечка лапки", circleSprite,
                new Color32(224, 137, 113, 255), new Vector2(0f, -10f),
                new Vector2(12f, 9f), 0f);

            // Put the face and the paw above the scarf while preserving a soft, layered silhouette.
            headRect.SetAsLastSibling();
            washingPawRect.SetAsLastSibling();
            BuildMischiefProps();
        }

        private void BuildMischiefProps()
        {
            GameObject propsObject = new GameObject(
                "Декоративные шалости кота", typeof(RectTransform), typeof(CanvasGroup));
            mischiefPropsRect = propsObject.GetComponent<RectTransform>();
            mischiefPropsRect.SetParent(transform, false);
            mischiefPropsRect.anchorMin = Vector2.zero;
            mischiefPropsRect.anchorMax = Vector2.one;
            mischiefPropsRect.offsetMin = Vector2.zero;
            mischiefPropsRect.offsetMax = Vector2.zero;

            mischiefPropsGroup = propsObject.GetComponent<CanvasGroup>();
            mischiefPropsGroup.alpha = 0f;
            mischiefPropsGroup.interactable = false;
            mischiefPropsGroup.blocksRaycasts = false;

            looseRibbonRect = CreateMischiefPropRect(mischiefPropsRect,
                "Свободно лежащая декоративная ленточка",
                LooseRibbonRestPosition, new Vector2(54f, 26f));
            AddImage(looseRibbonRect, "Красная ленточка", squareSprite,
                new Color32(176, 48, 52, 245), Vector2.zero, new Vector2(43f, 7f), -12f);
            AddImage(looseRibbonRect, "Золотая полоска ленточки", squareSprite,
                new Color32(239, 197, 115, 255), new Vector2(1f, 0f),
                new Vector2(30f, 2f), -12f);
            AddImage(looseRibbonRect, "Кончик ленточки слева", squareSprite,
                new Color32(176, 48, 52, 245), new Vector2(-16f, -5f),
                new Vector2(15f, 5f), 29f);
            AddImage(looseRibbonRect, "Кончик ленточки справа", squareSprite,
                new Color32(176, 48, 52, 245), new Vector2(16f, 5f),
                new Vector2(15f, 5f), 31f);

            littleBowRect = CreateMischiefPropRect(mischiefPropsRect,
                "Маленький декоративный бантик",
                LittleBowRestPosition, new Vector2(43f, 32f));
            AddImage(littleBowRect, "Левая петля бантика", circleSprite,
                new Color32(190, 49, 54, 255), new Vector2(-10f, 1f),
                new Vector2(23f, 17f), -29f);
            AddImage(littleBowRect, "Правая петля бантика", circleSprite,
                new Color32(190, 49, 54, 255), new Vector2(10f, 1f),
                new Vector2(23f, 17f), 29f);
            AddImage(littleBowRect, "Узелок бантика", circleSprite,
                new Color32(241, 195, 111, 255), new Vector2(0f, 0f),
                new Vector2(10f, 11f), 0f);
            AddImage(littleBowRect, "Хвостик бантика слева", squareSprite,
                new Color32(176, 48, 52, 255), new Vector2(-6f, -11f),
                new Vector2(8f, 15f), 17f);
            AddImage(littleBowRect, "Хвостик бантика справа", squareSprite,
                new Color32(176, 48, 52, 255), new Vector2(6f, -11f),
                new Vector2(8f, 15f), -17f);

            hangingOrnamentRect = CreateMischiefPropRect(mischiefPropsRect,
                "Подвес ёлочной игрушки", HangingOrnamentRestPosition, new Vector2(24f, 43f));
            hangingOrnamentRect.pivot = new Vector2(0.5f, 1f);
            AddImage(hangingOrnamentRect, "Золотая ниточка игрушки", squareSprite,
                new Color32(224, 184, 108, 255), new Vector2(0f, -10f),
                new Vector2(2f, 20f), 0f);
            AddImage(hangingOrnamentRect, "Красная ёлочная игрушка", circleSprite,
                new Color32(174, 47, 52, 255), new Vector2(0f, -29f),
                new Vector2(19f, 19f), 0f);
            AddImage(hangingOrnamentRect, "Золотая шапочка игрушки", squareSprite,
                new Color32(238, 197, 117, 255), new Vector2(0f, -19f),
                new Vector2(8f, 5f), 0f);
            AddImage(hangingOrnamentRect, "Блик на игрушке", circleSprite,
                new Color32(255, 224, 173, 230), new Vector2(-4f, -26f),
                new Vector2(4f, 5f), 0f);
        }

        private RectTransform CreateMischiefPropRect(
            Transform parent, string objectName, Vector2 position, Vector2 size)
        {
            GameObject prop = new GameObject(objectName, typeof(RectTransform));
            RectTransform rect = prop.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        private RectTransform CreateEye(Transform parent, Vector2 position, string name)
        {
            RectTransform eye = AddImage(parent, name, circleSprite,
                new Color32(255, 244, 224, 255), position,
                new Vector2(23f, 29f), 0f).rectTransform;
            AddImage(eye, "Радужка", circleSprite,
                new Color32(83, 121, 92, 255), new Vector2(0f, -1f),
                new Vector2(17f, 21f), 0f);
            AddImage(eye, "Зрачок", circleSprite,
                new Color32(42, 48, 39, 255), new Vector2(0f, -2f),
                new Vector2(9f, 14f), 0f);
            AddImage(eye, "Блик глаза", circleSprite,
                new Color32(255, 255, 244, 255), new Vector2(-4f, 5f),
                new Vector2(5f, 6f), 0f);
            return eye;
        }

        private void AddWhisker(Transform parent, Vector2 position, float angle)
        {
            AddImage(parent, "Усик", circleSprite,
                new Color32(111, 76, 58, 210), position,
                new Vector2(23f, 2.2f), angle);
        }

        private Image AddImage(Transform parent, string objectName, Sprite sprite,
            Color color, Vector2 position, Vector2 size, float angle)
        {
            GameObject item = new GameObject(objectName, typeof(RectTransform), typeof(Image));
            item.transform.SetParent(parent, false);
            RectTransform rect = item.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            rect.localRotation = Quaternion.Euler(0f, 0f, angle);
            Image image = item.GetComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            image.preserveAspect = false;
            return image;
        }

        private Sprite CreateCircleSprite()
        {
            const int size = 128;
            Color32[] pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f - size * 0.5f) / (size * 0.5f);
                    float dy = (y + 0.5f - size * 0.5f) / (size * 0.5f);
                    float distance = Mathf.Sqrt(dx * dx + dy * dy);
                    byte alpha = (byte)(255f * Mathf.Clamp01((1f - distance) * 32f + 0.5f));
                    pixels[y * size + x] = new Color32(255, 255, 255, alpha);
                }
            }
            return CreateSpriteFromPixels("LastGift Cat — мягкий овал", pixels, size, size);
        }

        private Sprite CreateSquareSprite()
        {
            Color32[] pixels = new Color32[4]
            {
                Color.white, Color.white, Color.white, Color.white
            };
            return CreateSpriteFromPixels("LastGift Cat — квадрат", pixels, 2, 2);
        }

        private Sprite CreateTriangleSprite()
        {
            const int size = 128;
            Color32[] pixels = new Color32[size * size];
            Vector2 a = new Vector2(size * 0.5f, size * 0.98f);
            Vector2 b = new Vector2(size * 0.06f, size * 0.04f);
            Vector2 c = new Vector2(size * 0.94f, size * 0.04f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float d1 = Sign(p, a, b);
                    float d2 = Sign(p, b, c);
                    float d3 = Sign(p, c, a);
                    bool inside = (d1 >= 0f && d2 >= 0f && d3 >= 0f)
                        || (d1 <= 0f && d2 <= 0f && d3 <= 0f);
                    pixels[y * size + x] = inside
                        ? new Color32(255, 255, 255, 255)
                        : new Color32(255, 255, 255, 0);
                }
            }
            return CreateSpriteFromPixels("LastGift Cat — треугольник", pixels, size, size);
        }

        private Sprite CreateTailSprite()
        {
            const int width = 192;
            const int height = 144;
            Color32[] pixels = new Color32[width * height];
            Vector2 start = new Vector2(28f, 31f);
            Vector2 control = new Vector2(69f, 132f);
            Vector2 end = new Vector2(165f, 89f);

            for (int step = 0; step <= 80; step++)
            {
                float t = step / 80f;
                float inverse = 1f - t;
                Vector2 point = inverse * inverse * start
                    + 2f * inverse * t * control + t * t * end;
                float radius = Mathf.Lerp(23f, 9f, t);
                PaintCircle(pixels, width, height, point, radius);
            }
            return CreateSpriteFromPixels("LastGift Cat — пушистый хвост", pixels, width, height);
        }

        private Sprite CreateSpriteFromPixels(string spriteName, Color32[] pixels, int width, int height)
        {
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.name = spriteName + " texture";
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.hideFlags = HideFlags.DontSave;
            texture.SetPixels32(pixels);
            // Keep the tiny procedural atlases readable for the cat's alpha-shaped click target.
            texture.Apply(false, false);
            runtimeTextures.Add(texture);

            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, width, height),
                new Vector2(0.5f, 0.5f), 100f);
            sprite.name = spriteName;
            sprite.hideFlags = HideFlags.DontSave;
            runtimeSprites.Add(sprite);
            return sprite;
        }

        private AudioClip CreatePurrClip()
        {
            const int sampleRate = 22050;
            const float duration = 0.72f;
            int sampleCount = Mathf.CeilToInt(sampleRate * duration);
            float[] samples = new float[sampleCount];
            for (int i = 0; i < sampleCount; i++)
            {
                float t = i / (float)sampleRate;
                float envelope = Mathf.Sin(Mathf.PI * i / (sampleCount - 1));
                float rumble = Mathf.Sin(2f * Mathf.PI * 37f * t
                    + Mathf.Sin(2f * Mathf.PI * 6f * t) * 0.32f) * 0.56f
                    + Mathf.Sin(2f * Mathf.PI * 74f * t) * 0.24f
                    + Mathf.Sin(2f * Mathf.PI * 111f * t) * 0.08f;
                samples[i] = rumble * envelope * 0.12f;
            }

            AudioClip clip = AudioClip.Create("LastGift — тихое мурлыканье", sampleCount, 1, sampleRate, false);
            clip.hideFlags = HideFlags.DontSave;
            clip.SetData(samples, 0);
            return clip;
        }

        private static float Sign(Vector2 p1, Vector2 p2, Vector2 p3)
        {
            return (p1.x - p3.x) * (p2.y - p3.y)
                - (p2.x - p3.x) * (p1.y - p3.y);
        }

        private static void PaintCircle(Color32[] pixels, int width, int height, Vector2 center, float radius)
        {
            int minX = Mathf.Max(0, Mathf.FloorToInt(center.x - radius - 1f));
            int maxX = Mathf.Min(width - 1, Mathf.CeilToInt(center.x + radius + 1f));
            int minY = Mathf.Max(0, Mathf.FloorToInt(center.y - radius - 1f));
            int maxY = Mathf.Min(height - 1, Mathf.CeilToInt(center.y + radius + 1f));
            float outer = radius + 0.5f;
            float inner = Mathf.Max(0f, radius - 0.5f);

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);
                    float alpha = Mathf.Clamp01(outer - distance);
                    if (distance <= inner)
                        alpha = 1f;
                    byte a = (byte)(alpha * 255f);
                    int index = y * width + x;
                    if (a > pixels[index].a)
                        pixels[index] = new Color32(255, 255, 255, a);
                }
            }
        }

        private void OnDestroy()
        {
            for (int i = 0; i < runtimeSprites.Count; i++)
                ReleaseObject(runtimeSprites[i]);
            for (int i = 0; i < runtimeTextures.Count; i++)
                ReleaseObject(runtimeTextures[i]);
            ReleaseObject(purrClip);
            runtimeSprites.Clear();
            runtimeTextures.Clear();
        }

        private static void ReleaseObject(Object value)
        {
            if (value == null)
                return;
#if UNITY_EDITOR
            if (!Application.isPlaying)
                DestroyImmediate(value);
            else
                Destroy(value);
#else
            Destroy(value);
#endif
        }

    }
}