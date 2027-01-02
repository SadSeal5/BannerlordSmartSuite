using System;
using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;

namespace BannerlordSmartSuite.SmartTroop
{
    public static class TroopClassifier
    {
        private static WeakReference<Campaign> _cachedCampaignRef;
        private static Dictionary<CharacterObject, TroopRole> _cache = new Dictionary<CharacterObject, TroopRole>();

        public static TroopRole Classify(CharacterObject troop)
        {
            if (troop == null)
            {
                return TroopRole.Unknown;
            }

            Campaign current = Campaign.Current;
            if (current != null)
            {
                if (_cachedCampaignRef == null
                    || !_cachedCampaignRef.TryGetTarget(out Campaign cached)
                    || cached != current)
                {
                    _cachedCampaignRef = new WeakReference<Campaign>(current);
                    _cache = new Dictionary<CharacterObject, TroopRole>();
                }
                else if (_cache.TryGetValue(troop, out TroopRole cachedRole))
                {
                    return cachedRole;
                }
            }

            TroopRole role = ComputeRole(troop);
            if (current != null)
            {
                _cache[troop] = role;
            }
            return role;
        }

        private static TroopRole ComputeRole(CharacterObject troop)
        {
            if (troop.IsMounted)
            {
                if (troop.IsRanged)
                {
                    return TroopRole.HorseArcher;
                }
                return TroopRole.MeleeCavalry;
            }

            if (troop.IsRanged)
            {
                return TroopRole.RangedFoot;
            }

            // Regular Infantry: Check if character has a shield in battle equipment
            Equipment equipment = troop.FirstBattleEquipment ?? troop.Equipment;
            if (equipment != null)
            {
                for (int i = 0; i < 4; i++)
                {
                    EquipmentElement element = equipment[i];
                    if (element.Item != null)
                    {
                        if ((element.Item.PrimaryWeapon != null && element.Item.PrimaryWeapon.IsShield) ||
                            element.Item.ItemType == ItemObject.ItemTypeEnum.Shield)
                        {
                            return TroopRole.ShieldInfantry;
                        }
                    }
                }
            }

            return TroopRole.ShockInfantry;
        }
    }
}
