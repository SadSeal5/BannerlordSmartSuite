using BannerlordSmartSuite.Core.Config;
using BannerlordSmartSuite.Core.Diagnostics;
using BannerlordSmartSuite.Core.Localization;
using BannerlordSmartSuite.Core.Safe;
using BannerlordSmartSuite.Core.Logging;
using System;
using System.Runtime.CompilerServices;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.ViewModelCollection.CharacterDeveloper;
using TaleWorlds.Library;

namespace BannerlordSmartSuite.AutoDualPerks
{
    /// <summary>
    /// Single source of truth for which heroes get dual perks, shared by the perk screen and AddPerk patches.
    /// </summary>
    public static class DualPerkEligibility
    {
        public static bool ShouldApply(Hero hero)
        {
            if (hero == null)
                return false;

            bool isPlayer = CampaignSafe.IsPlayer(hero);
            bool isCompanionOrClan = CampaignSafe.IsCompanionOrClan(hero);
            bool isAILord = hero.IsLord && !hero.IsChild && !isPlayer && !isCompanionOrClan;

            return (isPlayer && Settings.Instance.DualPerksApplyToPlayer) ||
                   (isCompanionOrClan && Settings.Instance.DualPerksApplyToCompanions) ||
                   (isAILord && Settings.Instance.DualPerksApplyToAILords);
        }
    }

    [HarmonyPatch(typeof(PerkVM), "get__hasAlternativeAndSelected")]
    public static class PerkVMHasAlternativeAndSelectedPatch
    {
        private sealed class HeroRef
        {
            public Hero Hero;
        }

        // PerkVM does not know its hero; resolve it once per view model and remember it.
        private static readonly ConditionalWeakTable<PerkVM, HeroRef> HeroCache = new ConditionalWeakTable<PerkVM, HeroRef>();
        private static bool _loggedResolveFailure;

        [HarmonyPrefix]
        public static bool Prefix(PerkVM __instance, ref bool __result)
        {
            if (!Settings.Instance.ModEnabled || !Settings.Instance.AutoDualPerksEnabled)
                return true;

            // Safe handling for capstone perks or perks without alternative
            if (__instance == null || __instance.Perk == null || __instance.Perk.AlternativePerk == null || __instance.Perk.AlternativePerk == __instance.Perk)
                return true;

            // Only unlock the alternative for heroes the settings cover (e.g. not companions when "Apply To Companions" is off).
            Hero hero = ResolveHero(__instance);
            if (hero != null && !DualPerkEligibility.ShouldApply(hero))
                return true;

            __result = false;
            return false;
        }

        private static Hero ResolveHero(PerkVM perkVM)
        {
            if (HeroCache.TryGetValue(perkVM, out HeroRef cached))
                return cached.Hero;

            Hero hero = null;
            try
            {
                // PerkVM is built by SkillVM with SkillVM.IsPerkSelected as its selection callback,
                // and SkillVM keeps the hero it belongs to in _heroItem.
                var callback = Traverse.Create(perkVM).Field("_getIsPerkSelected").GetValue() as Delegate;
                object skillVM = callback?.Target;
                if (skillVM != null)
                {
                    var heroItem = Traverse.Create(skillVM).Field("_heroItem").GetValue() as CharacterDeveloperHeroItemVM;
                    hero = heroItem?.Hero;
                }
            }
            catch (Exception ex)
            {
                if (!_loggedResolveFailure)
                {
                    _loggedResolveFailure = true;
                    SuiteLogger.Error("[AutoDualPerks] Could not resolve the hero of a perk on the character screen.", ex);
                }
            }

            if (hero == null)
            {
                if (!_loggedResolveFailure)
                {
                    // Game internals changed: keep the previous behaviour (unlock for everyone) rather than disabling the feature.
                    _loggedResolveFailure = true;
                    SuiteLogger.Warn("[AutoDualPerks] Perk screen hero lookup failed; dual perk selection is unlocked for all heroes.");
                }
                return null;
            }

            HeroCache.Remove(perkVM);
            HeroCache.Add(perkVM, new HeroRef { Hero = hero });
            return hero;
        }
    }

    [HarmonyPatch(typeof(HeroDeveloper), "AddPerk")]
    public static class HeroDeveloperAddPerkPatch
    {
        [ThreadStatic]
        private static bool _isGrantingAlternative;

        [ThreadStatic]
        private static int _batchGrantDepth;

        internal static void BeginBatchGrant()
        {
            _batchGrantDepth++;
        }

        internal static void EndBatchGrant()
        {
            if (_batchGrantDepth > 0)
            {
                _batchGrantDepth--;
            }
        }

        [HarmonyPostfix]
        public static void Postfix(HeroDeveloper __instance, PerkObject perk)
        {
            if (_isGrantingAlternative)
            {
                return;
            }

            if (!Settings.Instance.ModEnabled || !Settings.Instance.AutoDualPerksEnabled)
            {
                return;
            }

            try
            {
                Hero hero = __instance?.Hero;
                if (hero == null || perk == null || perk.AlternativePerk == null || perk.AlternativePerk == perk)
                {
                    return;
                }

                if (DualPerkEligibility.ShouldApply(hero) && !hero.GetPerkValue(perk.AlternativePerk))
                {
                    PerkObject altPerk = perk.AlternativePerk;
                    try
                    {
                        _isGrantingAlternative = true;
                        __instance.AddPerk(altPerk);
                    }
                    finally
                    {
                        _isGrantingAlternative = false;
                    }

                    if (_batchGrantDepth == 0 && (CampaignSafe.IsPlayer(hero) || CampaignSafe.IsCompanionOrClan(hero)))
                    {
                        SuiteDiagnostics.Record(
                            "AutoDualPerks",
                            $"Granted dual perk {altPerk.Name} to {hero.Name}",
                            $"Paired with: {perk.Name}");

                        if (Settings.Instance.PerkNotificationsEnabled)
                        {
                            string message = SuiteLocalization.Select(
                                $"[Auto Dual Perks] Granted counterpart perk '{altPerk.Name}' to {hero.Name}.",
                                $"[Auto Dual Perks] {hero.Name} için eş beceri avantajı '{altPerk.Name}' açıldı.");
                            InformationManager.DisplayMessage(new InformationMessage(
                                message,
                                Color.FromUint(0xFF40E0D0)));
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                SuiteLogger.Error("[AutoDualPerks] Error in HeroDeveloperAddPerkPatch:", ex);
            }
        }
    }

    [HarmonyPatch(typeof(PerkVM), "ExecuteStartSelection")]
    public static class PerkVMRefreshPatch
    {
        [HarmonyPostfix]
        public static void Postfix(PerkVM __instance)
        {
            if (!Settings.Instance.ModEnabled || !Settings.Instance.AutoDualPerksEnabled || __instance == null)
            {
                return;
            }

            try
            {
                __instance.RefreshState();
            }
            catch (Exception ex)
            {
                SuiteLogger.Error("[AutoDualPerks] Error in PerkVMRefreshPatch:", ex);
            }
        }
    }
}
