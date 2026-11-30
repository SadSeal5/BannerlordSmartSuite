using BannerlordSmartSuite.Core.Localization;
using BannerlordSmartSuite.Core.Logging;
using System;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.CampaignSystem.Settlements.Buildings;
using TaleWorlds.Library;

namespace BannerlordSmartSuite.AutoSettlement
{
    public static class NotificationHelper
    {
        private static readonly Color MessageColor = Color.FromUint(0xFFE5A93C);

        public static void NotifyAutoQueued(Town town, Building building)
        {
            if (town == null || building == null) return;

            string townName = town.Name?.ToString() ?? "Settlement";
            string buildingName = building.Name?.ToString() ?? "Building";
            int nextTier = building.CurrentLevel + 1;

            string text = SuiteLocalization.Select(
                $"[Smart Suite] Auto-queued '{buildingName} (Tier {nextTier})' in {townName} based on settlement needs.",
                $"[Smart Suite] Yerleşke ihtiyaçlarına göre {townName} için '{buildingName} (Seviye {nextTier})' sıraya alındı."
            );
            DisplayMessage(text);
        }

        public static void NotifyDailyProjectChanged(Town town, Building dailyBuilding)
        {
            if (town == null || dailyBuilding == null) return;

            string townName = town.Name?.ToString() ?? "Settlement";
            string dailyName = dailyBuilding.Name?.ToString() ?? "Daily Project";

            string text = SuiteLocalization.Select(
                $"[Smart Suite] Set daily project to '{dailyName}' in {townName} based on settlement needs.",
                $"[Smart Suite] Yerleşke ihtiyaçlarına göre {townName} günlük projesi '{dailyName}' olarak ayarlandı."
            );
            DisplayMessage(text);
        }

        public static void NotifyConstructionBoost(Town town, int amount)
        {
            if (town == null) return;

            string townName = town.Name?.ToString() ?? "Settlement";

            string text = SuiteLocalization.Select(
                $"[Smart Suite] Invested {amount} gold into construction reserve at {townName}.",
                $"[Smart Suite] {townName} inşaat rezervine {amount} altın aktarıldı."
            );
            DisplayMessage(text);
        }

        private static void DisplayMessage(string text)
        {
            try
            {
                InformationManager.DisplayMessage(new InformationMessage(text, MessageColor));
            }
            catch (Exception ex)
            {
                SuiteLogger.Error("Could not display settlement notification.", ex);
            }
        }
    }
}
