#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Verifies the two-outcome campaign evaluation and that a replay clears all
/// new campaign statistics on the existing progression manager.
/// Run from Tools/The Last Gift/Run Campaign Ending Smoke Test.
/// </summary>
public static class CampaignEndingSmokeTest
{
    private const string CampaignAssetPath = "Assets/Resources/StoryCampaign.asset";

    [MenuItem("Tools/The Last Gift/Run Campaign Ending Smoke Test")]
    private static void Run()
    {
        List<string> report = new List<string>();
        CampaignEndingThresholds thresholds = new CampaignEndingThresholds();

        try
        {
            Require(Enum.GetValues(typeof(CampaignEnding)).Length == 2,
                "The game must expose exactly two narrative outcomes.");

            // This run includes a single disappointed customer, one low-quality
            // wrapping, and two corrected packing attempts. It still qualifies.
            GameSummaryData goodWithMistakes = new GameSummaryData(
                0, 3, 0, 0, 2, 1,
                4, 5, 2, 1, 2, 1, 3, 2, 6, 1);
            Require(CampaignEndingEvaluator.Evaluate(goodWithMistakes, 4, thresholds)
                    == CampaignEnding.Good,
                "Three of four campaign orders and a few correctable mistakes should keep the good ending available.");
            report.Add("Good ending: 3/4 campaign orders, 2/3 happy customers and two retries: OK");

            GameSummaryData fullGoodRun = new GameSummaryData(
                25, 4, 500, 20, 3, 1,
                4, 6, 2, 1, 3, 1, 4, 3, 10, 2);
            Require(CampaignEndingEvaluator.Evaluate(fullGoodRun, 4, thresholds)
                    == CampaignEnding.Good,
                "The full scarf campaign should qualify when the final customer is satisfied.");
            report.Add("Good ending: complete four-order scarf campaign: OK");

            // A large balance must not conceal low reputation, unhappy customers,
            // failed packing and poor quality.
            GameSummaryData badWithCoins = new GameSummaryData(
                99999, 1, 99999, 0, 0, 1,
                3, 3, 2, 3, 1, 2, 3, 0, 0, 0);
            Require(CampaignEndingEvaluator.Evaluate(badWithCoins, 3, thresholds)
                    == CampaignEnding.Bad,
                "Coins must not turn a poorly managed shop into a good ending.");
            report.Add("Bad ending: high coins cannot override low reputation and unhappy customers: OK");

            Require(CampaignEndingEvaluator.Evaluate(null, 3, thresholds) == CampaignEnding.Bad,
                "Missing campaign statistics must fail safely.");
            report.Add("Missing/invalid campaign result safely resolves to one of the two endings: OK");

            OrderCampaignDefinition campaign =
                AssetDatabase.LoadAssetAtPath<OrderCampaignDefinition>(CampaignAssetPath);
            Require(campaign != null, "StoryCampaign was not found at " + CampaignAssetPath);

            GameObject testObject = new GameObject("CampaignEndingSmokeTest_Temporary");
            testObject.hideFlags = HideFlags.HideAndDontSave;
            try
            {
                OrderProgressionManager manager = testObject.AddComponent<OrderProgressionManager>();
                manager.ConfigureCampaign(campaign);
                int gameCompletedEvents = 0;
                manager.GameCompleted += summary => gameCompletedEvents++;

                manager.StartGame();
                Require(manager.CurrentOrder != null, "The campaign did not start its first order.");
                Require(manager.CountCampaignOrders(false) == 3,
                    "The compact story campaign should have three ordinary orders.");
                Require(manager.CountCampaignOrders(true) == 4,
                    "The compact story campaign should reserve the fourth scarf order.");

                int giftCount = manager.CurrentOrder.GiftNames == null
                    ? 0 : manager.CurrentOrder.GiftNames.Count;
                manager.CompleteCurrentOrder(
                    new PackingResult(true, true, giftCount, giftCount),
                    true, true, 2);
                Require(manager.TotalOrdersAttempted == 1
                    && manager.TotalOrdersCompleted == 1
                    && manager.TotalSatisfiedCustomers == 1
                    && manager.TotalQualityChecksPassed == 1,
                    "Progression did not record the first successful quality-checked order.");

                manager.ReturnToMenu();
                Require(manager.TotalOrdersAttempted == 0
                    && manager.TotalOrdersCompleted == 0
                    && manager.TotalFailedOrderAttempts == 0
                    && manager.TotalPoorlyExecutedOrders == 0
                    && manager.TotalSatisfiedCustomers == 0
                    && manager.TotalDissatisfiedCustomers == 0
                    && manager.TotalQualityChecksCompleted == 0
                    && manager.TotalQualityChecksPassed == 0
                    && manager.TotalQualityScore == 0
                    && manager.TotalPerfectQualityChecks == 0
                    && manager.TotalReputationEarned == 0,
                    "Returning to the menu retained statistics from the previous run.");

                manager.StartGame();
                Require(manager.TotalOrdersAttempted == 0
                    && manager.TotalOrdersCompleted == 0
                    && manager.TotalSatisfiedCustomers == 0
                    && manager.TotalReputationEarned == 0,
                    "A new game inherited the previous campaign result.");
                report.Add("Replay: reputation, customer, failed-order and quality counters reset: OK");

                // Simulate the full shipped four-order campaign with strong wrapping
                // and quality results. This uses the real ScriptableObject campaign data.
                GameSummaryData fullCampaignSummary = null;
                manager.GameCompleted += summary => fullCampaignSummary = summary;
                for (int i = 0; i < 4; i++)
                {
                    GiftOrderDefinition order = manager.CurrentOrder;
                    Require(order != null, "The real campaign ended before all four orders were simulated.");
                    int count = order.GiftNames == null ? 0 : order.GiftNames.Count;
                    manager.CompleteCurrentOrder(
                        new PackingResult(true, true, count, count), true, true, 4);
                    manager.ContinueAfterResult();
                }
                Require(manager.IsCompleted && fullCampaignSummary != null,
                    "The high-quality run did not complete the real campaign.");
                Require(fullCampaignSummary.OrdersCompleted == 4
                    && fullCampaignSummary.SatisfiedCustomers == 4
                    && fullCampaignSummary.ReputationEarned >= 2,
                    "The full-campaign summary omitted the real order, customer or reputation results.");
                Require(CampaignEndingEvaluator.Evaluate(fullCampaignSummary, 4, thresholds)
                    == CampaignEnding.Good,
                    "The strong full campaign should select the good ending.");
                report.Add("Real StoryCampaign assets: four successful orders resolve to the good ending: OK");

                manager.ReturnToMenu();
                manager.StartGame();
                for (int i = 0; i < 3; i++)
                {
                    GiftOrderDefinition order = manager.CurrentOrder;
                    Require(order != null && !order.IsStoryFinaleOrder,
                        "The scarf finale was offered before the three regular orders were evaluated.");
                    int count = order.GiftNames == null ? 0 : order.GiftNames.Count;
                    manager.CompleteCurrentOrder(
                        new PackingResult(true, true, count, count), false, false, 0);
                    if (i < 2)
                        manager.ContinueAfterResult();
                }

                GameSummaryData earlyBadSummary = manager.CreateCurrentSummary();
                Require(earlyBadSummary.OrdersCompleted == 3
                    && earlyBadSummary.DissatisfiedCustomers == 3
                    && earlyBadSummary.PoorlyExecutedOrders == 3,
                    "The low-quality run did not preserve the dissatisfied-customer statistics.");
                Require(CampaignEndingEvaluator.Evaluate(earlyBadSummary, 4, thresholds)
                    == CampaignEnding.Bad,
                    "The low-quality regular orders should select the bad ending before the scarf finale.");
                Require(manager.CurrentOrder != null && !manager.CurrentOrder.IsStoryFinaleOrder,
                    "The scarf order became active before the early bad-ending decision.");
                report.Add("Real StoryCampaign assets: three poor regular orders fail the gate before Misha's scarf: OK");

                manager.ReturnToMenu();
                manager.StartGame();
                int earlyFinishEvents = 0;
                int earlyDayFinishEvents = 0;
                manager.GameCompleted += summary => earlyFinishEvents++;
                manager.DayCompleted += summary => earlyDayFinishEvents++;
                Require(manager.FinishCampaignEarly(), "The campaign could not end before the scarf order.");
                Require(!manager.FinishCampaignEarly(), "The early ending could be triggered more than once.");
                Require(earlyFinishEvents == 1 && earlyDayFinishEvents == 1 && manager.IsCompleted,
                    "Early completion must raise DayCompleted and GameCompleted exactly once.");
                report.Add("Bad-ending gate: early completion is idempotent and uses GameCompleted: OK");

                manager.ReturnToMenu();
                manager.StartGame();
                Require(manager.CurrentOrder != null && manager.TotalOrdersAttempted == 0,
                    "Starting again after the early ending did not restore a clean campaign.");
                report.Add("Replay after early/bad ending: clean campaign can start again: OK");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(testObject);
            }

            report.Insert(0, "PASSED");
            Debug.Log("[Campaign Ending Smoke Test]\n" + string.Join("\n", report));
            EditorUtility.DisplayDialog("Campaign Ending Smoke Test",
                string.Join("\n", report), "OK");
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            Debug.LogError("[Campaign Ending Smoke Test] FAILED: " + exception.Message);
            EditorUtility.DisplayDialog("Campaign Ending Smoke Test",
                "FAILED\n\n" + exception.Message, "OK");
        }
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
#endif
