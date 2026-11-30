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
    }
}
