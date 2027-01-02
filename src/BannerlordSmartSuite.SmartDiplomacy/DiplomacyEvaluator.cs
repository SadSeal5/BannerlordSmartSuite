namespace BannerlordSmartSuite.SmartDiplomacy
{
    public static class DiplomacyEvaluator
    {
        public static bool ShouldWarnLowInfluence(bool inKingdom, float currentInfluence, int threshold)
        {
            return inKingdom && threshold > 0 && currentInfluence < threshold;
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
