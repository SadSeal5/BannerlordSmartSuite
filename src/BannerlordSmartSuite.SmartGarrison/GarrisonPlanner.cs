using System;

namespace BannerlordSmartSuite.SmartGarrison
{
    public static class GarrisonPlanner
    {
        public const int MinWageLimit = 100;
        public const int MaxWageLimit = 5000;

        public static int ComputeTargetWageLimit(
            bool isBorderSettlement,
            bool isAtWar,
            int borderBaseWage,
            int interiorBaseWage,
            float warMultiplier)
        {
            int baseWage = isBorderSettlement ? borderBaseWage : interiorBaseWage;
            float multiplier = isAtWar ? Math.Max(1.0f, warMultiplier) : 1.0f;
            int raw = (int)Math.Round(baseWage * multiplier);
            return Math.Max(MinWageLimit, Math.Min(MaxWageLimit, raw));
        }
    }
}
