using TaleWorlds.CampaignSystem;
using BannerlordSmartSuite.Core.Config;
using BannerlordSmartSuite.Core.Plugins;

namespace BannerlordSmartSuite.Diagnostics
{
    public class DiagnosticsPlugin : SmartSuitePluginBase
    {
        public override string Id => "Diagnostics";
        public override string Name => "Diagnostics";
        public override bool IsEnabled => Settings.Instance.ModEnabled && Settings.Instance.DiagnosticsEnabled;

        public override void RegisterCampaignBehaviors(CampaignGameStarter starter)
        {
            if (starter != null)
            {
                starter.AddBehavior(new DiagnosticsBehavior());
            }
        }
    }
}
