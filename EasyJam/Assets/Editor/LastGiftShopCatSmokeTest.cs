#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastGift.UI
{
    /// <summary>
    /// Lightweight editor smoke test for the procedural shop-cat rig and its public state hooks.
    /// Run from Tools > The Last Gift > Run Shop Cat Smoke Test.
    /// </summary>
    public static class LastGiftShopCatSmokeTest
    {
        [MenuItem("Tools/The Last Gift/Run Shop Cat Smoke Test")]
        public static void Run()
        {
            GameObject canvasObject = null;
            GameObject catObject = null;
            GameObject firstScreen = null;
            GameObject secondScreen = null;

            try
            {
                canvasObject = new GameObject(
                    "Shop Cat Smoke Test Canvas",
                    typeof(RectTransform),
                    typeof(Canvas),
                    typeof(CanvasScaler),
                    typeof(GraphicRaycaster));

                Canvas canvas = canvasObject.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;

                firstScreen = CreateScreen(canvas.transform, "Cat Test Screen A");
                secondScreen = CreateScreen(canvas.transform, "Cat Test Screen B");

                catObject = new GameObject(
                    "Shop Cat Smoke Test",
                    typeof(RectTransform));
                LastGiftShopCatController cat = catObject.AddComponent<LastGiftShopCatController>();
                cat.Initialize();

                Assert(cat.IsInitialized, "Cat rig initializes.");
                Assert(cat.transform.childCount >= 10, "Cat rig contains layered body parts.");

                cat.SetScreenRoot(firstScreen.transform, "Игровой экран");
                Transform originalInstance = cat.transform;
                Assert(cat.transform.parent == firstScreen.transform, "Cat is parented to the first screen.");

                cat.SetScreenRoot(secondScreen.transform, "Настройки");
                Assert(cat.transform == originalInstance, "Screen rebuild reuses the same cat instance.");
                Assert(cat.transform.parent == secondScreen.transform, "Cat follows the replacement screen.");

                cat.ReactToCustomerArrival();
                Assert(cat.CurrentAnimation == "Alert", "Customer arrival selects alert animation.");

                cat.ReactToCompletedOrder(false);
                Assert(cat.CurrentAnimation == "Interested", "Regular order selects interested animation.");

                cat.ReactToCompletedOrder(true);
                Assert(cat.CurrentAnimation == "Happy", "Great order selects happy animation.");

                cat.SetEndingPresentation(true, canvas.transform);
                Assert(cat.CurrentAnimation == "Sleeping", "Good ending selects the sleeping animation.");
                RectTransform endingCatRect = cat.GetComponent<RectTransform>();
                Assert(Vector2.Distance(endingCatRect.anchorMin, new Vector2(0.92f, 0.145f)) < 0.001f,
                    "Good-ending cat stays close to the fireplace.");

                cat.SetEndingPresentation(false, canvas.transform);
                Assert(cat.CurrentAnimation == "Washing", "Bad ending keeps the cat grooming beside the fireplace.");
                Assert(Vector2.Distance(endingCatRect.anchorMin, new Vector2(0.92f, 0.15f)) < 0.001f,
                    "Bad-ending cat stays close to the fireplace.");
                CanvasGroup badEndingGroup = cat.GetComponent<CanvasGroup>();
                Assert(Mathf.Approximately(badEndingGroup.alpha, 1f),
                    "Bad-ending cat remains fully visible.");

                cat.RestoreToShop(secondScreen.transform, "Настройки");
                Assert(cat.CurrentAnimation == "Sitting", "Cat can be restored to the shop.");

                Debug.Log("[LastGiftShopCatSmokeTest] All shop-cat smoke checks passed.");
            }
            catch (System.Exception exception)
            {
                Debug.LogError("[LastGiftShopCatSmokeTest] " + exception);
                throw;
            }
            finally
            {
                if (canvasObject != null)
                    Object.DestroyImmediate(canvasObject);
                if (catObject != null)
                    Object.DestroyImmediate(catObject);
                if (firstScreen != null)
                    Object.DestroyImmediate(firstScreen);
                if (secondScreen != null)
                    Object.DestroyImmediate(secondScreen);
            }
        }

        private static GameObject CreateScreen(Transform parent, string name)
        {
            GameObject screen = new GameObject(name, typeof(RectTransform));
            screen.transform.SetParent(parent, false);
            RectTransform rect = screen.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return screen;
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition)
                throw new System.InvalidOperationException(message);

            Debug.Log("[LastGiftShopCatSmokeTest] PASS: " + message);
        }
    }
}
#endif
