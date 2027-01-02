using BannerlordSmartSuite.Core.Config;
using BannerlordSmartSuite.Core.Plugins;
using TaleWorlds.CampaignSystem;

namespace BannerlordSmartSuite.SmartArena
{
    public class SmartArenaPlugin : SmartSuitePluginBase
    {
        public override string Id => "SmartArena";
        public override string Name => "Smart Arena";
        public override bool IsEnabled => Settings.Instance.ModEnabled && Settings.Instance.SmartArenaEnabled;

        public override void RegisterCampaignBehaviors(CampaignGameStarter starter)
        {
            if (starter != null)
            {
                starter.AddBehavior(new SmartArenaBehavior());
            }
        }
    }
}
