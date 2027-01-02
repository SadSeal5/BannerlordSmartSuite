using BannerlordSmartSuite.Core.Config;
using BannerlordSmartSuite.Core.Plugins;
using TaleWorlds.CampaignSystem;

namespace BannerlordSmartSuite.SmartDiplomacy
{
    public class SmartDiplomacyPlugin : SmartSuitePluginBase
    {
        public override string Id => "SmartDiplomacy";
        public override string Name => "Smart Diplomacy";
        public override bool IsEnabled => Settings.Instance.ModEnabled && Settings.Instance.SmartDiplomacyEnabled;

        public override void RegisterCampaignBehaviors(CampaignGameStarter starter)
        {
            if (starter != null)
            {
                starter.AddBehavior(new SmartDiplomacyBehavior());
            }
        }
    }
}
