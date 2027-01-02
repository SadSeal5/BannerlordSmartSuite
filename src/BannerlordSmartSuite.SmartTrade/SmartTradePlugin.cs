using BannerlordSmartSuite.Core.Config;
using BannerlordSmartSuite.Core.Plugins;
using TaleWorlds.CampaignSystem;

namespace BannerlordSmartSuite.SmartTrade
{
    public class SmartTradePlugin : SmartSuitePluginBase
    {
        public override string Id => "SmartTrade";
        public override string Name => "Smart Trade";
        public override bool IsEnabled => Settings.Instance.ModEnabled && Settings.Instance.SmartTradeEnabled;

        public override void RegisterCampaignBehaviors(CampaignGameStarter starter)
        {
            if (starter != null)
            {
                starter.AddBehavior(new SmartTradeBehavior());
            }
        }
    }
}
