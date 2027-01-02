using System;
using BannerlordSmartSuite.Core.Config;
using BannerlordSmartSuite.Core.Logging;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.CampaignSystem.ViewModelCollection.Inventory;
using TaleWorlds.Core;
using TaleWorlds.InputSystem;
using TaleWorlds.ScreenSystem;

namespace BannerlordSmartSuite.SmartLoadout
{
    public class SmartLoadoutBehavior : CampaignBehaviorBase
    {
        private readonly SmartLoadoutOverlay _overlay = new SmartLoadoutOverlay();

        public override void RegisterEvents()
        {
            CampaignEvents.TickEvent.AddNonSerializedListener(this, OnTick);
            CampaignEvents.OnGameLoadedEvent.AddNonSerializedListener(this, OnGameLoaded);
        }

        public override void SyncData(IDataStore dataStore)
        {
            // Transient UI behavior; no save state needed.
        }

        private void OnGameLoaded(CampaignGameStarter starter)
        {
            _overlay.Detach();
        }

        private void OnTick(float dt)
        {
            try
            {
                Settings settings = Settings.Instance;
                if (settings == null || !settings.ModEnabled || !settings.SmartLoadoutEnabled)
                {
                    if (_overlay.IsAttached)
                    {
                        _overlay.Detach();
                    }
                    return;
                }

                bool inInventory = GameStateManager.Current?.ActiveState is InventoryState;
                if (!inInventory)
                {
                    if (_overlay.IsAttached)
                    {
                        _overlay.Detach();
                    }
                    return;
                }

                SPInventoryVM vm = SPInventoryVMPatch.ActiveVM;
                _overlay.EnsureAttached(ScreenManager.TopScreen, vm);

                if (vm != null && Input.IsKeyPressed(InputKey.L))
                {
                    bool ctrlDown = Input.IsKeyDown(InputKey.LeftControl) || Input.IsKeyDown(InputKey.RightControl);
                    bool shiftDown = Input.IsKeyDown(InputKey.LeftShift) || Input.IsKeyDown(InputKey.RightShift);
                    if (ctrlDown && shiftDown)
                    {
                        SmartLoadoutApplier.ApplyToCurrentInventoryCharacter(vm);
                    }
                }
            }
            catch (Exception ex)
            {
                SuiteLogger.Error("[SmartLoadout] Error in OnTick:", ex);
            }
        }

        public void Cleanup()
        {
            _overlay.Detach();
        }
    }
}
