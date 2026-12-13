using System;
using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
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
        /// Returns case-insensitive StringIds of locked inventory items from the campaign view tracker, or an empty set if unavailable.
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
