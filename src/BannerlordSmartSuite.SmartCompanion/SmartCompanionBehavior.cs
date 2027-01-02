using System;
using System.Collections.Generic;
using BannerlordSmartSuite.Core.Config;
using BannerlordSmartSuite.Core.Diagnostics;
using BannerlordSmartSuite.Core.Logging;
using BannerlordSmartSuite.Core.Safe;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.Core;
using TaleWorlds.ScreenSystem;

namespace BannerlordSmartSuite.SmartCompanion
{
    public class SmartCompanionBehavior : CampaignBehaviorBase
    {
        private const int MaxAttributeLevel = 10;

        // Post-battle loot and XP are committed after the mission ends and the encounter closes, so defer
        // post-battle equipping/allocation until the player returns to the campaign map.
        private bool _processAfterBattlePending;

        private static readonly EquipmentIndex[] ArmorSlots =
        {
            EquipmentIndex.Head,
            EquipmentIndex.Body,
            EquipmentIndex.Leg,
            EquipmentIndex.Gloves,
            EquipmentIndex.Cape
        };

        public override void RegisterEvents()
        {
            CampaignEvents.OnGameLoadedEvent.AddNonSerializedListener(this, OnGameLoaded);
            CampaignEvents.DailyTickClanEvent.AddNonSerializedListener(this, OnDailyTickClan);
            CampaignEvents.HeroLevelledUp.AddNonSerializedListener(this, OnHeroLevelledUp);
            CampaignEvents.OnMissionEndedEvent.AddNonSerializedListener(this, OnMissionEnded);
            CampaignEvents.TickEvent.AddNonSerializedListener(this, OnTick);
        }

        public override void SyncData(IDataStore dataStore)
        {
        }

        private void OnGameLoaded(CampaignGameStarter starter)
        {
            _processAfterBattlePending = false;
            ProcessAllEligibleCompanions();
        }

        private void OnDailyTickClan(Clan clan)
        {
            Clan playerClan = CampaignSafe.PlayerClan;
            if (clan == null || playerClan == null || clan != playerClan)
            {
                return;
            }

            ProcessAllEligibleCompanions();
        }

        private void OnHeroLevelledUp(Hero hero, bool shouldNotify)
        {
            Settings settings = Settings.Instance;
            if (settings == null || !settings.ModEnabled || !settings.SmartCompanionEnabled)
            {
                return;
            }

            if (!settings.AutoAllocateCompanionPoints && !settings.AutoEquipCompanions)
            {
                return;
            }

            if (IsInventoryOrPartyScreenOpen())
            {
                return;
            }

            MobileParty mainParty = MobileParty.MainParty;
            if (mainParty != null && (mainParty.MapEvent != null || PlayerEncounter.Current != null))
            {
                _processAfterBattlePending = true;
                return;
            }

            Clan playerClan = CampaignSafe.PlayerClan;
            if (playerClan == null || !IsEligibleCompanion(hero, playerClan, settings.ApplyCompanionToClanFamily) ||
                (hero.Clan != playerClan && hero.CompanionOf != playerClan))
            {
                return;
            }

            try
            {
                HashSet<string> lockedIds = settings.AutoEquipCompanions ? CampaignSafe.GetLockedInventoryIds() : null;
                ProcessCompanion(hero, settings, lockedIds);
            }
            catch (Exception ex)
            {
                SuiteLogger.Error($"[SmartCompanion] Error processing levelled-up hero '{hero?.Name}':", ex);
            }
        }

        private void OnMissionEnded(IMission mission)
        {
            Settings settings = Settings.Instance;
            if (settings != null && settings.ModEnabled && settings.SmartCompanionEnabled &&
                (settings.AutoAllocateCompanionPoints || settings.AutoEquipCompanions))
            {
                _processAfterBattlePending = true;
            }
        }

        private void OnTick(float dt)
        {
            if (!_processAfterBattlePending)
            {
                return;
            }

            Settings settings = Settings.Instance;
            if (settings == null || !settings.ModEnabled || !settings.SmartCompanionEnabled)
            {
                _processAfterBattlePending = false;
                return;
            }

            if (IsInventoryOrPartyScreenOpen())
            {
                return;
            }

            MobileParty mainParty = MobileParty.MainParty;
            if (mainParty == null)
            {
                _processAfterBattlePending = false;
                return;
            }

            if (mainParty.MapEvent != null || PlayerEncounter.Current != null)
            {
                return;
            }

            _processAfterBattlePending = false;
            ProcessAllEligibleCompanions();
        }

        private static bool IsInventoryOrPartyScreenOpen()
        {
            return GameStateManager.Current?.ActiveState is PartyState ||
                   GameStateManager.Current?.ActiveState is InventoryState ||
                   (ScreenManager.TopScreen != null && ScreenManager.TopScreen.GetType().Name.Contains("Party"));
        }

        private static void ProcessAllEligibleCompanions()
        {
            Settings settings = Settings.Instance;
            if (settings == null || !settings.ModEnabled || !settings.SmartCompanionEnabled)
            {
                return;
            }

            if (!settings.AutoAllocateCompanionPoints && !settings.AutoEquipCompanions)
            {
                return;
            }

            if (IsInventoryOrPartyScreenOpen())
            {
                return;
            }

            Clan playerClan = CampaignSafe.PlayerClan;
            if (playerClan == null || MobileParty.MainParty == null)
            {
                return;
            }

            try
            {
                HashSet<string> lockedIds = settings.AutoEquipCompanions ? CampaignSafe.GetLockedInventoryIds() : null;
                var seen = new HashSet<Hero>();
                var heroes = new List<Hero>();

            bool includeFamily = settings.ApplyCompanionToClanFamily;
            if (includeFamily && playerClan.Heroes != null)
            {
                foreach (Hero hero in playerClan.Heroes)
                {
                    if (hero != null && seen.Add(hero))
                    {
                        heroes.Add(hero);
                    }
                }
            }

            if (playerClan.Companions != null)
            {
                foreach (Hero companion in playerClan.Companions)
                {
                    if (companion != null && seen.Add(companion))
                    {
                        heroes.Add(companion);
                    }
                }
            }

            foreach (Hero hero in heroes)
            {
                if (!IsEligibleCompanion(hero, playerClan, includeFamily))
                {
                    continue;
                }

                ProcessCompanion(hero, settings, lockedIds);
            }
        }
        catch (Exception ex)
        {
            SuiteLogger.Error("[SmartCompanion] Error processing eligible companions:", ex);
        }
    }

    private static bool IsEligibleCompanion(Hero hero, Clan playerClan = null, bool includeFamily = true)
    {
        if (hero == null ||
            hero == Hero.MainHero ||
            !hero.IsAlive ||
            hero.IsChild ||
            hero.IsPrisoner ||
            MobileParty.MainParty == null ||
            hero.PartyBelongedTo != MobileParty.MainParty)
        {
            return false;
        }

        if (!includeFamily && playerClan != null && hero.CompanionOf != playerClan)
        {
            return false;
        }

        return true;
    }

        private static void ProcessCompanion(Hero hero, Settings settings, HashSet<string> lockedIds)
        {
            if (settings.AutoAllocateCompanionPoints)
            {
                AllocatePoints(hero, settings);
            }

            // Vanilla blocks equipment changes for some heroes (e.g. during certain quests); respect that.
            if (settings.AutoEquipCompanions && hero.CanHeroEquipmentBeChanged())
            {
                EquipUpgrades(hero, lockedIds);
            }
        }

        private static void AllocatePoints(Hero hero, Settings settings)
        {
            HeroDeveloper developer = hero.HeroDeveloper;
            if (developer == null)
            {
                return;
            }

            if (developer.UnspentAttributePoints <= 0 && developer.UnspentFocusPoints <= 0)
            {
                return;
            }

            CompanionArchetype archetype = ResolveArchetype(hero, settings);
            int attrsSpent = 0;
            int focusSpent = 0;
            var details = new List<string>();

            if (developer.UnspentAttributePoints > 0)
            {
                foreach (string attrId in CompanionOptimizer.GetPriorityAttributeIds(archetype))
                {
                    CharacterAttribute attr = MapAttribute(attrId);
                    if (attr == null)
                    {
                        continue;
                    }

                    int addedForAttr = 0;
                    while (developer.UnspentAttributePoints > 0 && hero.GetAttributeValue(attr) < MaxAttributeLevel)
                    {
                        int before = developer.UnspentAttributePoints;
                        developer.AddAttribute(attr, 1, true);
                        if (developer.UnspentAttributePoints >= before)
                        {
                            break;
                        }

                        attrsSpent++;
                        addedForAttr++;
                    }

                    if (addedForAttr > 0)
                    {
                        details.Add($"{attrId}+{addedForAttr}");
                    }

                    if (developer.UnspentAttributePoints <= 0)
                    {
                        break;
                    }
                }
            }

            if (developer.UnspentFocusPoints > 0)
            {
                foreach (string skillId in CompanionOptimizer.GetPrioritySkillIds(archetype))
                {
                    SkillObject skill = MapSkill(skillId);
                    if (skill == null)
                    {
                        continue;
                    }

                    int addedForSkill = 0;
                    while (developer.UnspentFocusPoints > 0 && developer.CanAddFocusToSkill(skill))
                    {
                        int before = developer.UnspentFocusPoints;
                        developer.AddFocus(skill, 1, true);
                        if (developer.UnspentFocusPoints >= before)
                        {
                            break;
                        }

                        focusSpent++;
                        addedForSkill++;
                    }

                    if (addedForSkill > 0)
                    {
                        details.Add($"{skillId}+{addedForSkill}");
                    }

                    if (developer.UnspentFocusPoints <= 0)
                    {
                        break;
                    }
                }
            }

            if (attrsSpent > 0 || focusSpent > 0)
            {
                string summary = $"{hero.Name}: allocated {attrsSpent} attr, {focusSpent} focus ({archetype})";
                SuiteLogger.DebugLog($"[SmartCompanion] {summary} [{string.Join(", ", details)}]");
                SuiteDiagnostics.Record("SmartCompanion", summary, string.Join(", ", details));
            }
        }

        private static void EquipUpgrades(Hero hero, HashSet<string> lockedIds)
        {
            ItemRoster roster = MobileParty.MainParty?.ItemRoster;
            Equipment equipment = hero.BattleEquipment;
            if (roster == null || equipment == null)
            {
                return;
            }

            int upgradesCount = 0;
            var details = new List<string>();
            bool isFemale = hero.IsFemale;

            foreach (EquipmentIndex slot in ArmorSlots)
            {
                if (TryEquipBestSlotUpgrade(
                    roster,
                    equipment,
                    slot,
                    lockedIds,
                    ScoreArmorElement,
                    item => item.HasArmorComponent && item.ArmorComponent != null && IsUsableByGender(item, isFemale),
                    out string detail))
                {
                    upgradesCount++;
                    details.Add(detail);
                }
            }

            // Only upgrade an existing mount: giving a horse to a deliberately unmounted (infantry) companion would
            // change their battle role and consume horses reserved for troop upgrades.
            int ridingSkill = hero.GetSkillValue(DefaultSkills.Riding);
            // A harness only fits mounts of its own family (e.g. a horse harness does not fit a camel).
            ItemObject harness = equipment[EquipmentIndex.HorseHarness].Item;
            int? harnessFamily = harness?.ArmorComponent?.FamilyType;
            if (!equipment[EquipmentIndex.Horse].IsEmpty && TryEquipBestSlotUpgrade(
                roster,
                equipment,
                EquipmentIndex.Horse,
                lockedIds,
                ScoreMountElement,
                item => IsEligibleMount(item, ridingSkill) &&
                        (harnessFamily == null || item.HorseComponent.Monster?.FamilyType == harnessFamily),
                out string mountDetail))
            {
                upgradesCount++;
                details.Add(mountDetail);
            }

            // Upgrade horse harness for already-mounted companions, matching the mount's family (horse vs camel).
            ItemObject currentMount = equipment[EquipmentIndex.Horse].Item;
            int? mountFamily = currentMount?.HorseComponent?.Monster?.FamilyType;
            if (currentMount != null && mountFamily != null && TryEquipBestSlotUpgrade(
                roster,
                equipment,
                EquipmentIndex.HorseHarness,
                lockedIds,
                ScoreArmorElement,
                item => item.ItemType == ItemObject.ItemTypeEnum.HorseHarness &&
                        item.HasArmorComponent &&
                        item.ArmorComponent != null &&
                        item.ArmorComponent.FamilyType == mountFamily,
                out string harnessDetail))
            {
                upgradesCount++;
                details.Add(harnessDetail);
            }

            if (upgradesCount > 0)
            {
                string summary = $"{hero.Name}: equipped {upgradesCount} upgrade(s)";
                SuiteLogger.DebugLog($"[SmartCompanion] {summary} [{string.Join(", ", details)}]");
                SuiteDiagnostics.Record("SmartCompanion", summary, string.Join(", ", details));
            }
        }

        private static bool TryEquipBestSlotUpgrade(
            ItemRoster roster,
            Equipment equipment,
            EquipmentIndex slot,
            HashSet<string> lockedIds,
            Func<EquipmentElement, float> scorer,
            Func<ItemObject, bool> itemFilter,
            out string detail)
        {
            detail = null;
            EquipmentElement current = equipment[slot];
            if (current.IsQuestItem)
            {
                return false;
            }

            float currentScore = scorer(current);
            float bestScore = currentScore;
            EquipmentElement bestCandidate = default;

            for (int i = 0; i < roster.Count; i++)
            {
                ItemRosterElement rosterElement = roster.GetElementCopyAtIndex(i);
                if (rosterElement.Amount <= 0)
                {
                    continue;
                }

                EquipmentElement candidate = rosterElement.EquipmentElement;
                ItemObject item = candidate.Item;
                if (candidate.IsEmpty || item == null || candidate.IsQuestItem)
                {
                    continue;
                }

                if (CampaignSafe.IsItemLocked(lockedIds, candidate))
                {
                    continue;
                }

                if (!itemFilter(item) || !Equipment.IsItemFitsToSlot(slot, item))
                {
                    continue;
                }

                float candidateScore = scorer(candidate);
                if (candidateScore > bestScore)
                {
                    bestScore = candidateScore;
                    bestCandidate = candidate;
                }
            }

            if (bestCandidate.IsEmpty || bestCandidate.Item == null || bestScore <= currentScore)
            {
                return false;
            }

            roster.AddToCounts(bestCandidate, -1);
            if (!current.IsEmpty && current.Item != null)
            {
                roster.AddToCounts(current, 1);
            }

            equipment[slot] = new EquipmentElement(bestCandidate.Item, bestCandidate.ItemModifier);
            detail = $"{slot}: {bestCandidate.GetModifiedItemName()} ({currentScore:0.#}->{bestScore:0.#})";
            return true;
        }

        private static bool IsUsableByGender(ItemObject item, bool isFemale)
        {
            // Some armor is flagged for one gender only; the inventory screen refuses to equip it on the other.
            ItemFlags flags = item.ItemFlags;
            return isFemale
                ? (flags & ItemFlags.NotUsableByFemale) == 0
                : (flags & ItemFlags.NotUsableByMale) == 0;
        }

        private static bool IsEligibleMount(ItemObject item, int ridingSkill)
        {
            if (item == null ||
                item.ItemType != ItemObject.ItemTypeEnum.Horse ||
                !item.HasHorseComponent ||
                item.HorseComponent == null)
            {
                return false;
            }

            return item.HorseComponent.IsRideable &&
                   !item.HorseComponent.IsPackAnimal &&
                   item.Difficulty <= ridingSkill;
        }

        private static float ScoreArmorElement(EquipmentElement element)
        {
            if (element.IsEmpty || element.Item == null || !element.Item.HasArmorComponent || element.Item.ArmorComponent == null)
            {
                return 0f;
            }

            return CompanionOptimizer.ScoreArmor(
                element.GetModifiedHeadArmor(),
                element.GetModifiedBodyArmor(),
                element.GetModifiedLegArmor(),
                element.GetModifiedArmArmor());
        }

        private static float ScoreMountElement(EquipmentElement element)
        {
            if (element.IsEmpty || element.Item == null || !element.Item.HasHorseComponent || element.Item.HorseComponent == null)
            {
                return 0f;
            }

            EquipmentElement noHarness = default;
            return CompanionOptimizer.ScoreMount(
                element.GetModifiedMountSpeed(in noHarness),
                element.GetModifiedMountHitPoints(),
                element.GetModifiedMountCharge(in noHarness),
                element.GetModifiedMountManeuver(in noHarness));
        }

        private static CompanionArchetype ResolveArchetype(Hero hero, Settings settings)
        {
            int buildFocusIndex = settings.CompanionBuildFocus?.SelectedIndex ?? 0;
            return CompanionOptimizer.ResolveArchetype(
                buildFocusIndex,
                hero.GetSkillValue(DefaultSkills.Athletics),
                hero.GetSkillValue(DefaultSkills.Bow),
                hero.GetSkillValue(DefaultSkills.Crossbow),
                hero.GetSkillValue(DefaultSkills.Riding),
                hero.GetSkillValue(DefaultSkills.Steward));
        }

        private static CharacterAttribute MapAttribute(string id)
        {
            return id switch
            {
                "Vigor" => DefaultCharacterAttributes.Vigor,
                "Control" => DefaultCharacterAttributes.Control,
                "Endurance" => DefaultCharacterAttributes.Endurance,
                "Cunning" => DefaultCharacterAttributes.Cunning,
                "Social" => DefaultCharacterAttributes.Social,
                "Intelligence" => DefaultCharacterAttributes.Intelligence,
                _ => null
            };
        }

        private static SkillObject MapSkill(string id)
        {
            return id switch
            {
                "OneHanded" => DefaultSkills.OneHanded,
                "TwoHanded" => DefaultSkills.TwoHanded,
                "Polearm" => DefaultSkills.Polearm,
                "Bow" => DefaultSkills.Bow,
                "Crossbow" => DefaultSkills.Crossbow,
                "Throwing" => DefaultSkills.Throwing,
                "Riding" => DefaultSkills.Riding,
                "Athletics" => DefaultSkills.Athletics,
                "Tactics" => DefaultSkills.Tactics,
                "Scouting" => DefaultSkills.Scouting,
                "Roguery" => DefaultSkills.Roguery,
                "Charm" => DefaultSkills.Charm,
                "Leadership" => DefaultSkills.Leadership,
                "Trade" => DefaultSkills.Trade,
                "Steward" => DefaultSkills.Steward,
                "Medicine" => DefaultSkills.Medicine,
                "Engineering" => DefaultSkills.Engineering,
                _ => null
            };
        }
    }
}
