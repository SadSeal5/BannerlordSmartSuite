using BannerlordSmartSuite.Core.Config;
using BannerlordSmartSuite.Core.Plugins;
using TaleWorlds.CampaignSystem;

namespace BannerlordSmartSuite.SmartRecruit
{
    public class SmartRecruitPlugin : SmartSuitePluginBase
    {
        public override string Id => "SmartRecruit";
        public override string Name => "Smart Recruit";
        public override bool IsEnabled => Settings.Instance.ModEnabled && Settings.Instance.SmartRecruitEnabled;

        public override void RegisterCampaignBehaviors(CampaignGameStarter starter)
        {
            if (starter != null)
            {
                starter.AddBehavior(new SmartRecruitBehavior());
            }
        }
    }
}
