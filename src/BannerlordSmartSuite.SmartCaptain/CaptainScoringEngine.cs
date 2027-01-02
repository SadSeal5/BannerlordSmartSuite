using BannerlordSmartSuite.Core.Config;
using BannerlordSmartSuite.Core.Logging;
using System;
using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.ComponentInterfaces;
using TaleWorlds.CampaignSystem.GameComponents;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;

namespace BannerlordSmartSuite.SmartCaptain
{
    public struct FormationWeaponMix
    {
        public float BowRatio;
        public float CrossbowRatio;
        public float ThrownRatio;
        public float ShieldRatio;
        public float TwoHandedRatio;
        public float PolearmRatio;
        public int TotalUnits;
    }

    public static class CaptainScoringEngine
    {
        public static FormationWeaponMix AnalyzeFormation(Formation formation)
        {
            var mix = new FormationWeaponMix();
            if (formation == null || formation.CountOfUnits <= 0)
                return mix;

            int total = 0;
            int bowCount = 0;
            int crossbowCount = 0;
            int thrownCount = 0;
            int shieldCount = 0;
            int twoHandedCount = 0;
            int polearmCount = 0;

            try
            {
                formation.ApplyActionOnEachUnit(agent =>
                {
                    if (agent == null || !agent.IsActive())
                        return;

                    total++;

                    bool hasBow = false;
                    bool hasCrossbow = false;
                    bool hasThrown = false;
                    bool hasShield = agent.HasShieldCached;
                    bool hasTwoHanded = false;
                    bool hasPolearm = false;

                    MissionEquipment missionEq = agent.Equipment;
                    Equipment spawnEq = missionEq == null ? agent.SpawnEquipment : null;

                    for (EquipmentIndex i = EquipmentIndex.Weapon0; i <= EquipmentIndex.Weapon3; i++)
                    {
                        ItemObject item = missionEq != null ? missionEq[i].Item : spawnEq?[i].Item;
                        if (item == null)
                            continue;

                        switch (item.ItemType)
                        {
                            case ItemObject.ItemTypeEnum.Bow:
                                hasBow = true;
                                break;
                            case ItemObject.ItemTypeEnum.Crossbow:
                                hasCrossbow = true;
                                break;
                            case ItemObject.ItemTypeEnum.Thrown:
                                hasThrown = true;
                                break;
                            case ItemObject.ItemTypeEnum.Shield:
                                hasShield = true;
                                break;
                            case ItemObject.ItemTypeEnum.TwoHandedWeapon:
                                hasTwoHanded = true;
                                break;
                            case ItemObject.ItemTypeEnum.Polearm:
                                hasPolearm = true;
                                break;
                        }
                    }

                    if (hasBow) bowCount++;
                    if (hasCrossbow) crossbowCount++;
                    if (hasThrown) thrownCount++;
                    if (hasShield) shieldCount++;
                    if (hasTwoHanded) twoHandedCount++;
                    if (hasPolearm) polearmCount++;
                });
            }
            catch (Exception ex)
            {
                SuiteLogger.DebugLog("AnalyzeFormation failed: " + ex.Message);
                return default;
            }

            if (total <= 0)
                return mix;

            float invTotal = 1f / total;
            mix.TotalUnits = total;
            mix.BowRatio = bowCount * invTotal;
            mix.CrossbowRatio = crossbowCount * invTotal;
            mix.ThrownRatio = thrownCount * invTotal;
            mix.ShieldRatio = shieldCount * invTotal;
            mix.TwoHandedRatio = twoHandedCount * invTotal;
            mix.PolearmRatio = polearmCount * invTotal;
            return mix;
        }

        public static float ScoreHeroOrAgent(Hero hero, Agent agent, FormationClass formationClass)
        {
            return ScoreHeroOrAgent(hero, agent, formationClass, null, false);
        }

        public static float ScoreHeroOrAgent(
            Hero hero,
            Agent agent,
            FormationClass formationClass,
            FormationWeaponMix? mix,
            bool hasBanner = false)
        {
            if (hero == null && agent == null)
                return -10000f;

            BasicCharacterObject character = hero?.CharacterObject ?? agent?.Character;
            if (character == null)
                return -10000f;

            FormationClass mappedClass = NormalizeFormationClass(formationClass);

            bool hasHorse = CheckHasHorse(hero, agent);
            bool isDismountedBattle = Mission.Current != null
                && (Mission.Current.IsSiegeBattle || Mission.Current.IsNavalBattle || Mission.Current.IsNavalRaidBattle);

            if (!isDismountedBattle && (mappedClass == FormationClass.Cavalry || mappedClass == FormationClass.HorseArcher))
            {
                if (!hasHorse)
                    return -10000f;
            }

            if (mappedClass == FormationClass.Ranged || mappedClass == FormationClass.HorseArcher)
            {
                bool allowThrown = (mappedClass != FormationClass.HorseArcher);
                if (!CheckHasRangedWeapon(hero, agent, allowThrown))
                    return -5000f;
            }

            float score = 0f;

            if (mappedClass == FormationClass.Infantry)
            {
                if (hasHorse && !Settings.Instance.DismountMountedInfantryCaptains)
                {
                    score -= 50f;
                }
            }

            int athletics = character.GetSkillValue(DefaultSkills.Athletics);
            int oneHanded = character.GetSkillValue(DefaultSkills.OneHanded);
            int twoHanded = character.GetSkillValue(DefaultSkills.TwoHanded);
            int polearm = character.GetSkillValue(DefaultSkills.Polearm);
            int bow = character.GetSkillValue(DefaultSkills.Bow);
            int crossbow = character.GetSkillValue(DefaultSkills.Crossbow);
            int throwing = character.GetSkillValue(DefaultSkills.Throwing);
            int riding = character.GetSkillValue(DefaultSkills.Riding);

            bool hasValidMix = mix.HasValue && mix.Value.TotalUnits > 0;
            FormationWeaponMix weaponMix = hasValidMix ? mix.Value : default;

            switch (mappedClass)
            {
                case FormationClass.Infantry:
                    score += athletics * 1.0f;
                    if (hasValidMix && (weaponMix.ShieldRatio + weaponMix.TwoHandedRatio + weaponMix.PolearmRatio) > 0f)
                    {
                        score += oneHanded * (0.4f + 0.8f * weaponMix.ShieldRatio)
                               + twoHanded * (0.4f + 0.8f * weaponMix.TwoHandedRatio)
                               + polearm * (0.4f + 0.8f * weaponMix.PolearmRatio);
                    }
                    else
                    {
                        score += oneHanded * 0.7f + twoHanded * 0.7f + polearm * 0.7f;
                    }
                    if (hasValidMix && weaponMix.ThrownRatio > 0f)
                    {
                        score += throwing * (0.6f * weaponMix.ThrownRatio);
                    }
                    break;

                case FormationClass.Ranged:
                    score += athletics * 0.6f;
                    if (hasValidMix && (weaponMix.BowRatio + weaponMix.CrossbowRatio + weaponMix.ThrownRatio) > 0f)
                    {
                        score += bow * (0.2f + 1.4f * weaponMix.BowRatio)
                               + crossbow * (0.2f + 1.4f * weaponMix.CrossbowRatio)
                               + throwing * (0.1f + 1.1f * weaponMix.ThrownRatio);
                    }
                    else
                    {
                        score += bow * 1.2f + crossbow * 1.1f + throwing * 0.5f;
                    }
                    break;

                case FormationClass.Cavalry:
                    score += (isDismountedBattle ? athletics * 1.0f : riding * 1.2f);
                    if (hasValidMix && (weaponMix.ShieldRatio + weaponMix.TwoHandedRatio + weaponMix.PolearmRatio) > 0f)
                    {
                        score += polearm * (0.5f + 0.8f * weaponMix.PolearmRatio)
                               + oneHanded * (0.4f + 0.7f * weaponMix.ShieldRatio)
                               + twoHanded * (0.4f + 0.7f * weaponMix.TwoHandedRatio);
                    }
                    else
                    {
                        score += polearm * 0.8f + oneHanded * 0.7f + twoHanded * 0.7f;
                    }
                    if (hasValidMix && weaponMix.ThrownRatio > 0f)
                    {
                        score += throwing * (0.5f * weaponMix.ThrownRatio);
                    }
                    break;

                case FormationClass.HorseArcher:
                    score += (isDismountedBattle ? athletics * 0.6f : riding * 1.0f);
                    if (hasValidMix && (weaponMix.BowRatio + weaponMix.CrossbowRatio + weaponMix.ThrownRatio) > 0f)
                    {
                        score += bow * (0.2f + 1.2f * weaponMix.BowRatio)
                               + crossbow * (0.2f + 1.2f * weaponMix.CrossbowRatio)
                               + throwing * (0.1f + 0.9f * weaponMix.ThrownRatio);
                    }
                    else
                    {
                        score += bow * 1.1f + crossbow * 0.9f;
                    }
                    break;
            }

            int tactics = character.GetSkillValue(DefaultSkills.Tactics);
            int leadership = character.GetSkillValue(DefaultSkills.Leadership);
            score += tactics * 0.5f + leadership * 0.5f;

            if (hero != null)
            {
                try
                {
                    TroopUsageFlags flags = GetTroopUsageFlags(mappedClass);
                    if (isDismountedBattle && (flags & TroopUsageFlags.Mounted) != 0)
                    {
                        flags = (flags & ~TroopUsageFlags.Mounted) | TroopUsageFlags.OnFoot;
                    }
                    BattleCaptainModel captainModel = Campaign.Current?.Models?.BattleCaptainModel;
                    if (captainModel == null && MissionGameModels.Current != null)
                    {
                        try
                        {
                            captainModel = HarmonyLib.Traverse.Create(MissionGameModels.Current).Property("BattleCaptainModel")?.GetValue<BattleCaptainModel>();
                        }
                        catch { }
                    }
                    captainModel ??= new DefaultBattleCaptainModel();

                    BattleEnvironment battleEnv = Mission.Current != null && (Mission.Current.IsNavalBattle || Mission.Current.IsNavalRaidBattle)
                        ? BattleEnvironment.Naval
                        : BattleEnvironment.Land;

                    List<PerkObject> explanationList = null;
                    captainModel.GetCaptainRatingForTroopUsages(hero, flags, battleEnv, out explanationList);

                    if (explanationList != null)
                    {
                        score += explanationList.Count * 25f;
                    }
                }
                catch (Exception ex)
                {
                    SuiteLogger.DebugLog("Captain perk lookup failed: " + ex.Message);
                }
            }

            if (Settings.Instance.WeightCaptainSurvivability)
            {
                int bodyArmor = 0;
                if (hero?.BattleEquipment != null && !hero.BattleEquipment[EquipmentIndex.Body].IsEmpty)
                {
                    bodyArmor = hero.BattleEquipment[EquipmentIndex.Body].GetModifiedBodyArmor();
                }
                else if (agent?.SpawnEquipment != null && !agent.SpawnEquipment[EquipmentIndex.Body].IsEmpty)
                {
                    bodyArmor = agent.SpawnEquipment[EquipmentIndex.Body].GetModifiedBodyArmor();
                }
                score += bodyArmor * 0.5f;
            }

            if (Settings.Instance.WeightBannerBonus && hasBanner)
            {
                score += 30f;
            }

            return score;
        }

        public static float ScoreAgent(Agent agent, FormationClass formationClass)
        {
            if (agent == null) return -10000f;
            Hero hero = (agent.Character as CharacterObject)?.HeroObject;
            return ScoreHeroOrAgent(hero, agent, formationClass);
        }

        public static float ScoreHero(Hero hero, FormationClass formationClass)
        {
            if (hero == null) return -10000f;
            return ScoreHeroOrAgent(hero, null, formationClass);
        }

        public static FormationClass NormalizeFormationClass(FormationClass formationClass)
        {
            switch (formationClass)
            {
                case FormationClass.HeavyInfantry:
                case FormationClass.Infantry:
                    return FormationClass.Infantry;

                case FormationClass.Skirmisher:
                case FormationClass.Ranged:
                    return FormationClass.Ranged;

                case FormationClass.LightCavalry:
                case FormationClass.HeavyCavalry:
                case FormationClass.Cavalry:
                    return FormationClass.Cavalry;

                case FormationClass.HorseArcher:
                    return FormationClass.HorseArcher;

                default:
                    return FormationClass.Infantry;
            }
        }

        public static TroopUsageFlags GetTroopUsageFlags(FormationClass formationClass)
        {
            switch (NormalizeFormationClass(formationClass))
            {
                case FormationClass.Infantry:
                    return TroopUsageFlags.OnFoot | TroopUsageFlags.Melee | TroopUsageFlags.OneHandedUser | TroopUsageFlags.ShieldUser | TroopUsageFlags.TwoHandedUser | TroopUsageFlags.PolearmUser;

                case FormationClass.Ranged:
                    return TroopUsageFlags.OnFoot | TroopUsageFlags.Ranged | TroopUsageFlags.BowUser | TroopUsageFlags.CrossbowUser | TroopUsageFlags.ThrownUser;

                case FormationClass.Cavalry:
                    return TroopUsageFlags.Mounted | TroopUsageFlags.Melee | TroopUsageFlags.PolearmUser | TroopUsageFlags.OneHandedUser | TroopUsageFlags.ShieldUser | TroopUsageFlags.TwoHandedUser;

                case FormationClass.HorseArcher:
                    return TroopUsageFlags.Mounted | TroopUsageFlags.Ranged | TroopUsageFlags.BowUser | TroopUsageFlags.CrossbowUser;

                default:
                    return TroopUsageFlags.OnFoot | TroopUsageFlags.Melee;
            }
        }

        public static bool CheckHasHorse(Hero hero, Agent agent)
        {
            // A spawned agent is the truth: one whose horse died or who was dismounted is on foot, whatever its
            // spawn or campaign equipment says.
            if (agent != null && agent.IsActive())
            {
                return agent.HasMount || agent.MountAgent != null;
            }

            if (agent != null && agent.SpawnEquipment != null && agent.SpawnEquipment[EquipmentIndex.Horse].Item != null)
                return true;

            if (hero != null && hero.BattleEquipment != null)
            {
                if (hero.BattleEquipment[EquipmentIndex.Horse].Item != null)
                    return true;
            }

            return false;
        }

        public static bool CheckHasRangedWeapon(Hero hero, bool allowThrown = true)
        {
            return CheckHasRangedWeapon(hero, null, allowThrown);
        }

        public static bool CheckHasRangedWeapon(Hero hero, Agent agent, bool allowThrown = true)
        {
            if (agent != null)
            {
                if (allowThrown && agent.HasAnyRangedWeaponCached)
                    return true;

                if (agent.Equipment != null)
                {
                    for (EquipmentIndex i = EquipmentIndex.Weapon0; i <= EquipmentIndex.Weapon3; i++)
                    {
                        var item = agent.Equipment[i].Item;
                        if (item != null && (item.ItemType == ItemObject.ItemTypeEnum.Bow ||
                                             item.ItemType == ItemObject.ItemTypeEnum.Crossbow ||
                                             (allowThrown && item.ItemType == ItemObject.ItemTypeEnum.Thrown)))
                        {
                            return true;
                        }
                    }
                }

                // Active agents are authoritative: if they dropped/lost their ranged weapon, do not fall back to spawn/campaign gear.
                if (agent.IsActive())
                    return false;

                if (agent.SpawnEquipment != null)
                {
                    for (EquipmentIndex i = EquipmentIndex.Weapon0; i <= EquipmentIndex.Weapon3; i++)
                    {
                        var item = agent.SpawnEquipment[i].Item;
                        if (item != null && (item.ItemType == ItemObject.ItemTypeEnum.Bow ||
                                             item.ItemType == ItemObject.ItemTypeEnum.Crossbow ||
                                             (allowThrown && item.ItemType == ItemObject.ItemTypeEnum.Thrown)))
                        {
                            return true;
                        }
                    }
                }
            }

            if (hero != null && hero.BattleEquipment != null)
            {
                for (EquipmentIndex i = EquipmentIndex.Weapon0; i <= EquipmentIndex.Weapon3; i++)
                {
                    var item = hero.BattleEquipment[i].Item;
                    if (item != null && (item.ItemType == ItemObject.ItemTypeEnum.Bow ||
                                         item.ItemType == ItemObject.ItemTypeEnum.Crossbow ||
                                         (allowThrown && item.ItemType == ItemObject.ItemTypeEnum.Thrown)))
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}
