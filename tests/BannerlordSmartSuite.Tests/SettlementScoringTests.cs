using BannerlordSmartSuite.AutoSettlement;
using Xunit;

namespace BannerlordSmartSuite.Tests
{
    public class SettlementScoringTests
    {
        [Fact]
        public void CalculateScore_LoyaltyCrisis_PrioritizesLoyaltyOverOtherNeeds()
        {
            var loyaltyBuilding = new SettlementScoreInput(
                loyalty: 28f,
                loyaltyCriticalThreshold: 40f,
                foodStocks: 5f,
                foodDeficitThreshold: 10f,
                security: 25f,
                securityCriticalThreshold: 40f,
                hasLoyaltyEffect: true);

            var foodBuilding = new SettlementScoreInput(
                loyalty: 28f,
                loyaltyCriticalThreshold: 40f,
                foodStocks: 5f,
                foodDeficitThreshold: 10f,
                security: 25f,
                securityCriticalThreshold: 40f,
                hasFoodProductionEffect: true);

            var securityBuilding = new SettlementScoreInput(
                loyalty: 28f,
                loyaltyCriticalThreshold: 40f,
                foodStocks: 5f,
                foodDeficitThreshold: 10f,
                security: 25f,
                securityCriticalThreshold: 40f,
                hasSecurityEffect: true);

            float loyaltyScore = SettlementScoring.CalculateScore(in loyaltyBuilding);
            float foodScore = SettlementScoring.CalculateScore(in foodBuilding);
            float securityScore = SettlementScoring.CalculateScore(in securityBuilding);

            Assert.True(loyaltyScore > foodScore);
            Assert.True(loyaltyScore > securityScore);
        }

        [Fact]
        public void CalculateScore_DecliningLoyaltyBelow50_BoostsLoyaltyBuilding()
        {
            var declining = new SettlementScoreInput(
                loyalty: 45f,
                loyaltyChange: -1.5f,
                loyaltyCriticalThreshold: 40f,
                hasLoyaltyEffect: true);

            var stable = new SettlementScoreInput(
                loyalty: 45f,
                loyaltyChange: 0.5f,
                loyaltyCriticalThreshold: 40f,
                hasLoyaltyEffect: true);

            Assert.True(
                SettlementScoring.CalculateScore(in declining) >
                SettlementScoring.CalculateScore(in stable));
        }

        [Fact]
        public void CalculateScore_QueuedCrisisRelief_DeduplicatesSubsequentSameCrisisBuildings()
        {
            var secondLoyalty = new SettlementScoreInput(
                loyalty: 25f,
                loyaltyCriticalThreshold: 40f,
                foodStocks: 4f,
                foodDeficitThreshold: 10f,
                hasLoyaltyEffect: true,
                queuedHasLoyalty: true);

            var unqueuedFood = new SettlementScoreInput(
                loyalty: 25f,
                loyaltyCriticalThreshold: 40f,
                foodStocks: 4f,
                foodDeficitThreshold: 10f,
                hasFoodProductionEffect: true,
                queuedHasLoyalty: true);

            Assert.True(
                SettlementScoring.CalculateScore(in unqueuedFood) >
                SettlementScoring.CalculateScore(in secondLoyalty));

            var secondFood = new SettlementScoreInput(
                foodStocks: 2f,
                foodDeficitThreshold: 10f,
                foodChange: -5f,
                security: 20f,
                securityCriticalThreshold: 40f,
                hasFoodProductionEffect: true,
                queuedHasFood: true);

            var unqueuedSecurity = new SettlementScoreInput(
                foodStocks: 2f,
                foodDeficitThreshold: 10f,
                foodChange: -5f,
                security: 20f,
                securityCriticalThreshold: 40f,
                hasSecurityEffect: true,
                queuedHasFood: true);

            Assert.True(
                SettlementScoring.CalculateScore(in unqueuedSecurity) >
                SettlementScoring.CalculateScore(in secondFood));

            var secondSecurity = new SettlementScoreInput(
                security: 15f,
                securityCriticalThreshold: 40f,
                hasSecurityEffect: true,
                queuedHasSecurity: true);

            var construction = new SettlementScoreInput(
                loyalty: 60f,
                foodChange: 2f,
                security: 15f,
                securityCriticalThreshold: 40f,
                hasConstructionEffect: true,
                queuedHasSecurity: true);

            Assert.True(
                SettlementScoring.CalculateScore(in construction) >
                SettlementScoring.CalculateScore(in secondSecurity));
        }

        [Fact]
        public void CalculateScore_NegativeFoodChange_FoodProductionBeatsFoodStock()
        {
            var production = new SettlementScoreInput(
                foodStocks: 20f,
                foodChange: -4f,
                foodDeficitThreshold: 10f,
                hasFoodProductionEffect: true);

            var stock = new SettlementScoreInput(
                foodStocks: 20f,
                foodChange: -4f,
                foodDeficitThreshold: 10f,
                hasFoodStockEffect: true);

            Assert.True(
                SettlementScoring.CalculateScore(in production) >
                SettlementScoring.CalculateScore(in stock));
        }

        [Fact]
        public void CalculateScore_HealthySettlement_PrioritizesConstructionOverEconomyAndGarrison()
        {
            var mason = new SettlementScoreInput(
                loyalty: 65f,
                foodStocks: 60f,
                foodChange: 3f,
                security: 70f,
                hasConstructionEffect: true);

            var economy = new SettlementScoreInput(
                loyalty: 65f,
                foodStocks: 60f,
                foodChange: 3f,
                security: 70f,
                hasEconomyEffect: true);

            var garrison = new SettlementScoreInput(
                loyalty: 65f,
                foodStocks: 60f,
                foodChange: 3f,
                security: 70f,
                hasGarrisonEffect: true);

            float masonScore = SettlementScoring.CalculateScore(in mason);
            Assert.True(masonScore > SettlementScoring.CalculateScore(in economy));
            Assert.True(masonScore > SettlementScoring.CalculateScore(in garrison));
        }

        [Fact]
        public void CalculateScore_WartimeFortification_ReceivesWarAndLevelZeroBonuses()
        {
            var wartimeLevel1 = new SettlementScoreInput(
                isAtWar: true,
                currentLevel: 1,
                isFortification: true);

            var peacetimeLevel1 = new SettlementScoreInput(
                isAtWar: false,
                currentLevel: 1,
                isFortification: true);

            var wartimeLevel0 = new SettlementScoreInput(
                isAtWar: true,
                currentLevel: 0,
                isFortification: true);

            float warScore = SettlementScoring.CalculateScore(in wartimeLevel1);
            float peaceScore = SettlementScoring.CalculateScore(in peacetimeLevel1);
            float level0WarScore = SettlementScoring.CalculateScore(in wartimeLevel0);

            Assert.True(warScore > peaceScore);
            Assert.True(level0WarScore > warScore);
        }

        [Fact]
        public void CalculateScore_CustomLoyaltyCriticalThreshold_ControlsConstructionAndDecliningBonuses()
        {
            var constructionBelowCustomThreshold = new SettlementScoreInput(
                loyalty: 50f,
                loyaltyCriticalThreshold: 60f,
                foodChange: 2f,
                hasConstructionEffect: true);

            var constructionAtCustomThreshold = new SettlementScoreInput(
                loyalty: 60f,
                loyaltyCriticalThreshold: 60f,
                foodChange: 2f,
                hasConstructionEffect: true);

            Assert.True(
                SettlementScoring.CalculateScore(in constructionAtCustomThreshold) >
                SettlementScoring.CalculateScore(in constructionBelowCustomThreshold));

            var decliningNearHighThreshold = new SettlementScoreInput(
                loyalty: 65f,
                loyaltyChange: -1f,
                loyaltyCriticalThreshold: 60f,
                hasLoyaltyEffect: true);

            var stableNearHighThreshold = new SettlementScoreInput(
                loyalty: 65f,
                loyaltyChange: 1f,
                loyaltyCriticalThreshold: 60f,
                hasLoyaltyEffect: true);

            Assert.True(
                SettlementScoring.CalculateScore(in decliningNearHighThreshold) >
                SettlementScoring.CalculateScore(in stableNearHighThreshold));
        }
    }
}
