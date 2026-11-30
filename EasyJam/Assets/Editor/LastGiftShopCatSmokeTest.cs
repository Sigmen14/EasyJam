#if UNITY_EDITOR
using System;
using System.Reflection;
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
                Assert(cat.HasMischiefDecorations, "All three decorative props are built on the existing cat rig.");

                cat.SetScreenRoot(firstScreen.transform, "Главное меню");
                RectTransform sharedShopCatRect = cat.GetComponent<RectTransform>();
                Vector2 fireplaceAnchor = new Vector2(0.87f, 0.39f);
                Assert(Vector2.Distance(sharedShopCatRect.anchorMin, fireplaceAnchor) < 0.001f,
                    "The cat uses the fireplace position on the main menu.");

                cat.SetScreenRoot(firstScreen.transform, "Игровой экран");
                Assert(cat.CanPlayMischief, "Mischief is allowed on the safe shop gameplay screen.");
                Assert(Vector2.Distance(sharedShopCatRect.anchorMin, fireplaceAnchor) < 0.001f,
                    "The cat keeps exactly the same position when moving from menu to gameplay.");
                Transform originalInstance = cat.transform;
                Assert(cat.transform.parent == firstScreen.transform, "Cat is parented to the first screen.");

                cat.SetScreenRoot(secondScreen.transform, "Настройки");
                Assert(cat.transform == originalInstance, "Screen rebuild reuses the same cat instance.");
                Assert(cat.transform.parent == secondScreen.transform, "Cat follows the replacement screen.");
                Assert(!cat.CanPlayMischief, "Mischief is disabled on settings and other non-idle screens.");

                cat.SetScreenRoot(secondScreen.transform, "Сюжетный диалог");
                Assert(cat.CanPlayMischief, "Mischief is allowed during story dialogue.");
                RectTransform dialogueCatRect = cat.GetComponent<RectTransform>();
                Assert(Vector2.Distance(dialogueCatRect.anchorMin, fireplaceAnchor) < 0.001f,
                    "The cat keeps the same fireplace position when moving into story dialogue.");
                SetPrivateFloat(cat, "mischiefCooldown", 0f);
                SetPrivateFloat(cat, "idleTimer", 0f);
                InvokePrivate(cat, "UpdateIdleSchedule", 0f);
                Assert(cat.CurrentMischiefAction != "None",
                    "A playful interaction can start while the cat is visible beside the fireplace.");
                AdvanceMischief(cat);
                cat.SetScreenRoot(secondScreen.transform, "Игровой экран");
                cat.SetMischiefPaused(true);
                Assert(!cat.CanPlayMischief, "Mischief pauses while the 4x4 puzzle is open.");
                cat.SetMischiefPaused(false);
                Assert(cat.CanPlayMischief, "Mischief resumes after returning from the puzzle.");

                cat.ReactToCustomerArrival();
                Assert(cat.CurrentAnimation == "Alert", "Customer arrival selects alert animation.");

                cat.ReactToCompletedOrder(false);
                Assert(cat.CurrentAnimation == "Interested", "Regular order selects interested animation.");

                cat.ReactToCompletedOrder(true);
                Assert(cat.CurrentAnimation == "Happy", "Great order selects happy animation.");

                cat.SetEndingPresentation(true, canvas.transform);
                Assert(cat.CurrentAnimation == "Sleeping", "Good ending selects the sleeping animation.");

                cat.SetEndingPresentation(false, canvas.transform);
                Assert(cat.CurrentAnimation == "Quiet", "Bad ending API selects a calm animation.");
                RectTransform badEndingCatRect = cat.GetComponent<RectTransform>();
                CanvasGroup badEndingCatGroup = cat.GetComponent<CanvasGroup>();
                Assert(Vector2.Distance(badEndingCatRect.anchorMin, new Vector2(0.86f, 0.15f)) < 0.001f,
                    "The cat stays at its intended position in the bad ending.");
                Assert(Mathf.Approximately(badEndingCatGroup.alpha, 1f),
                    "The cat remains fully visible in the bad ending.");
                Assert(typeof(LastGiftShopCatController).GetMethod(
                    "UpdateBadEnding", BindingFlags.Instance | BindingFlags.NonPublic) == null,
                    "The old bad-ending walk-off and fade animation is no longer present.");

                cat.RestoreToShop(secondScreen.transform, "Игровой экран");
                Assert(cat.CurrentAnimation == "Sitting", "Cat can be restored to the shop.");

                // Force the real idle scheduler's cooldown to zero to verify that
                // an event can be selected without adding any player-facing trigger.
                SetPrivateFloat(cat, "mischiefCooldown", 0f);
                SetPrivateFloat(cat, "idleTimer", 0f);
                InvokePrivate(cat, "UpdateIdleSchedule", 0f);
                Assert(cat.CurrentMischiefAction != "None",
                    "The calm idle scheduler can randomly start a decorative interaction.");
                AdvanceMischief(cat);
                Assert(cat.CurrentMischiefAction == "None" && cat.CurrentAnimation == "Sitting",
                    "A randomly selected interaction returns the cat to its normal sitting state.");
                Assert(cat.AreMischiefDecorationsAtRest,
                    "Decorative ribbon, bow and ornament return to their original positions.");

                AssertMischiefActionLifecycle(cat, "StealRibbon");
                AssertMischiefActionLifecycle(cat, "ChaseBow");
                AssertMischiefActionLifecycle(cat, "TapOrnament");

                StartMischiefAction(cat, "StealRibbon");
                cat.ReactToCustomerArrival();
                Assert(cat.CurrentMischiefAction == "None" && cat.CurrentAnimation == "Alert",
                    "An existing customer reaction safely interrupts a mischief animation.");
                Assert(cat.AreMischiefDecorationsAtRest,
                    "Interrupting an interaction also restores every decorative prop.");

                StartMischiefAction(cat, "ChaseBow");
                cat.SetMischiefPaused(true);
                Assert(cat.CurrentMischiefAction == "None" && cat.AreMischiefDecorationsAtRest,
                    "Pausing the cat also cancels an interaction already in progress.");
                cat.SetMischiefPaused(false);

                cat.SetEndingPresentation(true, canvas.transform);
                Assert(!cat.CanPlayMischief, "Mischief is disabled during an ending presentation.");
                cat.RestoreToShop(secondScreen.transform, "Главное меню");
                Assert(cat.CanPlayMischief, "The idle interaction schedule is restored on the shop menu.");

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
                    UnityEngine.Object.DestroyImmediate(canvasObject);
                if (catObject != null)
                    UnityEngine.Object.DestroyImmediate(catObject);
                if (firstScreen != null)
                    UnityEngine.Object.DestroyImmediate(firstScreen);
                if (secondScreen != null)
                    UnityEngine.Object.DestroyImmediate(secondScreen);
            }
        }

        private static void AssertMischiefActionLifecycle(LastGiftShopCatController cat, string actionName)
        {
            StartMischiefAction(cat, actionName);
            Assert(cat.CurrentMischiefAction == actionName,
                actionName + " starts on the existing cat instance.");

            AdvanceMischief(cat);
            Assert(cat.CurrentMischiefAction == "None" && cat.CurrentAnimation == "Sitting",
                actionName + " completes and returns the cat to its normal state.");
            Assert(cat.AreMischiefDecorationsAtRest,
                actionName + " restores its prop to its original decorative position.");
        }

        private static void StartMischiefAction(LastGiftShopCatController cat, string actionName)
        {
            Type actionType = typeof(LastGiftShopCatController).GetNestedType(
                "MischiefAction", BindingFlags.NonPublic);
            MethodInfo start = typeof(LastGiftShopCatController).GetMethod(
                "StartMischief", BindingFlags.Instance | BindingFlags.NonPublic);
            if (actionType == null || start == null)
                throw new MissingMethodException("Mischief action hooks were not found.");

            object action = Enum.Parse(actionType, actionName);
            start.Invoke(cat, new[] { action });
        }

        private static void AdvanceMischief(LastGiftShopCatController cat)
        {
            MethodInfo updateMischief = typeof(LastGiftShopCatController).GetMethod(
                "UpdateMischief", BindingFlags.Instance | BindingFlags.NonPublic);
            MethodInfo updateRig = typeof(LastGiftShopCatController).GetMethod(
                "UpdateRig", BindingFlags.Instance | BindingFlags.NonPublic);
            if (updateMischief == null || updateRig == null)
                throw new MissingMethodException("Mischief update hooks were not found.");

            for (int frame = 0; frame < 50 && cat.CurrentMischiefAction != "None"; frame++)
            {
                updateMischief.Invoke(cat, new object[] { 0.2f });
                updateRig.Invoke(cat, new object[] { 0.2f });
            }
        }

        private static void SetPrivateFloat(object target, string fieldName, float value)
        {
            FieldInfo field = target.GetType().GetField(
                fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            if (field == null)
                throw new MissingFieldException(target.GetType().Name, fieldName);
            field.SetValue(target, value);
        }

        private static void InvokePrivate(object target, string methodName, float delta)
        {
            MethodInfo method = target.GetType().GetMethod(
                methodName, BindingFlags.Instance | BindingFlags.NonPublic);
            if (method == null)
                throw new MissingMethodException(target.GetType().Name, methodName);
            method.Invoke(target, new object[] { delta });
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
