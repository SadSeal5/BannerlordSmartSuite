using System;
using System.Collections.Generic;
using BannerlordSmartSuite.Core.Config;
using BannerlordSmartSuite.Core.Diagnostics;
using BannerlordSmartSuite.Core.Localization;
using BannerlordSmartSuite.Core.Logging;
using BannerlordSmartSuite.Core.Safe;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.CampaignSystem.Settlements.Workshops;
using TaleWorlds.Core;
using TaleWorlds.Library;

namespace BannerlordSmartSuite.SmartTrade
{
    public class SmartTradeBehavior : CampaignBehaviorBase
    {
        private const int MaxBargainsShown = 3;

        public override void RegisterEvents()
        {
            CampaignEvents.AfterSettlementEntered.AddNonSerializedListener(this, OnAfterSettlementEntered);
            CampaignEvents.DailyTickClanEvent.AddNonSerializedListener(this, OnDailyTickClan);
            CampaignEvents.OnGameLoadedEvent.AddNonSerializedListener(this, OnGameLoaded);
        }

        private void OnGameLoaded(CampaignGameStarter starter)
        {
            _lastProfitByWorkshop.Clear();
        }

        public override void SyncData(IDataStore dataStore)
        {
            // Transient monitoring; no save state needed.
        }

        private void OnAfterSettlementEntered(MobileParty party, Settlement settlement, Hero hero)
        {
            if (party == null || party != MobileParty.MainParty || settlement == null || !settlement.IsTown || settlement.Town == null || settlement.ItemRoster == null)
                return;

            Settings settings = Settings.Instance;
            if (settings == null || !settings.ModEnabled || !settings.SmartTradeEnabled)
                return;

            try
            {
                var bargains = new List<(string name, int price, int discountPct)>();
                Town town = settlement.Town;
                for (int i = 0; i < settlement.ItemRoster.Count; i++)
                {
                    ItemRosterElement element = settlement.ItemRoster.GetElementCopyAtIndex(i);
                    ItemObject item = element.EquipmentElement.Item;
                    if (item == null || !item.IsTradeGood || element.Amount <= 0 || element.EquipmentElement.IsQuestItem)
                        continue;

                    int marketPrice = town.GetItemPrice(element.EquipmentElement, party, false);
                    int baseValue = item.Value;
                    if (TradeEvaluator.IsBargain(marketPrice, baseValue, settings.TradeMinProfitPercent))
                    {
                        int pct = (int)Math.Round(TradeEvaluator.ComputeDiscountPercent(marketPrice, baseValue));
                        bargains.Add((item.Name?.ToString() ?? item.StringId, marketPrice, pct));
                    }
                }

                if (bargains.Count == 0)
                    return;

                bargains.Sort((a, b) => b.discountPct.CompareTo(a.discountPct));
                int take = Math.Min(MaxBargainsShown, bargains.Count);
                var parts = new List<string>(take);
                for (int i = 0; i < take; i++)
                {
                    parts.Add($"{bargains[i].name} ({bargains[i].price}g, -{bargains[i].discountPct}%)");
                }

                string listText = string.Join(", ", parts);
                SuiteDiagnostics.Record("SmartTrade", $"Found {bargains.Count} trade bargain(s) in {settlement.Name}", listText);

                if (settings.TradeAlertsEnabled)
                {
                    string msg = SuiteLocalization.Select(
                        $"[Smart Trade] Bargains in {settlement.Name}: {listText}",
                        $"[Smart Trade] {settlement.Name} fırsat ürünleri: {listText}");
                    InformationManager.DisplayMessage(new InformationMessage(msg, Color.FromUint(0xFF7FD1AE)));
                }
            }
            catch (Exception ex)
            {
                SuiteLogger.Error($"Error scanning trade bargains in '{settlement.Name}'.", ex);
            }
        }

        private readonly Dictionary<string, int> _lastProfitByWorkshop = new Dictionary<string, int>(StringComparer.Ordinal);

        private void OnDailyTickClan(Clan clan)
        {
            Clan playerClan = CampaignSafe.PlayerClan;
            Hero mainHero = CampaignSafe.MainHero;
            if (clan == null || playerClan == null || clan != playerClan || mainHero == null)
                return;

            Settings settings = Settings.Instance;
            if (settings == null || !settings.ModEnabled || !settings.SmartTradeEnabled || settings.TradeLowWorkshopProfitThreshold <= 0)
                return;

            try
            {
                var owned = mainHero.OwnedWorkshops;
                if (owned == null || owned.Count == 0)
                    return;

                var lowWorkshops = new List<string>();
                for (int i = 0; i < owned.Count; i++)
                {
                    Workshop workshop = owned[i];
                    if (workshop == null || workshop.WorkshopType == null || workshop.Settlement == null)
                        continue;

                    string key = $"{workshop.Settlement.StringId}:{workshop.Tag}";
                    int totalProfit = workshop.ProfitMade;
                    bool hasPrevious = _lastProfitByWorkshop.TryGetValue(key, out int prevProfit);
                    _lastProfitByWorkshop[key] = totalProfit;

                    if (!hasPrevious)
                        continue;

                    int dailyProfit = totalProfit - prevProfit;
                    if (TradeEvaluator.IsWorkshopUnderperforming(dailyProfit, settings.TradeLowWorkshopProfitThreshold))
                    {
                        lowWorkshops.Add($"{workshop.Name} ({workshop.Settlement?.Name}: {dailyProfit}g)");
                    }
                }

                if (lowWorkshops.Count == 0)
                    return;

                string detail = string.Join(", ", lowWorkshops);
                SuiteDiagnostics.Record("SmartTrade", $"{lowWorkshops.Count} underperforming workshop(s)", detail);
            }
            catch (Exception ex)
            {
                SuiteLogger.Error("Error checking workshop profitability.", ex);
            }
        }
    }
}
