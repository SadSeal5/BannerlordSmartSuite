using BannerlordSmartSuite.Core.Config;
using BannerlordSmartSuite.Core.Diagnostics;
using BannerlordSmartSuite.Core.Localization;
using BannerlordSmartSuite.Core.Logging;
using BannerlordSmartSuite.Core.Safe;
using System;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.CampaignSystem.Settlements.Buildings;
using TaleWorlds.Library;

namespace BannerlordSmartSuite.AutoSettlement
{
    public static class SettlementNeedEvaluator
    {
        public static void EvaluateAndEnqueue(Town town)
        {
            if (town == null || !Settings.Instance.ModEnabled || !Settings.Instance.AutoSettlementBuilderEnabled)
                return;

            if (town.Settlement != null && (town.Settlement.IsUnderSiege || town.Settlement.SiegeEvent != null))
                return;

            if (Settings.Instance.EmergencyRebellionQueuePause)
            {
                if (town.Loyalty < 25f)
                {
                    if (town.BuildingsInProgress.Count > 0)
                    {
                        town.BuildingsInProgress.Clear();
                        SuiteDiagnostics.Record(
                            "AutoSettlement",
                            $"Paused construction at {town.Name} due to rebellion risk",
                            $"Loyalty: {town.Loyalty:F0}");
                        if (Settings.Instance.SettlementNotificationsEnabled)
                        {
                            string pauseMessage = SuiteLocalization.Select(
                                $"[Smart Settlement] Construction paused at {town.Name} to address rebellion risk (Loyalty: {town.Loyalty:F0}).",
                                $"[Smart Settlement] İsyan riskini önlemek için {town.Name} inşaatları duraklatıldı (Sadakat: {town.Loyalty:F0})."
                            );
                            InformationManager.DisplayMessage(new InformationMessage(pauseMessage, Color.FromUint(0xFFFF4500)));
                        }
                    }
                    return;
                }

                if (town.Loyalty <= 35f)
                {
                    // Keep queue clear while loyalty recovers so daily festivals remain active
                    return;
                }
            }

            try
            {
                while (town.BuildingsInProgress.Count < Settings.Instance.MaxBuildingQueueDepth)
                {
                    var candidates = town.Buildings
                        .Where(b => !b.BuildingType.IsDailyProject && b.CurrentLevel < BuildingType.MaxLevel && !town.BuildingsInProgress.Contains(b))
                        .ToList();

                    if (candidates.Count == 0)
                        break;

                    GetQueuedCrisisCoverage(town, out bool queuedHasLoyalty, out bool queuedHasFood, out bool queuedHasSecurity);

                    Building bestBuilding = null;
                    float highestScore = float.MinValue;

                    foreach (var candidate in candidates)
                    {
                        float score = CalculateScore(candidate, town, queuedHasLoyalty, queuedHasFood, queuedHasSecurity);
                        if (score > highestScore)
                        {
                            highestScore = score;
                            bestBuilding = candidate;
                        }
                    }

                    if (bestBuilding == null)
                        break;

                    town.BuildingsInProgress.Enqueue(bestBuilding);
                    SuiteDiagnostics.Record(
                        "AutoSettlement",
                        $"Queued {bestBuilding.Name} (Tier {bestBuilding.CurrentLevel + 1}) in {town.Name}",
                        $"Score: {highestScore:F1}");

                    if (Settings.Instance.SettlementNotificationsEnabled)
                    {
                        NotificationHelper.NotifyAutoQueued(town, bestBuilding);
                    }
                }

                if (town.BuildingsInProgress.Count > 0)
                {
                    TryAutoBoostConstructionFund(town);
                }
            }
            catch (Exception ex)
            {
                SuiteLogger.Error($"Error evaluating settlement needs for '{town.Name}'.", ex);
            }
        }

        public static float CalculateScore(
            Building candidate,
            Town town,
            bool queuedHasLoyalty = false,
            bool queuedHasFood = false,
            bool queuedHasSecurity = false)
        {
            if (candidate == null || candidate.BuildingType == null || town == null)
                return 0f;

            var bType = candidate.BuildingType;
            var input = new SettlementScoreInput(
                loyalty: town.Loyalty,
                loyaltyChange: town.LoyaltyChange,
                loyaltyCriticalThreshold: Settings.Instance.LoyaltyCriticalThreshold,
                foodStocks: town.FoodStocks,
                foodChange: town.FoodChange,
                foodDeficitThreshold: Settings.Instance.FoodDeficitThreshold,
                security: town.Security,
                securityCriticalThreshold: Settings.Instance.SecurityCriticalThreshold,
                isAtWar: IsAtWar(town),
                currentLevel: candidate.CurrentLevel,
                hasLoyaltyEffect: bType.HasEffect(BuildingEffectEnum.Loyalty),
                hasFoodProductionEffect: bType.HasEffect(BuildingEffectEnum.FoodProduction),
                hasFoodStockEffect: bType.HasEffect(BuildingEffectEnum.FoodStock),
                hasSecurityEffect: bType.HasEffect(BuildingEffectEnum.SecurityPerDay),
                hasConstructionEffect: bType.HasEffect(BuildingEffectEnum.ConstructionPerDay),
                isFortification: IsFortificationBuilding(candidate),
                hasEconomyEffect: bType.HasEffect(BuildingEffectEnum.Prosperity) || bType.HasEffect(BuildingEffectEnum.TaxPerDay),
                hasGarrisonEffect: bType.HasEffect(BuildingEffectEnum.GarrisonCapacity) || bType.HasEffect(BuildingEffectEnum.ExperiencePerDay),
                queuedHasLoyalty: queuedHasLoyalty,
                queuedHasFood: queuedHasFood,
                queuedHasSecurity: queuedHasSecurity
            );

            return SettlementScoring.CalculateScore(in input);
        }

        public static float CalculateScore(in SettlementScoreInput input)
        {
            return SettlementScoring.CalculateScore(in input);
        }

        private static void GetQueuedCrisisCoverage(
            Town town,
            out bool queuedHasLoyalty,
            out bool queuedHasFood,
            out bool queuedHasSecurity)
        {
            queuedHasLoyalty = false;
            queuedHasFood = false;
            queuedHasSecurity = false;

            foreach (var queued in town.BuildingsInProgress)
            {
                var qType = queued?.BuildingType;
                if (qType == null)
                    continue;

                if (qType.HasEffect(BuildingEffectEnum.Loyalty))
                    queuedHasLoyalty = true;

                if (qType.HasEffect(BuildingEffectEnum.FoodProduction) || qType.HasEffect(BuildingEffectEnum.FoodStock))
                    queuedHasFood = true;

                if (qType.HasEffect(BuildingEffectEnum.SecurityPerDay))
                    queuedHasSecurity = true;
            }
        }

        private static void TryAutoBoostConstructionFund(Town town)
        {
            Hero mainHero = CampaignSafe.MainHero ?? Hero.MainHero;
            if (!Settings.Instance.AutoBoostConstructionFund || mainHero == null)
                return;

            int fundAmount = Settings.Instance.AutoBoostFundAmount;
            if (fundAmount <= 0)
                return;

            if (mainHero.Gold > Settings.Instance.AutoBoostMinPlayerGold &&
                mainHero.Gold >= fundAmount &&
                town.BoostBuildingProcess < fundAmount)
            {
                GiveGoldAction.ApplyBetweenCharacters(mainHero, null, fundAmount, false);
                town.BoostBuildingProcess += fundAmount;
                SuiteDiagnostics.Record(
                    "AutoSettlement",
                    $"Boosted construction fund at {town.Name} by {fundAmount} gold",
                    $"Reserve: {town.BoostBuildingProcess}");

                if (Settings.Instance.SettlementNotificationsEnabled)
                {
                    NotificationHelper.NotifyConstructionBoost(town, fundAmount);
                }
            }
        }

        private static bool IsFortificationBuilding(Building building)
        {
            if (building == null || building.BuildingType == null)
                return false;

            if (building.BuildingType.HasEffect(BuildingEffectEnum.WallRepairSpeed))
                return true;

            if (building.BuildingType == DefaultBuildingTypes.SettlementFortifications ||
                building.BuildingType == DefaultBuildingTypes.CastleFortifications)
                return true;

            string id = building.BuildingType.StringId;
            return !string.IsNullOrEmpty(id) && id.IndexOf("fortification", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool IsAtWar(Town town)
        {
            var mapFaction = town?.Settlement?.MapFaction;
            if (mapFaction == null)
                return false;

            return mapFaction.FactionsAtWarWith != null && mapFaction.FactionsAtWarWith.Count > 0;
        }
    }
}
