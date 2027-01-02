using BannerlordSmartSuite.Core.Config;
using BannerlordSmartSuite.Core.Diagnostics;
using BannerlordSmartSuite.Core.Localization;
using BannerlordSmartSuite.Core.Logging;
using BannerlordSmartSuite.Core.Safe;
using System;
using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.ObjectSystem;

namespace BannerlordSmartSuite.SmartTroop
{
    public static class TroopUpgradeManager
    {
        private const int MaxUpgradePasses = 200;
        private const int ClanPartyGoldBuffer = 500;
        private const int LookaheadMaxDepth = 3;
        private const float LookaheadDescendantWeight = 0.85f;

        private static Campaign _cachedCampaign;
        private static HashSet<string> _nobleTroopIds;

        public static int RunUpgrade(bool showSummary = true)
        {
            return RunUpgradeForParty(MobileParty.MainParty, showSummary);
        }

        public static int RunUpgradeForParty(MobileParty party, bool showSummary = true)
        {
            Settings settings = Settings.Instance;
            if (settings == null || !settings.ModEnabled || !settings.SmartTroopUpgradeEnabled)
            {
                return 0;
            }

            if (party == null || party.MemberRoster == null || party.Party == null)
            {
                return 0;
            }

            // A battle in progress still references this roster by troop type; upgrading now could
            // corrupt casualty bookkeeping and lose the battle's XP. Callers retry once it is over.
            if (party.MapEvent != null)
            {
                return 0;
            }

            Hero mainHero = CampaignSafe.MainHero;
            if (mainHero == null)
            {
                return 0;
            }

            bool isMain = party == MobileParty.MainParty;
            bool useMainHeroGold = isMain || party.IsGarrison || settings.ClanPartyGoldSource?.SelectedIndex == 1;
            if (!useMainHeroGold && !party.IsPartyTradeActive)
            {
                SuiteLogger.DebugLog($"Skipping clan party '{party.Name}': party trade is inactive.");
                return 0;
            }

            bool respectLockedTroops = isMain && settings.RespectLockedTroops;
            bool respectLockedItems = isMain;
            HashSet<string> lockedTroopIds = respectLockedTroops ? GetLockedTroopIds() : null;
            HashSet<string> lockedItemIds = respectLockedItems ? CampaignSafe.GetLockedInventoryIds() : null;

            var targetPercents = new Dictionary<TroopRole, float>
            {
                [TroopRole.ShieldInfantry] = settings.ShieldInfantryPercent,
                [TroopRole.ShockInfantry] = settings.ShockInfantryPercent,
                [TroopRole.RangedFoot] = settings.RangedPercent,
                [TroopRole.MeleeCavalry] = settings.CavalryPercent,
                [TroopRole.HorseArcher] = settings.HorseArcherPercent
            };

            int totalUpgradedOverall = 0;
            int passGuard = 0;
            bool upgradedAny;

            do
            {
                upgradedAny = false;
                passGuard++;
                if (passGuard > MaxUpgradePasses)
                {
                    SuiteLogger.Warn($"Troop upgrade pass guard reached {MaxUpgradePasses} for '{party.Name}'.");
                    break;
                }

                TroopRoster memberRoster = party.MemberRoster;
                Dictionary<TroopRole, int> roleCounts = CountRoleDistribution(memberRoster, out int totalCombatRegulars);
                Dictionary<TroopRole, int> deficits = TroopQuotaCalculator.CalculateDeficits(
                    roleCounts,
                    totalCombatRegulars,
                    targetPercents,
                    settings.NormalizeRoleQuotas);

                int availableGold = GetAvailableUpgradeGold(party, mainHero, settings, useMainHeroGold);

                for (int i = 0; i < memberRoster.Count; i++)
                {
                    TroopRosterElement element = memberRoster.GetElementCopyAtIndex(i);
                    CharacterObject troop = element.Character;
                    if (troop == null || troop.IsHero || element.Number <= 0)
                    {
                        continue;
                    }

                    if (respectLockedTroops && lockedTroopIds != null && troop.StringId != null && lockedTroopIds.Contains(troop.StringId))
                    {
                        continue;
                    }

                    if (troop.UpgradeTargets == null || troop.UpgradeTargets.Length == 0)
                    {
                        continue;
                    }

                    if (ShouldHoldForCavalryHorses(party, troop, deficits, settings, respectLockedItems, lockedItemIds))
                    {
                        continue;
                    }

                    if (TrySelectBestUpgrade(
                        party,
                        element,
                        troop,
                        deficits,
                        settings,
                        availableGold,
                        respectLockedItems,
                        lockedItemIds,
                        out CharacterObject bestTarget,
                        out int bestGoldCost,
                        out int bestXpCost,
                        out int bestReadyCount,
                        out ItemCategory bestReqCategory,
                        out int bestAvailHorses,
                        out int eligibleTargetCount,
                        out bool hasOtherNeededRoleBranch))
                    {
                        int countToUpgrade = bestReadyCount;
                        if (bestGoldCost > 0)
                        {
                            countToUpgrade = Math.Min(countToUpgrade, availableGold / bestGoldCost);
                        }

                        if (bestReqCategory != null)
                        {
                            int affordableHorses = Math.Max(0, bestAvailHorses - settings.MinHorseReserve);
                            countToUpgrade = Math.Min(countToUpgrade, affordableHorses);
                        }

                        TroopRole sourceRole = TroopClassifier.Classify(troop);
                        TroopRole targetRole = TroopClassifier.Classify(bestTarget);
                        int targetDeficit = deficits.TryGetValue(targetRole, out int d) ? d : 0;
                        countToUpgrade = TroopQuotaCalculator.ComputeBranchUpgradeCount(
                            countToUpgrade,
                            eligibleTargetCount,
                            sourceRole,
                            targetRole,
                            targetDeficit,
                            hasOtherNeededRoleBranch);

                        if (countToUpgrade > 0)
                        {
                            ApplyUpgrade(
                                party,
                                mainHero,
                                useMainHeroGold,
                                memberRoster,
                                element,
                                troop,
                                bestTarget,
                                countToUpgrade,
                                bestXpCost,
                                bestGoldCost,
                                bestReqCategory,
                                respectLockedItems,
                                lockedItemIds);

                            totalUpgradedOverall += countToUpgrade;
                            upgradedAny = true;
                            // Restart pass so roster indices and role deficits reflect the upgraded stack.
                            break;
                        }
                    }
                }
            } while (upgradedAny);

            if (totalUpgradedOverall > 0)
            {
                string goldSource = useMainHeroGold ? "PlayerGold" : "ClanPartyBudget";
                SuiteLogger.DebugLog(
                    $"Upgraded {totalUpgradedOverall} troop(s) in '{party.Name}' (GoldSource={goldSource}).");
                SuiteDiagnostics.Record(
                    "SmartTroop",
                    $"Upgraded {totalUpgradedOverall} troop(s) in {party.Name}",
                    $"GoldSource: {goldSource}");
            }

            if (showSummary && isMain && settings.ShowUpgradeSummary && totalUpgradedOverall > 0)
            {
                string summary = SuiteLocalization.Select(
                    $"[Smart Troop Upgrade] Auto-upgraded {totalUpgradedOverall} troop(s).",
                    $"[Akıllı Birlik Terfi] {totalUpgradedOverall} birlik otomatik terfi ettirildi.");
                InformationManager.DisplayMessage(new InformationMessage(summary));
            }

            return totalUpgradedOverall;
        }

        private static Dictionary<TroopRole, int> CountRoleDistribution(TroopRoster memberRoster, out int totalCombatRegulars)
        {
            var roleCounts = new Dictionary<TroopRole, int>
            {
                [TroopRole.ShieldInfantry] = 0,
                [TroopRole.ShockInfantry] = 0,
                [TroopRole.RangedFoot] = 0,
                [TroopRole.MeleeCavalry] = 0,
                [TroopRole.HorseArcher] = 0
            };

            totalCombatRegulars = 0;
            int rosterCount = memberRoster.Count;
            for (int i = 0; i < rosterCount; i++)
            {
                TroopRosterElement el = memberRoster.GetElementCopyAtIndex(i);
                CharacterObject ch = el.Character;
                if (ch == null || ch.IsHero)
                {
                    continue;
                }

                TroopRole role = TroopClassifier.Classify(ch);
                if (roleCounts.ContainsKey(role))
                {
                    roleCounts[role] += el.Number;
                }
                totalCombatRegulars += el.Number;
            }

            return roleCounts;
        }

        private static int GetAvailableUpgradeGold(MobileParty party, Hero mainHero, Settings settings, bool useMainHeroGold)
        {
            if (useMainHeroGold)
            {
                return Math.Max(0, mainHero.Gold - settings.MinGoldReserve);
            }

            if (!party.IsPartyTradeActive)
            {
                return 0;
            }

            return Math.Max(0, party.PartyTradeGold - ClanPartyGoldBuffer);
        }

        private static bool ShouldHoldForCavalryHorses(
            MobileParty party,
            CharacterObject troop,
            IReadOnlyDictionary<TroopRole, int> deficits,
            Settings settings,
            bool respectLockedItems,
            HashSet<string> lockedItemIds)
        {
            bool neededMountedBranchBlockedByHorses = false;
            bool footTargetNeeded = false;

            for (int tIdx = 0; tIdx < troop.UpgradeTargets.Length; tIdx++)
            {
                CharacterObject target = troop.UpgradeTargets[tIdx];
                if (target == null || target.Tier > settings.MaxTroopTier)
                {
                    continue;
                }

                ItemCategory req = target.UpgradeRequiresItemFromCategory;
                if (req == null)
                {
                    // A branch that needs no horse and fills a role the party is short of is worth taking now.
                    if (deficits.TryGetValue(TroopClassifier.Classify(target), out int footDeficit) &&
                        footDeficit > 0)
                    {
                        footTargetNeeded = true;
                    }
                }
                else
                {
                    int avail = GetAvailableHorses(party, req, respectLockedItems, lockedItemIds);
                    if (avail <= settings.MinHorseReserve && TargetBranchNeedsRole(target, deficits, settings))
                    {
                        neededMountedBranchBlockedByHorses = true;
                    }
                }
            }

            return neededMountedBranchBlockedByHorses && !footTargetNeeded;
        }

        private static bool TargetBranchNeedsRole(
            CharacterObject rootTarget,
            IReadOnlyDictionary<TroopRole, int> deficits,
            Settings settings)
        {
            TroopRole immediateRole = TroopClassifier.Classify(rootTarget);
            if (deficits.TryGetValue(immediateRole, out int immediateDeficit) && immediateDeficit > 0)
            {
                return true;
            }

            if (!settings.EnableTreeLookahead || rootTarget.UpgradeTargets == null || rootTarget.UpgradeTargets.Length == 0)
            {
                return false;
            }

            var visited = new HashSet<CharacterObject> { rootTarget };
            var queue = new Queue<(CharacterObject node, int depth)>();
            foreach (CharacterObject child in rootTarget.UpgradeTargets)
            {
                if (child != null && child.Tier <= settings.MaxTroopTier && visited.Add(child))
                {
                    queue.Enqueue((child, 1));
                }
            }

            while (queue.Count > 0)
            {
                var (node, depth) = queue.Dequeue();
                TroopRole role = TroopClassifier.Classify(node);
                if (deficits.TryGetValue(role, out int def) && def > 0)
                {
                    return true;
                }

                if (depth < LookaheadMaxDepth && node.UpgradeTargets != null)
                {
                    foreach (CharacterObject next in node.UpgradeTargets)
                    {
                        if (next != null && next.Tier <= settings.MaxTroopTier && visited.Add(next))
                        {
                            queue.Enqueue((next, depth + 1));
                        }
                    }
                }
            }

            return false;
        }

        private static bool TrySelectBestUpgrade(
            MobileParty party,
            TroopRosterElement element,
            CharacterObject troop,
            IReadOnlyDictionary<TroopRole, int> deficits,
            Settings settings,
            int availableGold,
            bool respectLockedItems,
            HashSet<string> lockedItemIds,
            out CharacterObject bestTarget,
            out int bestGoldCost,
            out int bestXpCost,
            out int bestReadyCount,
            out ItemCategory bestReqCategory,
            out int bestAvailHorses,
            out int eligibleTargetCount,
            out bool hasOtherNeededRoleBranch)
        {
            bestTarget = null;
            bestGoldCost = 0;
            bestXpCost = 0;
            bestReadyCount = 0;
            bestReqCategory = null;
            bestAvailHorses = 0;
            eligibleTargetCount = 0;
            hasOtherNeededRoleBranch = false;

            float bestScore = float.MinValue;
            bool isBandit = troop.Occupation == Occupation.Bandit || troop.GetDefaultOccupation() == Occupation.Bandit;
            bool bypassPerkCheck = settings.AllowBanditUpgradesWithoutPerk && isBandit;
            var eligibleTargets = new List<CharacterObject>(troop.UpgradeTargets.Length);

            for (int tIdx = 0; tIdx < troop.UpgradeTargets.Length; tIdx++)
            {
                CharacterObject target = troop.UpgradeTargets[tIdx];
                if (target == null || target.Tier > settings.MaxTroopTier)
                {
                    continue;
                }

                if (!bypassPerkCheck)
                {
                    bool canUpgrade = Campaign.Current?.Models?.PartyTroopUpgradeModel?.CanTroopBeUpgraded(party.Party, troop, target) ?? true;
                    if (!canUpgrade)
                    {
                        continue;
                    }
                }

                int targetXpCost = troop.GetUpgradeXpCost(party.Party, tIdx);
                int readyCount = targetXpCost > 0 ? element.Xp / targetXpCost : 0;
                readyCount = Math.Min(readyCount, element.Number);
                if (readyCount <= 0)
                {
                    continue;
                }

                ItemCategory reqCat = target.UpgradeRequiresItemFromCategory;
                int availHorses = int.MaxValue;
                if (reqCat != null)
                {
                    availHorses = GetAvailableHorses(party, reqCat, respectLockedItems, lockedItemIds);
                    if (availHorses <= settings.MinHorseReserve)
                    {
                        continue;
                    }
                }

                int unitGoldCost = troop.GetUpgradeGoldCost(party.Party, tIdx);
                if (unitGoldCost > 0 && availableGold < unitGoldCost)
                {
                    continue;
                }

                eligibleTargets.Add(target);

                float score = ComputeNodeScore(target, deficits, settings);
                if (settings.EnableTreeLookahead)
                {
                    score = ComputeLookaheadScore(target, score, deficits, settings);
                }

                if (score > bestScore)
                {
                    bestScore = score;
                    bestTarget = target;
                    bestGoldCost = unitGoldCost;
                    bestXpCost = targetXpCost;
                    bestReadyCount = readyCount;
                    bestReqCategory = reqCat;
                    bestAvailHorses = availHorses;
                }
            }

            eligibleTargetCount = eligibleTargets.Count;
            if (bestTarget != null && eligibleTargetCount > 1)
            {
                TroopRole bestRole = TroopClassifier.Classify(bestTarget);
                for (int i = 0; i < eligibleTargets.Count; i++)
                {
                    CharacterObject other = eligibleTargets[i];
                    if (other == bestTarget)
                    {
                        continue;
                    }

                    TroopRole otherRole = TroopClassifier.Classify(other);
                    if (otherRole != bestRole && TargetBranchNeedsRole(other, deficits, settings))
                    {
                        hasOtherNeededRoleBranch = true;
                        break;
                    }
                }
            }

            return bestTarget != null;
        }

        private static void ApplyUpgrade(
            MobileParty party,
            Hero mainHero,
            bool useMainHeroGold,
            TroopRoster memberRoster,
            TroopRosterElement element,
            CharacterObject troop,
            CharacterObject bestTarget,
            int countToUpgrade,
            int bestXpCost,
            int bestGoldCost,
            ItemCategory bestReqCategory,
            bool respectLockedItems,
            HashSet<string> lockedItemIds)
        {
            int totalXpCost = (int)Math.Min(Math.Max(0, element.Xp), (long)countToUpgrade * Math.Max(0, bestXpCost));
            int totalGold = (int)Math.Min(int.MaxValue, (long)countToUpgrade * Math.Max(0, bestGoldCost));

            int healthyCount = Math.Max(0, element.Number - element.WoundedNumber);
            int healthyUpgraded = Math.Min(countToUpgrade, healthyCount);
            int woundedUpgraded = countToUpgrade - healthyUpgraded;

            memberRoster.AddToCounts(troop, -countToUpgrade, false, -woundedUpgraded, -totalXpCost);
            memberRoster.AddToCounts(bestTarget, countToUpgrade, false, woundedUpgraded, 0);

            if (totalGold > 0)
            {
                if (useMainHeroGold)
                {
                    mainHero.ChangeHeroGold(-totalGold);
                }
                else
                {
                    party.PartyTradeGold -= totalGold;
                }
            }

            if (bestReqCategory != null)
            {
                ConsumeHorses(party, bestReqCategory, countToUpgrade, respectLockedItems, lockedItemIds);
            }

            NotifyTroopsUpgraded(party, troop, bestTarget, countToUpgrade);
        }

        /// <summary>
        /// Runs the side effects vanilla applies when troops are upgraded (party screen or AI upgrades):
        /// the leader's Leadership XP and, for the player's party, the upgrade event quests and other behaviors listen to.
        /// </summary>
        private static void NotifyTroopsUpgraded(MobileParty party, CharacterObject troop, CharacterObject target, int count)
        {
            if (count <= 0)
            {
                return;
            }

            try
            {
                SkillLevelingManager.OnUpgradeTroops(party.Party, troop, target, count);
            }
            catch (Exception ex)
            {
                SuiteLogger.DebugLog($"Upgrade skill XP hook failed: {ex.Message}");
            }

            if (party == MobileParty.MainParty)
            {
                try
                {
                    CampaignEventDispatcher.Instance?.OnPlayerUpgradedTroops(troop, target, count);
                }
                catch (Exception ex)
                {
                    SuiteLogger.DebugLog($"Upgrade event dispatch failed: {ex.Message}");
                }
            }
        }

        private static float ComputeNodeScore(CharacterObject node, IReadOnlyDictionary<TroopRole, int> deficits, Settings settings)
        {
            TroopRole role = TroopClassifier.Classify(node);
            float deficitScore = (deficits.TryGetValue(role, out int def) && def > 0) ? (def + 1f) : 0.2f;
            float cultureMultiplier = GetCultureMultiplier(node, role, settings);
            float nobleMultiplier = (settings.PrioritizeNobleTroops && IsNobleTroop(node)) ? 1.4f : 1.0f;
            return deficitScore * cultureMultiplier * nobleMultiplier;
        }

        private static float ComputeLookaheadScore(
            CharacterObject rootTarget,
            float immediateScore,
            IReadOnlyDictionary<TroopRole, int> deficits,
            Settings settings)
        {
            if (rootTarget.UpgradeTargets == null || rootTarget.UpgradeTargets.Length == 0)
            {
                return immediateScore;
            }

            var visited = new HashSet<CharacterObject> { rootTarget };
            var queue = new Queue<(CharacterObject node, int depth)>();

            foreach (CharacterObject child in rootTarget.UpgradeTargets)
            {
                if (child != null && child.Tier <= settings.MaxTroopTier && visited.Add(child))
                {
                    queue.Enqueue((child, 1));
                }
            }

            float bestDescendantScore = 0f;
            while (queue.Count > 0)
            {
                var (node, depth) = queue.Dequeue();
                float depthMultiplier = depth <= 1 ? 1f : (float)Math.Pow(LookaheadDescendantWeight, depth - 1);
                float nodeScore = ComputeNodeScore(node, deficits, settings) * depthMultiplier;
                if (nodeScore > bestDescendantScore)
                {
                    bestDescendantScore = nodeScore;
                }

                if (depth < LookaheadMaxDepth && node.UpgradeTargets != null)
                {
                    foreach (CharacterObject next in node.UpgradeTargets)
                    {
                        if (next != null && next.Tier <= settings.MaxTroopTier && visited.Add(next))
                        {
                            queue.Enqueue((next, depth + 1));
                        }
                    }
                }
            }

            return Math.Max(immediateScore, LookaheadDescendantWeight * bestDescendantScore);
        }

        private static float GetCultureMultiplier(CharacterObject target, TroopRole role, Settings settings)
        {
            string preferred = null;
            switch (role)
            {
                case TroopRole.ShieldInfantry:
                    preferred = settings.ShieldCulturePriority?.SelectedValue;
                    break;
                case TroopRole.ShockInfantry:
                    preferred = settings.ShockCulturePriority?.SelectedValue;
                    break;
                case TroopRole.RangedFoot:
                    preferred = settings.RangedCulturePriority?.SelectedValue;
                    break;
                case TroopRole.MeleeCavalry:
                    preferred = settings.CavalryCulturePriority?.SelectedValue;
                    break;
                case TroopRole.HorseArcher:
                    preferred = settings.HorseArcherCulturePriority?.SelectedValue;
                    break;
            }

            if (!string.IsNullOrEmpty(preferred) && target.Culture != null)
            {
                if (string.Equals(target.Culture.StringId, preferred, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(target.Culture.Name?.ToString(), preferred, StringComparison.OrdinalIgnoreCase))
                {
                    return 1.5f;
                }
            }

            return 1.0f;
        }

        private static HashSet<string> GetNobleTroopIds()
        {
            Campaign current = Campaign.Current;
            if (_nobleTroopIds != null && ReferenceEquals(_cachedCampaign, current))
            {
                return _nobleTroopIds;
            }

            var nobleIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                MBReadOnlyList<CultureObject> cultures = current?.ObjectManager?.GetObjectTypeList<CultureObject>()
                    ?? MBObjectManager.Instance?.GetObjectTypeList<CultureObject>();
                if (cultures != null)
                {
                    var visited = new HashSet<CharacterObject>();
                    var queue = new Queue<CharacterObject>();

                    foreach (CultureObject culture in cultures)
                    {
                        if (culture?.EliteBasicTroop != null && visited.Add(culture.EliteBasicTroop))
                        {
                            queue.Enqueue(culture.EliteBasicTroop);
                        }
                    }

                    while (queue.Count > 0)
                    {
                        CharacterObject node = queue.Dequeue();
                        if (!string.IsNullOrEmpty(node.StringId))
                        {
                            nobleIds.Add(node.StringId);
                        }

                        if (node.UpgradeTargets == null)
                        {
                            continue;
                        }

                        foreach (CharacterObject child in node.UpgradeTargets)
                        {
                            if (child != null && visited.Add(child))
                            {
                                queue.Enqueue(child);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                // Do not cache a partial result; retry on the next lookup.
                SuiteLogger.DebugLog($"Failed to build noble troop cache: {ex.Message}");
                return nobleIds;
            }

            _cachedCampaign = current;
            _nobleTroopIds = nobleIds;
            return _nobleTroopIds;
        }

        private static bool IsNobleTroop(CharacterObject troop)
        {
            if (troop == null || string.IsNullOrEmpty(troop.StringId))
            {
                return false;
            }

            HashSet<string> nobleIds = GetNobleTroopIds();
            if (nobleIds.Count > 0)
            {
                return nobleIds.Contains(troop.StringId);
            }

            string id = troop.StringId;
            return id.IndexOf("noble", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   id.IndexOf("elite", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   id.IndexOf("knight", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   id.IndexOf("hero", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   id.IndexOf("fian", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   id.IndexOf("druzhinnik", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   id.IndexOf("cataphract", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   id.IndexOf("vanguard", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   id.IndexOf("faris", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static int GetAvailableHorses(MobileParty party, ItemCategory category, bool respectLocked, HashSet<string> lockedItemIds)
        {
            int total = 0;
            if (party?.ItemRoster == null || category == null)
            {
                return 0;
            }

            for (int i = 0; i < party.ItemRoster.Count; i++)
            {
                ItemRosterElement element = party.ItemRoster.GetElementCopyAtIndex(i);
                ItemObject item = element.EquipmentElement.Item;
                if (item != null && item.ItemCategory == category && element.Amount > 0 && !element.EquipmentElement.IsQuestItem)
                {
                    if (respectLocked && CampaignSafe.IsItemLocked(lockedItemIds, element.EquipmentElement))
                    {
                        continue;
                    }
                    total += element.Amount;
                }
            }
            return total;
        }

        private static void ConsumeHorses(MobileParty party, ItemCategory category, int count, bool respectLocked, HashSet<string> lockedItemIds)
        {
            if (party?.ItemRoster == null || category == null || count <= 0)
            {
                return;
            }

            var matchingElements = new List<ItemRosterElement>();
            for (int i = 0; i < party.ItemRoster.Count; i++)
            {
                ItemRosterElement el = party.ItemRoster.GetElementCopyAtIndex(i);
                ItemObject item = el.EquipmentElement.Item;
                if (item != null && item.ItemCategory == category && el.Amount > 0 && !el.EquipmentElement.IsQuestItem)
                {
                    if (respectLocked && CampaignSafe.IsItemLocked(lockedItemIds, el.EquipmentElement))
                    {
                        continue;
                    }
                    matchingElements.Add(el);
                }
            }

            if (Settings.Instance.ConsumeCheapestHorsesFirst)
            {
                matchingElements.Sort((a, b) => a.EquipmentElement.Item.Value.CompareTo(b.EquipmentElement.Item.Value));
            }

            int needed = count;
            foreach (ItemRosterElement element in matchingElements)
            {
                if (needed <= 0)
                {
                    break;
                }

                // Count this exact stack (item and modifier): GetItemNumber sums every modifier of the item, which
                // would remove more from this stack than it holds and consume fewer horses than troops upgraded.
                int index = party.ItemRoster.FindIndexOfElement(element.EquipmentElement);
                int currentAmount = index >= 0 ? party.ItemRoster.GetElementNumber(index) : 0;
                if (currentAmount <= 0)
                {
                    continue;
                }

                int toRemove = Math.Min(currentAmount, needed);
                party.ItemRoster.AddToCounts(element.EquipmentElement, -toRemove);
                needed -= toRemove;
            }
        }

        private static HashSet<string> GetLockedTroopIds()
        {
            var locked = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                var tracker = Campaign.Current?.GetCampaignBehavior<IViewDataTracker>();
                if (tracker != null)
                {
                    var locks = tracker.GetPartyTroopLocks();
                    if (locks != null)
                    {
                        foreach (string id in locks)
                        {
                            if (!string.IsNullOrEmpty(id))
                            {
                                locked.Add(id);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                SuiteLogger.DebugLog($"Failed to read locked troop IDs: {ex.Message}");
            }
            return locked;
        }
    }

    public static class TroopUpgradeModelExtensions
    {
        public static bool CanTroopBeUpgraded(this TaleWorlds.CampaignSystem.ComponentInterfaces.PartyTroopUpgradeModel model, PartyBase party, CharacterObject troop, CharacterObject target)
        {
            if (model == null)
            {
                return true;
            }

            try
            {
                return model.CanPartyUpgradeTroopToTarget(party, troop, target);
            }
            catch (Exception ex)
            {
                SuiteLogger.DebugLog($"CanPartyUpgradeTroopToTarget failed for '{troop?.StringId}' -> '{target?.StringId}': {ex.Message}");
                return false;
            }
        }
    }
}
