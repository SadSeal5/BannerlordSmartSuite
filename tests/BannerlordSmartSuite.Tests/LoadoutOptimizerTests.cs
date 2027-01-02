using BannerlordSmartSuite.SmartLoadout;
using Xunit;

namespace BannerlordSmartSuite.Tests
{
    public class LoadoutOptimizerTests
    {
        [Theory]
        [InlineData(1, 0, 0, 0, 0, 0, 0, 0, 0, LoadoutRole.ShieldInfantry)]
        [InlineData(2, 0, 0, 0, 0, 0, 0, 0, 0, LoadoutRole.ShockInfantry)]
        [InlineData(3, 0, 0, 0, 0, 0, 0, 0, 0, LoadoutRole.Archer)]
        [InlineData(4, 0, 0, 0, 0, 0, 0, 0, 0, LoadoutRole.Crossbow)]
        [InlineData(5, 0, 0, 0, 0, 0, 0, 0, 0, LoadoutRole.Cavalry)]
        [InlineData(6, 0, 0, 0, 0, 0, 0, 0, 0, LoadoutRole.HorseArcher)]
        [InlineData(7, 0, 0, 0, 0, 0, 0, 0, 0, LoadoutRole.Governor)]
        public void ResolveRole_RespectsExplicitOverride(
            int configuredIndex, int oh, int th, int pole, int bow, int xbow, int ride, int ath, int stew, LoadoutRole expected)
        {
            Assert.Equal(expected, LoadoutOptimizer.ResolveRole(configuredIndex, oh, th, pole, bow, xbow, ride, ath, stew));
        }

        [Fact]
        public void ResolveRole_AutoDetectsCaptainArchetypesFromSkills()
        {
            Assert.Equal(LoadoutRole.Cavalry, LoadoutOptimizer.ResolveRole(0, 60, 20, 180, 10, 0, 180, 40, 20));
            Assert.Equal(LoadoutRole.HorseArcher, LoadoutOptimizer.ResolveRole(0, 40, 10, 20, 190, 0, 180, 30, 10));
            Assert.Equal(LoadoutRole.Archer, LoadoutOptimizer.ResolveRole(0, 40, 10, 10, 200, 10, 20, 120, 10));
            Assert.Equal(LoadoutRole.Crossbow, LoadoutOptimizer.ResolveRole(0, 40, 10, 10, 10, 200, 20, 100, 10));
            Assert.Equal(LoadoutRole.ShockInfantry, LoadoutOptimizer.ResolveRole(0, 50, 200, 40, 10, 0, 20, 130, 10));
            Assert.Equal(LoadoutRole.Governor, LoadoutOptimizer.ResolveRole(0, 30, 10, 10, 10, 0, 20, 30, 220));
        }

        [Fact]
        public void ScoreArmor_PenalizesWeightMoreForArchersThanInfantry()
        {
            float lightInf = LoadoutOptimizer.ScoreArmor(0, 40, 0, 0, 5f, LoadoutRole.ShieldInfantry);
            float heavyInf = LoadoutOptimizer.ScoreArmor(0, 45, 0, 0, 30f, LoadoutRole.ShieldInfantry);
            Assert.True(heavyInf > lightInf);

            float lightArcher = LoadoutOptimizer.ScoreArmor(0, 40, 0, 0, 5f, LoadoutRole.Archer);
            float heavyArcher = LoadoutOptimizer.ScoreArmor(0, 45, 0, 0, 30f, LoadoutRole.Archer);
            Assert.True(lightArcher > heavyArcher);
        }

        [Fact]
        public void ScoreMount_PrioritizesSpeedForHorseArcherAndChargeForCavalry()
        {
            float fastScoreHa = LoadoutOptimizer.ScoreMount(speed: 65, hp: 180, charge: 10, maneuver: 65, LoadoutRole.HorseArcher);
            float tankScoreHa = LoadoutOptimizer.ScoreMount(speed: 45, hp: 300, charge: 40, maneuver: 40, LoadoutRole.HorseArcher);
            Assert.True(fastScoreHa > tankScoreHa);

            float fastScoreCav = LoadoutOptimizer.ScoreMount(speed: 55, hp: 180, charge: 15, maneuver: 55, LoadoutRole.Cavalry);
            float tankScoreCav = LoadoutOptimizer.ScoreMount(speed: 50, hp: 300, charge: 45, maneuver: 45, LoadoutRole.Cavalry);
            Assert.True(tankScoreCav > fastScoreCav);
        }

        [Fact]
        public void ScoreWeaponCandidate_PrefersLongLanceForCavalryAndRejectsMismatchedOrUnmountable()
        {
            float shortLance = LoadoutOptimizer.ScoreWeaponCandidate(LoadoutRole.Cavalry, LoadoutWeaponKind.Polearm, LoadoutWeaponKind.Polearm, 4, 2000, 140, 0, true);
            float longLance = LoadoutOptimizer.ScoreWeaponCandidate(LoadoutRole.Cavalry, LoadoutWeaponKind.Polearm, LoadoutWeaponKind.Polearm, 4, 2000, 230, 0, true);
            Assert.True(longLance > shortLance);

            Assert.Equal(-1f, LoadoutOptimizer.ScoreWeaponCandidate(LoadoutRole.Cavalry, LoadoutWeaponKind.Polearm, LoadoutWeaponKind.Bow, 6, 5000, 0, 0, true));
            Assert.Equal(-1f, LoadoutOptimizer.ScoreWeaponCandidate(LoadoutRole.HorseArcher, LoadoutWeaponKind.Crossbow, LoadoutWeaponKind.Crossbow, 5, 5000, 0, 0, false));
        }

        [Fact]
        public void GetRoleLabel_ReturnsLocalizedStrings()
        {
            Assert.Equal("Cavalry", LoadoutOptimizer.GetRoleLabel(LoadoutRole.Cavalry, turkish: false));
            Assert.Equal("Süvari", LoadoutOptimizer.GetRoleLabel(LoadoutRole.Cavalry, turkish: true));
            Assert.Equal("Atlı Okçu", LoadoutOptimizer.GetRoleLabel(LoadoutRole.HorseArcher, turkish: true));
        }
    }
}
