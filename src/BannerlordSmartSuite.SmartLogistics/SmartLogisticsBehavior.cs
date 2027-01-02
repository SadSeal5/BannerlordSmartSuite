using System;
using BannerlordSmartSuite.Core.Config;
using BannerlordSmartSuite.Core.Diagnostics;
using BannerlordSmartSuite.Core.Localization;
using BannerlordSmartSuite.Core.Logging;
using BannerlordSmartSuite.Core.Safe;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.ComponentInterfaces;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Library;

namespace BannerlordSmartSuite.SmartLogistics
{
    public class SmartLogisticsBehavior : CampaignBehaviorBase
    {
        private double _lastFoodAlertDay = -1.0;
        private double _lastWoundedAlertDay = -1.0;
        private double _lastMoraleAlertDay = -1.0;
        private double _lastOverburdenedAlertDay = -1.0;
        private double _lastGoldAlertDay = -1.0;

        public override void RegisterEvents()
        {
            CampaignEvents.DailyTickPartyEvent.AddNonSerializedListener(this, OnDailyTickParty);
            CampaignEvents.OnGameLoadedEvent.AddNonSerializedListener(this, OnGameLoaded);
        }

        public override void SyncData(IDataStore dataStore)
        {
            // Transient monitoring; no save state needed.
        }

        private void OnGameLoaded(CampaignGameStarter starter)
        {
            _lastFoodAlertDay = -1.0;
            _lastWoundedAlertDay = -1.0;
            _lastMoraleAlertDay = -1.0;
            _lastOverburdenedAlertDay = -1.0;
            _lastGoldAlertDay = -1.0;
        }

        private void OnDailyTickParty(MobileParty party)
        {
            if (party == null || party != MobileParty.MainParty || !party.IsActive)
                return;

            Settings settings = Settings.Instance;
            if (settings == null || !settings.ModEnabled || !settings.SmartLogisticsEnabled)
                return;

            Hero mainHero = CampaignSafe.MainHero;
            Clan playerClan = CampaignSafe.PlayerClan;
            if (mainHero == null || mainHero.IsPrisoner || party.MemberRoster == null)
                return;

            try
            {
                double today = CampaignTime.Now.ToDays;
                int cooldown = settings.LogisticsAlertCooldownDays;

                // Food runway
                float foodDays = LogisticsEvaluator.EstimateFoodDays(party.ItemRoster?.TotalFood ?? 0, party.FoodChange);
                if (foodDays < settings.LogisticsMinFoodDays && LogisticsEvaluator.ShouldFireAlert(today, _lastFoodAlertDay, cooldown))
                {
                    _lastFoodAlertDay = today;
                    EmitAlert(
                        $"Low food supply: ~{foodDays:F1} day(s)",
                        $"[Smart Logistics] Low food supply (~{foodDays:F1} days left).",
                        $"[Smart Logistics] Düşük erzak uyarısı (~{foodDays:F1} günlük yemek kaldı).",
                        0xFFFF7F50);
                }

                // Wounded ratio
                float woundedPct = LogisticsEvaluator.ComputeWoundedPercent(party.MemberRoster.TotalWounded, party.MemberRoster.TotalManCount);
                if (woundedPct >= settings.LogisticsMaxWoundedPercent && LogisticsEvaluator.ShouldFireAlert(today, _lastWoundedAlertDay, cooldown))
                {
                    _lastWoundedAlertDay = today;
                    EmitAlert(
                        $"High wounded ratio: {woundedPct:F0}%",
                        $"[Smart Logistics] High wounded ratio: {woundedPct:F0}% of party.",
                        $"[Smart Logistics] Yüksek yaralı oranı: birliğin %{woundedPct:F0}'i yaralı.",
                        0xFFFF6B6B);
                }

                // Morale
                if (party.Morale < settings.LogisticsMinMorale && LogisticsEvaluator.ShouldFireAlert(today, _lastMoraleAlertDay, cooldown))
                {
                    _lastMoraleAlertDay = today;
                    EmitAlert(
                        $"Low party morale: {party.Morale:F0}",
                        $"[Smart Logistics] Low morale warning ({party.Morale:F0} < {settings.LogisticsMinMorale}).",
                        $"[Smart Logistics] Düşük moral uyarısı ({party.Morale:F0} < {settings.LogisticsMinMorale}).",
                        0xFFFFB347);
                }

                // Overburdened
                if (party.TotalWeightCarried > party.InventoryCapacity && LogisticsEvaluator.ShouldFireAlert(today, _lastOverburdenedAlertDay, cooldown))
                {
                    _lastOverburdenedAlertDay = today;
                    EmitAlert(
                        $"Party overburdened: {party.TotalWeightCarried:F0}/{party.InventoryCapacity}",
                        $"[Smart Logistics] Party is overburdened ({party.TotalWeightCarried:F0}/{party.InventoryCapacity}).",
                        $"[Smart Logistics] Aşırı yük uyarısı ({party.TotalWeightCarried:F0}/{party.InventoryCapacity}).",
                        0xFFE5A93C);
                }

                // Wage runway
                ClanFinanceModel financeModel = Campaign.Current?.Models?.ClanFinanceModel;
                if (financeModel != null && playerClan != null)
                {
                    float netDaily = financeModel.CalculateClanGoldChange(playerClan).ResultNumber;
                    float runwayDays = LogisticsEvaluator.EstimateWageRunwayDays(mainHero.Gold, netDaily);
                    if (runwayDays < settings.LogisticsWageRunwayDays && LogisticsEvaluator.ShouldFireAlert(today, _lastGoldAlertDay, cooldown))
                    {
                        _lastGoldAlertDay = today;
                        EmitAlert(
                            $"Low gold runway: ~{runwayDays:F1} day(s) (net {netDaily:F0}/day)",
                            $"[Smart Logistics] Gold runway critical (~{runwayDays:F1} days left, {netDaily:F0}g/day).",
                            $"[Smart Logistics] Altın rezervi kritik (~{runwayDays:F1} gün kaldı, günlük {netDaily:F0}).",
                            0xFFFF4500);
                    }
                }
            }
            catch (Exception ex)
            {
                SuiteLogger.Error("Error in SmartLogistics daily check.", ex);
            }
        }

        private static void EmitAlert(string diagSummary, string enMessage, string trMessage, uint colorArgb)
        {
            SuiteDiagnostics.Record("SmartLogistics", diagSummary);
            string msg = SuiteLocalization.Select(enMessage, trMessage);
            InformationManager.DisplayMessage(new InformationMessage(msg, Color.FromUint(colorArgb)));
        }
    }
}
