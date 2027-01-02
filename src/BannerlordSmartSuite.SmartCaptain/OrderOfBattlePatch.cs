using BannerlordSmartSuite.Core.Config;
using BannerlordSmartSuite.Core.Diagnostics;
using BannerlordSmartSuite.Core.Localization;
using BannerlordSmartSuite.Core.Logging;
using HarmonyLib;
using System;
using System.Collections.Generic;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;
using TaleWorlds.MountAndBlade.ViewModelCollection.OrderOfBattle;

namespace BannerlordSmartSuite.SmartCaptain
{
    [HarmonyPatch(typeof(OrderOfBattleVM), "SetInitialHeroFormations")]
    public static class OrderOfBattlePatch
    {
        public static bool OrderOfBattleRanThisMission { get; set; } = false;

        [HarmonyPostfix]
        public static void Postfix(OrderOfBattleVM __instance)
        {
            try
            {
                if (!Settings.Instance.ModEnabled || !Settings.Instance.SmartCaptainEnabled || !Settings.Instance.AutoAssignOnDeployment)
                    return;

                if (SmartCaptainMissionBehavior.IsExcludedMission(Mission.Current))
                    return;

                if (Settings.Instance.RequirePlayerGeneral && !__instance.IsPlayerGeneral)
                    return;

                if (RunSmartCaptainAutoAssign(__instance))
                {
                    OrderOfBattleRanThisMission = true;
                }
            }
            catch (Exception ex)
            {
                SuiteLogger.Error("Exception in OrderOfBattlePatch.Postfix:", ex);
            }
        }

        public static bool RunSmartCaptainAutoAssign(OrderOfBattleVM vm)
        {
            if (vm == null) return false;

            var formations = new List<OrderOfBattleFormationItemVM>();
            if (vm.FormationsFirstHalf != null)
            {
                foreach (var f in vm.FormationsFirstHalf)
                {
                    if (f != null && f.HasFormation && f.TroopCount > 0)
                        formations.Add(f);
                }
            }
            if (vm.FormationsSecondHalf != null)
            {
                foreach (var f in vm.FormationsSecondHalf)
                {
                    if (f != null && f.HasFormation && f.TroopCount > 0)
                        formations.Add(f);
                }
            }

            if (formations.Count == 0) return false;

            var allHeroes = new List<OrderOfBattleHeroItemVM>();
            var seenHeroes = new HashSet<OrderOfBattleHeroItemVM>();
            if (vm.UnassignedHeroes != null)
            {
                foreach (var h in vm.UnassignedHeroes)
                {
                    if (h != null && seenHeroes.Add(h))
                        allHeroes.Add(h);
                }
            }
            foreach (var f in formations)
            {
                if (f.Captain != null && seenHeroes.Add(f.Captain))
                    allHeroes.Add(f.Captain);

                if (f.HeroTroops != null)
                {
                    foreach (var h in f.HeroTroops)
                    {
                        if (h != null && seenHeroes.Add(h))
                            allHeroes.Add(h);
                    }
                }
            }

            try
            {
                var allHeroesField = Traverse.Create(vm).Field<List<OrderOfBattleHeroItemVM>>("_allHeroes")?.Value;
                if (allHeroesField != null)
                {
                    foreach (var h in allHeroesField)
                    {
                        if (h != null && seenHeroes.Add(h))
                            allHeroes.Add(h);
                    }
                }
            }
            catch { }

            if (allHeroes.Count == 0) return false;

            var matched = FormationMatcher.MatchOrderOfBattle(allHeroes, formations);
            foreach (var kvp in matched)
            {
                var formationItem = kvp.Key;
                var heroItem = kvp.Value;
                if (formationItem != null && heroItem != null)
                {
                    AssignCaptainSafe(vm, formationItem, heroItem);
                }
            }

            SuiteLogger.DebugLog($"OrderOfBattle assigned {matched.Count} captain(s) across {formations.Count} formation(s).");

            if (matched.Count > 0)
            {
                SuiteDiagnostics.Record(
                    "SmartCaptain",
                    $"Assigned {matched.Count} formation captain(s)",
                    $"Formations evaluated: {formations.Count}");
            }

            if (Settings.Instance.ShowCaptainAssignmentSummary && matched.Count > 0)
            {
                string summary = SuiteLocalization.Select(
                    $"[Smart Captain] Assigned {matched.Count} formation captain(s).",
                    $"[Smart Captain] {matched.Count} formasyon komutanı atandı.");
                InformationManager.DisplayMessage(new InformationMessage(summary, Color.FromUint(0xFF8CE68C)));
            }

            return true;
        }

        public static void AssignCaptainSafe(OrderOfBattleVM vm, OrderOfBattleFormationItemVM formationItem, OrderOfBattleHeroItemVM heroItem)
        {
            if (vm == null || formationItem == null || heroItem == null) return;

            try
            {
                if (formationItem.Captain == heroItem &&
                    heroItem.IsLeadingAFormation &&
                    heroItem.CurrentAssignedFormationItem == formationItem)
                {
                    return;
                }

                if (heroItem.IsLeadingAFormation && heroItem.CurrentAssignedFormationItem != null && heroItem.CurrentAssignedFormationItem != formationItem)
                {
                    heroItem.CurrentAssignedFormationItem.UnassignCaptain();
                }
                else if (heroItem.IsAssignedToAFormation && heroItem.CurrentAssignedFormationItem != null)
                {
                    heroItem.CurrentAssignedFormationItem.RemoveHeroTroop(heroItem);
                }

                if (formationItem.HasCaptain && formationItem.Captain != heroItem)
                {
                    if (formationItem.Captain != null)
                        formationItem.Captain.IsSelected = false;

                    formationItem.UnassignCaptain();
                }

                bool methodInvoked = false;
                try
                {
                    var mHero = Traverse.Create(vm).Method("AssignCaptain", heroItem, formationItem);
                    if (mHero.MethodExists())
                    {
                        mHero.GetValue();
                        methodInvoked = true;
                    }
                }
                catch { }

                if (!methodInvoked && heroItem.Agent != null)
                {
                    try
                    {
                        var mAgent = Traverse.Create(vm).Method("AssignCaptain", heroItem.Agent, formationItem);
                        if (mAgent.MethodExists())
                        {
                            mAgent.GetValue();
                            methodInvoked = true;
                        }
                    }
                    catch { }
                }

                // Fallback: sync VM properties directly only when the vanilla AssignCaptain could not be invoked,
                // so the state vanilla already set is not overwritten.
                if (!methodInvoked)
                {
                    formationItem.Captain = heroItem;
                    heroItem.SetAssignedFormationItem(formationItem);
                }
            }
            catch (Exception ex)
            {
                SuiteLogger.Error("Error in AssignCaptainSafe:", ex);
            }
        }
    }

    public static class OrderOfBattleExtensions
    {
        public static void SetAssignedFormationItem(this OrderOfBattleHeroItemVM heroItem, OrderOfBattleFormationItemVM formationItem)
        {
            if (heroItem == null) return;
            try
            {
                var method = Traverse.Create(heroItem).Method("SetAssignedFormationItem", formationItem);
                if (method.MethodExists())
                {
                    method.GetValue();
                    return;
                }
            }
            catch { }

            try
            {
                heroItem.CurrentAssignedFormationItem = formationItem;
                heroItem.IsLeadingAFormation = true;
                heroItem.IsAssignedToAFormation = true;
            }
            catch { }
        }
    }

    [HarmonyPatch(typeof(OrderOfBattleVM), "AfterAutoDeploy")]
    public static class OrderOfBattleAutoDeployPatch
    {
        [HarmonyPostfix]
        public static void Postfix(OrderOfBattleVM __instance)
        {
            try
            {
                if (!Settings.Instance.ModEnabled || !Settings.Instance.SmartCaptainEnabled || !Settings.Instance.AutoAssignOnDeployment)
                    return;

                if (SmartCaptainMissionBehavior.IsExcludedMission(Mission.Current))
                    return;

                if (Settings.Instance.RequirePlayerGeneral && !__instance.IsPlayerGeneral)
                    return;

                if (OrderOfBattlePatch.RunSmartCaptainAutoAssign(__instance))
                {
                    OrderOfBattlePatch.OrderOfBattleRanThisMission = true;
                }
            }
            catch (Exception ex)
            {
                SuiteLogger.Error("Exception in OrderOfBattleAutoDeployPatch.Postfix:", ex);
            }
        }
    }
}
