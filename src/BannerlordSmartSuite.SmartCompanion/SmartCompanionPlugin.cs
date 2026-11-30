using BannerlordSmartSuite.Core.Config;
using BannerlordSmartSuite.Core.Plugins;
using TaleWorlds.CampaignSystem;

namespace BannerlordSmartSuite.SmartCompanion
{
    public class SmartCompanionPlugin : SmartSuitePluginBase
    {
        public override string Id => "SmartCompanion";
        public override string Name => "Smart Companion";
        public override bool IsEnabled => Settings.Instance.ModEnabled && Settings.Instance.SmartCompanionEnabled;

        public override void RegisterCampaignBehaviors(CampaignGameStarter starter)
        {
            if (starter != null)
            {
                starter.AddBehavior(new SmartCompanionBehavior());
            }
        }
    }
}
