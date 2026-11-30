using BannerlordSmartSuite.SmartCompanion;
using Xunit;

namespace BannerlordSmartSuite.Tests
{
    public class CompanionOptimizerTests
    {
        [Theory]
        [InlineData(140, 20, 15, 30, 10, CompanionArchetype.InfantryCaptain)]
        [InlineData(40, 160, 20, 30, 10, CompanionArchetype.RangedCaptain)]
        [InlineData(40, 20, 155, 30, 10, CompanionArchetype.RangedCaptain)]
        [InlineData(40, 20, 25, 170, 10, CompanionArchetype.CavalryCaptain)]
        [InlineData(40, 20, 25, 60, 180, CompanionArchetype.GovernorSteward)]
        public void ResolveArchetype_AutoMode_PicksHighestMatchingSkillRole(
            int athletics,
            int bow,
            int crossbow,
            int riding,
            int steward,
            CompanionArchetype expected)
        {
            CompanionArchetype resolved = CompanionOptimizer.ResolveArchetype(
                buildFocusIndex: 0,
                athletics: athletics,
                bow: bow,
                crossbow: crossbow,
                riding: riding,
                steward: steward);

            Assert.Equal(expected, resolved);
        }

        [Theory]
        [InlineData(1, CompanionArchetype.InfantryCaptain)]
        [InlineData(2, CompanionArchetype.RangedCaptain)]
        [InlineData(3, CompanionArchetype.CavalryCaptain)]
        [InlineData(4, CompanionArchetype.GovernorSteward)]
        public void ResolveArchetype_ExplicitFocus_OverridesSkillDistribution(
            int focusIndex,
            CompanionArchetype expected)
        {
            CompanionArchetype resolved = CompanionOptimizer.ResolveArchetype(
                buildFocusIndex: focusIndex,
                athletics: 200,
                bow: 200,
                crossbow: 200,
                riding: 200,
                steward: 200);

            Assert.Equal(expected, resolved);
        }

        [Fact]
        public void ScoreArmorAndScoreMount_ReflectWeightedDefensiveAndMobilityStats()
        {
            float heavierBodyArmor = CompanionOptimizer.ScoreArmor(head: 20, body: 50, leg: 15, arm: 15);
            float lighterBodyArmor = CompanionOptimizer.ScoreArmor(head: 20, body: 35, leg: 15, arm: 15);
            Assert.True(heavierBodyArmor > lighterBodyArmor);

            float fasterMount = CompanionOptimizer.ScoreMount(speed: 65, hp: 140, charge: 12, maneuver: 55);
            float slowerMount = CompanionOptimizer.ScoreMount(speed: 45, hp: 140, charge: 12, maneuver: 55);
            Assert.True(fasterMount > slowerMount);
        }

        [Fact]
        public void PriorityIds_ReturnArchetypeAlignedSkillsAndAttributes()
        {
            Assert.Equal("OneHanded", CompanionOptimizer.GetPrioritySkillIds(CompanionArchetype.InfantryCaptain)[0]);
            Assert.Equal("Vigor", CompanionOptimizer.GetPriorityAttributeIds(CompanionArchetype.InfantryCaptain)[0]);

            Assert.Equal("Bow", CompanionOptimizer.GetPrioritySkillIds(CompanionArchetype.RangedCaptain)[0]);
            Assert.Equal("Control", CompanionOptimizer.GetPriorityAttributeIds(CompanionArchetype.RangedCaptain)[0]);

            Assert.Equal("Riding", CompanionOptimizer.GetPrioritySkillIds(CompanionArchetype.CavalryCaptain)[0]);
            Assert.Equal("Endurance", CompanionOptimizer.GetPriorityAttributeIds(CompanionArchetype.CavalryCaptain)[0]);

            Assert.Equal("Steward", CompanionOptimizer.GetPrioritySkillIds(CompanionArchetype.GovernorSteward)[0]);
            Assert.Equal("Intelligence", CompanionOptimizer.GetPriorityAttributeIds(CompanionArchetype.GovernorSteward)[0]);
        }
    }
}
