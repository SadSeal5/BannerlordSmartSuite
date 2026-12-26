using System.Collections.Generic;
using BannerlordSmartSuite.SmartTroop;
using Xunit;

namespace BannerlordSmartSuite.Tests
{
    public class TroopQuotaCalculatorTests
    {
        [Fact]
        public void CalculateDeficits_ExactHundredPercentTargets_ComputesExpectedDeficits()
        {
            var counts = new Dictionary<TroopRole, int>
            {
                [TroopRole.ShieldInfantry] = 30,
                [TroopRole.ShockInfantry] = 20,
                [TroopRole.RangedFoot] = 25,
                [TroopRole.MeleeCavalry] = 15,
                [TroopRole.HorseArcher] = 10
            };

            var targets = new Dictionary<TroopRole, float>
            {
                [TroopRole.ShieldInfantry] = 40f,
                [TroopRole.ShockInfantry] = 10f,
                [TroopRole.RangedFoot] = 25f,
                [TroopRole.MeleeCavalry] = 15f,
                [TroopRole.HorseArcher] = 10f
            };

            Dictionary<TroopRole, int> deficits = TroopQuotaCalculator.CalculateDeficits(
                counts,
                totalRegulars: 100,
                targets,
                normalizeTo100: true);

            Assert.Equal(10, deficits[TroopRole.ShieldInfantry]);
            Assert.Equal(-10, deficits[TroopRole.ShockInfantry]);
            Assert.Equal(0, deficits[TroopRole.RangedFoot]);
            Assert.Equal(0, deficits[TroopRole.MeleeCavalry]);
            Assert.Equal(0, deficits[TroopRole.HorseArcher]);
        }

        [Fact]
        public void CalculateDeficits_Normalized150PercentSum_ScalesProportionallyTo100()
        {
            var counts = new Dictionary<TroopRole, int>();
            var targets = new Dictionary<TroopRole, float>
            {
                [TroopRole.ShieldInfantry] = 60f,
                [TroopRole.RangedFoot] = 60f,
                [TroopRole.MeleeCavalry] = 30f
            };

            Dictionary<TroopRole, int> deficits = TroopQuotaCalculator.CalculateDeficits(
                counts,
                totalRegulars: 100,
                targets,
                normalizeTo100: true);

            Assert.Equal(40, deficits[TroopRole.ShieldInfantry]);
            Assert.Equal(40, deficits[TroopRole.RangedFoot]);
            Assert.Equal(20, deficits[TroopRole.MeleeCavalry]);
        }

        [Fact]
        public void CalculateDeficits_Normalized50PercentSum_ScalesUpTo100()
        {
            var counts = new Dictionary<TroopRole, int>
            {
                [TroopRole.ShieldInfantry] = 10,
                [TroopRole.RangedFoot] = 30
            };
            var targets = new Dictionary<TroopRole, float>
            {
                [TroopRole.ShieldInfantry] = 25f,
                [TroopRole.RangedFoot] = 25f
            };

            Dictionary<TroopRole, int> deficits = TroopQuotaCalculator.CalculateDeficits(
                counts,
                totalRegulars: 100,
                targets,
                normalizeTo100: true);

            Assert.Equal(40, deficits[TroopRole.ShieldInfantry]);
            Assert.Equal(20, deficits[TroopRole.RangedFoot]);
        }

        [Fact]
        public void CalculateDeficits_UnnormalizedMode_UsesRawPercentages()
        {
            var counts = new Dictionary<TroopRole, int>();
            var targets = new Dictionary<TroopRole, float>
            {
                [TroopRole.ShieldInfantry] = 60f,
                [TroopRole.RangedFoot] = 60f,
                [TroopRole.MeleeCavalry] = 30f
            };

            Dictionary<TroopRole, int> deficits = TroopQuotaCalculator.CalculateDeficits(
                counts,
                totalRegulars: 100,
                targets,
                normalizeTo100: false);

            Assert.Equal(60, deficits[TroopRole.ShieldInfantry]);
            Assert.Equal(60, deficits[TroopRole.RangedFoot]);
            Assert.Equal(30, deficits[TroopRole.MeleeCavalry]);
        }

        [Fact]
        public void CalculateDeficits_ZeroOrNegativeRegulars_ComputesZeroQuota()
        {
            var counts = new Dictionary<TroopRole, int>
            {
                [TroopRole.ShieldInfantry] = 3
            };
            var targets = new Dictionary<TroopRole, float>
            {
                [TroopRole.ShieldInfantry] = 50f,
                [TroopRole.RangedFoot] = 50f
            };

            Dictionary<TroopRole, int> zeroRegulars = TroopQuotaCalculator.CalculateDeficits(
                counts,
                totalRegulars: 0,
                targets,
                normalizeTo100: true);

            Assert.Equal(-3, zeroRegulars[TroopRole.ShieldInfantry]);
            Assert.Equal(0, zeroRegulars[TroopRole.RangedFoot]);

            Dictionary<TroopRole, int> negativeRegulars = TroopQuotaCalculator.CalculateDeficits(
                null,
                totalRegulars: -5,
                targets,
                normalizeTo100: true);

            Assert.Equal(0, negativeRegulars[TroopRole.ShieldInfantry]);
            Assert.Equal(0, negativeRegulars[TroopRole.RangedFoot]);
        }

        [Fact]
        public void CalculateDeficits_NegativePercentages_ClampedToZeroAndExcludedFromSum()
        {
            var counts = new Dictionary<TroopRole, int>();
            var targets = new Dictionary<TroopRole, float>
            {
                [TroopRole.ShieldInfantry] = -20f,
                [TroopRole.RangedFoot] = 50f,
                [TroopRole.MeleeCavalry] = 50f
            };

            Dictionary<TroopRole, int> deficits = TroopQuotaCalculator.CalculateDeficits(
                counts,
                totalRegulars: 100,
                targets,
                normalizeTo100: true);

            Assert.Equal(0, deficits[TroopRole.ShieldInfantry]);
            Assert.Equal(50, deficits[TroopRole.RangedFoot]);
            Assert.Equal(50, deficits[TroopRole.MeleeCavalry]);
        }

        [Fact]
        public void CalculateDeficits_NullTargets_ReturnsEmptyDictionary()
        {
            Dictionary<TroopRole, int> deficits = TroopQuotaCalculator.CalculateDeficits(
                new Dictionary<TroopRole, int>(),
                totalRegulars: 50,
                targetPercents: null,
                normalizeTo100: true);

            Assert.Empty(deficits);
        }

        [Fact]
        public void ComputeBranchUpgradeCount_BranchingWithOtherNeededRole_CapsToSelectedDeficit()
        {
            int count = TroopQuotaCalculator.ComputeBranchUpgradeCount(
                affordableCount: 40,
                eligibleTargetCount: 2,
                sourceRole: TroopRole.ShockInfantry,
                selectedTargetRole: TroopRole.ShieldInfantry,
                selectedTargetRoleDeficit: 20,
                hasOtherNeededRoleBranch: true);

            Assert.Equal(20, count);
        }

        [Fact]
        public void ComputeBranchUpgradeCount_SingleBranchOrNoOtherNeededRoleOrSameRole_UpgradesFullBatch()
        {
            // Only one eligible branch
            Assert.Equal(40, TroopQuotaCalculator.ComputeBranchUpgradeCount(
                affordableCount: 40,
                eligibleTargetCount: 1,
                sourceRole: TroopRole.ShockInfantry,
                selectedTargetRole: TroopRole.ShieldInfantry,
                selectedTargetRoleDeficit: 10,
                hasOtherNeededRoleBranch: true));

            // No other needed role branch
            Assert.Equal(40, TroopQuotaCalculator.ComputeBranchUpgradeCount(
                affordableCount: 40,
                eligibleTargetCount: 2,
                sourceRole: TroopRole.ShockInfantry,
                selectedTargetRole: TroopRole.ShieldInfantry,
                selectedTargetRoleDeficit: 10,
                hasOtherNeededRoleBranch: false));

            // Target role equals source role (upgrading does not change role deficit)
            Assert.Equal(40, TroopQuotaCalculator.ComputeBranchUpgradeCount(
                affordableCount: 40,
                eligibleTargetCount: 2,
                sourceRole: TroopRole.ShieldInfantry,
                selectedTargetRole: TroopRole.ShieldInfantry,
                selectedTargetRoleDeficit: 10,
                hasOtherNeededRoleBranch: true));

            // Already at/above quota (deficit <= 0)
            Assert.Equal(40, TroopQuotaCalculator.ComputeBranchUpgradeCount(
                affordableCount: 40,
                eligibleTargetCount: 2,
                sourceRole: TroopRole.ShockInfantry,
                selectedTargetRole: TroopRole.ShieldInfantry,
                selectedTargetRoleDeficit: 0,
                hasOtherNeededRoleBranch: true));

            // Non-positive affordable count
            Assert.Equal(0, TroopQuotaCalculator.ComputeBranchUpgradeCount(
                affordableCount: 0,
                eligibleTargetCount: 2,
                sourceRole: TroopRole.ShockInfantry,
                selectedTargetRole: TroopRole.ShieldInfantry,
                selectedTargetRoleDeficit: 10,
                hasOtherNeededRoleBranch: true));
        }
    }
}
