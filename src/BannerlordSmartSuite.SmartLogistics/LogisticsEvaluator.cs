using System;

namespace BannerlordSmartSuite.SmartLogistics
{
    public static class LogisticsEvaluator
    {
        public static float EstimateFoodDays(float totalFood, float dailyConsumptionSigned)
        {
            // Positive or near-zero FoodChange means the party is gaining or breaking even on food.
            if (dailyConsumptionSigned >= -0.001f)
            {
                return float.PositiveInfinity;
            }

            return Math.Max(0f, totalFood) / (-dailyConsumptionSigned);
        }

        public static float ComputeWoundedPercent(int woundedMembers, int totalMembers)
        {
            if (totalMembers <= 0 || woundedMembers <= 0)
            {
                return 0f;
            }

            return Math.Min(100f, (woundedMembers / (float)totalMembers) * 100f);
        }

        public static float EstimateWageRunwayDays(int currentGold, float netDailyGoldChange)
        {
            if (netDailyGoldChange >= -0.01f)
            {
                return float.PositiveInfinity;
            }

            return Math.Max(0, currentGold) / (-netDailyGoldChange);
        }

        public static bool ShouldFireAlert(double currentDay, double lastAlertDay, int cooldownDays)
        {
            if (cooldownDays <= 0)
            {
                return true;
            }

            return lastAlertDay < 0.0 || (currentDay - lastAlertDay) >= cooldownDays;
        }
    }
}
