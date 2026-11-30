using BannerlordSmartSuite.Core.Config;
using BannerlordSmartSuite.Core.Plugins;
using TaleWorlds.CampaignSystem;

namespace BannerlordSmartSuite.SmartSteward
{
    public class SmartStewardPlugin : SmartSuitePluginBase
    {
        public override string Id => "SmartSteward";
        public override string Name => "Smart Steward";
        public override bool IsEnabled => Settings.Instance.ModEnabled && Settings.Instance.SmartStewardEnabled;

        public override void RegisterCampaignBehaviors(CampaignGameStarter starter)
        {
            if (starter != null)
            {
                starter.AddBehavior(new SmartStewardBehavior());
            }
        }
    }
}
