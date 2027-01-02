using BannerlordSmartSuite.Core.Config;
using BannerlordSmartSuite.Core.Diagnostics;
using BannerlordSmartSuite.Core.Localization;
using BannerlordSmartSuite.Core.Logging;
using BannerlordSmartSuite.Core.Safe;
using System;
using System.Collections.Generic;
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
        public static void EvaluateAndEnqueue(Town town, RebellionPauseStore pauseStore)
        {
            if (town == null || !Settings.Instance.ModEnabled || !Settings.Instance.AutoSettlementBuilderEnabled)
                return;

            if (town.Settlement != null && (town.Settlement.IsUnderSiege || town.Settlement.SiegeEvent != null))
                return;

            string settlementId = town.Settlement?.StringId;
            bool isPaused = pauseStore != null && pauseStore.HasPaused(settlementId);
            // Castles have no Festivals and Games daily project, so pausing their queue gains nothing.
            bool pauseApplies = Settings.Instance.EmergencyRebellionQueuePause && !town.IsCastle;
            RebellionPauseAction pauseAction = RebellionPausePolicy.Decide(
                pauseApplies,
                town.Loyalty,
                isPaused,
                RebellionPausePolicy.ResolveResumeThreshold(
                    Settings.Instance.LoyaltyCriticalThreshold,
                    Settings.Instance.DailyProjectHysteresis));

            switch (pauseAction)
            {
                case RebellionPauseAction.Pause:
                    PauseQueue(town, pauseStore);
                    return;

                case RebellionPauseAction.Hold:
                    // A paused settlement is recovering: do not auto-queue yet so daily festivals remain active
                    return;

                case RebellionPauseAction.Resume:
                    RestorePausedQueue(town, pauseStore);
                    break;
            }

            if (town.Buildings == null || town.BuildingsInProgress == null)
                return;

            try
            {
                while (town.BuildingsInProgress.Count < Settings.Instance.MaxBuildingQueueDepth)
                {
                    var candidates = town.Buildings
                        .Where(b => b?.BuildingType != null && !b.BuildingType.IsDailyProject && b.CurrentLevel < BuildingType.MaxLevel && !town.BuildingsInProgress.Contains(b))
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

        private static void PauseQueue(Town town, RebellionPauseStore pauseStore)
        {
            string settlementId = town.Settlement?.StringId;
            if (pauseStore == null || !RebellionPauseStore.IsValidId(settlementId))
            {
                return;
            }

            if (town.BuildingsInProgress.Count == 0)
            {
                // Nothing to move aside, but remember the pause so the 25-35 band holds auto-queueing
                // until loyalty has really recovered (otherwise construction would restart at 25).
                if (!pauseStore.HasPaused(settlementId))
                {
                    pauseStore.Pause(settlementId, Array.Empty<string>());
                }

                return;
            }

            int pausedCount = town.BuildingsInProgress.Count;
            // Remember the queue (including manual choices) so it can be resumed once loyalty recovers.
            // Construction progress is stored on each Building, so nothing already built is lost.
            pauseStore.Pause(
                settlementId,
                town.BuildingsInProgress
                    .Where(b => b?.BuildingType != null)
                    .Select(b => b.BuildingType.StringId));

            town.BuildingsInProgress.Clear();
            SuiteDiagnostics.Record(
                "AutoSettlement",
                $"Paused construction at {town.Name} due to rebellion risk",
                $"Loyalty: {town.Loyalty:F0}, buildings saved for resume: {pausedCount}");

            if (Settings.Instance.SettlementNotificationsEnabled)
            {
                try
                {
                    string pauseMessage = SuiteLocalization.Select(
                        $"[Smart Suite] Construction paused at {town.Name} to address rebellion risk (Loyalty: {town.Loyalty:F0}). It will resume automatically once loyalty recovers.",
                        $"[Smart Suite] İsyan riskini önlemek için {town.Name} inşaatları duraklatıldı (Sadakat: {town.Loyalty:F0}). Sadakat toparlanınca otomatik olarak devam edecek."
                    );
                    InformationManager.DisplayMessage(new InformationMessage(pauseMessage, Color.FromUint(0xFFFF4500)));
                }
                catch { }
            }
        }

        /// <summary>
        /// Puts a queue that was paused for rebellion risk back in front of the current queue,
        /// skipping buildings that were finished or maxed out in the meantime.
        /// </summary>
        public static void RestorePausedQueue(Town town, RebellionPauseStore pauseStore)
        {
            if (town == null || pauseStore == null || town.Buildings == null || town.BuildingsInProgress == null)
                return;

            string settlementId = town.Settlement?.StringId;
            if (!pauseStore.TryTake(settlementId, out var pausedIds))
                return;

            try
            {
                var restored = new List<Building>();
                foreach (string typeId in pausedIds)
                {
                    Building building = town.Buildings.FirstOrDefault(b =>
                        b?.BuildingType != null &&
                        b.BuildingType.StringId == typeId &&
                        !b.BuildingType.IsDailyProject &&
                        b.CurrentLevel < BuildingType.MaxLevel);

                    if (building != null && !restored.Contains(building))
                        restored.Add(building);
                }

                if (restored.Count == 0)
                    return;

                var ordered = new List<Building>(restored);
                foreach (Building queued in town.BuildingsInProgress)
                {
                    if (queued != null && !ordered.Contains(queued))
                        ordered.Add(queued);
                }

                town.BuildingsInProgress.Clear();
                foreach (Building building in ordered)
                {
                    town.BuildingsInProgress.Enqueue(building);
                }

                SuiteDiagnostics.Record(
                    "AutoSettlement",
                    $"Resumed paused construction at {town.Name}",
                    $"Loyalty: {town.Loyalty:F0}, restored: {restored.Count}");

                if (Settings.Instance.SettlementNotificationsEnabled)
                {
                    try
                    {
                        string resumeMessage = SuiteLocalization.Select(
                            $"[Smart Suite] Rebellion risk has passed at {town.Name}; the paused construction queue was resumed (Loyalty: {town.Loyalty:F0}).",
                            $"[Smart Suite] {town.Name} için isyan riski geçti; duraklatılan inşaat kuyruğu devam ediyor (Sadakat: {town.Loyalty:F0})."
                        );
                        InformationManager.DisplayMessage(new InformationMessage(resumeMessage, Color.FromUint(0xFF32CD32)));
                    }
                    catch { }
                }
            }
            catch (Exception ex)
            {
                // Restore the saved queue IDs so a transient error does not permanently lose them.
                pauseStore.Pause(settlementId, pausedIds);
                SuiteLogger.Error($"Error resuming paused construction queue for '{town.Name}'.", ex);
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
            Hero mainHero = CampaignSafe.MainHero;
            if (!Settings.Instance.AutoBoostConstructionFund || mainHero == null)
                return;

            int fundAmount = Settings.Instance.AutoBoostFundAmount;
            if (fundAmount <= 0)
                return;

            // The minimum applies to the gold left after the deposit, so a boost never takes the player below it.
            // Vanilla consumes up to 500 reserve gold per day; top up only when less than a day remains so we do not
            // immediately double-deposit on the day after boosting.
            int refillThreshold = Math.Min(500, fundAmount);
            if ((long)mainHero.Gold - fundAmount >= Settings.Instance.AutoBoostMinPlayerGold &&
                mainHero.Gold >= fundAmount &&
                town.BoostBuildingProcess < refillThreshold)
            {
                // Our own notification replaces the vanilla gold message when settlement notifications are on.
                GiveGoldAction.ApplyBetweenCharacters(mainHero, null, fundAmount, Settings.Instance.SettlementNotificationsEnabled);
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
