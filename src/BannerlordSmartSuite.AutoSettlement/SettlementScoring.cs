namespace BannerlordSmartSuite.AutoSettlement
{
    public readonly struct SettlementScoreInput
    {
        public float Loyalty { get; }
        public float LoyaltyChange { get; }
        public float LoyaltyCriticalThreshold { get; }
        public float FoodStocks { get; }
        public float FoodChange { get; }
        public float FoodDeficitThreshold { get; }
        public float Security { get; }
        public float SecurityCriticalThreshold { get; }
        public bool IsAtWar { get; }
        public int CurrentLevel { get; }
        public bool HasLoyaltyEffect { get; }
        public bool HasFoodProductionEffect { get; }
        public bool HasFoodStockEffect { get; }
        public bool HasSecurityEffect { get; }
        public bool HasConstructionEffect { get; }
        public bool IsFortification { get; }
        public bool HasEconomyEffect { get; }
        public bool HasGarrisonEffect { get; }
        public bool QueuedHasLoyalty { get; }
        public bool QueuedHasFood { get; }
        public bool QueuedHasSecurity { get; }

        public SettlementScoreInput(
            float loyalty = 50f,
            float loyaltyChange = 0f,
            float loyaltyCriticalThreshold = 40f,
            float foodStocks = 50f,
            float foodChange = 0f,
            float foodDeficitThreshold = 10f,
            float security = 50f,
            float securityCriticalThreshold = 40f,
            bool isAtWar = false,
            int currentLevel = 0,
            bool hasLoyaltyEffect = false,
            bool hasFoodProductionEffect = false,
            bool hasFoodStockEffect = false,
            bool hasSecurityEffect = false,
            bool hasConstructionEffect = false,
            bool isFortification = false,
            bool hasEconomyEffect = false,
            bool hasGarrisonEffect = false,
            bool queuedHasLoyalty = false,
            bool queuedHasFood = false,
            bool queuedHasSecurity = false)
        {
            Loyalty = loyalty;
            LoyaltyChange = loyaltyChange;
            LoyaltyCriticalThreshold = loyaltyCriticalThreshold;
            FoodStocks = foodStocks;
            FoodChange = foodChange;
            FoodDeficitThreshold = foodDeficitThreshold;
            Security = security;
            SecurityCriticalThreshold = securityCriticalThreshold;
            IsAtWar = isAtWar;
            CurrentLevel = currentLevel;
            HasLoyaltyEffect = hasLoyaltyEffect;
            HasFoodProductionEffect = hasFoodProductionEffect;
            HasFoodStockEffect = hasFoodStockEffect;
            HasSecurityEffect = hasSecurityEffect;
            HasConstructionEffect = hasConstructionEffect;
            IsFortification = isFortification;
            HasEconomyEffect = hasEconomyEffect;
            HasGarrisonEffect = hasGarrisonEffect;
            QueuedHasLoyalty = queuedHasLoyalty;
            QueuedHasFood = queuedHasFood;
            QueuedHasSecurity = queuedHasSecurity;
        }
    }

    public static class SettlementScoring
    {
        public static float CalculateScore(in SettlementScoreInput input)
        {
            float score = 100f;

            if (!input.QueuedHasLoyalty && input.HasLoyaltyEffect)
            {
                if (input.Loyalty < input.LoyaltyCriticalThreshold)
                {
                    score += 1000f * (input.LoyaltyCriticalThreshold - input.Loyalty + 5f);
                }
                float decliningLoyaltyCeiling = System.Math.Max(50f, input.LoyaltyCriticalThreshold + 10f);
                if (input.LoyaltyChange < 0f && input.Loyalty < decliningLoyaltyCeiling)
                {
                    score += 400f;
                }
            }

            bool hasFoodEffect = input.HasFoodProductionEffect || input.HasFoodStockEffect;
            if (!input.QueuedHasFood && hasFoodEffect)
            {
                if (input.FoodStocks < input.FoodDeficitThreshold)
                {
                    score += 600f * (input.FoodDeficitThreshold - input.FoodStocks + 5f);
                }
                if (input.FoodChange < 0f)
                {
                    // Permanent food output resolves deficit; stock capacity alone only buffers surplus
                    score += input.HasFoodProductionEffect ? 350f : 150f;
                }
            }

            if (!input.QueuedHasSecurity && input.Security < input.SecurityCriticalThreshold && input.HasSecurityEffect)
            {
                score += 300f * (input.SecurityCriticalThreshold - input.Security + 5f);
            }

            if (input.Loyalty >= input.LoyaltyCriticalThreshold && input.FoodChange >= 0f && input.HasConstructionEffect)
            {
                score += 250f;
            }

            if (input.IsFortification)
            {
                if (input.IsAtWar)
                {
                    score += 200f;
                }
                if (input.CurrentLevel == 0)
                {
                    score += 150f;
                }
            }

            if (input.HasEconomyEffect)
            {
                score += 100f;
            }

            if (input.HasGarrisonEffect)
            {
                score += 80f;
            }

            return score;
        }
    }
}
