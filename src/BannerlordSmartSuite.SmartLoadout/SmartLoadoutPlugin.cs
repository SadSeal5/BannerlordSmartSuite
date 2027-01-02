using BannerlordSmartSuite.Core.Config;
using BannerlordSmartSuite.Core.Plugins;
using HarmonyLib;
using TaleWorlds.CampaignSystem;

namespace BannerlordSmartSuite.SmartLoadout
{
    public class SmartLoadoutPlugin : SmartSuitePluginBase
    {
        private SmartLoadoutBehavior _behavior;

        public override string Id => "SmartLoadout";
        public override string Name => "Smart Loadout";
        public override bool IsEnabled => Settings.Instance.ModEnabled && Settings.Instance.SmartLoadoutEnabled;

        public override void RegisterPatches(Harmony harmony)
        {
            PatchClasses(harmony, typeof(SPInventoryVMPatch));
        }

        public override void RegisterCampaignBehaviors(CampaignGameStarter starter)
        {
            if (starter != null)
            {
                _behavior = new SmartLoadoutBehavior();
                starter.AddBehavior(_behavior);
            }
        }

        public override void OnSubModuleUnloaded()
        {
            _behavior?.Cleanup();
            _behavior = null;
        }
    }
}
