using BannerlordSmartSuite.Core.Config;
using BannerlordSmartSuite.Core.Logging;
using BannerlordSmartSuite.Core.Safe;
using System;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.CampaignSystem.Settlements.Buildings;

namespace BannerlordSmartSuite.AutoSettlement
{
    public class AutoSettlementBehavior : CampaignBehaviorBase
    {
        private const string PausedQueuesSaveKey = "BannerlordSmartSuite_AutoSettlement_PausedQueues";

        private RebellionPauseStore _pauseStore = new RebellionPauseStore();

        public override void RegisterEvents()
        {
            CampaignEvents.DailyTickSettlementEvent.AddNonSerializedListener(this, OnDailyTickSettlement);
            CampaignEvents.OnBuildingLevelChangedEvent.AddNonSerializedListener(this, OnBuildingLevelChanged);
            CampaignEvents.OnSettlementOwnerChangedEvent.AddNonSerializedListener(this, OnSettlementOwnerChanged);
        }

        private void OnSettlementOwnerChanged(Settlement settlement, bool openToClaim, Hero newOwner, Hero oldOwner, Hero capturerHero, TaleWorlds.CampaignSystem.Actions.ChangeOwnerOfSettlementAction.ChangeOwnerOfSettlementDetail detail)
        {
            if (settlement == null || !settlement.IsFortification || settlement.Town == null)
                return;

            Clan playerClan = CampaignSafe.PlayerClan;
            if (playerClan == null)
                return;

            if (newOwner?.Clan != playerClan)
            {
                if (_pauseStore.Count > 0)
                {
                    _pauseStore.Remove(settlement.StringId);
                }
                return;
            }

            if (!Settings.Instance.ModEnabled || !Settings.Instance.AutoSettlementBuilderEnabled)
                return;

            try
            {
                SettlementNeedEvaluator.EvaluateAndEnqueue(settlement.Town, _pauseStore);
                DailyProjectEvaluator.EvaluateDailyProject(settlement.Town, _pauseStore.HasPaused(settlement.StringId));
            }
            catch (Exception ex)
            {
                SuiteLogger.Error($"Error in OnSettlementOwnerChanged for '{settlement.Name}'.", ex);
            }
        }

        private void OnDailyTickSettlement(Settlement settlement)
        {
            if (settlement == null || !settlement.IsFortification || settlement.Town == null)
                return;

            Clan playerClan = CampaignSafe.PlayerClan;
            if (playerClan == null || settlement.OwnerClan != playerClan)
            {
                // The fief was lost: a queue paused for rebellion risk no longer belongs to the player.
                if (_pauseStore.Count > 0)
                {
                    _pauseStore.Remove(settlement.StringId);
                }
                return;
            }

            if (!Settings.Instance.ModEnabled || !Settings.Instance.AutoSettlementBuilderEnabled)
            {
                // Never leave a queue stranded in the paused state when the builder is switched off.
                if (_pauseStore.HasPaused(settlement.StringId))
                {
                    SettlementNeedEvaluator.RestorePausedQueue(settlement.Town, _pauseStore);
                }

                return;
            }

            try
            {
                SettlementNeedEvaluator.EvaluateAndEnqueue(settlement.Town, _pauseStore);
                DailyProjectEvaluator.EvaluateDailyProject(settlement.Town, _pauseStore.HasPaused(settlement.StringId));
            }
            catch (Exception ex)
            {
                SuiteLogger.Error($"Error in OnDailyTickSettlement for '{settlement.Name}'.", ex);
            }
        }

        private void OnBuildingLevelChanged(Town town, Building building, int levelChange)
        {
            Clan playerClan = CampaignSafe.PlayerClan;
            if (town == null || playerClan == null || town.OwnerClan != playerClan)
                return;

            string settlementId = town.Settlement?.StringId;
            if (!Settings.Instance.ModEnabled || !Settings.Instance.AutoSettlementBuilderEnabled)
            {
                if (_pauseStore.HasPaused(settlementId))
                {
                    SettlementNeedEvaluator.RestorePausedQueue(town, _pauseStore);
                }

                return;
            }

            try
            {
                SettlementNeedEvaluator.EvaluateAndEnqueue(town, _pauseStore);
                DailyProjectEvaluator.EvaluateDailyProject(town, _pauseStore.HasPaused(settlementId));
            }
            catch (Exception ex)
            {
                SuiteLogger.Error($"Error in OnBuildingLevelChanged for '{town.Name}'.", ex);
            }
        }

        public override void SyncData(IDataStore dataStore)
        {
            // Only a plain string is saved (no custom types), so saves stay loadable without the mod.
            try
            {
                string pausedQueues = dataStore.IsSaving ? _pauseStore.Serialize() : null;
                dataStore.SyncData(PausedQueuesSaveKey, ref pausedQueues);
                if (dataStore.IsLoading)
                {
                    _pauseStore = RebellionPauseStore.Deserialize(pausedQueues);
                }
            }
            catch (Exception ex)
            {
                SuiteLogger.Error("Error syncing paused construction queues.", ex);
                if (dataStore.IsLoading)
                {
                    _pauseStore = new RebellionPauseStore();
                }
            }
        }
    }
}
