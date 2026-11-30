using TaleWorlds.CampaignSystem;
using BannerlordSmartSuite.Core.Config;
using BannerlordSmartSuite.Core.Plugins;

namespace BannerlordSmartSuite.SmartGovernor
{
    public class SmartGovernorPlugin : SmartSuitePluginBase
    {
        public override string Id => "SmartGovernor";
        public override string Name => "Smart Governor";
        public override bool IsEnabled => Settings.Instance.ModEnabled && Settings.Instance.SmartGovernorEnabled;

        public override void RegisterCampaignBehaviors(CampaignGameStarter starter)
        {
            if (starter != null)
            {
                starter.AddBehavior(new SmartGovernorBehavior());
            }
        }
    }
}
