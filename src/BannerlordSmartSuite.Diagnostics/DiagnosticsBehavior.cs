using System;
using BannerlordSmartSuite.Core.Config;
using BannerlordSmartSuite.Core.Diagnostics;
using BannerlordSmartSuite.Core.Localization;
using BannerlordSmartSuite.Core.Logging;
using TaleWorlds.CampaignSystem;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;
using TaleWorlds.ScreenSystem;

namespace BannerlordSmartSuite.Diagnostics
{
    public class DiagnosticsBehavior : CampaignBehaviorBase
    {
        private const int MaxDisplayedEntries = 25;

        public override void RegisterEvents()
        {
            CampaignEvents.TickEvent.AddNonSerializedListener(this, OnTick);
        }

        private void OnTick(float dt)
        {
            try
            {
                Settings settings = Settings.Instance;
                if (settings == null
                    || !settings.ModEnabled
                    || !settings.DiagnosticsEnabled
                    || !settings.DiagnosticsHotkeyEnabled)
                {
                    return;
                }

                if (ScreenManager.TopScreen == null)
                {
                    return;
                }

                if (!Input.IsKeyPressed(InputKey.D))
                {
                    return;
                }

                bool ctrlDown = Input.IsKeyDown(InputKey.LeftControl) || Input.IsKeyDown(InputKey.RightControl);
                bool shiftDown = Input.IsKeyDown(InputKey.LeftShift) || Input.IsKeyDown(InputKey.RightShift);
                if (!ctrlDown || !shiftDown)
                {
                    return;
                }

                ShowDiagnosticsInquiry();
            }
            catch (Exception ex)
            {
                SuiteLogger.Error("Error displaying diagnostics inquiry.", ex);
            }
        }

        private static void ShowDiagnosticsInquiry()
        {
            bool turkish = SuiteLocalization.IsTurkish();
            string title = turkish ? "Smart Suite Karar Özeti" : "Smart Suite Diagnostics";
            string body = DiagnosticsFormatter.FormatReport(SuiteDiagnostics.GetRecent(null, MaxDisplayedEntries), turkish);
            string affirmativeText = turkish ? "Kapat" : "Close";
            string negativeText = turkish ? "Geçmişi Temizle" : "Clear Log";

            InformationManager.ShowInquiry(
                new InquiryData(
                    title,
                    body,
                    true,
                    true,
                    affirmativeText,
                    negativeText,
                    null,
                    SuiteDiagnostics.Clear,
                    "",
                    0f,
                    null,
                    null,
                    null),
                true,
                true);
        }

        public override void SyncData(IDataStore dataStore)
        {
            // Empty sync data preserves save game compatibility without storing transient log state.
        }
    }
}
