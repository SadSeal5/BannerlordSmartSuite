using BannerlordSmartSuite.Core.Config;
using BannerlordSmartSuite.Core.Plugins;
using TaleWorlds.CampaignSystem;

namespace BannerlordSmartSuite.SmartGarrison
{
    public class SmartGarrisonPlugin : SmartSuitePluginBase
    {
        public override string Id => "SmartGarrison";
        public override string Name => "Smart Garrison";
        public override bool IsEnabled => Settings.Instance.ModEnabled && Settings.Instance.SmartGarrisonEnabled;

        public override void RegisterCampaignBehaviors(CampaignGameStarter starter)
        {
            if (starter != null)
            {
                starter.AddBehavior(new SmartGarrisonBehavior());
            }
        }
    }
}
