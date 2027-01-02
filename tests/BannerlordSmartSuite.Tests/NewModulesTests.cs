using BannerlordSmartSuite.SmartArena;
using BannerlordSmartSuite.SmartDiplomacy;
using BannerlordSmartSuite.SmartGarrison;
using BannerlordSmartSuite.SmartLogistics;
using BannerlordSmartSuite.SmartRecruit;
using BannerlordSmartSuite.SmartSmithing;
using BannerlordSmartSuite.SmartTrade;
using Xunit;

namespace BannerlordSmartSuite.Tests
{
    public class NewModulesTests
    {
        [Theory]
        [InlineData(false, false, false, true, 1, 2, 100, 20, 5, true)]
        [InlineData(true, false, false, true, 1, 2, 100, 20, 5, false)]
        [InlineData(false, true, false, true, 1, 2, 100, 20, 5, false)]
        [InlineData(false, false, true, true, 1, 2, 100, 20, 5, false)]
        [InlineData(false, false, false, false, 1, 2, 100, 20, 5, false)]
        [InlineData(false, false, false, true, 3, 2, 100, 20, 5, false)]
        [InlineData(false, false, false, true, 1, 2, 25, 20, 5, false)]
        [InlineData(false, false, false, true, 1, 2, 100, 20, 0, false)]
        public void SmithingPlanner_ShouldSmeltWeapon_EnforcesAllGuards(
            bool isLocked,
            bool isQuest,
            bool isCrafted,
            bool isSupported,
            int tier,
            int maxTier,
            int stamina,
            int minStamina,
            int charcoal,
            bool expected)
        {
            Assert.Equal(expected, SmithingPlanner.ShouldSmeltWeapon(
                isLocked, isQuest, isCrafted, isSupported, tier, maxTier, stamina, minStamina, charcoal));
        }

        [Fact]
        public void SmithingPlanner_ShouldRefineCharcoal_RespectsStockAndStamina()
        {
            Assert.True(SmithingPlanner.ShouldRefineCharcoal(charcoalCount: 2, hardwoodCount: 4, currentStamina: 40, minStaminaReserve: 20));
            Assert.False(SmithingPlanner.ShouldRefineCharcoal(charcoalCount: 10, hardwoodCount: 4, currentStamina: 40, minStaminaReserve: 20));
            Assert.False(SmithingPlanner.ShouldRefineCharcoal(charcoalCount: 2, hardwoodCount: 1, currentStamina: 40, minStaminaReserve: 20));
            Assert.False(SmithingPlanner.ShouldRefineCharcoal(charcoalCount: 2, hardwoodCount: 4, currentStamina: 25, minStaminaReserve: 20));
        }

        [Fact]
        public void TradeEvaluator_EvaluatesBargainsAndWorkshops()
        {
            Assert.Equal(30f, TradeEvaluator.ComputeDiscountPercent(70, 100));
            Assert.True(TradeEvaluator.IsBargain(70, 100, 25));
            Assert.False(TradeEvaluator.IsBargain(80, 100, 25));
            Assert.False(TradeEvaluator.IsBargain(0, 100, 25));
            Assert.True(TradeEvaluator.IsWorkshopUnderperforming(50, 100));
            Assert.False(TradeEvaluator.IsWorkshopUnderperforming(150, 100));
            Assert.False(TradeEvaluator.IsWorkshopUnderperforming(50, 0));
        }

        [Theory]
        [InlineData(true, false, 1200, 500, 1.5f, 1200)]
        [InlineData(true, true, 1200, 500, 1.5f, 1800)]
        [InlineData(false, false, 1200, 500, 1.5f, 500)]
        [InlineData(false, true, 1200, 500, 1.5f, 750)]
        [InlineData(true, true, 4000, 500, 2.0f, 5000)]
        [InlineData(false, false, 1200, 10, 1.0f, 100)]
        public void GarrisonPlanner_ComputeTargetWageLimit_AppliesBorderWarAndClamps(
            bool isBorder, bool isAtWar, int borderWage, int interiorWage, float warMult, int expected)
        {
            Assert.Equal(expected, GarrisonPlanner.ComputeTargetWageLimit(isBorder, isAtWar, borderWage, interiorWage, warMult));
        }

        [Fact]
        public void DiplomacyEvaluator_ChecksInfluenceAndCooldown()
        {
            Assert.True(DiplomacyEvaluator.ShouldWarnLowInfluence(inKingdom: true, currentInfluence: 50f, threshold: 100));
            Assert.False(DiplomacyEvaluator.ShouldWarnLowInfluence(inKingdom: false, currentInfluence: 50f, threshold: 100));
            Assert.False(DiplomacyEvaluator.ShouldWarnLowInfluence(inKingdom: true, currentInfluence: 150f, threshold: 100));
            Assert.True(DiplomacyEvaluator.ShouldFireAlert(currentDay: 10.0, lastAlertDay: -1.0, cooldownDays: 3));
            Assert.False(DiplomacyEvaluator.ShouldFireAlert(currentDay: 11.5, lastAlertDay: 10.0, cooldownDays: 3));
            Assert.True(DiplomacyEvaluator.ShouldFireAlert(currentDay: 13.0, lastAlertDay: 10.0, cooldownDays: 3));
        }

        [Theory]
        [InlineData(false, 5000, 0, false)]
        [InlineData(true, 0, 0, true)]
        [InlineData(true, 1000, 2000, false)]
        [InlineData(true, 2500, 2000, true)]
        public void ArenaEvaluator_ShouldNotifyTournament_FiltersByPrizeValue(
            bool hasTournament, int prizeValue, int minPrizeValue, bool expected)
        {
            Assert.Equal(expected, ArenaEvaluator.ShouldNotifyTournament(hasTournament, prizeValue, minPrizeValue));
        }

        [Fact]
        public void RecruitPlanner_ChecksBudgetAndPrioritizesNoblesAndCulture()
        {
            Assert.True(RecruitPlanner.CanAffordRecruit(freeSlots: 2, availableGold: 5200, minGoldReserve: 5000, unitCost: 200));
            Assert.False(RecruitPlanner.CanAffordRecruit(freeSlots: 2, availableGold: 5100, minGoldReserve: 5000, unitCost: 200));
            Assert.False(RecruitPlanner.CanAffordRecruit(freeSlots: 0, availableGold: 50000, minGoldReserve: 5000, unitCost: 10));

            int nobleScore = RecruitPlanner.ComputeVolunteerPriority(isNoble: true, tier: 2, matchesPreferredCulture: false, preferNoble: true);
            int regularScore = RecruitPlanner.ComputeVolunteerPriority(isNoble: false, tier: 3, matchesPreferredCulture: true, preferNoble: true);
            Assert.True(nobleScore > regularScore);
        }

        [Fact]
        public void LogisticsEvaluator_ComputesRunwaysAndRatios()
        {
            Assert.Equal(4f, LogisticsEvaluator.EstimateFoodDays(20f, -5f));
            Assert.True(float.IsPositiveInfinity(LogisticsEvaluator.EstimateFoodDays(20f, 0f)));
            Assert.True(float.IsPositiveInfinity(LogisticsEvaluator.EstimateFoodDays(20f, 3f)));
            Assert.Equal(25f, LogisticsEvaluator.ComputeWoundedPercent(10, 40));
            Assert.Equal(0f, LogisticsEvaluator.ComputeWoundedPercent(5, 0));
            Assert.Equal(3f, LogisticsEvaluator.EstimateWageRunwayDays(600, -200f));
            Assert.True(float.IsPositiveInfinity(LogisticsEvaluator.EstimateWageRunwayDays(600, 100f)));
            Assert.False(LogisticsEvaluator.ShouldFireAlert(5.0, 4.0, 2));
            Assert.True(LogisticsEvaluator.ShouldFireAlert(6.0, 4.0, 2));
        }
    }
}
