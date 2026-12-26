using System;

namespace BannerlordSmartSuite.SmartGovernor
{
    public enum ClanPartyRoleKind
    {
        Scout,
        Quartermaster,
        Surgeon,
        Engineer
    }

    public readonly struct GovernorCandidateInput
    {
        public int Steward { get; }
        public int Engineering { get; }
        public int Leadership { get; }
        public int Trade { get; }
        public int Medicine { get; }
        public bool CultureMatches { get; }
        public float TownLoyalty { get; }
        public float TownFoodStocks { get; }
        public float TownFoodChange { get; }
        public bool HasActiveConstruction { get; }
        public int LoyaltyPerkCount { get; }
        public int FoodPerkCount { get; }
        public int ConstructionPerkCount { get; }
        public int ProsperityPerkCount { get; }
        public bool IsIncumbent { get; }

        public GovernorCandidateInput(
            int steward = 0,
            int engineering = 0,
            int leadership = 0,
            int trade = 0,
            int medicine = 0,
            bool cultureMatches = false,
            float townLoyalty = 50f,
            float townFoodStocks = 50f,
            float townFoodChange = 0f,
            bool hasActiveConstruction = false,
            int loyaltyPerkCount = 0,
            int foodPerkCount = 0,
            int constructionPerkCount = 0,
            int prosperityPerkCount = 0,
            bool isIncumbent = false)
        {
            Steward = steward;
            Engineering = engineering;
            Leadership = leadership;
            Trade = trade;
            Medicine = medicine;
            CultureMatches = cultureMatches;
            TownLoyalty = townLoyalty;
            TownFoodStocks = townFoodStocks;
            TownFoodChange = townFoodChange;
            HasActiveConstruction = hasActiveConstruction;
            LoyaltyPerkCount = loyaltyPerkCount;
            FoodPerkCount = foodPerkCount;
            ConstructionPerkCount = constructionPerkCount;
            ProsperityPerkCount = prosperityPerkCount;
            IsIncumbent = isIncumbent;
        }
    }

    public readonly struct PartyRoleCandidateInput
    {
        public ClanPartyRoleKind Role { get; }
        public int SkillLevel { get; }
        public int AttributeLevel { get; }
        public int MatchingPerkCount { get; }
        public bool IsIncumbent { get; }

        public PartyRoleCandidateInput(
            ClanPartyRoleKind role,
            int skillLevel = 0,
            int attributeLevel = 0,
            int matchingPerkCount = 0,
            bool isIncumbent = false)
        {
            Role = role;
            SkillLevel = skillLevel;
            AttributeLevel = attributeLevel;
            MatchingPerkCount = matchingPerkCount;
            IsIncumbent = isIncumbent;
        }
    }

    public static class GovernorScoring
    {
        /// <summary>
        /// Bonus for the hero already governing the evaluated settlement. Town state (loyalty, food, construction)
        /// changes daily, so without it near-equal candidates swap fiefs back and forth on every daily re-evaluation.
        /// </summary>
        public const float IncumbencyBonus = 25f;

        /// <summary>
        /// Bonus for the hero already holding the evaluated party role, so near-equal heroes do not swap roles every day.
        /// Worth about ten skill points.
        /// </summary>
        public const float PartyRoleIncumbencyBonus = 10f;

        public static float ScoreGovernor(in GovernorCandidateInput input)
        {
            float score = 1f;

            bool isLowLoyalty = input.TownLoyalty < 50f;
            bool isCriticalLoyalty = input.TownLoyalty < 35f;
            bool isFoodStrained = input.TownFoodStocks < 20f || input.TownFoodChange < 0f;

            // Matching culture avoids the -3 daily loyalty penalty in Bannerlord settlements.
            if (input.CultureMatches)
            {
                score += isCriticalLoyalty ? 90f : (isLowLoyalty ? 70f : 45f);
            }

            float stewardWeight = isFoodStrained ? 0.55f : 0.45f;
            float engineeringWeight = input.HasActiveConstruction ? 0.55f : 0.25f;
            float leadershipWeight = isLowLoyalty ? 0.45f : 0.25f;

            score += Math.Max(0, input.Steward) * stewardWeight;
            score += Math.Max(0, input.Engineering) * engineeringWeight;
            score += Math.Max(0, input.Leadership) * leadershipWeight;
            score += Math.Max(0, input.Trade) * 0.20f;
            score += Math.Max(0, input.Medicine) * 0.15f;

            float loyaltyPerkValue = isCriticalLoyalty ? 34f : (isLowLoyalty ? 26f : 14f);
            float foodPerkValue = isFoodStrained ? 24f : 12f;
            float constructionPerkValue = input.HasActiveConstruction ? 22f : 10f;

            score += Math.Max(0, input.LoyaltyPerkCount) * loyaltyPerkValue;
            score += Math.Max(0, input.FoodPerkCount) * foodPerkValue;
            score += Math.Max(0, input.ConstructionPerkCount) * constructionPerkValue;
            score += Math.Max(0, input.ProsperityPerkCount) * 12f;

            if (input.IsIncumbent)
            {
                score += IncumbencyBonus;
            }

            return score;
        }

        /// <summary>
        /// A hero is idle (and may be made a governor) only when they are not in any mobile party
        /// (the player's party, a clan party or a caravan), are in the active state (not travelling,
        /// disabled on a quest, fugitive or released) and do not already govern a settlement that is
        /// not being re-evaluated.
        /// </summary>
        public static bool IsIdleGovernorCandidate(bool belongsToParty, bool isActive, bool governsOtherSettlement)
        {
            return !belongsToParty && isActive && !governsOtherSettlement;
        }

        /// <summary>
        /// Whether a town's governor may be (re)assigned this evaluation. A town is left alone when it is under
        /// siege, when the player's manual assignments are respected and it has a governor, and also when its
        /// governor is not active yet (e.g. still travelling to take the post): such a hero is not an idle
        /// candidate, so re-evaluating the town would hand it to someone else and override the assignment mid-journey.
        /// </summary>
        public static bool ShouldEvaluateTownGovernor(
            bool respectManual,
            bool hasGovernor,
            bool governorIsActive,
            bool isUnderSiege = false)
        {
            if (isUnderSiege)
            {
                return false;
            }

            if (!hasGovernor)
            {
                return true;
            }

            return !respectManual && governorIsActive;
        }

        /// <summary>
        /// In Bannerlord, the party leader automatically fills any unassigned party role. Assigning a companion
        /// only improves the party if the companion strictly outperforms the leader's effective role score.
        /// </summary>
        public static bool ShouldAssignCompanionOverLeader(float companionScore, float leaderScore)
        {
            return companionScore > leaderScore;
        }

        /// <summary>
        /// Lowercases perk descriptions safely for both English and Turkish text, converting dotted capital 'İ'
        /// (which ToLowerInvariant leaves unchanged) before invariant lowercasing.
        /// </summary>
        public static string NormalizeForKeywordMatch(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            return text.Replace('\u0130', 'i').ToLowerInvariant();
        }

        public static float ScorePartyRole(in PartyRoleCandidateInput input)
        {
            float score = Math.Max(0, input.SkillLevel) * 1.0f
                        + Math.Max(0, input.AttributeLevel) * 4.0f
                        + Math.Max(0, input.MatchingPerkCount) * 15.0f;

            if (input.IsIncumbent)
            {
                score += PartyRoleIncumbencyBonus;
            }

            // Small tiebreaker prefers universally high-impact roles when companion count is limited.
            switch (input.Role)
            {
                case ClanPartyRoleKind.Quartermaster:
                    score += 0.4f;
                    break;
                case ClanPartyRoleKind.Surgeon:
                    score += 0.3f;
                    break;
                case ClanPartyRoleKind.Scout:
                    score += 0.2f;
                    break;
                case ClanPartyRoleKind.Engineer:
                    score += 0.1f;
                    break;
            }

            return score;
        }
    }
}
