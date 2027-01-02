using System;
using System.Collections.Generic;
using BannerlordSmartSuite.Core.Config;
using BannerlordSmartSuite.Core.Diagnostics;
using BannerlordSmartSuite.Core.Localization;
using BannerlordSmartSuite.Core.Logging;
using BannerlordSmartSuite.Core.Safe;
using Helpers;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.ComponentInterfaces;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Library;

namespace BannerlordSmartSuite.SmartRecruit
{
    public class SmartRecruitBehavior : CampaignBehaviorBase
    {
        private readonly struct RecruitCandidate
        {
            public RecruitCandidate(Hero notable, int slotIndex, CharacterObject troop, int cost, int priority)
            {
                Notable = notable;
                SlotIndex = slotIndex;
                Troop = troop;
                Cost = cost;
                Priority = priority;
            }

            public Hero Notable { get; }
            public int SlotIndex { get; }
            public CharacterObject Troop { get; }
            public int Cost { get; }
            public int Priority { get; }
        }

        public override void RegisterEvents()
        {
            CampaignEvents.AfterSettlementEntered.AddNonSerializedListener(this, OnAfterSettlementEntered);
        }

        public override void SyncData(IDataStore dataStore)
        {
            // Transient behavior; no save state needed.
        }

        private void OnAfterSettlementEntered(MobileParty party, Settlement settlement, Hero hero)
        {
            if (party == null || party != MobileParty.MainParty || settlement == null || settlement.Notables == null)
                return;

            if (!settlement.IsTown && !settlement.IsVillage)
                return;

            Settings settings = Settings.Instance;
            if (settings == null || !settings.ModEnabled || !settings.SmartRecruitEnabled)
                return;

            Hero mainHero = CampaignSafe.MainHero;
            Clan playerClan = CampaignSafe.PlayerClan;
            if (mainHero == null || playerClan == null || mainHero.IsPrisoner)
                return;

            if (settlement.MapFaction != null && mainHero.MapFaction != null && settlement.MapFaction.IsAtWarWith(mainHero.MapFaction))
                return;

            int freeSlots = party.Party.PartySizeLimit - party.Party.NumberOfAllMembers;
            if (freeSlots <= 0)
                return;

            PartyWageModel wageModel = Campaign.Current?.Models?.PartyWageModel;
            VolunteerModel volunteerModel = Campaign.Current?.Models?.VolunteerModel;
            if (wageModel == null || volunteerModel == null)
                return;

            try
            {
                var candidates = new List<RecruitCandidate>();
                CultureObject preferredCulture = playerClan.Culture;

                foreach (Hero notable in settlement.Notables)
                {
                    if (notable == null || notable.VolunteerTypes == null)
                        continue;

                    int maxIndex = volunteerModel.MaximumIndexHeroCanRecruitFromHero(mainHero, notable);
                    int upper = Math.Min(maxIndex, notable.VolunteerTypes.Length);
                    for (int i = 0; i < upper; i++)
                    {
                        CharacterObject troop = notable.VolunteerTypes[i];
                        if (troop == null)
                            continue;

                        bool matchesCulture = preferredCulture != null && troop.Culture == preferredCulture;
                        if (settings.RecruitPreferredCultureOnly && !matchesCulture)
                            continue;

                        bool isNoble = troop.Culture?.EliteBasicTroop == troop ||
                                       (troop.StringId != null && troop.StringId.IndexOf("noble", StringComparison.OrdinalIgnoreCase) >= 0);
                        int cost = wageModel.GetTroopRecruitmentCost(troop, mainHero).RoundedResultNumber;
                        int priority = RecruitPlanner.ComputeVolunteerPriority(isNoble, troop.Tier, matchesCulture, settings.RecruitPreferNoble);
                        candidates.Add(new RecruitCandidate(notable, i, troop, cost, priority));
                    }
                }

                if (candidates.Count == 0)
                    return;

                candidates.Sort((a, b) => b.Priority.CompareTo(a.Priority));

                int recruited = 0;
                int goldSpent = 0;
                foreach (RecruitCandidate candidate in candidates)
                {
                    if (freeSlots <= 0)
                        break;

                    if (candidate.Notable.VolunteerTypes[candidate.SlotIndex] != candidate.Troop)
                        continue;

                    if (!RecruitPlanner.CanAffordRecruit(freeSlots, mainHero.Gold, settings.RecruitMinGoldReserve, candidate.Cost))
                        continue;

                    party.MemberRoster.AddToCounts(candidate.Troop, 1);
                    candidate.Notable.VolunteerTypes[candidate.SlotIndex] = null;
                    if (candidate.Cost > 0)
                    {
                        GiveGoldAction.ApplyBetweenCharacters(mainHero, candidate.Notable, candidate.Cost, disableNotification: true);
                        goldSpent += candidate.Cost;
                    }

                    freeSlots--;
                    recruited++;
                }

                if (recruited > 0)
                {
                    string summary = $"Recruited {recruited} volunteer(s) at {settlement.Name} for {goldSpent}g";
                    SuiteDiagnostics.Record("SmartRecruit", summary, $"Free slots remaining: {freeSlots}");
                    SuiteLogger.DebugLog(summary);

                    if (settings.RecruitNotificationsEnabled)
                    {
                        string msg = SuiteLocalization.Select(
                            $"[Smart Recruit] Recruited {recruited} troop(s) at {settlement.Name} ({goldSpent}g).",
                            $"[Smart Recruit] {settlement.Name} yerleşiminden {recruited} gönüllü alındı ({goldSpent} altın).");
                        InformationManager.DisplayMessage(new InformationMessage(msg, Color.FromUint(0xFF8CE68C)));
                    }
                }
            }
            catch (Exception ex)
            {
                SuiteLogger.Error($"Error in SmartRecruit at '{settlement.Name}'.", ex);
            }
        }
    }
}
