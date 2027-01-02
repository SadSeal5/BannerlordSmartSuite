using BannerlordSmartSuite.Core.Config;
using BannerlordSmartSuite.Core.Diagnostics;
using BannerlordSmartSuite.Core.Logging;
using Helpers;
using System;
using System.Linq;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.CampaignSystem.Settlements.Buildings;

namespace BannerlordSmartSuite.AutoSettlement
{
    public static class DailyProjectEvaluator
    {
        /// <param name="rebellionPaused">The town's construction queue is paused for rebellion risk.</param>
        public static void EvaluateDailyProject(Town town, bool rebellionPaused = false)
        {
            if (town == null || town.Buildings == null || !Settings.Instance.ModEnabled || !Settings.Instance.AutoSettlementBuilderEnabled)
                return;

            if (town.Settlement != null && (town.Settlement.IsUnderSiege || town.Settlement.SiegeEvent != null))
                return;

            try
            {
                Building targetDaily = town.IsCastle
                    ? SelectCastleDailyProject(town)
                    : SelectTownDailyProject(town, rebellionPaused);

                if (targetDaily != null && town.CurrentDefaultBuilding != targetDaily)
                {
                    BuildingHelper.ChangeDefaultBuilding(targetDaily, town);
                    SuiteDiagnostics.Record(
                        "AutoSettlement",
                        $"Changed daily project in {town.Name} to {targetDaily.Name}",
                        $"Loyalty: {town.Loyalty:F0}, Food: {town.FoodStocks:F0}");

                    if (Settings.Instance.SettlementNotificationsEnabled)
                    {
                        NotificationHelper.NotifyDailyProjectChanged(town, targetDaily);
                    }
                }
            }
            catch (Exception ex)
            {
                SuiteLogger.Error($"Error evaluating daily project for '{town.Name}'.", ex);
            }
        }

        private static Building SelectCastleDailyProject(Town town)
        {
            if (ShouldUseFoodDailyProject(town))
            {
                return town.Buildings.FirstOrDefault(IsCastleFoodDailyProject);
            }

            string preferred = Settings.Instance.CastleDefaultProject?.SelectedValue ?? "Militia";
            switch (preferred)
            {
                case "Militia":
                    return town.Buildings.FirstOrDefault(b =>
                        b?.BuildingType != null &&
                        b.BuildingType.IsDailyProject &&
                        (b.BuildingType == DefaultBuildingTypes.CastleDailyRaiseTroops ||
                         b.BuildingType == DefaultBuildingTypes.CastleDailyDrills ||
                         HasStringIdToken(b.BuildingType, "troops") ||
                         HasStringIdToken(b.BuildingType, "militia") ||
                         b.BuildingType.HasEffect(BuildingEffectEnum.Militia) ||
                         b.BuildingType.HasEffect(BuildingEffectEnum.ExperiencePerDay)));

                case "Housing":
                    return town.Buildings.FirstOrDefault(b =>
                        b?.BuildingType != null &&
                        b.BuildingType.IsDailyProject &&
                        (b.BuildingType == DefaultBuildingTypes.SettlementDailyHousing ||
                         HasStringIdToken(b.BuildingType, "housing") ||
                         b.BuildingType.HasEffect(BuildingEffectEnum.Prosperity)));

                case "Irrigation":
                    return town.Buildings.FirstOrDefault(b =>
                        b?.BuildingType != null &&
                        b.BuildingType.IsDailyProject &&
                        (b.BuildingType == DefaultBuildingTypes.CastleDailyIrrigation ||
                         b.BuildingType == DefaultBuildingTypes.SettlementDailyIrrigation ||
                         HasStringIdToken(b.BuildingType, "irrigation")));

                case "KeepCurrent":
                default:
                    return null;
            }
        }

        private static Building SelectTownDailyProject(Town town, bool rebellionPaused)
        {
            // A queue paused for rebellion risk only helps if Festivals and Games run meanwhile, even when the
            // Loyalty Critical Threshold is set below the pause threshold.
            if (rebellionPaused || ShouldUseLoyaltyDailyProject(town))
            {
                return town.Buildings.FirstOrDefault(b =>
                        b?.BuildingType != null &&
                        b.BuildingType.IsDailyProject &&
                        b.BuildingType == DefaultBuildingTypes.SettlementDailyFestivalAndGames)
                    ?? town.Buildings.FirstOrDefault(b =>
                        b?.BuildingType != null &&
                        b.BuildingType.IsDailyProject &&
                        b.BuildingType.HasEffect(BuildingEffectEnum.Loyalty));
            }

            if (ShouldUseFoodDailyProject(town))
            {
                return town.Buildings.FirstOrDefault(IsTownFoodDailyProject);
            }

            string preferred = Settings.Instance.DefaultDailyProject?.SelectedValue ?? "Housing";
            switch (preferred)
            {
                case "Housing":
                    return town.Buildings.FirstOrDefault(b =>
                        b?.BuildingType != null &&
                        b.BuildingType.IsDailyProject &&
                        (b.BuildingType == DefaultBuildingTypes.SettlementDailyHousing ||
                         HasStringIdToken(b.BuildingType, "housing") ||
                         b.BuildingType.HasEffect(BuildingEffectEnum.Prosperity)));

                case "Militia":
                    return town.Buildings.FirstOrDefault(b =>
                        b?.BuildingType != null &&
                        b.BuildingType.IsDailyProject &&
                        (b.BuildingType == DefaultBuildingTypes.SettlementDailyTrainMilitia ||
                         b.BuildingType == DefaultBuildingTypes.CastleDailyRaiseTroops ||
                         b.BuildingType == DefaultBuildingTypes.CastleDailyDrills ||
                         HasStringIdToken(b.BuildingType, "militia") ||
                         b.BuildingType.HasEffect(BuildingEffectEnum.Militia)));

                case "Irrigation":
                    return town.Buildings.FirstOrDefault(b =>
                        b?.BuildingType != null &&
                        b.BuildingType.IsDailyProject &&
                        (b.BuildingType == DefaultBuildingTypes.SettlementDailyIrrigation ||
                         b.BuildingType == DefaultBuildingTypes.CastleDailyIrrigation ||
                         HasStringIdToken(b.BuildingType, "irrigation")));

                case "Festivals":
                    return town.Buildings.FirstOrDefault(b =>
                        b?.BuildingType != null &&
                        b.BuildingType.IsDailyProject &&
                        (b.BuildingType == DefaultBuildingTypes.SettlementDailyFestivalAndGames ||
                         HasStringIdToken(b.BuildingType, "festival") ||
                         b.BuildingType.HasEffect(BuildingEffectEnum.Loyalty)));

                case "KeepCurrent":
                default:
                    return null;
            }
        }

        private static bool ShouldUseLoyaltyDailyProject(Town town)
        {
            float threshold = Settings.Instance.LoyaltyCriticalThreshold;
            if (IsLoyaltyDailyProject(town.CurrentDefaultBuilding))
            {
                float exitThreshold = Math.Min(
                    RebellionPausePolicy.MaxResumeAboveLoyalty,
                    threshold + Math.Max(0f, Settings.Instance.DailyProjectHysteresis));
                return town.Loyalty <= exitThreshold;
            }

            return town.Loyalty < threshold;
        }

        private static bool ShouldUseFoodDailyProject(Town town)
        {
            float threshold = Settings.Instance.FoodDeficitThreshold;
            bool isFoodCurrent = town.IsCastle
                ? IsCastleFoodDailyProject(town.CurrentDefaultBuilding)
                : IsTownFoodDailyProject(town.CurrentDefaultBuilding);
            float hysteresis = isFoodCurrent ? Math.Max(0f, Settings.Instance.DailyProjectHysteresis) : 0f;
            bool negativeTrendLowStock = town.FoodChange < 0f && town.FoodStocks < Math.Max(threshold + hysteresis, 50f);

            return town.FoodStocks < threshold + hysteresis || negativeTrendLowStock;
        }

        private static bool IsLoyaltyDailyProject(Building building)
        {
            var bType = building?.BuildingType;
            return bType != null &&
                bType.IsDailyProject &&
                (bType == DefaultBuildingTypes.SettlementDailyFestivalAndGames ||
                 bType.HasEffect(BuildingEffectEnum.Loyalty));
        }

        private static bool IsCastleFoodDailyProject(Building building)
        {
            var bType = building?.BuildingType;
            return bType != null &&
                bType.IsDailyProject &&
                (bType == DefaultBuildingTypes.CastleDailyIrrigation ||
                 HasStringIdToken(bType, "irrigation") ||
                 bType.HasEffect(BuildingEffectEnum.FoodProduction) ||
                 bType.HasEffect(BuildingEffectEnum.FoodStock));
        }

        private static bool IsTownFoodDailyProject(Building building)
        {
            var bType = building?.BuildingType;
            return bType != null &&
                bType.IsDailyProject &&
                (bType == DefaultBuildingTypes.SettlementDailyIrrigation ||
                 HasStringIdToken(bType, "irrigation") ||
                 bType.HasEffect(BuildingEffectEnum.FoodProduction) ||
                 bType.HasEffect(BuildingEffectEnum.FoodStock));
        }

        private static bool HasStringIdToken(BuildingType buildingType, string token)
        {
            return buildingType.StringId != null &&
                buildingType.StringId.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}
