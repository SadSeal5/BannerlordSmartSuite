using System;
using BannerlordSmartSuite.Core.Config;
using BannerlordSmartSuite.Core.Diagnostics;
using BannerlordSmartSuite.Core.Localization;
using BannerlordSmartSuite.Core.Logging;
using BannerlordSmartSuite.Core.Safe;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Library;

namespace BannerlordSmartSuite.SmartGarrison
{
    public class SmartGarrisonBehavior : CampaignBehaviorBase
    {
        private const float BorderDistanceSquared = 120f * 120f;

        public override void RegisterEvents()
        {
            CampaignEvents.DailyTickSettlementEvent.AddNonSerializedListener(this, OnDailyTickSettlement);
        }

        public override void SyncData(IDataStore dataStore)
        {
            // Transient behavior; no save state needed.
        }

        private void OnDailyTickSettlement(Settlement settlement)
        {
            if (settlement == null || !settlement.IsFortification || settlement.Town == null)
                return;

            Settings settings = Settings.Instance;
            if (settings == null || !settings.ModEnabled || !settings.SmartGarrisonEnabled)
                return;

            Clan playerClan = CampaignSafe.PlayerClan;
            if (playerClan == null || settlement.OwnerClan != playerClan)
                return;

            MobileParty garrisonParty = settlement.Town.GarrisonParty;
            if (garrisonParty == null)
                return;

            try
            {
                bool isAtWar = IsClanAtWar(playerClan);
                bool isBorder = settlement.IsUnderSiege || settlement.SiegeEvent != null || IsNearHostileSettlement(settlement, playerClan);
                int targetWage = GarrisonPlanner.ComputeTargetWageLimit(
                    isBorder,
                    isAtWar,
                    settings.GarrisonBorderWageLimit,
                    settings.GarrisonInteriorWageLimit,
                    settings.GarrisonWarBudgetMultiplier);

                int currentWage = garrisonParty.PaymentLimit;
                if (currentWage == targetWage)
                    return;

                garrisonParty.SetWagePaymentLimit(targetWage);
                string role = isBorder ? "border" : "interior";
                SuiteDiagnostics.Record(
                    "SmartGarrison",
                    $"Updated {settlement.Name} garrison wage limit: {currentWage} -> {targetWage}",
                    $"Status: {role}, at war: {isAtWar}");

                if (settings.GarrisonNotificationsEnabled)
                {
                    string roleTr = isBorder ? "sınır" : "iç";
                    string msg = SuiteLocalization.Select(
                        $"[Smart Garrison] {settlement.Name} ({role}) wage limit set to {targetWage}.",
                        $"[Smart Garrison] {settlement.Name} ({roleTr}) garnizon maaş sınırı {targetWage} olarak ayarlandı.");
                    InformationManager.DisplayMessage(new InformationMessage(msg, Color.FromUint(0xFF9AC5F4)));
                }
            }
            catch (Exception ex)
            {
                SuiteLogger.Error($"Error updating garrison budget for '{settlement.Name}'.", ex);
            }
        }

        private static bool IsClanAtWar(Clan playerClan)
        {
            IFaction playerFaction = playerClan?.MapFaction;
            if (playerFaction == null || Campaign.Current?.Factions == null)
                return false;

            foreach (IFaction faction in Campaign.Current.Factions)
            {
                if (faction != null && faction != playerFaction && playerFaction.IsAtWarWith(faction))
                    return true;
            }

            return false;
        }

        private static bool IsNearHostileSettlement(Settlement settlement, Clan playerClan)
        {
            if (settlement == null || playerClan?.MapFaction == null || Settlement.All == null)
                return false;

            var pos = settlement.GatePosition;
            foreach (Settlement other in Settlement.All)
            {
                if (other == null || other == settlement || !other.IsFortification || other.MapFaction == null)
                    continue;

                if (!playerClan.MapFaction.IsAtWarWith(other.MapFaction))
                    continue;

                if (pos.DistanceSquared(other.GatePosition) <= BorderDistanceSquared)
                    return true;
            }

            return false;
        }
    }
}
