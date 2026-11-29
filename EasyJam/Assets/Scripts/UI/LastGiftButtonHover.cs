using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TheLastGift.UI
{
    /// <summary>
    /// Adds smooth hover, press and staggered entrance animations to runtime UI buttons.
    /// Uses unscaled time so the feedback remains responsive while the game is paused.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Button))]
    public sealed class LastGiftButtonHover : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler,
        IPointerDownHandler, IPointerUpHandler, ISubmitHandler
    {
        [SerializeField, Range(1.01f, 1.15f)]
        private float hoverScale = 1.055f;

        [SerializeField, Range(4f, 30f)]
        private float animationSharpness = 28f;

        [SerializeField, Range(0.85f, 0.99f)]
        private float pressedScale = 0.95f;

        private Vector3 baseScale;
        private bool pointerInside;
        private bool selected;
        private bool pressed;
        private float entranceScale = 1f;
        private CanvasGroup entranceGroup;
        private Coroutine entranceRoutine;
        private Coroutine submitRoutine;

        private void Awake()
        {
            baseScale = transform.localScale;
            entranceGroup = GetComponent<CanvasGroup>();
        }

        private void OnEnable()
        {
            pointerInside = false;
            selected = false;
            pressed = false;

            if (baseScale == Vector3.zero)
                baseScale = transform.localScale;
        }

        private void OnDisable()
        {
            pointerInside = false;
            selected = false;
            pressed = false;
            entranceScale = 1f;
            transform.localScale = baseScale;

            // A disabled menu button must not keep submit feedback running.
            if (submitRoutine != null)
            {
                StopCoroutine(submitRoutine);
                submitRoutine = null;
            }

            if (entranceGroup != null)
            {
                entranceGroup.alpha = 1f;
                entranceGroup.interactable = true;
                entranceGroup.blocksRaycasts = true;
            }
        }

        private void Update()
        {
            float hoverMultiplier = pointerInside || selected ? hoverScale : 1f;
            float pressMultiplier = pressed ? pressedScale : 1f;
            Vector3 targetScale = baseScale * hoverMultiplier * pressMultiplier * entranceScale;
            float blend = 1f - Mathf.Exp(-animationSharpness * Time.unscaledDeltaTime);
            transform.localScale = Vector3.Lerp(transform.localScale, targetScale, blend);
        }

        /// <summary>
        /// Fades and settles a button after the menu is built.
        /// Interaction is enabled only when the entrance has finished.
        /// </summary>
        public void PlayEntrance(float delay, float duration)
        {
            if (!isActiveAndEnabled)
                return;

            if (entranceRoutine != null)
                StopCoroutine(entranceRoutine);

            if (entranceGroup == null)
                entranceGroup = gameObject.AddComponent<CanvasGroup>();

            entranceGroup.alpha = 0f;
            entranceGroup.interactable = false;
            entranceGroup.blocksRaycasts = false;
            entranceScale = 0.9f;
            pressed = false;
            entranceRoutine = StartCoroutine(AnimateEntrance(
                Mathf.Max(0f, delay), Mathf.Max(0.05f, duration)));
        }

        private IEnumerator AnimateEntrance(float delay, float duration)
        {
            float wait = 0f;
            while (wait < delay)
            {
                wait += Time.unscaledDeltaTime;
                yield return null;
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);
                float eased = 1f - Mathf.Pow(1f - progress, 3f);
                entranceGroup.alpha = eased;
                entranceScale = Mathf.Lerp(0.9f, 1f, eased);
                yield return null;
            }

            entranceGroup.alpha = 1f;
            entranceGroup.interactable = true;
            entranceGroup.blocksRaycasts = true;
            entranceScale = 1f;
            entranceRoutine = null;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            pointerInside = true;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            pointerInside = false;
            pressed = false;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            pressed = true;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            pressed = false;
        }

        public void OnSelect(BaseEventData eventData)
        {
            selected = true;
        }

        public void OnDeselect(BaseEventData eventData)
        {
            selected = false;
            pressed = false;
        }

        public void OnSubmit(BaseEventData eventData)
        {
            // EventSystem callbacks can arrive while a screen is being switched
            // and this button is already inactive.
            if (!isActiveAndEnabled)
                return;

            if (submitRoutine != null)
            {
                StopCoroutine(submitRoutine);
                submitRoutine = null;
            }

            submitRoutine = StartCoroutine(AnimateSubmitPress());
        }

        private IEnumerator AnimateSubmitPress()
        {
            pressed = true;
            yield return new WaitForSecondsRealtime(0.07f);
            pressed = false;
            submitRoutine = null;
        }

        public static void Attach(Button button)
        {
            if (button == null)
                return;

            if (button.GetComponent<LastGiftButtonHover>() == null)
                button.gameObject.AddComponent<LastGiftButtonHover>();
        }
    }
}
