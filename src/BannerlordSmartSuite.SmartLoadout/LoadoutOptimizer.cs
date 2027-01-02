using System;

namespace BannerlordSmartSuite.SmartLoadout
{
    public enum LoadoutRole
    {
        ShieldInfantry,
        ShockInfantry,
        Archer,
        Crossbow,
        Cavalry,
        HorseArcher,
        Governor
    }

    public enum LoadoutWeaponKind
    {
        None,
        OneHanded,
        TwoHanded,
        Polearm,
        Shield,
        Bow,
        Crossbow,
        Arrows,
        Bolts,
        Thrown
    }

    /// <summary>
    /// Pure role-detection and equipment-scoring logic for Smart Loadout (no game references, unit-tested).
    /// </summary>
    public static class LoadoutOptimizer
    {
        public static LoadoutRole ResolveRole(
            int configuredIndex,
            int oneHanded,
            int twoHanded,
            int polearm,
            int bow,
            int crossbow,
            int riding,
            int athletics,
            int steward)
        {
            switch (configuredIndex)
            {
                case 1: return LoadoutRole.ShieldInfantry;
                case 2: return LoadoutRole.ShockInfantry;
                case 3: return LoadoutRole.Archer;
                case 4: return LoadoutRole.Crossbow;
                case 5: return LoadoutRole.Cavalry;
                case 6: return LoadoutRole.HorseArcher;
                case 7: return LoadoutRole.Governor;
            }

            int meleeFoot = Math.Max(oneHanded, twoHanded);
            int rangedBest = Math.Max(bow, crossbow);

            float shieldInfantryScore = (oneHanded * 0.8f) + (athletics * 0.5f) + (polearm * 0.2f);
            float shockInfantryScore = (twoHanded * 1.0f) + (athletics * 0.45f);
            float archerScore = (bow * 1.05f) + (athletics * 0.3f);
            float crossbowScore = (crossbow * 1.05f) + (athletics * 0.3f);
            float cavalryScore = (riding * 0.8f) + (polearm * 0.7f) + (oneHanded * 0.3f);
            float horseArcherScore = (riding * 0.75f) + (bow * 0.9f);
            float governorScore = (steward * 1.15f) - (Math.Max(meleeFoot, Math.Max(rangedBest, riding)) * 0.1f);

            LoadoutRole best = LoadoutRole.ShieldInfantry;
            float bestScore = shieldInfantryScore;

            if (shockInfantryScore > bestScore) { bestScore = shockInfantryScore; best = LoadoutRole.ShockInfantry; }
            if (archerScore > bestScore) { bestScore = archerScore; best = LoadoutRole.Archer; }
            if (crossbowScore > bestScore) { bestScore = crossbowScore; best = LoadoutRole.Crossbow; }
            if (cavalryScore > bestScore) { bestScore = cavalryScore; best = LoadoutRole.Cavalry; }
            if (horseArcherScore > bestScore) { bestScore = horseArcherScore; best = LoadoutRole.HorseArcher; }
            if (governorScore > bestScore) { best = LoadoutRole.Governor; }

            return best;
        }

        public static string GetRoleLabel(LoadoutRole role, bool turkish)
        {
            return role switch
            {
                LoadoutRole.ShieldInfantry => turkish ? "Kalkanlı Piyade" : "Shield Infantry",
                LoadoutRole.ShockInfantry => turkish ? "Şok Piyade" : "Shock Infantry",
                LoadoutRole.Archer => turkish ? "Okçu" : "Archer",
                LoadoutRole.Crossbow => turkish ? "Arbaletçi" : "Crossbow",
                LoadoutRole.Cavalry => turkish ? "Süvari" : "Cavalry",
                LoadoutRole.HorseArcher => turkish ? "Atlı Okçu" : "Horse Archer",
                LoadoutRole.Governor => turkish ? "Vali / Kâhya" : "Governor",
                _ => turkish ? "Piyade" : "Infantry"
            };
        }

        public static bool PrefersMount(LoadoutRole role)
        {
            return role == LoadoutRole.Cavalry || role == LoadoutRole.HorseArcher;
        }

        public static float ScoreArmor(int head, int body, int leg, int arm, float weight, LoadoutRole role)
        {
            float baseArmor = head * 1.2f + body * 1.5f + leg * 0.9f + arm * 0.9f;
            float weightPenalty = (role == LoadoutRole.Archer || role == LoadoutRole.HorseArcher || role == LoadoutRole.Governor)
                ? Math.Max(0f, weight) * 0.45f
                : Math.Max(0f, weight) * 0.05f;
            return baseArmor - weightPenalty;
        }

        public static float ScoreMount(int speed, int hp, int charge, int maneuver, LoadoutRole role)
        {
            if (role == LoadoutRole.HorseArcher)
            {
                return speed * 2.5f + maneuver * 1.8f + hp * 0.25f + charge * 0.4f;
            }

            return speed * 1.8f + hp * 0.45f + charge * 1.8f + maneuver * 1.0f;
        }

        public static LoadoutWeaponKind[] GetDesiredWeaponSlotKinds(LoadoutRole role)
        {
            return role switch
            {
                LoadoutRole.ShieldInfantry => new[]
                {
                    LoadoutWeaponKind.OneHanded,
                    LoadoutWeaponKind.Shield,
                    LoadoutWeaponKind.Polearm,
                    LoadoutWeaponKind.Thrown
                },
                LoadoutRole.ShockInfantry => new[]
                {
                    LoadoutWeaponKind.TwoHanded,
                    LoadoutWeaponKind.Polearm,
                    LoadoutWeaponKind.Thrown,
                    LoadoutWeaponKind.OneHanded
                },
                LoadoutRole.Archer => new[]
                {
                    LoadoutWeaponKind.Bow,
                    LoadoutWeaponKind.Arrows,
                    LoadoutWeaponKind.Arrows,
                    LoadoutWeaponKind.OneHanded
                },
                LoadoutRole.Crossbow => new[]
                {
                    LoadoutWeaponKind.Crossbow,
                    LoadoutWeaponKind.Bolts,
                    LoadoutWeaponKind.Shield,
                    LoadoutWeaponKind.OneHanded
                },
                LoadoutRole.Cavalry => new[]
                {
                    LoadoutWeaponKind.Polearm,
                    LoadoutWeaponKind.Shield,
                    LoadoutWeaponKind.OneHanded,
                    LoadoutWeaponKind.Thrown
                },
                LoadoutRole.HorseArcher => new[]
                {
                    LoadoutWeaponKind.Bow,
                    LoadoutWeaponKind.Arrows,
                    LoadoutWeaponKind.Arrows,
                    LoadoutWeaponKind.OneHanded
                },
                LoadoutRole.Governor => new[]
                {
                    LoadoutWeaponKind.OneHanded,
                    LoadoutWeaponKind.Shield,
                    LoadoutWeaponKind.Bow,
                    LoadoutWeaponKind.Arrows
                },
                _ => new[]
                {
                    LoadoutWeaponKind.OneHanded,
                    LoadoutWeaponKind.Shield,
                    LoadoutWeaponKind.Polearm,
                    LoadoutWeaponKind.Thrown
                }
            };
        }

        public static float ScoreWeaponCandidate(
            LoadoutRole role,
            LoadoutWeaponKind desiredKind,
            LoadoutWeaponKind actualKind,
            int tierOneBased,
            int value,
            int weaponLength,
            int ammoAmount,
            bool isUsableOnMount)
        {
            if (actualKind == LoadoutWeaponKind.None || actualKind != desiredKind)
            {
                return -1f;
            }

            if (PrefersMount(role) && !isUsableOnMount &&
                (actualKind == LoadoutWeaponKind.Crossbow || actualKind == LoadoutWeaponKind.TwoHanded))
            {
                return -1f;
            }

            float score = Math.Max(1, tierOneBased) * 100f + Math.Min(200f, Math.Max(0, value) * 0.01f);

            if (actualKind == LoadoutWeaponKind.Polearm && role == LoadoutRole.Cavalry)
            {
                score += Math.Max(0, weaponLength) * 0.6f;
            }
            else if (actualKind == LoadoutWeaponKind.Arrows || actualKind == LoadoutWeaponKind.Bolts)
            {
                score += Math.Max(0, ammoAmount) * 4f;
            }

            return score;
        }
    }
}
