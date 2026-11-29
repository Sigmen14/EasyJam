using UnityEngine;

namespace TheLastGift.UI
{
    /// <summary>
    /// Serialized reference map for the editable scene composition. The visible shop,
    /// UI preview, cat rig and story placeholders live in the scene, not in runtime code.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LastGiftSceneHierarchy : MonoBehaviour
    {
        [Header("Игровые контроллеры")]
        [SerializeField] private LastGiftUIController uiController;
        [SerializeField] private OrderProgressionManager progressionManager;
        [SerializeField] private OrderProgressionUIAdapter progressionAdapter;
        [SerializeField] private LastGiftShopCatController shopCatController;
        [SerializeField] private LastGiftShopAtmosphere atmosphereController;
        [SerializeField] private LastGiftIntroController introController;
        [SerializeField] private LastGiftDialogueAnimator dialogueAnimator;

        [Header("Окружение магазина")]
        [SerializeField] private Transform shopEnvironmentRoot;
        [SerializeField] private Transform shopFrontRoot;
        [SerializeField] private Transform roofRoot;
        [SerializeField] private Transform counterRoot;
        [SerializeField] private Transform decorationsRoot;
        [SerializeField] private Transform fireplaceRoot;
        [SerializeField] private Transform garlandRoot;
        [SerializeField] private Transform snowRoot;

        [Header("Редактируемый интерфейс")]
        [SerializeField] private Canvas uiCanvas;
        [SerializeField] private RectTransform editorPreviewRoot;
        [SerializeField] private RectTransform mainMenuPanel;
        [SerializeField] private RectTransform gameplayPanel;
        [SerializeField] private RectTransform customerPanel;
        [SerializeField] private RectTransform dialoguePanel;
        [SerializeField] private RectTransform giftWrappingPanel;
        [SerializeField] private RectTransform qualityCheckPanel;
        [SerializeField] private RectTransform pauseMenuPanel;
        [SerializeField] private RectTransform settingsPanel;
        [SerializeField] private RectTransform endingPanel;
        [SerializeField] private RectTransform workshopPanel;

        [Header("Кот и сюжет")]
        [SerializeField] private Transform catRoot;
        [SerializeField] private Transform introRoot;
        [SerializeField] private Transform introShopRoot;
        [SerializeField] private Transform introCharactersRoot;
        [SerializeField] private Transform introSnowRoot;
        [SerializeField] private Transform introDialogueRoot;

        public Canvas UICanvas => uiCanvas;
        public LastGiftShopCatController ShopCat => shopCatController;
        public RectTransform EditorPreviewRoot => editorPreviewRoot;
        public LastGiftIntroController IntroController => introController;

        /// <summary>Hides only the static edit-time UI mockup after the runtime UI is built.</summary>
        public void HideEditorPreview()
        {
            if (editorPreviewRoot != null)
                editorPreviewRoot.gameObject.SetActive(false);
        }
    }
}
