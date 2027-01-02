using BannerlordSmartSuite.Core.Config;
using BannerlordSmartSuite.Core.Plugins;
using TaleWorlds.CampaignSystem;

namespace BannerlordSmartSuite.SmartSmithing
{
    public class SmartSmithingPlugin : SmartSuitePluginBase
    {
        public override string Id => "SmartSmithing";
        public override string Name => "Smart Smithing";
        public override bool IsEnabled => Settings.Instance.ModEnabled && Settings.Instance.SmartSmithingEnabled;

        public override void RegisterCampaignBehaviors(CampaignGameStarter starter)
        {
            if (starter != null)
            {
                starter.AddBehavior(new SmartSmithingBehavior());
            }
        }
    }
}
