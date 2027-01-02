namespace BannerlordSmartSuite.SmartSmithing
{
    public static class SmithingPlanner
    {
        public const int CharcoalRefiningCostHardwood = 2;
        public const int CharcoalTargetStock = 10;
        public const int SmeltStaminaCost = 10;
        public const int RefineStaminaCost = 6;

        public static bool ShouldSmeltWeapon(
            bool isLocked,
            bool isQuestItem,
            bool isCraftedWeapon,
            bool isSupportedWeaponType,
            int itemTierOneBased,
            int maxSmeltTier,
            int currentStamina,
            int minStaminaReserve,
            int charcoalAvailable,
            int smeltStaminaCost = SmeltStaminaCost)
        {
            if (isLocked || isQuestItem || isCraftedWeapon || !isSupportedWeaponType)
            {
                return false;
            }

            if (itemTierOneBased < 1 || itemTierOneBased > maxSmeltTier)
            {
                return false;
            }

            if (charcoalAvailable < 1)
            {
                return false;
            }

            int cost = smeltStaminaCost > 0 ? smeltStaminaCost : SmeltStaminaCost;
            return currentStamina - cost >= minStaminaReserve;
        }

        public static bool ShouldRefineCharcoal(
            int charcoalCount,
            int hardwoodCount,
            int currentStamina,
            int minStaminaReserve)
        {
            if (charcoalCount >= CharcoalTargetStock || hardwoodCount < CharcoalRefiningCostHardwood)
            {
                return false;
            }

            return currentStamina - RefineStaminaCost >= minStaminaReserve;
        }
    }
}
