using System;
using System.Collections.Generic;
using BannerlordSmartSuite.Core.Config;
using BannerlordSmartSuite.Core.Diagnostics;
using BannerlordSmartSuite.Core.Logging;
using BannerlordSmartSuite.Core.Safe;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.ComponentInterfaces;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.ScreenSystem;

namespace BannerlordSmartSuite.SmartSteward
{
    public class SmartStewardBehavior : CampaignBehaviorBase
    {
        private readonly struct MarketItemEntry
        {
            public MarketItemEntry(ItemRosterElement element, int unitPrice)
            {
                Element = element;
                UnitPrice = unitPrice;
            }

            public ItemRosterElement Element { get; }
            public int UnitPrice { get; }
        }

        public override void RegisterEvents()
        {
            CampaignEvents.AfterSettlementEntered.AddNonSerializedListener(this, OnAfterSettlementEntered);
            CampaignEvents.HourlyTickPartyEvent.AddNonSerializedListener(this, OnHourlyTickParty);
        }

        public override void SyncData(IDataStore dataStore)
        {
        }

        private void OnAfterSettlementEntered(MobileParty party, Settlement settlement, Hero hero)
        {
            // Castles also carry a Town component but have no market or ransom broker, so only real towns qualify.
            if (party == null || party != MobileParty.MainParty || !party.IsActive || party.MapEvent != null ||
                settlement == null || !settlement.IsTown || settlement.Town == null || settlement.ItemRoster == null)
                return;

            Hero mainHero = CampaignSafe.MainHero ?? Hero.MainHero;
            if (mainHero == null || mainHero.IsPrisoner)
                return;

            // Sneaking into a hostile town (disguise) must not trade or sell prisoners.
            if (settlement.MapFaction != null && party.MapFaction != null && FactionManager.IsAtWarAgainstFaction(settlement.MapFaction, party.MapFaction))
                return;

            Settings settings = Settings.Instance;
            if (!settings.ModEnabled || !settings.SmartStewardEnabled)
                return;

            try
            {
                // Sell and ransom first so the proceeds are available for provisioning purchases.
                if (settings.AutoSellLoot)
                    AutoSellLoot(party, settlement, settings);

                // Let prisoners who are ready to join do so before the rest are ransomed.
                if (settings.AutoRecruitPrisoners)
                    RecruitEligiblePrisoners(party);

                if (settings.AutoRansomNonHeroPrisoners)
                    AutoRansomNonHeroPrisoners(party, settlement);

                if (settings.MaintainFoodVariety)
                    MaintainFoodVariety(party, settlement, settings);

                if (settings.AutoBuyWarHorsesForQuota)
                    AutoBuyWarHorsesForQuota(party, settlement, settings);
            }
            catch (Exception ex)
            {
                SuiteLogger.Error($"Error in SmartSteward OnAfterSettlementEntered at '{settlement.Name}'.", ex);
            }
        }

        private void OnHourlyTickParty(MobileParty party)
        {
            if (party == null || party != MobileParty.MainParty || !party.IsActive)
                return;

            Hero mainHero = CampaignSafe.MainHero;
            if (mainHero == null || mainHero.IsPrisoner)
                return;

            if (GameStateManager.Current?.ActiveState is PartyState ||
                GameStateManager.Current?.ActiveState is InventoryState ||
                (ScreenManager.TopScreen != null && ScreenManager.TopScreen.GetType().Name.Contains("Party")))
            {
                return;
            }

            // Like SmartTroop: never change the roster of a party that is in a battle or raid; the map event
            // tracks its troops. Recruitment resumes on the next hourly tick after it ends.
            if (party.MapEvent != null)
                return;

            Settings settings = Settings.Instance;
            if (!settings.ModEnabled || !settings.SmartStewardEnabled || !settings.AutoRecruitPrisoners)
                return;

            try
            {
                RecruitEligiblePrisoners(party);
            }
            catch (Exception ex)
            {
                SuiteLogger.Error("Error in SmartSteward OnHourlyTickParty.", ex);
            }
        }

        private static void MaintainFoodVariety(MobileParty party, Settlement settlement, Settings settings)
        {
            Hero mainHero = CampaignSafe.MainHero ?? Hero.MainHero;
            if (mainHero == null || party.ItemRoster == null || party.MemberRoster == null)
                return;

            Town town = settlement.Town;
            int totalBought = 0;
            int varietyAdded = 0;

            List<MarketItemEntry> foodEntries = CollectMarketItems(settlement.ItemRoster, party, town, isSelling: false, item => item.IsFood);
            if (foodEntries.Count == 0)
                return;

            var ownedFoodTypes = new HashSet<ItemObject>();
            for (int i = 0; i < party.ItemRoster.Count; i++)
            {
                ItemRosterElement element = party.ItemRoster.GetElementCopyAtIndex(i);
                ItemObject item = element.EquipmentElement.Item;
                if (item != null && item.IsFood && element.Amount > 0)
                    ownedFoodTypes.Add(item);
            }

            foreach (MarketItemEntry entry in foodEntries)
            {
                ItemObject item = entry.Element.EquipmentElement.Item;
                if (ownedFoodTypes.Contains(item))
                    continue;

                int availableStock = GetCurrentStackAmount(settlement.ItemRoster, entry.Element.EquipmentElement);
                int liveUnitPrice = town.GetItemPrice(entry.Element.EquipmentElement, party, false);
                int buyCount = StewardPlanner.ComputeAffordableUnits(1, availableStock, liveUnitPrice, mainHero.Gold, settings.StewardMinGoldReserve);
                if (buyCount <= 0)
                    continue;

                SellItemsAction.Apply(settlement.Party, party.Party, entry.Element, buyCount, settlement);
                ownedFoodTypes.Add(item);
                totalBought += buyCount;
                varietyAdded += buyCount;
            }

            int targetFoodUnits = StewardPlanner.ComputeTargetFoodUnits(
                settings.TargetFoodDays,
                party.MemberRoster.TotalManCount,
                party.PrisonRoster?.TotalManCount ?? 0);
            int deficit = targetFoodUnits - party.ItemRoster.TotalFood;
            if (deficit > 0)
            {
                float carryCapacity = settings.AvoidOverburdenedFoodBuy ? party.InventoryCapacity : float.MaxValue;
                float currentWeight = settings.AvoidOverburdenedFoodBuy ? party.TotalWeightCarried : 0f;

                // Re-collect after variety purchases so remaining settlement stock amounts and prices are current.
                List<MarketItemEntry> remainingFood = CollectMarketItems(settlement.ItemRoster, party, town, isSelling: false, item => item.IsFood);
                foreach (MarketItemEntry entry in remainingFood)
                {
                    if (deficit <= 0)
                        break;

                    int maxByWeight = deficit;
                    if (settings.AvoidOverburdenedFoodBuy)
                    {
                        float unitWeight = entry.Element.EquipmentElement.GetEquipmentElementWeight();
                        if (unitWeight > 0.001f)
                        {
                            float freeWeight = carryCapacity - currentWeight;
                            if (freeWeight <= 0f)
                                break;
                            maxByWeight = Math.Min(maxByWeight, (int)Math.Floor(freeWeight / unitWeight));
                            if (maxByWeight <= 0)
                                continue;
                        }
                    }

                    int availableStock = GetCurrentStackAmount(settlement.ItemRoster, entry.Element.EquipmentElement);
                    int liveUnitPrice = town.GetItemPrice(entry.Element.EquipmentElement, party, false);
                    int buyCount = StewardPlanner.ComputeAffordableUnits(maxByWeight, availableStock, liveUnitPrice, mainHero.Gold, settings.StewardMinGoldReserve);
                    if (buyCount <= 0)
                        continue;

                    SellItemsAction.Apply(settlement.Party, party.Party, entry.Element, buyCount, settlement);
                    currentWeight += entry.Element.EquipmentElement.GetEquipmentElementWeight() * buyCount;
                    totalBought += buyCount;
                    deficit -= buyCount;
                }
            }

            if (totalBought > 0)
            {
                string summary = $"Bought {totalBought} food in {settlement.Name}";
                string detail = $"Variety added: {varietyAdded}, target food: {targetFoodUnits}, party food now: {party.ItemRoster.TotalFood}";
                SuiteDiagnostics.Record("SmartSteward", summary, detail);
                SuiteLogger.DebugLog($"{summary} ({detail}).");
            }
        }

        private static void AutoBuyWarHorsesForQuota(MobileParty party, Settlement settlement, Settings settings)
        {
            Hero mainHero = CampaignSafe.MainHero;
            if (mainHero == null || party.ItemRoster == null)
                return;

            HashSet<string> lockedIds = CampaignSafe.GetLockedInventoryIds();
            int currentMounts = 0;
            int currentWarHorses = 0;

            for (int i = 0; i < party.ItemRoster.Count; i++)
            {
                ItemRosterElement element = party.ItemRoster.GetElementCopyAtIndex(i);
                ItemObject item = element.EquipmentElement.Item;
                if (item == null || element.Amount <= 0 || element.EquipmentElement.IsQuestItem || !IsHorseCategory(item))
                    continue;

                if (CampaignSafe.IsItemLocked(lockedIds, element.EquipmentElement))
                    continue;

                if (item.ItemCategory == DefaultItemCategories.WarHorse)
                    currentWarHorses += element.Amount;
                else
                    currentMounts += element.Amount;
            }

            int boughtTotal = 0;
            if (settings.SeparateWarHorseQuota)
            {
                int mountTarget = settings.MinHorseReserve + settings.TargetHorseBuffer;
                int mountDeficit = mountTarget - currentMounts;
                if (mountDeficit > 0)
                {
                    boughtTotal += BuyHorseCategory(party, settlement, mainHero, settings, DefaultItemCategories.Horse, mountDeficit);
                }

                int warHorseTarget = settings.TargetWarHorseBuffer;
                int warHorseDeficit = warHorseTarget - currentWarHorses;
                if (warHorseDeficit > 0)
                {
                    boughtTotal += BuyHorseCategory(party, settlement, mainHero, settings, DefaultItemCategories.WarHorse, warHorseDeficit);
                }

                if (boughtTotal > 0)
                {
                    string summary = $"Bought {boughtTotal} horse(s) in {settlement.Name}";
                    string detail = $"Mounts: {currentMounts}/{mountTarget}, WarHorses: {currentWarHorses}/{warHorseTarget}";
                    SuiteDiagnostics.Record("SmartSteward", summary, detail);
                    SuiteLogger.DebugLog($"{summary} ({detail}).");
                }
            }
            else
            {
                int currentHorses = currentMounts + currentWarHorses;
                int targetQuota = settings.MinHorseReserve + settings.TargetHorseBuffer;
                int deficit = targetQuota - currentHorses;
                if (deficit <= 0)
                    return;

                boughtTotal = BuyHorseCategory(party, settlement, mainHero, settings, null, deficit);
                if (boughtTotal > 0)
                {
                    string summary = $"Bought {boughtTotal} horses in {settlement.Name}";
                    string detail = $"Quota: {targetQuota} (had {currentHorses})";
                    SuiteDiagnostics.Record("SmartSteward", summary, detail);
                    SuiteLogger.DebugLog($"{summary} ({detail}).");
                }
            }
        }

        private static int BuyHorseCategory(
            MobileParty party,
            Settlement settlement,
            Hero mainHero,
            Settings settings,
            ItemCategory categoryFilter,
            int deficit)
        {
            Func<ItemObject, bool> predicate = categoryFilter != null
                ? (Func<ItemObject, bool>)(item => item.ItemCategory == categoryFilter)
                : IsHorseCategory;
            List<MarketItemEntry> horseEntries = CollectMarketItems(settlement.ItemRoster, party, settlement.Town, isSelling: false, predicate);
            int bought = 0;

            foreach (MarketItemEntry entry in horseEntries)
            {
                if (deficit <= 0)
                    break;

                int availableStock = GetCurrentStackAmount(settlement.ItemRoster, entry.Element.EquipmentElement);
                int liveUnitPrice = settlement.Town.GetItemPrice(entry.Element.EquipmentElement, party, false);
                int buyCount = StewardPlanner.ComputeAffordableUnits(deficit, availableStock, liveUnitPrice, mainHero.Gold, settings.StewardMinGoldReserve);
                if (buyCount <= 0)
                    continue;

                SellItemsAction.Apply(settlement.Party, party.Party, entry.Element, buyCount, settlement);
                bought += buyCount;
                deficit -= buyCount;
            }

            return bought;
        }

        private static void AutoSellLoot(MobileParty party, Settlement settlement, Settings settings)
        {
            if (party.ItemRoster == null)
                return;

            Hero mainHero = CampaignSafe.MainHero;
            Town town = settlement.Town;
            HashSet<string> lockedIds = CampaignSafe.GetLockedInventoryIds();
            var sellCandidates = new List<MarketItemEntry>();

            for (int i = 0; i < party.ItemRoster.Count; i++)
            {
                ItemRosterElement element = party.ItemRoster.GetElementCopyAtIndex(i);
                ItemObject item = element.EquipmentElement.Item;
                if (item == null || element.Amount <= 0 || element.EquipmentElement.IsQuestItem)
                    continue;

                if (settings.AutoSellSkipCraftedWeapons && item.IsCraftedWeapon)
                    continue;

                if (!IsSellableEquipmentType(item.ItemType))
                    continue;

                int unitPrice = town.GetItemPrice(element.EquipmentElement, party, true);
                bool isLocked = CampaignSafe.IsItemLocked(lockedIds, element.EquipmentElement);
                int itemTierOneBased = (int)item.Tier + 1;

                if (!StewardPlanner.ShouldSellLootItem(
                        isLocked,
                        item.IsFood,
                        item.IsMountable,
                        item.IsBannerItem,
                        item.IsTradeGood,
                        itemTierOneBased,
                        settings.AutoSellMaxTier,
                        unitPrice))
                {
                    continue;
                }

                sellCandidates.Add(new MarketItemEntry(element, unitPrice));
            }

            // Sell highest-value eligible loot first when town gold is limited.
            sellCandidates.Sort((a, b) => b.UnitPrice.CompareTo(a.UnitPrice));

            int totalSold = 0;
            int totalGold = 0;

            foreach (MarketItemEntry entry in sellCandidates)
            {
                int availableCount = GetCurrentStackAmount(party.ItemRoster, entry.Element.EquipmentElement);
                int liveUnitPrice = town.GetItemPrice(entry.Element.EquipmentElement, party, true);
                int sellCount = StewardPlanner.ComputeSellableUnits(availableCount, liveUnitPrice, town.Gold);
                if (sellCount <= 0)
                    continue;

                int goldBefore = mainHero != null ? mainHero.Gold : 0;
                SellItemsAction.Apply(party.Party, settlement.Party, entry.Element, sellCount, settlement);
                totalSold += sellCount;
                totalGold += mainHero != null ? Math.Max(0, mainHero.Gold - goldBefore) : sellCount * liveUnitPrice;
            }

            if (totalSold > 0)
            {
                string summary = $"Sold {totalSold} loot items in {settlement.Name} for {totalGold} gold";
                SuiteDiagnostics.Record("SmartSteward", summary, $"MaxTier={settings.AutoSellMaxTier}");
                SuiteLogger.DebugLog(summary);
            }
        }

        private static void AutoRansomNonHeroPrisoners(MobileParty party, Settlement settlement)
        {
            if (party.PrisonRoster == null || party.PrisonRoster.TotalManCount <= 0)
                return;

            int maxRansomTier = Settings.Instance.AutoRansomMaxTier;
            HashSet<string> lockedIds = CampaignSafe.GetLockedPrisonerIds();
            TroopRoster ransomRoster = TroopRoster.CreateDummyTroopRoster();
            for (int i = 0; i < party.PrisonRoster.Count; i++)
            {
                TroopRosterElement element = party.PrisonRoster.GetElementCopyAtIndex(i);
                if (element.Character == null || element.Character.IsHero || element.Number <= 0)
                    continue;

                if (element.Character.Tier > maxRansomTier)
                    continue;

                // Prisoners locked in the party screen stay with the party.
                if (element.Character.StringId != null && lockedIds.Contains(element.Character.StringId))
                    continue;

                ransomRoster.AddToCounts(element.Character, element.Number, false, element.WoundedNumber);
            }

            if (ransomRoster.TotalManCount <= 0)
                return;

            int prisonerCount = ransomRoster.TotalManCount;
            Hero mainHero = CampaignSafe.MainHero;
            int goldBefore = mainHero != null ? mainHero.Gold : 0;
            SellPrisonersAction.ApplyForSelectedPrisoners(party.Party, settlement.Party, ransomRoster);
            int goldEarned = mainHero != null ? Math.Max(0, mainHero.Gold - goldBefore) : 0;

            string summary = $"Ransomed {prisonerCount} prisoners in {settlement.Name}";
            string detail = mainHero != null ? $"Gold earned: {goldEarned}" : string.Empty;
            SuiteDiagnostics.Record("SmartSteward", summary, detail);
            SuiteLogger.DebugLog(detail.Length > 0 ? $"{summary} ({detail})." : summary);
        }

        private static void RecruitEligiblePrisoners(MobileParty party)
        {
            if (party.PrisonRoster == null || party.PrisonRoster.TotalManCount <= 0 || party.MemberRoster == null)
                return;

            Settings settings = Settings.Instance;
            if (party.Morale < settings.AutoRecruitMinMorale)
                return;

            int freeSlots = party.Party.PartySizeLimit - party.Party.NumberOfAllMembers;
            if (freeSlots <= 0)
                return;

            PrisonerRecruitmentCalculationModel model = Campaign.Current?.Models?.PrisonerRecruitmentCalculationModel;
            if (model == null)
                return;

            var prisonerSnapshot = new List<TroopRosterElement>(party.PrisonRoster.Count);
            for (int i = 0; i < party.PrisonRoster.Count; i++)
            {
                prisonerSnapshot.Add(party.PrisonRoster.GetElementCopyAtIndex(i));
            }

            // Recruit highest-tier prisoners first when party slots are limited.
            prisonerSnapshot.Sort((a, b) => (b.Character?.Tier ?? 0).CompareTo(a.Character?.Tier ?? 0));

            HashSet<string> lockedIds = CampaignSafe.GetLockedPrisonerIds();
            int totalRecruited = 0;
            FlattenedTroopRoster recruitedRoster = null;
            foreach (TroopRosterElement element in prisonerSnapshot)
            {
                if (freeSlots <= 0)
                    break;

                CharacterObject character = element.Character;
                if (character == null || character.IsHero || element.Number <= 0)
                    continue;

                if (settings.AutoRecruitExcludeBandits && character.Occupation == Occupation.Bandit)
                    continue;

                // Prisoners locked in the party screen are left as prisoners.
                if (character.StringId != null && lockedIds.Contains(character.StringId))
                    continue;

                int recruitable = model.CalculateRecruitableNumber(party.Party, character);
                int toRecruit = Math.Min(freeSlots, Math.Min(element.Number, recruitable));
                if (toRecruit <= 0)
                    continue;

                int conformityCost = Math.Max(0, model.GetConformityNeededToRecruitPrisoner(character));
                int totalConformityCost = (int)Math.Min(Math.Max(0, element.Xp), (long)toRecruit * conformityCost);
                int healthyCount = Math.Max(0, element.Number - element.WoundedNumber);
                int woundedToMove = Math.Max(0, toRecruit - healthyCount);

                party.PrisonRoster.AddToCounts(character, -toRecruit, false, -woundedToMove, -totalConformityCost);
                party.MemberRoster.AddToCounts(character, toRecruit, false, woundedToMove);

                // Apply the same morale consequence vanilla applies when recruiting prisoners via the party screen.
                party.RecentEventsMorale += model.GetPrisonerRecruitmentMoraleEffect(party.Party, character, toRecruit);

                recruitedRoster ??= new FlattenedTroopRoster();
                recruitedRoster.Add(character, toRecruit, woundedToMove);
                freeSlots -= toRecruit;
                totalRecruited += toRecruit;
            }

            if (totalRecruited > 0)
            {
                // The party screen fires this event when the player recruits prisoners; quests and other behaviors listen to it.
                try
                {
                    CampaignEventDispatcher.Instance?.OnMainPartyPrisonerRecruited(recruitedRoster);
                }
                catch (Exception ex)
                {
                    SuiteLogger.DebugLog($"Prisoner recruitment event dispatch failed: {ex.Message}");
                }

                string summary = $"Recruited {totalRecruited} compliant prisoners";
                SuiteDiagnostics.Record("SmartSteward", summary, $"Free slots remaining: {freeSlots}");
                SuiteLogger.DebugLog(summary);
            }
        }

        private static int GetCurrentStackAmount(ItemRoster roster, EquipmentElement element)
        {
            if (roster == null || element.IsEmpty)
                return 0;

            int index = roster.FindIndexOfElement(element);
            return index >= 0 ? roster.GetElementNumber(index) : 0;
        }

        private static List<MarketItemEntry> CollectMarketItems(
            ItemRoster roster,
            MobileParty party,
            Town town,
            bool isSelling,
            Func<ItemObject, bool> predicate)
        {
            var entries = new List<MarketItemEntry>();
            for (int i = 0; i < roster.Count; i++)
            {
                ItemRosterElement element = roster.GetElementCopyAtIndex(i);
                ItemObject item = element.EquipmentElement.Item;
                if (item == null || element.Amount <= 0 || element.EquipmentElement.IsQuestItem || !predicate(item))
                    continue;

                int unitPrice = town.GetItemPrice(element.EquipmentElement, party, isSelling);
                if (unitPrice <= 0)
                    continue;

                entries.Add(new MarketItemEntry(element, unitPrice));
            }

            entries.Sort((a, b) => a.UnitPrice.CompareTo(b.UnitPrice));
            return entries;
        }

        private static bool IsHorseCategory(ItemObject item)
        {
            return item.ItemCategory == DefaultItemCategories.Horse
                || item.ItemCategory == DefaultItemCategories.WarHorse;
        }

        private static bool IsSellableEquipmentType(ItemObject.ItemTypeEnum itemType)
        {
            switch (itemType)
            {
                case ItemObject.ItemTypeEnum.OneHandedWeapon:
                case ItemObject.ItemTypeEnum.TwoHandedWeapon:
                case ItemObject.ItemTypeEnum.Polearm:
                case ItemObject.ItemTypeEnum.Bow:
                case ItemObject.ItemTypeEnum.Crossbow:
                case ItemObject.ItemTypeEnum.Thrown:
                case ItemObject.ItemTypeEnum.Shield:
                case ItemObject.ItemTypeEnum.Arrows:
                case ItemObject.ItemTypeEnum.Bolts:
                case ItemObject.ItemTypeEnum.HeadArmor:
                case ItemObject.ItemTypeEnum.BodyArmor:
                case ItemObject.ItemTypeEnum.LegArmor:
                case ItemObject.ItemTypeEnum.HandArmor:
                case ItemObject.ItemTypeEnum.Cape:
                case ItemObject.ItemTypeEnum.HorseHarness:
                    return true;
                default:
                    return false;
            }
        }
    }
}
