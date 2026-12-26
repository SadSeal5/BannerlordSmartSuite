using BannerlordSmartSuite.SmartGovernor;
using Xunit;

namespace BannerlordSmartSuite.Tests
{
    public class GovernorScoringTests
    {
        [Fact]
        public void ScoreGovernor_CultureMatch_IncreasesScoreMoreDuringLoyaltyCrisis()
        {
            var healthyMismatch = new GovernorCandidateInput(steward: 100, cultureMatches: false, townLoyalty: 65f);
            var healthyMatch = new GovernorCandidateInput(steward: 100, cultureMatches: true, townLoyalty: 65f);

            var crisisMismatch = new GovernorCandidateInput(steward: 100, cultureMatches: false, townLoyalty: 25f);
            var crisisMatch = new GovernorCandidateInput(steward: 100, cultureMatches: true, townLoyalty: 25f);

            float healthyDelta = GovernorScoring.ScoreGovernor(in healthyMatch) - GovernorScoring.ScoreGovernor(in healthyMismatch);
            float crisisDelta = GovernorScoring.ScoreGovernor(in crisisMatch) - GovernorScoring.ScoreGovernor(in crisisMismatch);

            Assert.True(healthyDelta > 0f);
            Assert.True(crisisDelta > healthyDelta);
        }

        [Fact]
        public void ScoreGovernor_Incumbent_KeepsSeatAgainstMarginallyBetterChallenger()
        {
            var incumbent = new GovernorCandidateInput(steward: 100, isIncumbent: true);
            var challenger = new GovernorCandidateInput(steward: 110);
            var muchStronger = new GovernorCandidateInput(steward: 200);

            Assert.Equal(
                GovernorScoring.IncumbencyBonus,
                GovernorScoring.ScoreGovernor(in incumbent) - GovernorScoring.ScoreGovernor(new GovernorCandidateInput(steward: 100)),
                3);
            Assert.True(GovernorScoring.ScoreGovernor(in incumbent) > GovernorScoring.ScoreGovernor(in challenger));
            Assert.True(GovernorScoring.ScoreGovernor(in muchStronger) > GovernorScoring.ScoreGovernor(in incumbent));
        }

        [Fact]
        public void ScoreGovernor_CrisisWeightedPerks_OutweighUnrelatedPerksInMatchingCrisis()
        {
            var loyaltyGov = new GovernorCandidateInput(
                townLoyalty: 25f,
                loyaltyPerkCount: 2);
            var prosperityGov = new GovernorCandidateInput(
                townLoyalty: 25f,
                prosperityPerkCount: 2);

            Assert.True(GovernorScoring.ScoreGovernor(in loyaltyGov) > GovernorScoring.ScoreGovernor(in prosperityGov));

            var foodGov = new GovernorCandidateInput(
                townFoodStocks: 10f,
                townFoodChange: -2f,
                foodPerkCount: 2);
            var nonFoodGov = new GovernorCandidateInput(
                townFoodStocks: 10f,
                townFoodChange: -2f,
                prosperityPerkCount: 2);

            Assert.True(GovernorScoring.ScoreGovernor(in foodGov) > GovernorScoring.ScoreGovernor(in nonFoodGov));

            var builderGov = new GovernorCandidateInput(
                hasActiveConstruction: true,
                engineering: 120,
                constructionPerkCount: 2);
            var idleBuilderGov = new GovernorCandidateInput(
                hasActiveConstruction: false,
                engineering: 120,
                constructionPerkCount: 2);

            Assert.True(GovernorScoring.ScoreGovernor(in builderGov) > GovernorScoring.ScoreGovernor(in idleBuilderGov));
        }

        [Theory]
        [InlineData(false, true, false, true)]   // waiting in a settlement or already governing a re-evaluated town
        [InlineData(true, true, false, false)]   // in the player's party, a clan party or a caravan
        [InlineData(false, false, false, false)] // travelling, disabled on a quest, fugitive or released
        [InlineData(false, true, true, false)]   // already governs a settlement kept out of evaluation
        public void IsIdleGovernorCandidate_OnlyAcceptsIdleHeroes(bool belongsToParty, bool isActive, bool governsOther, bool expected)
        {
            Assert.Equal(expected, GovernorScoring.IsIdleGovernorCandidate(belongsToParty, isActive, governsOther));
        }

        [Theory]
        [InlineData(false, false, false, true)] // no governor: always evaluated
        [InlineData(true, false, false, true)]
        [InlineData(false, true, true, true)]   // active governor, manual not respected: may be reassigned
        [InlineData(true, true, true, false)]   // manual assignments respected
        [InlineData(false, true, false, false)] // governor still travelling to the town: never overridden
        [InlineData(true, true, false, false)]
        public void ShouldEvaluateTownGovernor_LeavesTravellingAndManualGovernorsAlone(bool respectManual, bool hasGovernor, bool governorIsActive, bool expected)
        {
            Assert.Equal(expected, GovernorScoring.ShouldEvaluateTownGovernor(respectManual, hasGovernor, governorIsActive));
        }

        [Fact]
        public void ScorePartyRole_IncumbentKeepsRoleAgainstSlightlyBetterChallenger()
        {
            var incumbent = new PartyRoleCandidateInput(ClanPartyRoleKind.Surgeon, skillLevel: 100, attributeLevel: 5, matchingPerkCount: 2, isIncumbent: true);
            var slightlyBetter = new PartyRoleCandidateInput(ClanPartyRoleKind.Surgeon, skillLevel: 105, attributeLevel: 5, matchingPerkCount: 2);
            var muchBetter = new PartyRoleCandidateInput(ClanPartyRoleKind.Surgeon, skillLevel: 130, attributeLevel: 5, matchingPerkCount: 2);

            Assert.True(GovernorScoring.ScorePartyRole(in incumbent) > GovernorScoring.ScorePartyRole(in slightlyBetter));
            Assert.True(GovernorScoring.ScorePartyRole(in muchBetter) > GovernorScoring.ScorePartyRole(in incumbent));
        }

        [Fact]
        public void ScorePartyRole_RewardsSkillAttributePerksAndAppliesDeterministicTiebreaker()
        {
            var higherSkill = new PartyRoleCandidateInput(ClanPartyRoleKind.Scout, skillLevel: 120, attributeLevel: 5, matchingPerkCount: 3);
            var lowerSkill = new PartyRoleCandidateInput(ClanPartyRoleKind.Scout, skillLevel: 80, attributeLevel: 5, matchingPerkCount: 3);
            var morePerks = new PartyRoleCandidateInput(ClanPartyRoleKind.Scout, skillLevel: 80, attributeLevel: 5, matchingPerkCount: 4);
            var higherAttr = new PartyRoleCandidateInput(ClanPartyRoleKind.Scout, skillLevel: 80, attributeLevel: 7, matchingPerkCount: 3);

            Assert.True(GovernorScoring.ScorePartyRole(in higherSkill) > GovernorScoring.ScorePartyRole(in lowerSkill));
            Assert.True(GovernorScoring.ScorePartyRole(in morePerks) > GovernorScoring.ScorePartyRole(in lowerSkill));
            Assert.True(GovernorScoring.ScorePartyRole(in higherAttr) > GovernorScoring.ScorePartyRole(in lowerSkill));

            var quartermaster = new PartyRoleCandidateInput(ClanPartyRoleKind.Quartermaster, 100, 4, 2);
            var surgeon = new PartyRoleCandidateInput(ClanPartyRoleKind.Surgeon, 100, 4, 2);
            var scout = new PartyRoleCandidateInput(ClanPartyRoleKind.Scout, 100, 4, 2);
            var engineer = new PartyRoleCandidateInput(ClanPartyRoleKind.Engineer, 100, 4, 2);

            Assert.True(GovernorScoring.ScorePartyRole(in quartermaster) > GovernorScoring.ScorePartyRole(in surgeon));
            Assert.True(GovernorScoring.ScorePartyRole(in surgeon) > GovernorScoring.ScorePartyRole(in scout));
            Assert.True(GovernorScoring.ScorePartyRole(in scout) > GovernorScoring.ScorePartyRole(in engineer));
        }

        [Theory]
        [InlineData(false, false, false, true, false)] // under siege with no governor
        [InlineData(false, true, true, true, false)]   // under siege with active governor
        [InlineData(true, true, true, true, false)]    // under siege with manual governor
        public void ShouldEvaluateTownGovernor_SkipsTownsUnderSiege(
            bool respectManual,
            bool hasGovernor,
            bool governorIsActive,
            bool isUnderSiege,
            bool expected)
        {
            Assert.Equal(
                expected,
                GovernorScoring.ShouldEvaluateTownGovernor(respectManual, hasGovernor, governorIsActive, isUnderSiege));
        }

        [Fact]
        public void ShouldAssignCompanionOverLeader_RequiresStrictlyHigherScoreThanLeader()
        {
            Assert.False(GovernorScoring.ShouldAssignCompanionOverLeader(companionScore: 50f, leaderScore: 150f));
            Assert.False(GovernorScoring.ShouldAssignCompanionOverLeader(companionScore: 100f, leaderScore: 100f));
            Assert.True(GovernorScoring.ShouldAssignCompanionOverLeader(companionScore: 120f, leaderScore: 100f));
        }

        [Fact]
        public void NormalizeForKeywordMatch_ConvertsTurkishDottedCapitalI()
        {
            string normalized = GovernorScoring.NormalizeForKeywordMatch("İnşaat hızına +10% bonus");

            Assert.Contains("inşaat", normalized);
            Assert.Equal(string.Empty, GovernorScoring.NormalizeForKeywordMatch(null));
        }
    }
}
