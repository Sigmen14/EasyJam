using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TheLastGift.UI
{
    /// <summary>
    /// One reusable interaction animator automatically attached to runtime UI buttons.
    /// The Button and its listeners remain untouched; only presentation is animated.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Button))]
    public sealed class LastGiftGlobalButtonMotion : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler,
        ISelectHandler, IDeselectHandler, ISubmitHandler
    {
        [SerializeField, Range(1.01f, 1.12f)]
        private float hoverScale = 1.045f;

        [SerializeField, Range(0.88f, 0.99f)]
        private float pressedScale = 0.955f;

        [SerializeField, Range(8f, 30f)]
        private float animationSharpness = 28f;

        private Button button;
        private CanvasGroup canvasGroup;
        private Vector3 baseScale = Vector3.one;
        private bool pointerInside;
        private bool pointerPressed;
        private bool selected;
        private bool submitPressed;
        private float entranceDelay;
        private float entranceDuration = 0.23f;
        private float entranceElapsed;
        private float entranceScale = 0.9f;
        private bool entranceStarted;
        private bool entranceComplete;
        private float originalAlpha = 1f;
        private bool originalInteractable = true;
        private bool originalBlocksRaycasts = true;
        private Coroutine submitRoutine;

        private void Awake()
        {
            button = GetComponent<Button>();
            baseScale = transform.localScale;
            canvasGroup = GetComponent<CanvasGroup>();
            if (canvasGroup == null)
                canvasGroup = gameObject.AddComponent<CanvasGroup>();
        }

        /// <summary>Starts a single staggered reveal using an explicit unscaled-time baseline.</summary>
        public void PlayEntrance(Vector3 referenceScale, float delay, float duration)
        {
            if (button == null)
                button = GetComponent<Button>();

            if (canvasGroup == null)
            {
                canvasGroup = GetComponent<CanvasGroup>();
                if (canvasGroup == null)
                    canvasGroup = gameObject.AddComponent<CanvasGroup>();
            }

            baseScale = referenceScale == Vector3.zero ? Vector3.one : referenceScale;
            entranceDelay = Mathf.Max(0f, delay);
            entranceDuration = Mathf.Max(0.08f, duration);
            entranceElapsed = 0f;
            entranceScale = 0.9f;
            entranceStarted = false;
            entranceComplete = false;

            originalAlpha = canvasGroup.alpha;
            originalInteractable = canvasGroup.interactable;
            originalBlocksRaycasts = canvasGroup.blocksRaycasts;
            canvasGroup.alpha = 0f;
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
        }

        private void Update()
        {
            if (button == null || canvasGroup == null)
                return;

            if (!entranceComplete)
                UpdateEntrance(Time.unscaledDeltaTime);

            float multiplier = pointerPressed || submitPressed
                ? pressedScale
                : pointerInside || selected ? hoverScale : 1f;
            Vector3 targetScale = baseScale * multiplier * entranceScale;
            float blend = 1f - Mathf.Exp(-animationSharpness * Time.unscaledDeltaTime);
            transform.localScale = Vector3.Lerp(transform.localScale, targetScale, blend);
        }

        private void UpdateEntrance(float deltaTime)
        {
            entranceElapsed += deltaTime;
            if (entranceElapsed < entranceDelay)
                return;

            entranceStarted = true;
            float progress = Mathf.Clamp01(
                (entranceElapsed - entranceDelay) / entranceDuration);
            float eased = 1f - Mathf.Pow(1f - progress, 3f);

            canvasGroup.alpha = Mathf.Lerp(0f, originalAlpha, eased);
            entranceScale = Mathf.Lerp(0.9f, 1f, eased);

            if (progress < 1f)
                return;

            entranceComplete = true;
            entranceScale = 1f;
            canvasGroup.alpha = originalAlpha;
            canvasGroup.interactable = originalInteractable && button.interactable;
            canvasGroup.blocksRaycasts = originalBlocksRaycasts;
        }

        private void OnDisable()
        {
            pointerInside = false;
            pointerPressed = false;
            selected = false;
            submitPressed = false;

            if (submitRoutine != null)
            {
                StopCoroutine(submitRoutine);
                submitRoutine = null;
            }

            if (baseScale != Vector3.zero)
                transform.localScale = baseScale;

            if (canvasGroup != null)
            {
                canvasGroup.alpha = originalAlpha;
                canvasGroup.interactable = originalInteractable;
                canvasGroup.blocksRaycasts = originalBlocksRaycasts;
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            pointerInside = true;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            pointerInside = false;
            pointerPressed = false;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            pointerPressed = true;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            pointerPressed = false;
        }

        public void OnSelect(BaseEventData eventData)
        {
            selected = true;
        }

        public void OnDeselect(BaseEventData eventData)
        {
            selected = false;
            submitPressed = false;
        }

        public void OnSubmit(BaseEventData eventData)
        {
            if (submitRoutine != null)
                StopCoroutine(submitRoutine);
            submitRoutine = StartCoroutine(SubmitFeedback());
        }

        private IEnumerator SubmitFeedback()
        {
            submitPressed = true;
            yield return new WaitForSecondsRealtime(0.07f);
            submitPressed = false;
            submitRoutine = null;
        }
    }
}