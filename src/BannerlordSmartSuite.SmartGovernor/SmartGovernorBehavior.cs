using System;
using System.Collections.Generic;
using BannerlordSmartSuite.Core.Algorithms;
using BannerlordSmartSuite.Core.Config;
using BannerlordSmartSuite.Core.Diagnostics;
using BannerlordSmartSuite.Core.Logging;
using BannerlordSmartSuite.Core.Safe;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;

namespace BannerlordSmartSuite.SmartGovernor
{
    public class SmartGovernorBehavior : CampaignBehaviorBase
    {
        private static readonly PartyRole[] ManagedPartyRoles =
        {
            PartyRole.Scout,
            PartyRole.Quartermaster,
            PartyRole.Surgeon,
            PartyRole.Engineer
        };

        public override void RegisterEvents()
        {
            CampaignEvents.DailyTickClanEvent.AddNonSerializedListener(this, OnDailyTickClan);
            CampaignEvents.OnSettlementOwnerChangedEvent.AddNonSerializedListener(this, OnSettlementOwnerChanged);
            CampaignEvents.NewCompanionAdded.AddNonSerializedListener(this, OnNewCompanionAdded);
            CampaignEvents.OnGameLoadedEvent.AddNonSerializedListener(this, OnGameLoaded);
        }

        public override void SyncData(IDataStore dataStore)
        {
        }

        private void OnDailyTickClan(Clan clan)
        {
            Clan playerClan = CampaignSafe.PlayerClan;
            if (clan == null || playerClan == null || clan != playerClan)
            {
                return;
            }

            EvaluateAll();
        }

        private void OnSettlementOwnerChanged(
            Settlement settlement,
            bool openToClaim,
            Hero newOwner,
            Hero oldOwner,
            Hero capturerHero,
            ChangeOwnerOfSettlementAction.ChangeOwnerOfSettlementDetail detail)
        {
            Clan playerClan = CampaignSafe.PlayerClan;
            if (settlement == null || !settlement.IsFortification || playerClan == null || settlement.OwnerClan != playerClan)
            {
                return;
            }

            EvaluateAll();
        }

        private void OnNewCompanionAdded(Hero newCompanion)
        {
            if (newCompanion == null || !CampaignSafe.IsCompanionOrClan(newCompanion))
            {
                return;
            }

            EvaluateAll();
        }

        private void OnGameLoaded(CampaignGameStarter starter)
        {
            EvaluateAll();
        }

        private static void EvaluateAll()
        {
            Settings settings = Settings.Instance;
            if (settings == null || !settings.ModEnabled || !settings.SmartGovernorEnabled)
            {
                return;
            }

            Clan playerClan = CampaignSafe.PlayerClan;
            if (playerClan == null)
            {
                return;
            }

            try
            {
                if (settings.AutoAssignPartyRoles)
                {
                    AssignPartyRoles(playerClan, settings.GovernorRespectManualAssignments);
                }

                if (settings.AutoAssignGovernors)
                {
                    AssignGovernors(playerClan, settings.GovernorRespectManualAssignments);
                }
            }
            catch (Exception ex)
            {
                SuiteLogger.Error("[SmartGovernor] Error evaluating clan role/governor assignments:", ex);
            }
        }

        private static void AssignPartyRoles(Clan playerClan, bool respectManual)
        {
            MobileParty mainParty = MobileParty.MainParty;
            if (mainParty == null || !mainParty.IsActive)
            {
                return;
            }

            var targetRoles = new List<PartyRole>();
            var lockedHolders = new HashSet<Hero>();

            foreach (PartyRole role in ManagedPartyRoles)
            {
                Hero currentHolder = mainParty.GetRoleHolder(role);
                if (respectManual && currentHolder != null)
                {
                    lockedHolders.Add(currentHolder);
                    continue;
                }

                targetRoles.Add(role);
            }

            if (targetRoles.Count == 0)
            {
                return;
            }

            Hero mainHero = CampaignSafe.MainHero;
            List<Hero> candidates = CollectClanHeroes(playerClan);
            var eligibleHeroes = new List<Hero>();

            foreach (Hero hero in candidates)
            {
                if (!hero.IsActive || hero.PartyBelongedTo != mainParty || hero.GovernorOf != null)
                {
                    continue;
                }

                if (respectManual && lockedHolders.Contains(hero))
                {
                    continue;
                }

                eligibleHeroes.Add(hero);
            }

            if (eligibleHeroes.Count == 0)
            {
                if (!respectManual && mainHero != null)
                {
                    foreach (PartyRole role in targetRoles)
                    {
                        Hero existingHolder = mainParty.GetRoleHolder(role);
                        if (existingHolder != null && existingHolder != mainHero)
                        {
                            mainParty.RemovePartyRoleOfHero(existingHolder, role);
                            SuiteDiagnostics.Record(
                                "SmartGovernor",
                                $"Cleared {existingHolder.Name} from {role} (no eligible companions)",
                                $"Leader: {mainHero.Name}");
                        }
                    }
                }
                return;
            }

            int nRoles = targetRoles.Count;
            int nHeroes = eligibleHeroes.Count;
            float[,] scores = new float[nRoles, nHeroes];
            float[,] rawScores = new float[nRoles, nHeroes];
            float[] leaderScores = new float[nRoles];

            for (int r = 0; r < nRoles; r++)
            {
                PartyRole role = targetRoles[r];
                GetRoleSkillAndAttribute(role, out ClanPartyRoleKind roleKind, out SkillObject skill, out CharacterAttribute attribute);
                Hero currentHolder = mainParty.GetRoleHolder(role);

                // In vanilla, an unassigned party role automatically uses the party leader (MainHero).
                // Only assign a companion if they strictly beat the leader's effective score.
                float leaderBaseline = -1f;
                if (mainHero != null)
                {
                    int leaderSkill = skill != null ? mainHero.GetSkillValue(skill) : 0;
                    int leaderAttr = attribute != null ? mainHero.GetAttributeValue(attribute) : 0;
                    int leaderPerks = CountMatchingPartyRolePerks(mainHero, role);
                    bool leaderIsEffectiveHolder = currentHolder == null || currentHolder == mainHero;
                    var leaderInput = new PartyRoleCandidateInput(roleKind, leaderSkill, leaderAttr, leaderPerks, leaderIsEffectiveHolder);
                    leaderBaseline = GovernorScoring.ScorePartyRole(in leaderInput);
                }
                leaderScores[r] = leaderBaseline;

                for (int h = 0; h < nHeroes; h++)
                {
                    Hero hero = eligibleHeroes[h];
                    int skillLevel = skill != null ? hero.GetSkillValue(skill) : 0;
                    int attrLevel = attribute != null ? hero.GetAttributeValue(attribute) : 0;
                    int perkCount = CountMatchingPartyRolePerks(hero, role);

                    bool isIncumbent = currentHolder == hero;
                    var input = new PartyRoleCandidateInput(roleKind, skillLevel, attrLevel, perkCount, isIncumbent);
                    float candidateScore = GovernorScoring.ScorePartyRole(in input);
                    rawScores[r, h] = candidateScore;

                    // When unassigned roles fall back to MainHero, maximize the net gain over MainHero
                    // rather than raw score so limited companions cover the largest gaps first.
                    scores[r, h] = mainHero == null
                        ? candidateScore
                        : (GovernorScoring.ShouldAssignCompanionOverLeader(candidateScore, leaderBaseline)
                            ? candidateScore - leaderBaseline
                            : -1f);
                }
            }

            int[] assignment = HungarianSolver.SolveMaxAssignment(scores, nRoles, nHeroes, 0f);

            // Clear old managed roles from newly assigned heroes before setting new ones so one hero does not retain stale roles.
            for (int r = 0; r < nRoles; r++)
            {
                int heroIdx = assignment[r];
                if (heroIdx < 0 || heroIdx >= nHeroes)
                {
                    continue;
                }

                PartyRole targetRole = targetRoles[r];
                Hero assignedHero = eligibleHeroes[heroIdx];
                if (mainParty.GetRoleHolder(targetRole) == assignedHero)
                {
                    continue;
                }

                foreach (PartyRole managedRole in targetRoles)
                {
                    if (managedRole != targetRole && mainParty.GetRoleHolder(managedRole) == assignedHero)
                    {
                        mainParty.RemovePartyRoleOfHero(assignedHero, managedRole);
                    }
                }
            }

            for (int r = 0; r < nRoles; r++)
            {
                PartyRole role = targetRoles[r];
                int heroIdx = assignment[r];
                if (heroIdx < 0 || heroIdx >= nHeroes)
                {
                    // No companion outperformed MainHero for this role: clear any inferior companion so MainHero covers it.
                    Hero existingHolder = mainParty.GetRoleHolder(role);
                    if (!respectManual && mainHero != null && existingHolder != null && existingHolder != mainHero)
                    {
                        mainParty.RemovePartyRoleOfHero(existingHolder, role);
                        SuiteDiagnostics.Record(
                            "SmartGovernor",
                            $"Cleared {existingHolder.Name} from {role} (leader {mainHero.Name} is stronger)",
                            $"Leader score: {leaderScores[r]:F1}");
                    }
                    continue;
                }

                Hero assignedHero = eligibleHeroes[heroIdx];
                if (mainParty.GetRoleHolder(role) == assignedHero)
                {
                    continue;
                }

                SetMainPartyRole(mainParty, role, assignedHero);
                SuiteDiagnostics.Record(
                    "SmartGovernor",
                    $"Assigned {assignedHero.Name} as {role}",
                    mainHero != null
                        ? $"Score: {rawScores[r, heroIdx]:F1} (gain over leader: +{scores[r, heroIdx]:F1})"
                        : $"Score: {rawScores[r, heroIdx]:F1}");
            }
        }

        private static void AssignGovernors(Clan playerClan, bool respectManual)
        {
            if (Settlement.All == null)
            {
                return;
            }

            var targetTowns = new List<Town>();
            foreach (Settlement settlement in Settlement.All)
            {
                if (settlement == null || !settlement.IsFortification || settlement.Town == null || settlement.OwnerClan != playerClan)
                {
                    continue;
                }

                Hero currentGovernor = settlement.Town.Governor;
                bool isUnderSiege = settlement.IsUnderSiege || settlement.SiegeEvent != null;
                if (!GovernorScoring.ShouldEvaluateTownGovernor(
                        respectManual,
                        hasGovernor: currentGovernor != null,
                        governorIsActive: currentGovernor != null && currentGovernor.IsActive,
                        isUnderSiege: isUnderSiege))
                {
                    continue;
                }

                targetTowns.Add(settlement.Town);
            }

            if (targetTowns.Count == 0)
            {
                return;
            }

            List<Hero> candidates = CollectClanHeroes(playerClan);
            var eligibleHeroes = new List<Hero>();
            IAlleyCampaignBehavior alleyBehavior = Campaign.Current?.GetCampaignBehavior<IAlleyCampaignBehavior>();

            foreach (Hero hero in candidates)
            {
                // Vanilla never lets a governor lead an alley; keep the reverse true as well so an alley is not
                // left without its leader.
                if (IsPlayerAlleyLeader(alleyBehavior, hero))
                {
                    continue;
                }

                // Only idle heroes may govern: never pull anyone out of the player's party, a clan party or a caravan.
                // Heroes who are travelling, disabled (e.g. away on a quest's alternative solution) or fugitive are not idle either.
                bool governsTargetTown = hero.GovernorOf != null && targetTowns.Contains(hero.GovernorOf);
                if (!GovernorScoring.IsIdleGovernorCandidate(
                        belongsToParty: hero.PartyBelongedTo != null,
                        isActive: hero.IsActive,
                        governsOtherSettlement: hero.GovernorOf != null && !governsTargetTown))
                {
                    continue;
                }

                eligibleHeroes.Add(hero);
            }

            if (eligibleHeroes.Count == 0)
            {
                return;
            }

            int nTowns = targetTowns.Count;
            int nHeroes = eligibleHeroes.Count;
            float[,] scores = new float[nTowns, nHeroes];

            var perkSummaries = new GovernorPerkSummary[nHeroes];
            for (int h = 0; h < nHeroes; h++)
            {
                perkSummaries[h] = SummarizeGovernorPerks(eligibleHeroes[h]);
            }

            for (int t = 0; t < nTowns; t++)
            {
                Town town = targetTowns[t];
                CultureObject townCulture = town.Culture ?? town.Settlement?.Culture;
                bool hasActiveConstruction = (town.BuildingsInProgress != null && town.BuildingsInProgress.Count > 0)
                    || (town.CurrentBuilding != null && town.CurrentBuilding.BuildingType != null && !town.CurrentBuilding.BuildingType.IsDailyProject);

                for (int h = 0; h < nHeroes; h++)
                {
                    Hero hero = eligibleHeroes[h];
                    GovernorPerkSummary perks = perkSummaries[h];
                    bool cultureMatches = hero.Culture != null && townCulture != null && hero.Culture == townCulture;

                    var input = new GovernorCandidateInput(
                        steward: hero.GetSkillValue(DefaultSkills.Steward),
                        engineering: hero.GetSkillValue(DefaultSkills.Engineering),
                        leadership: hero.GetSkillValue(DefaultSkills.Leadership),
                        trade: hero.GetSkillValue(DefaultSkills.Trade),
                        medicine: hero.GetSkillValue(DefaultSkills.Medicine),
                        cultureMatches: cultureMatches,
                        townLoyalty: town.Loyalty,
                        townFoodStocks: town.FoodStocks,
                        townFoodChange: town.FoodChange,
                        hasActiveConstruction: hasActiveConstruction,
                        loyaltyPerkCount: perks.LoyaltyPerks,
                        foodPerkCount: perks.FoodPerks,
                        constructionPerkCount: perks.ConstructionPerks,
                        prosperityPerkCount: perks.ProsperityPerks,
                        isIncumbent: town.Governor == hero);

                    scores[t, h] = GovernorScoring.ScoreGovernor(in input);
                }
            }

            int[] assignment = HungarianSolver.SolveMaxAssignment(scores, nTowns, nHeroes, 0f);

            for (int t = 0; t < nTowns; t++)
            {
                int heroIdx = assignment[t];
                if (heroIdx < 0 || heroIdx >= nHeroes)
                {
                    continue;
                }

                Town town = targetTowns[t];
                Hero hero = eligibleHeroes[heroIdx];
                if (town.Governor == hero)
                {
                    continue;
                }

                try
                {
                    ChangeGovernorAction.Apply(town, hero);
                    SuiteDiagnostics.Record(
                        "SmartGovernor",
                        $"Assigned {hero.Name} as governor of {town.Name}",
                        $"Score: {scores[t, heroIdx]:F1}");
                }
                catch (Exception ex)
                {
                    SuiteLogger.Error($"[SmartGovernor] Failed assigning '{hero.Name}' as governor of '{town.Name}':", ex);
                }
            }
        }

        private static bool IsPlayerAlleyLeader(IAlleyCampaignBehavior alleyBehavior, Hero hero)
        {
            if (alleyBehavior == null || hero == null)
            {
                return false;
            }

            try
            {
                return alleyBehavior.IsHeroAlleyLeaderOfAnyPlayerAlley(hero);
            }
            catch
            {
                return false;
            }
        }

        private static List<Hero> CollectClanHeroes(Clan playerClan)
        {
            Hero mainHero = CampaignSafe.MainHero;
            var seen = new HashSet<Hero>();
            var result = new List<Hero>();

            void TryAdd(Hero hero)
            {
                if (hero == null || hero == mainHero || !seen.Add(hero))
                {
                    return;
                }

                if (!hero.IsAlive || hero.IsChild || hero.IsPrisoner || !hero.CanBeGovernorOrHavePartyRole())
                {
                    return;
                }

                result.Add(hero);
            }

            if (playerClan.Heroes != null)
            {
                foreach (Hero hero in playerClan.Heroes)
                {
                    TryAdd(hero);
                }
            }

            if (playerClan.Companions != null)
            {
                foreach (Hero companion in playerClan.Companions)
                {
                    TryAdd(companion);
                }
            }

            return result;
        }

        private static void GetRoleSkillAndAttribute(
            PartyRole role,
            out ClanPartyRoleKind roleKind,
            out SkillObject skill,
            out CharacterAttribute attribute)
        {
            switch (role)
            {
                case PartyRole.Scout:
                    roleKind = ClanPartyRoleKind.Scout;
                    skill = DefaultSkills.Scouting;
                    attribute = DefaultCharacterAttributes.Cunning;
                    break;
                case PartyRole.Quartermaster:
                    roleKind = ClanPartyRoleKind.Quartermaster;
                    skill = DefaultSkills.Steward;
                    attribute = DefaultCharacterAttributes.Intelligence;
                    break;
                case PartyRole.Surgeon:
                    roleKind = ClanPartyRoleKind.Surgeon;
                    skill = DefaultSkills.Medicine;
                    attribute = DefaultCharacterAttributes.Intelligence;
                    break;
                case PartyRole.Engineer:
                default:
                    roleKind = ClanPartyRoleKind.Engineer;
                    skill = DefaultSkills.Engineering;
                    attribute = DefaultCharacterAttributes.Intelligence;
                    break;
            }
        }

        private static void SetMainPartyRole(MobileParty mainParty, PartyRole role, Hero hero)
        {
            switch (role)
            {
                case PartyRole.Scout:
                    mainParty.SetPartyScout(hero);
                    break;
                case PartyRole.Quartermaster:
                    mainParty.SetPartyQuartermaster(hero);
                    break;
                case PartyRole.Surgeon:
                    mainParty.SetPartySurgeon(hero);
                    break;
                case PartyRole.Engineer:
                    mainParty.SetPartyEngineer(hero);
                    break;
            }
        }

        [Flags]
        private enum GovernorPerkFlags
        {
            None = 0,
            Loyalty = 1,
            Food = 2,
            Construction = 4,
            Prosperity = 8
        }

        private readonly struct CachedGovernorPerk
        {
            public CachedGovernorPerk(PerkObject perk, GovernorPerkFlags flags)
            {
                Perk = perk;
                Flags = flags;
            }

            public PerkObject Perk { get; }
            public GovernorPerkFlags Flags { get; }
        }

        private static WeakReference<Campaign> _perkCacheCampaignRef;
        private static string _perkCacheLanguageKey;
        private static Dictionary<PartyRole, PerkObject[]> _partyRolePerksCache;
        private static CachedGovernorPerk[] _governorPerksCache;

        private static void EnsurePerkCaches()
        {
            Campaign current = Campaign.Current;
            string langKey = BannerlordSmartSuite.Core.Localization.SuiteLocalization.IsTurkish() ? "tr" : "en";
            if (_partyRolePerksCache != null
                && _governorPerksCache != null
                && string.Equals(_perkCacheLanguageKey, langKey, StringComparison.Ordinal)
                && _perkCacheCampaignRef != null
                && _perkCacheCampaignRef.TryGetTarget(out Campaign cached)
                && cached == current)
            {
                return;
            }

            var roleLists = new Dictionary<PartyRole, List<PerkObject>>();
            var govList = new List<CachedGovernorPerk>();

            if (PerkObject.All != null)
            {
                foreach (PerkObject perk in PerkObject.All)
                {
                    if (perk == null)
                        continue;

                    if (perk.PrimaryRole != PartyRole.None && perk.PrimaryRole != PartyRole.Governor)
                    {
                        if (!roleLists.TryGetValue(perk.PrimaryRole, out List<PerkObject> list))
                        {
                            list = new List<PerkObject>();
                            roleLists[perk.PrimaryRole] = list;
                        }
                        list.Add(perk);
                    }
                    if (perk.SecondaryRole != PartyRole.None
                        && perk.SecondaryRole != PartyRole.Governor
                        && perk.SecondaryRole != perk.PrimaryRole)
                    {
                        if (!roleLists.TryGetValue(perk.SecondaryRole, out List<PerkObject> list))
                        {
                            list = new List<PerkObject>();
                            roleLists[perk.SecondaryRole] = list;
                        }
                        list.Add(perk);
                    }

                    bool isPrimaryGov = perk.PrimaryRole == PartyRole.Governor;
                    bool isSecondaryGov = perk.SecondaryRole == PartyRole.Governor;
                    if (isPrimaryGov || isSecondaryGov)
                    {
                        string desc = string.Empty;
                        if (isPrimaryGov && perk.PrimaryDescription != null)
                            desc += " " + perk.PrimaryDescription.ToString();
                        if (isSecondaryGov && perk.SecondaryDescription != null)
                            desc += " " + perk.SecondaryDescription.ToString();

                        string lower = GovernorScoring.NormalizeForKeywordMatch(desc);
                        GovernorPerkFlags flags = GovernorPerkFlags.None;

                        if (ContainsAny(lower, "loyalty", "sadakat"))
                            flags |= GovernorPerkFlags.Loyalty;
                        if (ContainsAny(lower, "food", "granary", "yiyecek", "tahıl", "erzak"))
                            flags |= GovernorPerkFlags.Food;
                        if (ContainsAny(lower, "construction", "build", "inşaat", "yapı", "yapi"))
                            flags |= GovernorPerkFlags.Construction;
                        if (ContainsAny(lower, "prosperity", "tariff", "tax", "refah", "vergi"))
                            flags |= GovernorPerkFlags.Prosperity;

                        if (flags == GovernorPerkFlags.None && perk.Skill != null)
                        {
                            if (perk.Skill == DefaultSkills.Leadership || perk.Skill == DefaultSkills.Charm)
                                flags |= GovernorPerkFlags.Loyalty;
                            else if (perk.Skill == DefaultSkills.Engineering)
                                flags |= GovernorPerkFlags.Construction;
                            else if (perk.Skill == DefaultSkills.Steward)
                                flags |= GovernorPerkFlags.Food;
                            else if (perk.Skill == DefaultSkills.Trade)
                                flags |= GovernorPerkFlags.Prosperity;
                        }

                        if (flags != GovernorPerkFlags.None)
                        {
                            govList.Add(new CachedGovernorPerk(perk, flags));
                        }
                    }
                }
            }

            var roleArrays = new Dictionary<PartyRole, PerkObject[]>(roleLists.Count);
            foreach (KeyValuePair<PartyRole, List<PerkObject>> kvp in roleLists)
            {
                roleArrays[kvp.Key] = kvp.Value.ToArray();
            }

            _partyRolePerksCache = roleArrays;
            _governorPerksCache = govList.ToArray();
            _perkCacheLanguageKey = langKey;
            _perkCacheCampaignRef = current != null ? new WeakReference<Campaign>(current) : null;
        }

        private static int CountMatchingPartyRolePerks(Hero hero, PartyRole role)
        {
            if (hero == null || PerkObject.All == null)
            {
                return 0;
            }

            EnsurePerkCaches();
            if (!_partyRolePerksCache.TryGetValue(role, out PerkObject[] perks))
            {
                return 0;
            }

            int count = 0;
            for (int i = 0; i < perks.Length; i++)
            {
                if (hero.GetPerkValue(perks[i]))
                {
                    count++;
                }
            }

            return count;
        }

        private static GovernorPerkSummary SummarizeGovernorPerks(Hero hero)
        {
            var summary = new GovernorPerkSummary();
            if (hero == null || PerkObject.All == null)
            {
                return summary;
            }

            EnsurePerkCaches();
            for (int i = 0; i < _governorPerksCache.Length; i++)
            {
                CachedGovernorPerk entry = _governorPerksCache[i];
                if (!hero.GetPerkValue(entry.Perk))
                {
                    continue;
                }

                if ((entry.Flags & GovernorPerkFlags.Loyalty) != 0)
                    summary.LoyaltyPerks++;
                if ((entry.Flags & GovernorPerkFlags.Food) != 0)
                    summary.FoodPerks++;
                if ((entry.Flags & GovernorPerkFlags.Construction) != 0)
                    summary.ConstructionPerks++;
                if ((entry.Flags & GovernorPerkFlags.Prosperity) != 0)
                    summary.ProsperityPerks++;
            }

            return summary;
        }

        private static bool ContainsAny(string text, params string[] needles)
        {
            if (string.IsNullOrEmpty(text))
            {
                return false;
            }

            foreach (string needle in needles)
            {
                if (text.IndexOf(needle, StringComparison.Ordinal) >= 0)
                {
                    return true;
                }
            }

            return false;
        }

        private struct GovernorPerkSummary
        {
            public int LoyaltyPerks;
            public int FoodPerks;
            public int ConstructionPerks;
            public int ProsperityPerks;
        }
    }
}
