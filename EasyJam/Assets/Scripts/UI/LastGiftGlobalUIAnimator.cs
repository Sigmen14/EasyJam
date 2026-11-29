using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastGift.UI
{
    /// <summary>
    /// Shared runtime animator for a complete UI screen. It discovers buttons added
    /// after the screen was built, staggers their entrances, and gently reveals headings.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class LastGiftGlobalUIAnimator : MonoBehaviour
    {
        private const float ScanInterval = 0.10f;
        private const float HeadingDuration = 0.62f;
        private const float ButtonDuration = 0.38f;
        private const float ScreenDuration = 0.32f;

        private sealed class HeadingMotion
        {
            public RectTransform Rect;
            public CanvasGroup Group;
            public Vector2 BasePosition;
            public Vector3 BaseScale;
            public float Elapsed;
            public bool Revealed;
            public float Phase;
        }

        private readonly HashSet<int> attachedButtons = new HashSet<int>();
        private readonly HashSet<int> animatedHeadings = new HashSet<int>();
        private readonly List<HeadingMotion> headingMotions = new List<HeadingMotion>();

        private CanvasGroup screenGroup;
        private Coroutine transitionRoutine;
        private float scanTimer;
        private int buttonSequence;

        private void Awake()
        {
            screenGroup = GetComponent<CanvasGroup>();
            if (screenGroup == null)
                screenGroup = gameObject.AddComponent<CanvasGroup>();
        }

        private void Update()
        {
            scanTimer -= Time.unscaledDeltaTime;
            if (scanTimer <= 0f)
            {
                scanTimer = ScanInterval;
                ScanForUiElements();
            }

            AnimateHeadings(Time.unscaledDeltaTime);
        }

        /// <summary>Gets or adds the shared animator on a runtime UI container.</summary>
        public static LastGiftGlobalUIAnimator Attach(GameObject screenRoot)
        {
            if (screenRoot == null)
                return null;

            LastGiftGlobalUIAnimator animator = screenRoot.GetComponent<LastGiftGlobalUIAnimator>();
            if (animator == null)
                animator = screenRoot.AddComponent<LastGiftGlobalUIAnimator>();
            return animator;
        }

        /// <summary>
        /// Enables button and heading discovery without taking control of a cinematic
        /// CanvasGroup that already owns its own carefully timed fade.
        /// </summary>
        public void AttachContentOnly()
        {
            scanTimer = 0f;
        }

        /// <summary>
        /// Cross-fades to this screen. The outgoing root can be destroyed or kept
        /// disabled so a temporarily covered screen (for example, gameplay under wrapping)
        /// can be restored later.
        /// </summary>
        public void PlayScreenTransition(
            GameObject outgoingRoot,
            bool destroyOutgoing = true,
            bool deactivateOutgoing = false,
            float duration = ScreenDuration)
        {
            if (transitionRoutine != null)
                StopCoroutine(transitionRoutine);

            if (outgoingRoot == gameObject)
                outgoingRoot = null;

            CanvasGroup incomingGroup = GetScreenGroup();
            incomingGroup.alpha = 0f;
            incomingGroup.interactable = false;
            incomingGroup.blocksRaycasts = false;

            CanvasGroup outgoingGroup = null;
            float outgoingStartAlpha = 0f;
            if (outgoingRoot != null)
            {
                outgoingGroup = GetOrAddCanvasGroup(outgoingRoot);
                outgoingStartAlpha = outgoingGroup.alpha;
                outgoingGroup.interactable = false;
                outgoingGroup.blocksRaycasts = false;
            }

            transitionRoutine = StartCoroutine(CrossFade(
                outgoingRoot, outgoingGroup, outgoingStartAlpha,
                incomingGroup, Mathf.Max(0.08f, duration),
                destroyOutgoing, deactivateOutgoing));
        }

        /// <summary>Fades a modal screen out before running its existing close callback.</summary>
        public void TransitionOut(Action onCompleted, float duration = 0.22f)
        {
            if (transitionRoutine != null)
                StopCoroutine(transitionRoutine);

            CanvasGroup group = GetScreenGroup();
            group.interactable = false;
            group.blocksRaycasts = false;
            transitionRoutine = StartCoroutine(FadeOutAndContinue(group,
                Mathf.Max(0.08f, duration), onCompleted));
        }

        private IEnumerator CrossFade(
            GameObject outgoingRoot,
            CanvasGroup outgoingGroup,
            float outgoingStartAlpha,
            CanvasGroup incomingGroup,
            float duration,
            bool destroyOutgoing,
            bool deactivateOutgoing)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);
                float eased = Mathf.SmoothStep(0f, 1f, progress);

                incomingGroup.alpha = eased;
                if (outgoingGroup != null)
                    outgoingGroup.alpha = Mathf.Lerp(outgoingStartAlpha, 0f, eased);

                yield return null;
            }

            incomingGroup.alpha = 1f;
            incomingGroup.interactable = true;
            incomingGroup.blocksRaycasts = true;

            if (outgoingRoot != null)
            {
                if (destroyOutgoing)
                    Destroy(outgoingRoot);
                else if (deactivateOutgoing)
                    outgoingRoot.SetActive(false);
            }

            transitionRoutine = null;
            scanTimer = 0f;
        }

        private IEnumerator FadeOutAndContinue(
            CanvasGroup group,
            float duration,
            Action onCompleted)
        {
            float startAlpha = group.alpha;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                group.alpha = Mathf.Lerp(startAlpha, 0f,
                    Mathf.SmoothStep(0f, 1f, elapsed / duration));
                yield return null;
            }

            group.alpha = 0f;
            transitionRoutine = null;
            onCompleted?.Invoke();
        }

        private void ScanForUiElements()
        {
            Button[] buttons = GetComponentsInChildren<Button>(true);
            for (int i = 0; i < buttons.Length; i++)
                AttachButton(buttons[i]);

            Text[] labels = GetComponentsInChildren<Text>(true);
            for (int i = 0; i < labels.Length; i++)
                AttachHeading(labels[i]);
        }

        private void AttachButton(Button button)
        {
            if (button == null || !button.gameObject.activeInHierarchy)
                return;

            int instanceId = button.GetInstanceID();
            if (!attachedButtons.Add(instanceId))
                return;

            float delay = Mathf.Min(buttonSequence * 0.045f, 0.36f);
            buttonSequence++;

            if (button.targetGraphic == null)
                button.targetGraphic = button.GetComponent<Graphic>();

            ColorBlock colors = button.colors;
            colors.fadeDuration = 0.18f;
            button.colors = colors;
            if (button.transition == Selectable.Transition.None)
                button.transition = Selectable.Transition.ColorTint;

            // PR #29 adds its own richer hover/press component. Reuse it when
            // that version is present rather than stacking two scale controllers.
            Component existingHover = button.GetComponent("LastGiftButtonHover");
            if (existingHover != null)
            {
                MethodInfo playEntrance = existingHover.GetType().GetMethod(
                    "PlayEntrance",
                    BindingFlags.Instance | BindingFlags.Public,
                    null,
                    new[] { typeof(float), typeof(float) },
                    null);

                if (playEntrance != null)
                {
                    CanvasGroup existingGroup = button.GetComponent<CanvasGroup>();
                    bool alreadyRevealing = existingGroup != null
                        && existingGroup.alpha < 0.98f
                        && !existingGroup.interactable;

                    if (!alreadyRevealing)
                        playEntrance.Invoke(existingHover, new object[] { delay, ButtonDuration });
                    return;
                }

                // The main branch's earlier hover-only component is superseded by
                // the shared handler so press feedback and stagger are consistent.
                Vector3 originalScale = button.transform.localScale;
                FieldInfo scaleField = existingHover.GetType().GetField(
                    "baseScale", BindingFlags.Instance | BindingFlags.NonPublic);
                if (scaleField != null && scaleField.FieldType == typeof(Vector3))
                    originalScale = (Vector3)scaleField.GetValue(existingHover);

                Behaviour legacyBehaviour = existingHover as Behaviour;
                if (legacyBehaviour != null)
                    legacyBehaviour.enabled = false;

                LastGiftGlobalButtonMotion motion = button.GetComponent<LastGiftGlobalButtonMotion>();
                if (motion == null)
                    motion = button.gameObject.AddComponent<LastGiftGlobalButtonMotion>();
                motion.PlayEntrance(originalScale, delay, ButtonDuration);
                return;
            }

            LastGiftGlobalButtonMotion newMotion = button.GetComponent<LastGiftGlobalButtonMotion>();
            if (newMotion == null)
                newMotion = button.gameObject.AddComponent<LastGiftGlobalButtonMotion>();
            newMotion.PlayEntrance(button.transform.localScale, delay, ButtonDuration);
        }

        /// <summary>Explicitly marks a short text element as a screen heading.</summary>
        public void RegisterHeading(Text label)
        {
            AttachHeading(label, true);
        }

        private void AttachHeading(Text label)
        {
            AttachHeading(label, false);
        }

        private void AttachHeading(Text label, bool force)
        {
            if (label == null || !label.gameObject.activeInHierarchy
                || string.IsNullOrWhiteSpace(label.text))
                return;

            string headingText = label.text.Trim();
            if (!force && (label.fontSize < 30 || headingText.Length > 54
                || headingText.IndexOf('\n') >= 0))
                return;

            // PR #29 already animates the main-menu heading. The intro has its own
            // story-timed title reveal, so automatic discovery must not compete with either.
            if (!force && (label.GetComponentInParent<LastGiftScreenAnimator>() != null
                || label.GetComponentInParent<LastGiftIntroController>() != null))
                return;

            // Button captions should follow the button's own entrance, not a second title animation.
            if (label.GetComponentInParent<Button>() != null)
                return;

            int instanceId = label.GetInstanceID();
            if (!animatedHeadings.Add(instanceId))
                return;

            CanvasGroup group = label.GetComponent<CanvasGroup>();
            if (group == null)
                group = label.gameObject.AddComponent<CanvasGroup>();

            HeadingMotion motion = new HeadingMotion
            {
                Rect = label.rectTransform,
                Group = group,
                BasePosition = label.rectTransform.anchoredPosition,
                BaseScale = label.rectTransform.localScale,
                Elapsed = 0f,
                Revealed = false,
                Phase = (float)(instanceId % 1000) * 0.013f
            };

            group.alpha = 0f;
            label.rectTransform.localScale = motion.BaseScale * 0.94f;
            headingMotions.Add(motion);
        }

        private void AnimateHeadings(float deltaTime)
        {
            for (int i = headingMotions.Count - 1; i >= 0; i--)
            {
                HeadingMotion motion = headingMotions[i];
                if (motion.Rect == null || motion.Group == null)
                {
                    headingMotions.RemoveAt(i);
                    continue;
                }

                if (!motion.Revealed)
                {
                    motion.Elapsed += deltaTime;
                    float progress = Mathf.Clamp01(motion.Elapsed / HeadingDuration);
                    float eased = 1f - Mathf.Pow(1f - progress, 3f);
                    motion.Group.alpha = eased;
                    motion.Rect.localScale = Vector3.Lerp(
                        motion.BaseScale * 0.94f, motion.BaseScale, eased);

                    if (progress >= 1f)
                    {
                        motion.Group.alpha = 1f;
                        motion.Rect.localScale = motion.BaseScale;
                        motion.Revealed = true;
                    }
                }
                else
                {
                    float bob = Mathf.Sin(Time.unscaledTime * 0.78f + motion.Phase) * 1.15f;
                    motion.Rect.anchoredPosition = motion.BasePosition + Vector2.up * bob;
                }
            }
        }

        private CanvasGroup GetScreenGroup()
        {
            if (screenGroup == null)
                screenGroup = GetOrAddCanvasGroup(gameObject);
            return screenGroup;
        }

        private static CanvasGroup GetOrAddCanvasGroup(GameObject target)
        {
            CanvasGroup group = target.GetComponent<CanvasGroup>();
            return group != null ? group : target.AddComponent<CanvasGroup>();
        }
    }
}