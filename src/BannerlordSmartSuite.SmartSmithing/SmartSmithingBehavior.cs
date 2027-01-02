using System;
using System.Collections.Generic;
using BannerlordSmartSuite.Core.Config;
using BannerlordSmartSuite.Core.Diagnostics;
using BannerlordSmartSuite.Core.Localization;
using BannerlordSmartSuite.Core.Logging;
using BannerlordSmartSuite.Core.Safe;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;

namespace BannerlordSmartSuite.SmartSmithing
{
    public class SmartSmithingBehavior : CampaignBehaviorBase
    {
        public override void RegisterEvents()
        {
            CampaignEvents.AfterSettlementEntered.AddNonSerializedListener(this, OnAfterSettlementEntered);
        }

        public override void SyncData(IDataStore dataStore)
        {
            // Transient behavior; no save state needed.
        }

        private void OnAfterSettlementEntered(MobileParty party, Settlement settlement, Hero hero)
        {
            if (party == null || party != MobileParty.MainParty || settlement == null || !settlement.IsTown || settlement.Town == null)
                return;

            Settings settings = Settings.Instance;
            if (settings == null || !settings.ModEnabled || !settings.SmartSmithingEnabled)
                return;

            Hero mainHero = CampaignSafe.MainHero;
            if (mainHero == null || mainHero.IsPrisoner || party.ItemRoster == null)
                return;

            if (settlement.MapFaction != null && mainHero.MapFaction != null && settlement.MapFaction.IsAtWarWith(mainHero.MapFaction))
                return;

            ICraftingCampaignBehavior crafting = Campaign.Current?.GetCampaignBehavior<ICraftingCampaignBehavior>();
            if (crafting == null)
                return;

            try
            {
                int stamina = crafting.GetHeroCraftingStamina(mainHero);
                int maxStamina = crafting.GetMaxHeroCraftingStamina(mainHero);
                if (maxStamina <= 0)
                    return;

                ItemObject hardwood = DefaultItems.HardWood;
                ItemObject charcoal = DefaultItems.Charcoal;
                int hardwoodCount = hardwood != null ? party.ItemRoster.GetItemNumber(hardwood) : 0;
                int charcoalCount = charcoal != null ? party.ItemRoster.GetItemNumber(charcoal) : 0;
                int refined = 0;

                if (settings.SmithingAutoRefineCharcoal && hardwood != null && charcoal != null)
                {
                    while (SmithingPlanner.ShouldRefineCharcoal(charcoalCount, hardwoodCount, stamina, settings.SmithingMinStamina))
                    {
                        party.ItemRoster.AddToCounts(hardwood, -SmithingPlanner.CharcoalRefiningCostHardwood);
                        party.ItemRoster.AddToCounts(charcoal, 1);
                        hardwoodCount -= SmithingPlanner.CharcoalRefiningCostHardwood;
                        charcoalCount += 1;
                        stamina -= SmithingPlanner.RefineStaminaCost;
                        refined++;
                    }
                }

                if (refined > 0)
                {
                    crafting.SetHeroCraftingStamina(mainHero, Math.Max(0, stamina));
                }

                int smelted = 0;
                if (charcoal != null && charcoalCount > 0)
                {
                    var smithingModel = Campaign.Current?.Models?.SmithingModel;
                    HashSet<string> lockedIds = CampaignSafe.GetLockedInventoryIds();
                    var candidates = new List<EquipmentElement>();

                    for (int i = 0; i < party.ItemRoster.Count; i++)
                    {
                        ItemRosterElement element = party.ItemRoster.GetElementCopyAtIndex(i);
                        ItemObject item = element.EquipmentElement.Item;
                        if (item == null || element.Amount <= 0)
                            continue;

                        bool isLocked = CampaignSafe.IsItemLocked(lockedIds, element.EquipmentElement);
                        int tier = (int)item.Tier + 1;
                        int smeltCost = smithingModel != null ? smithingModel.GetEnergyCostForSmelting(item, mainHero) : SmithingPlanner.SmeltStaminaCost;
                        if (SmithingPlanner.ShouldSmeltWeapon(
                                isLocked,
                                element.EquipmentElement.IsQuestItem,
                                item.IsCraftedWeapon,
                                IsSmeltableWeapon(item.ItemType),
                                tier,
                                settings.SmithingAutoSmeltMaxTier,
                                stamina,
                                settings.SmithingMinStamina,
                                charcoalCount,
                                smeltCost))
                        {
                            for (int c = 0; c < element.Amount; c++)
                            {
                                candidates.Add(element.EquipmentElement);
                            }
                        }
                    }

                    foreach (EquipmentElement weapon in candidates)
                    {
                        int liveStamina = crafting.GetHeroCraftingStamina(mainHero);
                        int liveCharcoal = party.ItemRoster.GetItemNumber(charcoal);
                        int smeltCost = smithingModel != null ? smithingModel.GetEnergyCostForSmelting(weapon.Item, mainHero) : SmithingPlanner.SmeltStaminaCost;
                        if (liveCharcoal < 1 || liveStamina - smeltCost < settings.SmithingMinStamina)
                            break;

                        int index = party.ItemRoster.FindIndexOfElement(weapon);
                        if (index < 0)
                            continue;

                        int beforeCount = party.ItemRoster.GetElementNumber(index);
                        if (beforeCount <= 0)
                            continue;

                        // Vanilla DoSmelting consumes the weapon, charcoal, and stamina and grants outputs/XP.
                        crafting.DoSmelting(mainHero, weapon);
                        stamina = crafting.GetHeroCraftingStamina(mainHero);
                        charcoalCount = party.ItemRoster.GetItemNumber(charcoal);
                        smelted++;

                        int afterIndex = party.ItemRoster.FindIndexOfElement(weapon);
                        int afterCount = afterIndex >= 0 ? party.ItemRoster.GetElementNumber(afterIndex) : 0;
                        if (afterCount >= beforeCount && stamina >= liveStamina && charcoalCount >= liveCharcoal)
                        {
                            // Defensive stop if a mod overrides DoSmelting to be a no-op.
                            break;
                        }
                    }
                }

                if (refined > 0 || smelted > 0)
                {
                    string summary = $"Smelted {smelted} weapon(s), refined {refined} charcoal in {settlement.Name}";
                    SuiteDiagnostics.Record("SmartSmithing", summary, $"Stamina left: {stamina}");
                    SuiteLogger.DebugLog(summary);

                    if (settings.SmithingNotificationsEnabled)
                    {
                        string msg = SuiteLocalization.Select(
                            $"[Smart Smithing] {settlement.Name}: smelted {smelted} weapon(s), refined {refined} charcoal.",
                            $"[Smart Smithing] {settlement.Name}: {smelted} silah eritildi, {refined} kömür üretildi.");
                        InformationManager.DisplayMessage(new InformationMessage(msg, Color.FromUint(0xFFFFB347)));
                    }
                }
            }
            catch (Exception ex)
            {
                SuiteLogger.Error($"Error in SmartSmithing at '{settlement.Name}'.", ex);
            }
        }

        private static bool IsSmeltableWeapon(ItemObject.ItemTypeEnum itemType)
        {
            switch (itemType)
            {
                case ItemObject.ItemTypeEnum.OneHandedWeapon:
                case ItemObject.ItemTypeEnum.TwoHandedWeapon:
                case ItemObject.ItemTypeEnum.Polearm:
                    return true;
                default:
                    return false;
            }
        }
    }
}
