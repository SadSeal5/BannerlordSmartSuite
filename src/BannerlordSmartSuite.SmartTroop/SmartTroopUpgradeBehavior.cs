using BannerlordSmartSuite.Core.Config;
using BannerlordSmartSuite.Core.Localization;
using BannerlordSmartSuite.Core.Logging;
using BannerlordSmartSuite.Core.Safe;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;
using TaleWorlds.ScreenSystem;

namespace BannerlordSmartSuite.SmartTroop
{
    public class SmartTroopUpgradeBehavior : CampaignBehaviorBase
    {
        // Battle XP is committed and casualties settled only after the mission ends, so the
        // post-battle upgrade waits until the player's encounter is fully resolved.
        private bool _upgradeAfterBattlePending;

        public override void RegisterEvents()
        {
            CampaignEvents.HourlyTickPartyEvent.AddNonSerializedListener(this, OnHourlyTickParty);
            CampaignEvents.OnMissionEndedEvent.AddNonSerializedListener(this, OnMissionEnded);
            CampaignEvents.OnGameLoadedEvent.AddNonSerializedListener(this, OnGameLoaded);
            CampaignEvents.TickEvent.AddNonSerializedListener(this, OnTick);
        }

        public override void SyncData(IDataStore dataStore)
        {
            // Empty - Mod state is driven by MCM settings and game state
        }

        private void OnHourlyTickParty(MobileParty party)
        {
            if (party == null || !Settings.Instance.ModEnabled || !Settings.Instance.SmartTroopUpgradeEnabled)
                return;

            if (GameStateManager.Current?.ActiveState is PartyState ||
                GameStateManager.Current?.ActiveState is InventoryState ||
                (ScreenManager.TopScreen != null && ScreenManager.TopScreen.GetType().Name.Contains("Party")))
            {
                return;
            }

            // Never change the roster of a party that is still in a battle: the battle tracks its troops by type.
            if (party.MapEvent != null || party.IsDisbanding || (party.CurrentSettlement != null && (party.CurrentSettlement.IsUnderSiege || party.CurrentSettlement.SiegeEvent != null)))
                return;

            Clan playerClan = CampaignSafe.PlayerClan;
            if (party == MobileParty.MainParty)
            {
                TroopUpgradeManager.RunUpgradeForParty(party);
            }
            else if (Settings.Instance.UpgradeClanParties && playerClan != null && party.ActualClan == playerClan && party.IsLordParty)
            {
                TroopUpgradeManager.RunUpgradeForParty(party);
            }
            else if (Settings.Instance.UpgradeGarrisons && party.IsGarrison && playerClan != null && (party.ActualClan == playerClan || party.CurrentSettlement?.OwnerClan == playerClan))
            {
                TroopUpgradeManager.RunUpgradeForParty(party);
            }
        }

        private void OnMissionEnded(IMission mission)
        {
            if (!Settings.Instance.ModEnabled || !Settings.Instance.SmartTroopUpgradeEnabled)
                return;

            if (mission is TaleWorlds.MountAndBlade.Mission m &&
                (m.IsFieldBattle || m.IsSiegeBattle || m.IsNavalBattle || m.IsNavalRaidBattle || m.CombatType == TaleWorlds.MountAndBlade.Mission.MissionCombatType.Combat))
            {
                _upgradeAfterBattlePending = true;
            }
        }

        private void TryRunPendingBattleUpgrade()
        {
            if (!_upgradeAfterBattlePending)
                return;

            MobileParty mainParty = MobileParty.MainParty;
            if (mainParty == null)
            {
                _upgradeAfterBattlePending = false;
                return;
            }

            if (mainParty.MapEvent != null || PlayerEncounter.Current != null)
                return;

            _upgradeAfterBattlePending = false;
            TroopUpgradeManager.RunUpgrade();
        }

        private void OnGameLoaded(CampaignGameStarter starter)
        {
            _upgradeAfterBattlePending = false;
            if (Settings.Instance.ModEnabled && Settings.Instance.SmartTroopUpgradeEnabled)
            {
                TroopUpgradeManager.RunUpgrade();
            }
        }

        private void OnTick(float dt)
        {
            if (!Settings.Instance.ModEnabled || !Settings.Instance.SmartTroopUpgradeEnabled)
                return;

            if (GameStateManager.Current?.ActiveState is PartyState ||
                GameStateManager.Current?.ActiveState is InventoryState ||
                (ScreenManager.TopScreen != null && ScreenManager.TopScreen.GetType().Name.Contains("Party")))
            {
                return;
            }

            TryRunPendingBattleUpgrade();

            if (!Input.IsKeyPressed(InputKey.U))
                return;

            bool ctrlDown = Input.IsKeyDown(InputKey.LeftControl) || Input.IsKeyDown(InputKey.RightControl);
            bool shiftDown = Input.IsKeyDown(InputKey.LeftShift) || Input.IsKeyDown(InputKey.RightShift);
            if (!ctrlDown || !shiftDown)
                return;

            MobileParty mainParty = MobileParty.MainParty;
            if (mainParty == null || mainParty.MapEvent != null || PlayerEncounter.Current != null)
                return;

            int upgraded = TroopUpgradeManager.RunUpgrade(showSummary: false);
            SuiteLogger.DebugLog($"Manual upgrade hotkey triggered: {upgraded} troop(s) upgraded.");
            string message = SuiteLocalization.Select(
                $"[Smart Troop Upgrade] Manual upgrade processed: {upgraded} troop(s) upgraded.",
                $"[Akıllı Birlik Terfi] Manuel terfi tamamlandı: {upgraded} birlik terfi ettirildi.");
            InformationManager.DisplayMessage(new InformationMessage(message));
        }
    }
}
