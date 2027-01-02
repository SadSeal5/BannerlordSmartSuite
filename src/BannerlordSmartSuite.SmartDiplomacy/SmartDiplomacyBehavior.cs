using System;
using BannerlordSmartSuite.Core.Config;
using BannerlordSmartSuite.Core.Diagnostics;
using BannerlordSmartSuite.Core.Localization;
using BannerlordSmartSuite.Core.Logging;
using BannerlordSmartSuite.Core.Safe;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.Library;

namespace BannerlordSmartSuite.SmartDiplomacy
{
    public class SmartDiplomacyBehavior : CampaignBehaviorBase
    {
        private const int AlertCooldownDays = 3;
        private double _lastInfluenceAlertDay = -1.0;
        private double _lastPrisonerLordAlertDay = -1.0;

        public override void RegisterEvents()
        {
            CampaignEvents.WarDeclared.AddNonSerializedListener(this, OnWarDeclared);
            CampaignEvents.MakePeace.AddNonSerializedListener(this, OnMakePeace);
            CampaignEvents.DailyTickClanEvent.AddNonSerializedListener(this, OnDailyTickClan);
            CampaignEvents.OnGameLoadedEvent.AddNonSerializedListener(this, OnGameLoaded);
        }

        public override void SyncData(IDataStore dataStore)
        {
            // Transient monitoring; no save state needed.
        }

        private void OnGameLoaded(CampaignGameStarter starter)
        {
            _lastInfluenceAlertDay = -1.0;
            _lastPrisonerLordAlertDay = -1.0;
        }

        private void OnWarDeclared(IFaction faction1, IFaction faction2, DeclareWarAction.DeclareWarDetail detail)
        {
            Settings settings = Settings.Instance;
            if (settings == null || !settings.ModEnabled || !settings.SmartDiplomacyEnabled)
                return;

            Clan playerClan = CampaignSafe.PlayerClan;
            IFaction playerFaction = playerClan?.MapFaction;
            if (playerFaction == null || (faction1 != playerFaction && faction2 != playerFaction))
                return;

            IFaction enemy = faction1 == playerFaction ? faction2 : faction1;
            SuiteDiagnostics.Record("SmartDiplomacy", $"War declared with {enemy?.Name}", detail.ToString());
        }

        private void OnMakePeace(IFaction faction1, IFaction faction2, MakePeaceAction.MakePeaceDetail detail)
        {
            Settings settings = Settings.Instance;
            if (settings == null || !settings.ModEnabled || !settings.SmartDiplomacyEnabled)
                return;

            Clan playerClan = CampaignSafe.PlayerClan;
            IFaction playerFaction = playerClan?.MapFaction;
            if (playerFaction == null || (faction1 != playerFaction && faction2 != playerFaction))
                return;

            IFaction other = faction1 == playerFaction ? faction2 : faction1;
            SuiteDiagnostics.Record("SmartDiplomacy", $"Peace made with {other?.Name}", detail.ToString());
        }

        private void OnDailyTickClan(Clan clan)
        {
            Clan playerClan = CampaignSafe.PlayerClan;
            if (clan == null || playerClan == null || clan != playerClan)
                return;

            Settings settings = Settings.Instance;
            if (settings == null || !settings.ModEnabled || !settings.SmartDiplomacyEnabled)
                return;

            try
            {
                double today = CampaignTime.Now.ToDays;
                bool inKingdom = playerClan.Kingdom != null;

                if (DiplomacyEvaluator.ShouldWarnLowInfluence(inKingdom, playerClan.Influence, settings.DiplomacyLowInfluenceThreshold)
                    && DiplomacyEvaluator.ShouldFireAlert(today, _lastInfluenceAlertDay, AlertCooldownDays))
                {
                    _lastInfluenceAlertDay = today;
                    string summary = $"Low kingdom influence: {playerClan.Influence:F0}/{settings.DiplomacyLowInfluenceThreshold}";
                    SuiteDiagnostics.Record("SmartDiplomacy", summary);

                    if (settings.DiplomacyNotificationsEnabled)
                    {
                        string msg = SuiteLocalization.Select(
                            $"[Smart Diplomacy] Low influence warning ({playerClan.Influence:F0} < {settings.DiplomacyLowInfluenceThreshold}).",
                            $"[Smart Diplomacy] Düşük nüfuz uyarısı ({playerClan.Influence:F0} < {settings.DiplomacyLowInfluenceThreshold}).");
                        InformationManager.DisplayMessage(new InformationMessage(msg, Color.FromUint(0xFFE5A93C)));
                    }
                }

                int heroPrisoners = CountHeldHeroPrisoners(MobileParty.MainParty);
                if (heroPrisoners > 0 && DiplomacyEvaluator.ShouldFireAlert(today, _lastPrisonerLordAlertDay, AlertCooldownDays))
                {
                    _lastPrisonerLordAlertDay = today;
                    SuiteDiagnostics.Record("SmartDiplomacy", $"Holding {heroPrisoners} noble prisoner(s)", "Consider ransom, barter, or dungeon deposit");

                    if (settings.DiplomacyNotificationsEnabled)
                    {
                        string msg = SuiteLocalization.Select(
                            $"[Smart Diplomacy] You are holding {heroPrisoners} lord prisoner(s).",
                            $"[Smart Diplomacy] Birliğinizde {heroPrisoners} esir lord bulunuyor.");
                        InformationManager.DisplayMessage(new InformationMessage(msg, Color.FromUint(0xFFD6A2E8)));
                    }
                }
            }
            catch (Exception ex)
            {
                SuiteLogger.Error("Error in SmartDiplomacy daily check.", ex);
            }
        }

        private static int CountHeldHeroPrisoners(MobileParty party)
        {
            if (party?.PrisonRoster == null || party.PrisonRoster.TotalHeroes <= 0)
                return 0;

            int count = 0;
            for (int i = 0; i < party.PrisonRoster.Count; i++)
            {
                TroopRosterElement element = party.PrisonRoster.GetElementCopyAtIndex(i);
                if (element.Character != null && element.Character.IsHero && element.Number > 0)
                    count += element.Number;
            }
            return count;
        }
    }
}
