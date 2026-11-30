using BannerlordSmartSuite.Core.Algorithms;
using BannerlordSmartSuite.Core.Config;
using BannerlordSmartSuite.Core.Logging;
using HarmonyLib;
using System;
using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;
using TaleWorlds.MountAndBlade.ViewModelCollection.OrderOfBattle;

namespace BannerlordSmartSuite.SmartCaptain
{
    public static class FormationMatcher
    {
        public static Dictionary<OrderOfBattleFormationItemVM, OrderOfBattleHeroItemVM> MatchOrderOfBattle(
            List<OrderOfBattleHeroItemVM> allHeroes,
            List<OrderOfBattleFormationItemVM> allFormations)
        {
            var result = new Dictionary<OrderOfBattleFormationItemVM, OrderOfBattleHeroItemVM>();
            if (allHeroes == null || allFormations == null || allHeroes.Count == 0 || allFormations.Count == 0)
                return result;

            bool optimizeMainHero = Settings.Instance.OptimizeMainHero;

            var targetFormations = new List<OrderOfBattleFormationItemVM>();
            var availableHeroes = new List<OrderOfBattleHeroItemVM>();

            var lockedFormations = new HashSet<OrderOfBattleFormationItemVM>();
            var lockedHeroes = new HashSet<OrderOfBattleHeroItemVM>();

            if (!optimizeMainHero)
            {
                foreach (var formation in allFormations)
                {
                    if (formation != null && formation.Captain != null && formation.Captain.IsMainHero)
                    {
                        lockedFormations.Add(formation);
                        lockedHeroes.Add(formation.Captain);
                    }
                }
            }

            foreach (var formation in allFormations)
            {
                if (formation != null && formation.HasFormation && formation.TroopCount > 0 && !lockedFormations.Contains(formation))
                {
                    targetFormations.Add(formation);
                }
            }

            foreach (var heroItem in allHeroes)
            {
                if (heroItem == null || heroItem.IsDisabled || heroItem.IsAssignedBeforePlayer || lockedHeroes.Contains(heroItem))
                    continue;

                if (!optimizeMainHero && heroItem.IsMainHero)
                    continue;

                if (!availableHeroes.Contains(heroItem))
                    availableHeroes.Add(heroItem);
            }

            int nFormations = targetFormations.Count;
            int nHeroes = availableHeroes.Count;
            if (nFormations == 0 || nHeroes == 0)
                return result;

            float[,] scores = new float[nFormations, nHeroes];
            for (int f = 0; f < nFormations; f++)
            {
                var formItem = targetFormations[f];
                FormationClass fClass = formItem.Formation != null
                    ? formItem.Formation.PhysicalClass
                    : FormationClass.Infantry;
                FormationWeaponMix mix = CaptainScoringEngine.AnalyzeFormation(formItem.Formation);

                for (int h = 0; h < nHeroes; h++)
                {
                    var heroItem = availableHeroes[h];
                    Hero hero = ExtractHero(heroItem);
                    bool hasBanner = heroItem.BannerOfHero != null;
                    scores[f, h] = CaptainScoringEngine.ScoreHeroOrAgent(hero, heroItem.Agent, fClass, mix, hasBanner);
                }
            }

            int[] assignment = HungarianSolver.SolveMaxAssignment(scores, nFormations, nHeroes, 0f);
            for (int f = 0; f < nFormations; f++)
            {
                int heroIdx = assignment[f];
                if (heroIdx >= 0 && heroIdx < nHeroes && scores[f, heroIdx] >= 0f)
                {
                    result[targetFormations[f]] = availableHeroes[heroIdx];
                }
            }

            return result;
        }

        public static Dictionary<Formation, Agent> MatchMission(
            List<Agent> availableAgents,
            List<Formation> targetFormations)
        {
            var result = new Dictionary<Formation, Agent>();
            if (availableAgents == null || targetFormations == null || availableAgents.Count == 0 || targetFormations.Count == 0)
                return result;

            bool optimizeMainHero = Settings.Instance.OptimizeMainHero;

            var filteredFormations = new List<Formation>();
            var filteredAgents = new List<Agent>();

            var lockedFormations = new HashSet<Formation>();
            var lockedAgents = new HashSet<Agent>();

            if (!optimizeMainHero)
            {
                foreach (var formation in targetFormations)
                {
                    if (formation != null && formation.Captain != null && formation.Captain.IsMainAgent)
                    {
                        lockedFormations.Add(formation);
                        lockedAgents.Add(formation.Captain);
                    }
                }
            }

            foreach (var formation in targetFormations)
            {
                if (formation != null && formation.CountOfUnits > 0 && !lockedFormations.Contains(formation))
                {
                    filteredFormations.Add(formation);
                }
            }

            foreach (var agent in availableAgents)
            {
                if (agent == null || !agent.IsActive() || !agent.IsHero || lockedAgents.Contains(agent))
                    continue;

                if (!optimizeMainHero && agent.IsMainAgent)
                    continue;

                if (!filteredAgents.Contains(agent))
                    filteredAgents.Add(agent);
            }

            int nFormations = filteredFormations.Count;
            int nAgents = filteredAgents.Count;
            if (nFormations == 0 || nAgents == 0)
                return result;

            float[,] scores = new float[nFormations, nAgents];
            for (int f = 0; f < nFormations; f++)
            {
                var form = filteredFormations[f];
                FormationClass fClass = form.PhysicalClass;
                FormationWeaponMix mix = CaptainScoringEngine.AnalyzeFormation(form);

                for (int a = 0; a < nAgents; a++)
                {
                    var agent = filteredAgents[a];
                    Hero hero = (agent.Character as CharacterObject)?.HeroObject;
                    bool hasBanner = agent.Banner != null || hero?.BannerItem.Item != null;
                    scores[f, a] = CaptainScoringEngine.ScoreHeroOrAgent(hero, agent, fClass, mix, hasBanner);
                }
            }

            int[] assignment = HungarianSolver.SolveMaxAssignment(scores, nFormations, nAgents, 0f);
            for (int f = 0; f < nFormations; f++)
            {
                int agentIdx = assignment[f];
                if (agentIdx >= 0 && agentIdx < nAgents && scores[f, agentIdx] >= 0f)
                {
                    result[filteredFormations[f]] = filteredAgents[agentIdx];
                }
            }

            return result;
        }

        public static int[] FindOptimalAssignment(float[,] scoreMatrix, int nRows, int nCols)
        {
            return HungarianSolver.SolveMaxAssignment(scoreMatrix, nRows, nCols, 0f);
        }

        private static Hero ExtractHero(OrderOfBattleHeroItemVM heroItem)
        {
            if (heroItem == null)
                return null;

            if (heroItem.Agent?.Character is CharacterObject agentCharacter)
                return agentCharacter.HeroObject;

            try
            {
                var traverse = Traverse.Create(heroItem);
                Hero hero = traverse.Property("Hero")?.GetValue<Hero>()
                    ?? traverse.Field("_hero")?.GetValue<Hero>();
                if (hero != null)
                    return hero;

                var character = traverse.Property("Character")?.GetValue<BasicCharacterObject>()
                    ?? traverse.Field("_character")?.GetValue<BasicCharacterObject>();
                if (character is CharacterObject charObj)
                    return charObj.HeroObject;
            }
            catch (Exception ex)
            {
                SuiteLogger.DebugLog("Failed to extract Hero from OrderOfBattleHeroItemVM: " + ex.Message);
            }

            return null;
        }
    }
}
