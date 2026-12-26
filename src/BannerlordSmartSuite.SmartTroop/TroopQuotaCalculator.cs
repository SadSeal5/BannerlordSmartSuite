using System;
using System.Collections.Generic;

namespace BannerlordSmartSuite.SmartTroop
{
    public static class TroopQuotaCalculator
    {
        public static Dictionary<TroopRole, int> CalculateDeficits(
            IReadOnlyDictionary<TroopRole, int> roleCounts,
            int totalRegulars,
            IReadOnlyDictionary<TroopRole, float> targetPercents,
            bool normalizeTo100)
        {
            var deficits = new Dictionary<TroopRole, int>();
            if (targetPercents == null)
            {
                return deficits;
            }

            float sum = 0f;
            foreach (float percent in targetPercents.Values)
            {
                if (percent > 0f)
                {
                    sum += percent;
                }
            }

            float scale = (normalizeTo100 && sum > 0f) ? (100f / sum) : 1f;
            int clampedTotal = Math.Max(0, totalRegulars);

            foreach (KeyValuePair<TroopRole, float> entry in targetPercents)
            {
                float ratio = (Math.Max(0f, entry.Value) * scale) / 100f;
                int quota = (int)Math.Round(clampedTotal * ratio);
                int current = (roleCounts != null && roleCounts.TryGetValue(entry.Key, out int count)) ? count : 0;
                deficits[entry.Key] = quota - current;
            }

            return deficits;
        }

        /// <summary>
        /// Computes how many troops from a ready stack to upgrade into the selected branch on this pass.
        /// When multiple eligible branches target different needed roles, capping the batch to the selected
        /// branch's positive deficit allows remaining troops in the stack to fill the other needed branch(es)
        /// on subsequent passes instead of overshooting a single role.
        /// </summary>
        public static int ComputeBranchUpgradeCount(
            int affordableCount,
            int eligibleTargetCount,
            TroopRole sourceRole,
            TroopRole selectedTargetRole,
            int selectedTargetRoleDeficit,
            bool hasOtherNeededRoleBranch)
        {
            if (affordableCount <= 0)
            {
                return 0;
            }

            if (eligibleTargetCount > 1 &&
                hasOtherNeededRoleBranch &&
                selectedTargetRoleDeficit > 0 &&
                selectedTargetRole != sourceRole)
            {
                return Math.Min(affordableCount, selectedTargetRoleDeficit);
            }

            return affordableCount;
        }
    }
}
