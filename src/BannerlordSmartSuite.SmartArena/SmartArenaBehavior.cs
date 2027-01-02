using System;
using BannerlordSmartSuite.Core.Config;
using BannerlordSmartSuite.Core.Diagnostics;
using BannerlordSmartSuite.Core.Localization;
using BannerlordSmartSuite.Core.Logging;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.CampaignSystem.TournamentGames;
using TaleWorlds.Library;

namespace BannerlordSmartSuite.SmartArena
{
    public class SmartArenaBehavior : CampaignBehaviorBase
    {
        public override void RegisterEvents()
        {
            CampaignEvents.AfterSettlementEntered.AddNonSerializedListener(this, OnAfterSettlementEntered);
        }

        public override void SyncData(IDataStore dataStore)
        {
            // Transient monitoring; no save state needed.
        }

        private void OnAfterSettlementEntered(MobileParty party, Settlement settlement, Hero hero)
        {
            if (party == null || party != MobileParty.MainParty || settlement == null || !settlement.IsTown || settlement.Town == null)
                return;

            Settings settings = Settings.Instance;
            if (settings == null || !settings.ModEnabled || !settings.SmartArenaEnabled)
                return;

            try
            {
                ITournamentManager manager = Campaign.Current?.TournamentManager;
                TournamentGame tournament = manager?.GetTournamentGame(settlement.Town);
                if (tournament == null)
                    return;

                int prizeValue = tournament.Prize?.Value ?? 0;
                if (!ArenaEvaluator.ShouldNotifyTournament(true, prizeValue, settings.ArenaMinPrizeValue))
                    return;

                string prizeName = tournament.Prize?.Name?.ToString() ?? SuiteLocalization.Select("Unknown Prize", "Bilinmeyen Ödül");
                SuiteDiagnostics.Record(
                    "SmartArena",
                    $"Active tournament in {settlement.Name}",
                    $"Prize: {prizeName} ({prizeValue}g)");

                if (settings.ArenaNotificationsEnabled)
                {
                    string msg = SuiteLocalization.Select(
                        $"[Smart Arena] Tournament active in {settlement.Name}! Prize: {prizeName} ({prizeValue}g).",
                        $"[Smart Arena] {settlement.Name} şehrinde aktif turnuva var! Ödül: {prizeName} ({prizeValue} altın).");
                    InformationManager.DisplayMessage(new InformationMessage(msg, Color.FromUint(0xFFFFD700)));
                }
            }
            catch (Exception ex)
            {
                SuiteLogger.Error($"Error checking tournament in '{settlement.Name}'.", ex);
            }
        }
    }
}
