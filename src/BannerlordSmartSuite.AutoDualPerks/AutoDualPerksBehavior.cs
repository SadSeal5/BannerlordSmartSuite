using BannerlordSmartSuite.Core.Config;
using BannerlordSmartSuite.Core.Diagnostics;
using BannerlordSmartSuite.Core.Localization;
using BannerlordSmartSuite.Core.Logging;
using BannerlordSmartSuite.Core.Safe;
using System;
using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.Core;
using TaleWorlds.Library;

namespace BannerlordSmartSuite.AutoDualPerks
{
    public class AutoDualPerksBehavior : CampaignBehaviorBase
    {
        public override void RegisterEvents()
        {
            // OnSessionLaunched fires for both new and loaded games; listening to OnGameLoaded/OnNewGameCreated
            // as well ran the full scan (all heroes x all perks with AI lords on) twice per session.
            CampaignEvents.OnSessionLaunchedEvent.AddNonSerializedListener(this, OnSessionLaunched);
            CampaignEvents.OnCharacterCreationIsOverEvent.AddNonSerializedListener(this, OnCharacterCreationIsOver);
            CampaignEvents.HeroGainedSkill.AddNonSerializedListener(this, OnHeroGainedSkill);
            CampaignEvents.NewCompanionAdded.AddNonSerializedListener(this, OnCompanionAdded);
        }

        public override void SyncData(IDataStore dataStore)
        {
            // Empty sync data ensures complete save game compatibility and vanilla safety.
        }

        private void OnSessionLaunched(CampaignGameStarter starter)
        {
            CheckAndGrantEligibleHeroes();
        }

        private void OnCharacterCreationIsOver(int _)
        {
            // Character creation sets starting skills without skill-gain events, so check the player once it is done.
            if (!Settings.Instance.ModEnabled || !Settings.Instance.AutoDualPerksEnabled || !Settings.Instance.DualPerksApplyToPlayer)
                return;

            try
            {
                Hero mainHero = CampaignSafe.MainHero;
                if (mainHero != null)
                {
                    CheckAndGrantAllPerks(mainHero);
                }
            }
            catch (Exception ex)
            {
                SuiteLogger.Error("[AutoDualPerks] Error in OnCharacterCreationIsOver:", ex);
            }
        }

        private void OnCompanionAdded(Hero newCompanion)
        {
            if (newCompanion == null || newCompanion.IsChild || !Settings.Instance.ModEnabled || !Settings.Instance.AutoDualPerksEnabled)
                return;

            try
            {
                if (Settings.Instance.DualPerksApplyToCompanions)
                {
                    CheckAndGrantAllPerks(newCompanion);
                }
            }
            catch (Exception ex)
            {
                SuiteLogger.Error("[AutoDualPerks] Error in OnCompanionAdded:", ex);
            }
        }

        private void OnHeroGainedSkill(Hero hero, SkillObject skill, int change, bool shouldNotify)
        {
            if (hero == null || skill == null || change <= 0 || !Settings.Instance.ModEnabled || !Settings.Instance.AutoDualPerksEnabled)
                return;

            try
            {
                bool isPlayer = CampaignSafe.IsPlayer(hero);
                bool isCompanionOrClan = CampaignSafe.IsCompanionOrClan(hero);

                if ((isPlayer && Settings.Instance.DualPerksApplyToPlayer) ||
                    (isCompanionOrClan && !hero.IsChild && Settings.Instance.DualPerksApplyToCompanions))
                {
                    CheckAndGrantPerksForSkill(hero, skill);
                }
                else if (hero.IsLord && !hero.IsChild && !isPlayer && !isCompanionOrClan && Settings.Instance.DualPerksApplyToAILords)
                {
                    CheckAndGrantPerksForSkill(hero, skill, notify: false);
                }
            }
            catch (Exception ex)
            {
                SuiteLogger.Error("[AutoDualPerks] Error in OnHeroGainedSkill:", ex);
            }
        }

        private void CheckAndGrantEligibleHeroes()
        {
            if (!Settings.Instance.ModEnabled || !Settings.Instance.AutoDualPerksEnabled)
                return;

            try
            {
                var visited = new HashSet<Hero>();
                Hero mainHero = CampaignSafe.MainHero;
                if (Settings.Instance.DualPerksApplyToPlayer && mainHero != null && visited.Add(mainHero))
                {
                    CheckAndGrantAllPerks(mainHero);
                }

                Clan playerClan = CampaignSafe.PlayerClan;
                if (Settings.Instance.DualPerksApplyToCompanions && playerClan != null)
                {
                    if (playerClan.Heroes != null)
                    {
                        foreach (Hero hero in playerClan.Heroes)
                        {
                            if (hero != null && hero != mainHero && hero.IsAlive && !hero.IsChild && visited.Add(hero))
                            {
                                CheckAndGrantAllPerks(hero);
                            }
                        }
                    }

                    if (playerClan.Companions != null)
                    {
                        foreach (Hero companion in playerClan.Companions)
                        {
                            if (companion != null && companion != mainHero && companion.IsAlive && !companion.IsChild && visited.Add(companion))
                            {
                                CheckAndGrantAllPerks(companion);
                            }
                        }
                    }
                }

                if (Settings.Instance.DualPerksApplyToAILords && Hero.AllAliveHeroes != null)
                {
                    foreach (Hero hero in Hero.AllAliveHeroes)
                    {
                        if (hero == null || !hero.IsAlive || !hero.IsLord || hero.IsChild)
                            continue;

                        if (hero == mainHero || (playerClan != null && (hero.Clan == playerClan || hero.CompanionOf == playerClan)))
                            continue;

                        if (visited.Add(hero))
                        {
                            CheckAndGrantAllPerks(hero, notify: false);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                SuiteLogger.Error("[AutoDualPerks] Error in CheckAndGrantEligibleHeroes:", ex);
            }
        }

        public static void CheckAndGrantAllPerks(Hero hero, bool notify = true)
        {
            GrantPerksInternal(hero, skillFilter: null, notify);
        }

        public static void CheckAndGrantPerksForSkill(Hero hero, SkillObject skill, bool notify = true)
        {
            if (skill == null) return;
            GrantPerksInternal(hero, skill, notify);
        }

        private static WeakReference<Campaign> _cachedCampaignRef;
        private static Dictionary<SkillObject, PerkObject[]> _perksBySkill;

        private static PerkObject[] GetPerksForSkill(SkillObject skill)
        {
            if (skill == null || PerkObject.All == null)
                return Array.Empty<PerkObject>();

            EnsurePerkCache();
            return _perksBySkill != null && _perksBySkill.TryGetValue(skill, out PerkObject[] arr)
                ? arr
                : Array.Empty<PerkObject>();
        }

        private static void EnsurePerkCache()
        {
            Campaign current = Campaign.Current;
            if (_perksBySkill != null
                && _cachedCampaignRef != null
                && _cachedCampaignRef.TryGetTarget(out Campaign cached)
                && cached == current)
            {
                return;
            }

            var grouped = new Dictionary<SkillObject, List<PerkObject>>();
            foreach (PerkObject perk in PerkObject.All)
            {
                if (perk?.Skill == null)
                    continue;

                if (!grouped.TryGetValue(perk.Skill, out List<PerkObject> list))
                {
                    list = new List<PerkObject>();
                    grouped[perk.Skill] = list;
                }
                list.Add(perk);
            }

            var map = new Dictionary<SkillObject, PerkObject[]>(grouped.Count);
            foreach (KeyValuePair<SkillObject, List<PerkObject>> kvp in grouped)
            {
                map[kvp.Key] = kvp.Value.ToArray();
            }

            _cachedCampaignRef = current != null ? new WeakReference<Campaign>(current) : null;
            _perksBySkill = map;
        }

        private static void GrantPerksInternal(Hero hero, SkillObject skillFilter, bool notify)
        {
            if (hero == null || hero.HeroDeveloper == null || PerkObject.All == null) return;

            int grantMode = Settings.Instance.PerkGrantMode?.SelectedIndex ?? 0;
            int cachedSkillValue = skillFilter != null ? hero.GetSkillValue(skillFilter) : 0;
            int perksGranted = 0;

            IEnumerable<PerkObject> perks = skillFilter != null
                ? (IEnumerable<PerkObject>)GetPerksForSkill(skillFilter)
                : PerkObject.All;

            HeroDeveloperAddPerkPatch.BeginBatchGrant();
            try
            {
                if (grantMode == 0)
                {
                    foreach (PerkObject perk in perks)
                    {
                        if (perk == null || perk.AlternativePerk == null || perk.AlternativePerk == perk) continue;

                        if (hero.GetPerkValue(perk) && !hero.GetPerkValue(perk.AlternativePerk))
                        {
                            hero.HeroDeveloper.AddPerk(perk.AlternativePerk);
                            perksGranted++;
                        }
                    }
                }
                else
                {
                    foreach (PerkObject perk in perks)
                    {
                        if (perk == null || perk.Skill == null) continue;

                        int skillValue = skillFilter != null ? cachedSkillValue : hero.GetSkillValue(perk.Skill);
                        if (skillValue >= perk.RequiredSkillValue)
                        {
                            PerkObject alt = perk.AlternativePerk != null && perk.AlternativePerk != perk
                                ? perk.AlternativePerk
                                : null;
                            bool hadAltBefore = alt != null && hero.GetPerkValue(alt);

                            if (!hero.GetPerkValue(perk))
                            {
                                hero.HeroDeveloper.AddPerk(perk);
                                perksGranted++;
                            }

                            if (alt != null)
                            {
                                if (!hero.GetPerkValue(alt))
                                {
                                    hero.HeroDeveloper.AddPerk(alt);
                                    perksGranted++;
                                }
                                else if (!hadAltBefore)
                                {
                                    // Granted automatically by HeroDeveloperAddPerkPatch during AddPerk(perk).
                                    perksGranted++;
                                }
                            }
                        }
                    }
                }
            }
            finally
            {
                HeroDeveloperAddPerkPatch.EndBatchGrant();
            }

            if (perksGranted > 0 && (CampaignSafe.IsPlayer(hero) || CampaignSafe.IsCompanionOrClan(hero)))
            {
                string detail = skillFilter != null ? $"Skill: {skillFilter.Name}" : "All skills";
                SuiteDiagnostics.Record(
                    "AutoDualPerks",
                    $"Granted {perksGranted} dual perk(s) to {hero.Name}",
                    detail);
            }

            if (notify && perksGranted > 0 && Settings.Instance.PerkNotificationsEnabled)
            {
                string message = SuiteLocalization.Select(
                    $"[Auto Dual Perks] Granted {perksGranted} perk{(perksGranted > 1 ? "s" : "")} to {hero.Name}.",
                    $"[Auto Dual Perks] {hero.Name} için {perksGranted} beceri avantajı açıldı.");
                InformationManager.DisplayMessage(new InformationMessage(
                    message,
                    Color.FromUint(0xFF40E0D0)
                ));
            }
        }
    }
}
