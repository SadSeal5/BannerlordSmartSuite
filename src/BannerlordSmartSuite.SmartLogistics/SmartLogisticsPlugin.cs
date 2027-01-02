using BannerlordSmartSuite.Core.Config;
using BannerlordSmartSuite.Core.Plugins;
using TaleWorlds.CampaignSystem;

namespace BannerlordSmartSuite.SmartLogistics
{
    public class SmartLogisticsPlugin : SmartSuitePluginBase
    {
        public override string Id => "SmartLogistics";
        public override string Name => "Smart Logistics";
        public override bool IsEnabled => Settings.Instance.ModEnabled && Settings.Instance.SmartLogisticsEnabled;

        public override void RegisterCampaignBehaviors(CampaignGameStarter starter)
        {
            if (starter != null)
            {
                starter.AddBehavior(new SmartLogisticsBehavior());
            }
        }
    }
}
