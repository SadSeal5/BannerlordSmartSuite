using BannerlordSmartSuite.SmartSteward;
using Xunit;

namespace BannerlordSmartSuite.Tests
{
    public class StewardPlannerTests
    {
        [Theory]
        [InlineData(false, false, false, false, false, 1, 3, 100, true)]
        [InlineData(false, false, false, false, false, 3, 3, 100, true)]
        [InlineData(true, false, false, false, false, 2, 3, 100, false)]
        [InlineData(false, true, false, false, false, 2, 3, 100, false)]
        [InlineData(false, false, true, false, false, 2, 3, 100, false)]
        [InlineData(false, false, false, true, false, 2, 3, 100, false)]
        [InlineData(false, false, false, false, true, 2, 3, 100, false)]
        [InlineData(false, false, false, false, false, 4, 3, 100, false)]
        [InlineData(false, false, false, false, false, 0, 3, 100, false)]
        [InlineData(false, false, false, false, false, 2, 3, 0, false)]
        public void ShouldSellLootItem_EnforcesAllProtectionAndTierGuards(
            bool isLocked,
            bool isFood,
            bool isMountable,
            bool isBanner,
            bool isTradeGood,
            int itemTierOneBased,
            int maxSellTier,
            int unitPrice,
            bool expected)
        {
            bool result = StewardPlanner.ShouldSellLootItem(
                isLocked,
                isFood,
                isMountable,
                isBanner,
                isTradeGood,
                itemTierOneBased,
                maxSellTier,
                unitPrice);

            Assert.Equal(expected, result);
        }

        [Fact]
        public void ComputeAffordableUnits_RespectsGoldReserveStockAndDesiredCount()
        {
            Assert.Equal(3, StewardPlanner.ComputeAffordableUnits(
                desiredUnits: 10,
                availableStock: 8,
                unitPrice: 100,
                currentGold: 5350,
                minGoldReserve: 5000));

            Assert.Equal(4, StewardPlanner.ComputeAffordableUnits(
                desiredUnits: 4,
                availableStock: 20,
                unitPrice: 100,
                currentGold: 20000,
                minGoldReserve: 5000));

            Assert.Equal(5, StewardPlanner.ComputeAffordableUnits(
                desiredUnits: 10,
                availableStock: 5,
                unitPrice: 100,
                currentGold: 20000,
                minGoldReserve: 5000));

            Assert.Equal(0, StewardPlanner.ComputeAffordableUnits(
                desiredUnits: 5,
                availableStock: 5,
                unitPrice: 100,
                currentGold: 4500,
                minGoldReserve: 5000));

            Assert.Equal(0, StewardPlanner.ComputeAffordableUnits(0, 5, 100, 10000, 0));
            Assert.Equal(0, StewardPlanner.ComputeAffordableUnits(5, 0, 100, 10000, 0));
            Assert.Equal(0, StewardPlanner.ComputeAffordableUnits(5, 5, 0, 10000, 0));
        }

        [Fact]
        public void ComputeTargetFoodUnits_CountsPrisonersAsHalf()
        {
            Assert.Equal(15, StewardPlanner.ComputeTargetFoodUnits(15, memberCount: 20, prisonerCount: 0));
            Assert.Equal(30, StewardPlanner.ComputeTargetFoodUnits(15, memberCount: 20, prisonerCount: 40));
            Assert.Equal(15, StewardPlanner.ComputeTargetFoodUnits(15, memberCount: 5, prisonerCount: 0)); // at least 1/day
            Assert.Equal(0, StewardPlanner.ComputeTargetFoodUnits(0, memberCount: 100, prisonerCount: 10));
        }

        [Fact]
        public void ComputeSellableUnits_CapsByBuyerGoldAndHandlesEdgeCases()
        {
            Assert.Equal(3, StewardPlanner.ComputeSellableUnits(itemCount: 10, unitPrice: 250, buyerGold: 800));
            Assert.Equal(4, StewardPlanner.ComputeSellableUnits(itemCount: 4, unitPrice: 250, buyerGold: 5000));
            Assert.Equal(0, StewardPlanner.ComputeSellableUnits(itemCount: 5, unitPrice: 300, buyerGold: 299));
            Assert.Equal(0, StewardPlanner.ComputeSellableUnits(itemCount: 0, unitPrice: 100, buyerGold: 1000));
            Assert.Equal(0, StewardPlanner.ComputeSellableUnits(itemCount: 5, unitPrice: 0, buyerGold: 1000));
            Assert.Equal(0, StewardPlanner.ComputeSellableUnits(itemCount: 5, unitPrice: 100, buyerGold: 0));
        }
    }
}
