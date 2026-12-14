using System;
using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.ViewModelCollection;
using TaleWorlds.Core;

namespace BannerlordSmartSuite.Core.Safe
{
    public static class CampaignSafe
    {
        public static Hero MainHero
        {
            get
            {
                try
                {
                    if (Game.Current == null) return null;
                    return CharacterObject.PlayerCharacter?.HeroObject;
                }
                catch
                {
                    return null;
                }
            }
        }

        public static Clan PlayerClan
        {
            get
            {
                try
                {
                    if (Campaign.Current == null) return null;
                    return Clan.PlayerClan;
                }
                catch
                {
                    return null;
                }
            }
        }

        public static bool IsPlayer(Hero hero)
        {
            if (hero == null) return false;
            Hero main = MainHero;
            return main != null && hero == main;
        }

        public static bool IsCompanionOrClan(Hero hero)
        {
            if (hero == null || IsPlayer(hero)) return false;
            Clan playerClan = PlayerClan;
            if (playerClan == null) return false;
            return hero.Clan == playerClan || hero.CompanionOf == playerClan;
        }

        /// <summary>
        /// Returns case-insensitive StringIds of prisoner troops locked in the party screen, or an empty set if unavailable.
        /// </summary>
        public static HashSet<string> GetLockedPrisonerIds()
        {
            var result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                IEnumerable<string> locks = Campaign.Current?.GetCampaignBehavior<IViewDataTracker>()?.GetPartyPrisonerLocks();
                if (locks != null)
                {
                    foreach (string id in locks)
                    {
                        if (!string.IsNullOrEmpty(id))
                        {
                            result.Add(id);
                        }
                    }
                }
            }
            catch
            {
            }

            return result;
        }

        /// <summary>
        /// The key the inventory screen stores when the player locks this item stack. Vanilla builds it from the
        /// whole equipment element (item and modifier), so a plain item StringId does not match a locked modified item.
        /// </summary>
        public static string GetItemLockKey(EquipmentElement element)
        {
            if (element.Item == null)
            {
                return null;
            }

            try
            {
                return CampaignUIHelper.GetItemLockStringID(element);
            }
            catch
            {
                return element.Item.StringId + (element.ItemModifier != null ? element.ItemModifier.StringId : string.Empty);
            }
        }

        /// <summary>
        /// True when this exact item stack (item and modifier) is locked in the inventory screen.
        /// </summary>
        public static bool IsItemLocked(HashSet<string> lockedInventoryIds, EquipmentElement element)
        {
            if (lockedInventoryIds == null || lockedInventoryIds.Count == 0)
            {
                return false;
            }

            string key = GetItemLockKey(element);
            return !string.IsNullOrEmpty(key) && lockedInventoryIds.Contains(key);
        }

        /// <summary>
        /// Returns the case-insensitive lock keys of locked inventory items (see <see cref="GetItemLockKey"/>) from the
        /// campaign view tracker, or an empty set if unavailable.
        /// </summary>
        public static HashSet<string> GetLockedInventoryIds()
        {
            var result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                IEnumerable<string> locks = Campaign.Current?.GetCampaignBehavior<IViewDataTracker>()?.GetInventoryLocks();
                if (locks != null)
                {
                    foreach (string id in locks)
                    {
                        if (!string.IsNullOrEmpty(id))
                        {
                            result.Add(id);
                        }
                    }
                }
            }
            catch
            {
            }

            return result;
        }
    }
}
