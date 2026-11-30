using System;

namespace BannerlordSmartSuite.SmartCompanion
{
    public enum CompanionArchetype
    {
        InfantryCaptain,
        RangedCaptain,
        CavalryCaptain,
        GovernorSteward
    }

    public static class CompanionOptimizer
    {
        private static readonly string[] InfantryAttributes =
        {
            "Vigor", "Endurance", "Social", "Cunning", "Control", "Intelligence"
        };

        private static readonly string[] RangedAttributes =
        {
            "Control", "Endurance", "Vigor", "Social", "Cunning", "Intelligence"
        };

        private static readonly string[] CavalryAttributes =
        {
            "Endurance", "Vigor", "Control", "Social", "Cunning", "Intelligence"
        };

        private static readonly string[] GovernorAttributes =
        {
            "Intelligence", "Social", "Cunning", "Endurance", "Vigor", "Control"
        };

        private static readonly string[] InfantrySkills =
        {
            "OneHanded", "Athletics", "Polearm", "TwoHanded", "Leadership", "Tactics"
        };

        private static readonly string[] RangedSkills =
        {
            "Bow", "Crossbow", "Athletics", "Throwing", "Leadership", "Tactics"
        };

        private static readonly string[] CavalrySkills =
        {
            "Riding", "Polearm", "OneHanded", "Bow", "Leadership", "Tactics"
        };

        private static readonly string[] GovernorSkills =
        {
            "Steward", "Engineering", "Medicine", "Leadership", "Charm", "Trade"
        };

        public static CompanionArchetype ResolveArchetype(
            int buildFocusIndex,
            int athletics,
            int bow,
            int crossbow,
            int riding,
            int steward)
        {
            switch (buildFocusIndex)
            {
                case 1:
                    return CompanionArchetype.InfantryCaptain;
                case 2:
                    return CompanionArchetype.RangedCaptain;
                case 3:
                    return CompanionArchetype.CavalryCaptain;
                case 4:
                    return CompanionArchetype.GovernorSteward;
            }

            int ranged = Math.Max(bow, crossbow);
            CompanionArchetype best = CompanionArchetype.InfantryCaptain;
            int bestScore = athletics;

            if (ranged > bestScore)
            {
                bestScore = ranged;
                best = CompanionArchetype.RangedCaptain;
            }

            if (riding > bestScore)
            {
                bestScore = riding;
                best = CompanionArchetype.CavalryCaptain;
            }

            if (steward > bestScore)
            {
                best = CompanionArchetype.GovernorSteward;
            }

            return best;
        }

        public static float ScoreArmor(int head, int body, int leg, int arm)
        {
            return head * 1.2f + body * 1.5f + leg * 0.9f + arm * 0.9f;
        }

        public static float ScoreMount(int speed, int hp, int charge, int maneuver)
        {
            return speed * 2.0f + hp * 0.35f + charge * 1.5f + maneuver * 1.0f;
        }

        public static string[] GetPrioritySkillIds(CompanionArchetype archetype)
        {
            return archetype switch
            {
                CompanionArchetype.RangedCaptain => RangedSkills,
                CompanionArchetype.CavalryCaptain => CavalrySkills,
                CompanionArchetype.GovernorSteward => GovernorSkills,
                _ => InfantrySkills
            };
        }

        public static string[] GetPriorityAttributeIds(CompanionArchetype archetype)
        {
            return archetype switch
            {
                CompanionArchetype.RangedCaptain => RangedAttributes,
                CompanionArchetype.CavalryCaptain => CavalryAttributes,
                CompanionArchetype.GovernorSteward => GovernorAttributes,
                _ => InfantryAttributes
            };
        }
    }
}
