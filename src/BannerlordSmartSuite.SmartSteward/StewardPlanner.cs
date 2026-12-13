using System;

namespace BannerlordSmartSuite.SmartSteward
{
    public static class StewardPlanner
    {
        public static bool ShouldSellLootItem(
            bool isLocked,
            bool isFood,
            bool isMountable,
            bool isBanner,
            bool isTradeGood,
            int itemTierOneBased,
            int maxSellTier,
            int unitPrice)
        {
            if (isLocked || isFood || isMountable || isBanner || isTradeGood)
                return false;

            if (unitPrice <= 0)
                return false;

            return itemTierOneBased >= 1 && itemTierOneBased <= maxSellTier;
        }

        public static int ComputeAffordableUnits(
            int desiredUnits,
            int availableStock,
            int unitPrice,
            int currentGold,
            int minGoldReserve)
        {
            if (desiredUnits <= 0 || availableStock <= 0 || unitPrice <= 0)
                return 0;

            int spendableGold = currentGold - Math.Max(0, minGoldReserve);
            if (spendableGold <= 0)
                return 0;

            int maxByGold = spendableGold / unitPrice;
            return Math.Max(0, Math.Min(desiredUnits, Math.Min(availableStock, maxByGold)));
        }

        /// <summary>
        /// Food units needed for the target number of days. Mirrors vanilla consumption: every 20 people eat one
        /// unit a day, members count fully and prisoners count as half.
        /// </summary>
        public static int ComputeTargetFoodUnits(int targetDays, int memberCount, int prisonerCount)
        {
            if (targetDays <= 0)
            {
                return 0;
            }

            int eaters = Math.Max(0, memberCount) + Math.Max(0, prisonerCount) / 2;
            float dailyConsumption = Math.Max(1f, eaters / 20f);
            return (int)Math.Ceiling(targetDays * dailyConsumption);
        }

        public static int ComputeSellableUnits(int itemCount, int unitPrice, int buyerGold)
        {
            if (itemCount <= 0 || unitPrice <= 0 || buyerGold <= 0)
                return 0;

            int maxByBuyerGold = buyerGold / unitPrice;
            return Math.Min(itemCount, maxByBuyerGold);
        }
    }
}
