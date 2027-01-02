using System;
using System.Collections.Generic;
using BannerlordSmartSuite.Core.Config;
using BannerlordSmartSuite.Core.Diagnostics;
using BannerlordSmartSuite.Core.Localization;
using BannerlordSmartSuite.Core.Logging;
using BannerlordSmartSuite.Core.Safe;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Inventory;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.ViewModelCollection.Inventory;
using TaleWorlds.Core;
using TaleWorlds.Library;

namespace BannerlordSmartSuite.SmartLoadout
{
    public static class SmartLoadoutApplier
    {
        private static readonly EquipmentIndex[] ArmorSlots =
        {
            EquipmentIndex.Head,
            EquipmentIndex.Body,
            EquipmentIndex.Leg,
            EquipmentIndex.Gloves,
            EquipmentIndex.Cape
        };

        private static readonly EquipmentIndex[] WeaponSlots =
        {
            EquipmentIndex.Weapon0,
            EquipmentIndex.Weapon1,
            EquipmentIndex.Weapon2,
            EquipmentIndex.Weapon3
        };

        public static LoadoutRole GetActiveHeroRole(SPInventoryVM vm)
        {
            Hero hero = SPInventoryVMPatch.GetCurrentHero(vm) ?? CampaignSafe.MainHero;
            return ResolveRoleForHero(hero, Settings.Instance);
        }

        public static LoadoutRole ResolveRoleForHero(Hero hero, Settings settings)
        {
            int focusIndex = settings?.SmartLoadoutRoleFocus?.SelectedIndex ?? 0;
            if (hero == null)
            {
                return LoadoutOptimizer.ResolveRole(focusIndex, 0, 0, 0, 0, 0, 0, 0, 0);
            }

            return LoadoutOptimizer.ResolveRole(
                focusIndex,
                hero.GetSkillValue(DefaultSkills.OneHanded),
                hero.GetSkillValue(DefaultSkills.TwoHanded),
                hero.GetSkillValue(DefaultSkills.Polearm),
                hero.GetSkillValue(DefaultSkills.Bow),
                hero.GetSkillValue(DefaultSkills.Crossbow),
                hero.GetSkillValue(DefaultSkills.Riding),
                hero.GetSkillValue(DefaultSkills.Athletics),
                hero.GetSkillValue(DefaultSkills.Steward));
        }

        public static int ApplyToCurrentInventoryCharacter(SPInventoryVM vm)
        {
            Settings settings = Settings.Instance;
            if (settings == null || !settings.ModEnabled || !settings.SmartLoadoutEnabled || vm == null)
            {
                return 0;
            }

            InventoryLogic logic = SPInventoryVMPatch.GetInventoryLogic(vm);
            Hero hero = SPInventoryVMPatch.GetCurrentHero(vm);
            if (logic == null || hero == null || !hero.CanHeroEquipmentBeChanged())
            {
                return 0;
            }

            // Verified from SPInventoryVM.EquipmentModes: Civilian=0, Battle=1, Stealth=2
            if (vm.EquipmentMode != 0 && vm.EquipmentMode != 1)
            {
                return 0;
            }

            bool isCivilian = vm.EquipmentMode == 0;
            Equipment equipment = isCivilian ? hero.CivilianEquipment : hero.BattleEquipment;
            ItemRoster playerRoster = TaleWorlds.CampaignSystem.Party.MobileParty.MainParty?.ItemRoster;
            if (equipment == null || playerRoster == null)
            {
                return 0;
            }

            LoadoutRole role = ResolveRoleForHero(hero, settings);
            HashSet<string> lockedIds = CampaignSafe.GetLockedInventoryIds();
            int ridingSkill = hero.GetSkillValue(DefaultSkills.Riding);
            bool prefersMount = !isCivilian && LoadoutOptimizer.PrefersMount(role);
            int changes = 0;

            try
            {
                // 1. Best armor for all 5 armor slots
                foreach (EquipmentIndex slot in ArmorSlots)
                {
                    if (TryEquipBestSlot(
                            logic,
                            playerRoster,
                            equipment,
                            hero,
                            slot,
                            lockedIds,
                            settings,
                            item => item.HasArmorComponent && IsUsableByGender(item, hero.IsFemale) && (!isCivilian || item.IsCivilian),
                            el => ScoreArmorElement(el, role),
                            minReserveCount: 0))
                    {
                        changes++;
                    }
                }

                // 2. Mount & matching harness (battle mode)
                if (!isCivilian && settings.SmartLoadoutEquipMount && (prefersMount || !equipment[EquipmentIndex.Horse].IsEmpty))
                {
                    int minHorseReserve = settings.SmartLoadoutRespectHorseReserve ? settings.MinHorseReserve : 0;
                    if (TryEquipBestSlot(
                            logic,
                            playerRoster,
                            equipment,
                            hero,
                            EquipmentIndex.Horse,
                            lockedIds,
                            settings,
                            item => IsEligibleMount(item, ridingSkill),
                            el => ScoreMountElement(el, role),
                            minReserveCount: minHorseReserve))
                    {
                        changes++;
                    }

                    EquipmentElement currentMount = equipment[EquipmentIndex.Horse];
                    if (!currentMount.IsEmpty && currentMount.Item?.HasHorseComponent == true)
                    {
                        int mountFamily = currentMount.Item.HorseComponent.Monster?.FamilyType ?? 0;
                        if (TryEquipBestSlot(
                                logic,
                                playerRoster,
                                equipment,
                                hero,
                                EquipmentIndex.HorseHarness,
                                lockedIds,
                                settings,
                                item => item.ItemType == ItemObject.ItemTypeEnum.HorseHarness
                                    && item.HasArmorComponent
                                    && (mountFamily == 0 || item.ArmorComponent.FamilyType == mountFamily),
                                el => el.GetModifiedMountBodyArmor(),
                                minReserveCount: 0))
                        {
                            changes++;
                        }
                    }
                }

                // 3. Captain-role weapons (battle mode)
                if (!isCivilian && settings.SmartLoadoutEquipWeapons)
                {
                    LoadoutWeaponKind[] desiredKinds = LoadoutOptimizer.GetDesiredWeaponSlotKinds(role);
                    for (int i = 0; i < WeaponSlots.Length && i < desiredKinds.Length; i++)
                    {
                        EquipmentIndex slot = WeaponSlots[i];
                        LoadoutWeaponKind desired = desiredKinds[i];
                        if (TryEquipBestSlot(
                                logic,
                                playerRoster,
                                equipment,
                                hero,
                                slot,
                                lockedIds,
                                settings,
                                item => IsWeaponCandidateAllowed(item, hero, desired, settings),
                                el => ScoreWeaponElement(el, role, desired),
                                minReserveCount: 0))
                        {
                            changes++;
                        }
                    }
                }

                if (changes > 0)
                {
                    SPInventoryVMPatch.RefreshInventoryUI(vm);
                    string roleEn = LoadoutOptimizer.GetRoleLabel(role, false);
                    SuiteDiagnostics.Record(
                        "SmartLoadout",
                        $"Equipped {changes} item(s) on {hero.Name} ({roleEn})",
                        isCivilian ? "Civilian" : "Battle");
                }

                if (settings.SmartLoadoutNotificationsEnabled)
                {
                    bool tr = SuiteLocalization.IsTurkish();
                    string roleLabel = LoadoutOptimizer.GetRoleLabel(role, tr);
                    string msg = changes > 0
                        ? SuiteLocalization.Select(
                            $"[Smart Loadout] Equipped {changes} upgrade(s) for {hero.Name} ({roleLabel}).",
                            $"[Smart Loadout] {hero.Name} ({roleLabel}) için {changes} parça ekipman güncellendi.")
                        : SuiteLocalization.Select(
                            $"[Smart Loadout] {hero.Name} ({roleLabel}) already has the best available gear.",
                            $"[Smart Loadout] {hero.Name} ({roleLabel}) zaten mevcut en iyi ekipmana sahip.");
                    InformationManager.DisplayMessage(new InformationMessage(msg, Color.FromUint(0xFF8CE68C)));
                }
            }
            catch (Exception ex)
            {
                SuiteLogger.Error($"[SmartLoadout] Error applying loadout to '{hero.Name}':", ex);
            }

            return changes;
        }

        private static bool TryEquipBestSlot(
            InventoryLogic logic,
            ItemRoster roster,
            Equipment equipment,
            Hero hero,
            EquipmentIndex slot,
            HashSet<string> lockedIds,
            Settings settings,
            Func<ItemObject, bool> filter,
            Func<EquipmentElement, float> scorer,
            int minReserveCount)
        {
            EquipmentElement current = equipment[slot];
            float currentScore = current.IsEmpty ? 0f : scorer(current);

            EquipmentElement best = default;
            float bestScore = currentScore;

            int totalCategoryCount = 0;
            if (minReserveCount > 0 && slot == EquipmentIndex.Horse)
            {
                for (int i = 0; i < roster.Count; i++)
                {
                    ItemRosterElement el = roster.GetElementCopyAtIndex(i);
                    if (el.Amount > 0 && el.EquipmentElement.Item?.ItemType == ItemObject.ItemTypeEnum.Horse && !el.EquipmentElement.IsQuestItem)
                    {
                        totalCategoryCount += el.Amount;
                    }
                }
            }

            for (int i = 0; i < roster.Count; i++)
            {
                ItemRosterElement element = roster.GetElementCopyAtIndex(i);
                EquipmentElement candidate = element.EquipmentElement;
                ItemObject item = candidate.Item;
                if (item == null || element.Amount <= 0 || candidate.IsQuestItem)
                    continue;

                if (CampaignSafe.IsItemLocked(lockedIds, candidate))
                    continue;

                if (minReserveCount > 0 && slot == EquipmentIndex.Horse && totalCategoryCount <= minReserveCount)
                    continue;

                if (!Equipment.IsItemFitsToSlot(slot, item) || !filter(item))
                    continue;

                float score = scorer(candidate);
                if (score > bestScore)
                {
                    bestScore = score;
                    best = candidate;
                }
            }

            if (best.IsEmpty || best.Item == null || bestScore <= currentScore)
                return false;

            int rosterIndex = roster.FindIndexOfElement(best);
            if (rosterIndex < 0)
                return false;

            ItemRosterElement sourceElement = roster.GetElementCopyAtIndex(rosterIndex);
            InventoryLogic.InventorySide toSide = equipment == hero.CivilianEquipment
                ? InventoryLogic.InventorySide.CivilianEquipment
                : InventoryLogic.InventorySide.BattleEquipment;
            var equipCmd = TransferCommand.Transfer(
                1,
                InventoryLogic.InventorySide.PlayerInventory,
                toSide,
                sourceElement,
                EquipmentIndex.None,
                slot,
                hero.CharacterObject);
            logic.AddTransferCommand(equipCmd);
            return true;
        }

        private static bool IsWeaponCandidateAllowed(ItemObject item, Hero hero, LoadoutWeaponKind desired, Settings settings)
        {
            if (item == null || (settings.SmartLoadoutSkipCraftedWeapons && item.IsCraftedWeapon))
                return false;

            LoadoutWeaponKind kind = ClassifyWeapon(item);
            if (kind != desired)
                return false;

            if (item.RelevantSkill != null && item.Difficulty > hero.GetSkillValue(item.RelevantSkill))
                return false;

            return true;
        }

        private static LoadoutWeaponKind ClassifyWeapon(ItemObject item)
        {
            return item.ItemType switch
            {
                ItemObject.ItemTypeEnum.OneHandedWeapon => LoadoutWeaponKind.OneHanded,
                ItemObject.ItemTypeEnum.TwoHandedWeapon => LoadoutWeaponKind.TwoHanded,
                ItemObject.ItemTypeEnum.Polearm => LoadoutWeaponKind.Polearm,
                ItemObject.ItemTypeEnum.Shield => LoadoutWeaponKind.Shield,
                ItemObject.ItemTypeEnum.Bow => LoadoutWeaponKind.Bow,
                ItemObject.ItemTypeEnum.Crossbow => LoadoutWeaponKind.Crossbow,
                ItemObject.ItemTypeEnum.Arrows => LoadoutWeaponKind.Arrows,
                ItemObject.ItemTypeEnum.Bolts => LoadoutWeaponKind.Bolts,
                ItemObject.ItemTypeEnum.Thrown => LoadoutWeaponKind.Thrown,
                _ => LoadoutWeaponKind.None
            };
        }

        private static float ScoreWeaponElement(EquipmentElement element, LoadoutRole role, LoadoutWeaponKind desired)
        {
            ItemObject item = element.Item;
            if (item == null)
                return -1f;

            LoadoutWeaponKind kind = ClassifyWeapon(item);
            int weaponLength = item.PrimaryWeapon?.WeaponLength ?? 0;
            int ammoAmount = item.PrimaryWeapon?.MaxDataValue ?? 0;
            bool usableOnMount = item.PrimaryWeapon == null
                || !item.PrimaryWeapon.WeaponFlags.HasAnyFlag(WeaponFlags.CantReloadOnHorseback);

            return LoadoutOptimizer.ScoreWeaponCandidate(
                role,
                desired,
                kind,
                (int)item.Tier + 1,
                item.Value,
                weaponLength,
                ammoAmount,
                usableOnMount);
        }

        private static float ScoreArmorElement(EquipmentElement element, LoadoutRole role)
        {
            if (element.IsEmpty || element.Item == null || !element.Item.HasArmorComponent)
                return 0f;

            return LoadoutOptimizer.ScoreArmor(
                element.GetModifiedHeadArmor(),
                element.GetModifiedBodyArmor(),
                element.GetModifiedLegArmor(),
                element.GetModifiedArmArmor(),
                element.GetEquipmentElementWeight(),
                role);
        }

        private static float ScoreMountElement(EquipmentElement element, LoadoutRole role)
        {
            if (element.IsEmpty || element.Item == null || !element.Item.HasHorseComponent)
                return 0f;

            EquipmentElement noHarness = default;
            return LoadoutOptimizer.ScoreMount(
                element.GetModifiedMountSpeed(in noHarness),
                element.GetModifiedMountHitPoints(),
                element.GetModifiedMountCharge(in noHarness),
                element.GetModifiedMountManeuver(in noHarness),
                role);
        }

        private static bool IsUsableByGender(ItemObject item, bool isFemale)
        {
            ItemFlags flags = item.ItemFlags;
            return isFemale
                ? (flags & ItemFlags.NotUsableByFemale) == 0
                : (flags & ItemFlags.NotUsableByMale) == 0;
        }

        private static bool IsEligibleMount(ItemObject item, int ridingSkill)
        {
            if (item == null || item.ItemType != ItemObject.ItemTypeEnum.Horse || !item.HasHorseComponent || item.HorseComponent == null)
                return false;

            return item.HorseComponent.IsRideable && !item.HorseComponent.IsPackAnimal && item.Difficulty <= ridingSkill;
        }
    }
}
