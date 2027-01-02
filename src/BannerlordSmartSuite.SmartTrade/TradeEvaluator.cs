using System;

namespace BannerlordSmartSuite.SmartTrade
{
    public static class TradeEvaluator
    {
        public static float ComputeDiscountPercent(int marketPrice, int baseValue)
        {
            if (marketPrice <= 0 || baseValue <= 0)
            {
                return 0f;
            }

            return (float)(((baseValue - marketPrice) * 100.0) / baseValue);
        }

        public static bool IsBargain(int marketPrice, int baseValue, int minProfitPercent)
        {
            if (marketPrice <= 0 || baseValue <= 0)
            {
                return false;
            }

            return ComputeDiscountPercent(marketPrice, baseValue) >= Math.Max(0, minProfitPercent);
        }

        public static bool IsWorkshopUnderperforming(int dailyProfit, int threshold)
        {
            return threshold > 0 && dailyProfit < threshold;
        }
    }
}
