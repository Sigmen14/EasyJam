using UnityEngine;

namespace TheLastGift.UI
{
    /// <summary>
    /// Keeps scene-only visual mockups available for editing without rendering them
    /// over the live game. The Canvas component stays on the same active GameObject,
    /// so every preview object remains in the Hierarchy and editable in the Inspector.
    /// </summary>
    [ExecuteAlways]
    [DefaultExecutionOrder(-32000)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Canvas))]
    public sealed class LastGiftEditorPreviewCanvas : MonoBehaviour
    {
        private Canvas previewCanvas;

        // Runs after the first scene is loaded but before Start/first-frame rendering.
        // This also covers Play Mode sessions where Unity skips a domain or scene reload.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void HidePreviewCanvasesAfterSceneLoad()
        {
            if (!Application.isPlaying)
                return;

            LastGiftEditorPreviewCanvas[] previews =
                Resources.FindObjectsOfTypeAll<LastGiftEditorPreviewCanvas>();

            for (int i = 0; i < previews.Length; i++)
            {
                LastGiftEditorPreviewCanvas preview = previews[i];
                if (preview == null
                    || !preview.gameObject.scene.IsValid()
                    || !preview.gameObject.scene.isLoaded)
                    continue;

                preview.ApplyPlayModeVisibility();
            }
        }

        private void OnEnable()
        {
            ApplyPlayModeVisibility();
        }

        private void Awake()
        {
            ApplyPlayModeVisibility();
        }

        private void Start()
        {
            ApplyPlayModeVisibility();
        }

        private void OnValidate()
        {
            ApplyPlayModeVisibility();
        }

        private void Update()
        {
            // Keep the runtime Canvas hidden if another component tries to re-enable it.
            // In Edit Mode this restores the preview after leaving Play Mode.
            ApplyPlayModeVisibility();
        }

        private void ApplyPlayModeVisibility()
        {
            if (previewCanvas == null)
                previewCanvas = GetComponent<Canvas>();

            if (previewCanvas == null)
                return;

            bool shouldRender = !Application.isPlaying;
            if (previewCanvas.enabled != shouldRender)
                previewCanvas.enabled = shouldRender;
        }
    }
}