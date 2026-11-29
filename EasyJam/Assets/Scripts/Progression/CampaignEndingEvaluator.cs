using System;
using UnityEngine;

/// <summary>Exactly two campaign outcomes; the evaluator never creates a neutral ending.</summary>
public enum CampaignEnding
{
    Good,
    Bad
}

/// <summary>
/// Designer-tunable thresholds for the short Christmas Eve campaign. The defaults
/// allow one disappointed customer and two corrected packing attempts while still
/// requiring meaningful reputation and consistent wrapping quality.
/// </summary>
[Serializable]
public sealed class CampaignEndingThresholds
{
    [Min(0)] public int MinimumReputation = 2;
    [Range(0f, 1f)] public float MinimumCustomerSatisfactionRatio = 0.66f;
    [Range(0f, 1f)] public float MinimumOrderCompletionRatio = 0.75f;
    [Range(0f, 1f)] public float MinimumAttemptSuccessRatio = 0.60f;
    [Range(0f, 1f)] public float MinimumQualityCheckSuccessRatio = 0.50f;
    [Min(0)] public int MaximumPoorlyExecutedOrders = 1;
    [Min(0)] public int MaximumFailedOrderAttempts = 2;
}

/// <summary>Calculates an ending from existing progression statistics, never from coins alone.</summary>
public static class CampaignEndingEvaluator
{
    public static CampaignEnding Evaluate(
        GameSummaryData summary,
        int expectedOrders,
        CampaignEndingThresholds thresholds)
    {
        if (summary == null || thresholds == null || expectedOrders <= 0)
            return CampaignEnding.Bad;

        int customersEvaluated = summary.SatisfiedCustomers + summary.DissatisfiedCustomers;
        float satisfactionRatio = customersEvaluated > 0
            ? summary.SatisfiedCustomers / (float)customersEvaluated
            : 0f;
        float orderCompletionRatio = summary.OrdersCompleted / (float)expectedOrders;
        float attemptSuccessRatio = summary.OrdersAttempted > 0
            ? summary.OrdersCompleted / (float)summary.OrdersAttempted
            : 0f;
        float qualitySuccessRatio = summary.QualityChecksCompleted > 0
            ? summary.QualityChecksPassed / (float)summary.QualityChecksCompleted
            : 1f;

        bool reputationEnough = summary.ReputationEarned >= Mathf.Max(0, thresholds.MinimumReputation);
        bool customersMostlySatisfied = customersEvaluated > 0
            && satisfactionRatio >= Mathf.Clamp01(thresholds.MinimumCustomerSatisfactionRatio);
        bool enoughOrdersCompleted = orderCompletionRatio
            >= Mathf.Clamp01(thresholds.MinimumOrderCompletionRatio);
        bool packingAttemptsUnderControl = summary.FailedOrderAttempts
            <= Mathf.Max(0, thresholds.MaximumFailedOrderAttempts)
            && attemptSuccessRatio >= Mathf.Clamp01(thresholds.MinimumAttemptSuccessRatio);
        bool executionQualityEnough = summary.PoorlyExecutedOrders
            <= Mathf.Max(0, thresholds.MaximumPoorlyExecutedOrders)
            && qualitySuccessRatio >= Mathf.Clamp01(thresholds.MinimumQualityCheckSuccessRatio);

        return reputationEnough && customersMostlySatisfied && enoughOrdersCompleted
            && packingAttemptsUnderControl && executionQualityEnough
            ? CampaignEnding.Good
            : CampaignEnding.Bad;
    }
}
