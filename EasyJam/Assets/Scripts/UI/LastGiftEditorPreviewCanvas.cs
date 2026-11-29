using UnityEngine;

namespace TheLastGift.UI
{
    /// <summary>
    /// Keeps scene-only visual mockups available for editing without rendering them
    /// over the live game. The Canvas component stays on the same active GameObject,
    /// so every preview object remains in the Hierarchy and editable in the Inspector.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Canvas))]
    public sealed class LastGiftEditorPreviewCanvas : MonoBehaviour
    {
        private Canvas previewCanvas;

        private void OnEnable()
        {
            ApplyPlayModeVisibility();
        }

        private void Awake()
        {
            ApplyPlayModeVisibility();
        }

        private void OnValidate()
        {
            ApplyPlayModeVisibility();
        }

        private void Update()
        {
            // Also covers Enter Play Mode configurations without a domain reload.
            ApplyPlayModeVisibility();
        }

        private void ApplyPlayModeVisibility()
        {
            if (previewCanvas == null)
                previewCanvas = GetComponent<Canvas>();

            bool shouldRender = !Application.isPlaying;
            if (previewCanvas != null && previewCanvas.enabled != shouldRender)
                previewCanvas.enabled = shouldRender;
        }
    }
}
