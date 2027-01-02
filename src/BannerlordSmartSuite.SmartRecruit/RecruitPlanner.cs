using System;

namespace BannerlordSmartSuite.SmartRecruit
{
    public static class RecruitPlanner
    {
        public static bool CanAffordRecruit(int freeSlots, int availableGold, int minGoldReserve, int unitCost)
        {
            if (freeSlots <= 0)
            {
                return false;
            }

            if (unitCost <= 0)
            {
                return true;
            }

            return (availableGold - unitCost) >= Math.Max(0, minGoldReserve);
        }

        public static int ComputeVolunteerPriority(bool isNoble, int tier, bool matchesPreferredCulture, bool preferNoble)
        {
            int score = Math.Max(0, tier) * 10;
            if (preferNoble && isNoble)
            {
                score += 100;
            }
            if (matchesPreferredCulture)
            {
                score += 25;
            }
            return score;
        }
    }
}
