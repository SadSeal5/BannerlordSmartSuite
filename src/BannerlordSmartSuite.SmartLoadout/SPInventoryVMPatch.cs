using System;
using System.Reflection;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Inventory;
using TaleWorlds.CampaignSystem.ViewModelCollection.Inventory;

namespace BannerlordSmartSuite.SmartLoadout
{
    [HarmonyPatch(typeof(SPInventoryVM))]
    public static class SPInventoryVMPatch
    {
        private static readonly FieldInfo InventoryLogicField = AccessTools.Field(typeof(SPInventoryVM), "_inventoryLogic");
        private static readonly FieldInfo CurrentCharacterField = AccessTools.Field(typeof(SPInventoryVM), "_currentCharacter");
        private static readonly MethodInfo UpdateRightCharacterMethod = AccessTools.Method(typeof(SPInventoryVM), "UpdateRightCharacter");

        private static WeakReference<SPInventoryVM> _activeVmRef;

        public static SPInventoryVM ActiveVM
        {
            get
            {
                if (_activeVmRef != null && _activeVmRef.TryGetTarget(out SPInventoryVM vm))
                {
                    return vm;
                }
                return null;
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch("RefreshValues")]
        public static void RefreshValuesPostfix(SPInventoryVM __instance)
        {
            if (__instance != null)
            {
                _activeVmRef = new WeakReference<SPInventoryVM>(__instance);
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch("UpdateRightCharacter")]
        public static void UpdateRightCharacterPostfix(SPInventoryVM __instance)
        {
            if (__instance != null)
            {
                _activeVmRef = new WeakReference<SPInventoryVM>(__instance);
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch("OnFinalize")]
        public static void OnFinalizePostfix(SPInventoryVM __instance)
        {
            if (ActiveVM == __instance)
            {
                _activeVmRef = null;
            }
        }

        public static InventoryLogic GetInventoryLogic(SPInventoryVM vm)
        {
            if (vm == null || InventoryLogicField == null)
                return null;

            return InventoryLogicField.GetValue(vm) as InventoryLogic;
        }

        public static Hero GetCurrentHero(SPInventoryVM vm)
        {
            if (vm == null)
                return null;

            if (CurrentCharacterField?.GetValue(vm) is CharacterObject charObj && charObj.HeroObject != null)
            {
                return charObj.HeroObject;
            }

            return Hero.MainHero;
        }

        public static void RefreshInventoryUI(SPInventoryVM vm)
        {
            if (vm == null)
                return;

            try
            {
                vm.RefreshValues();
                UpdateRightCharacterMethod?.Invoke(vm, null);
            }
            catch
            {
                // Best-effort refresh; items are already synced via InventoryLogic.
            }
        }
    }
}
