using BannerlordSmartSuite.Core.Config;
using BannerlordSmartSuite.Core.Diagnostics;
using BannerlordSmartSuite.Core.Localization;
using BannerlordSmartSuite.Core.Logging;
using System;
using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace BannerlordSmartSuite.SmartCaptain
{
    public class SmartCaptainMissionBehavior : MissionBehavior
    {
        private bool _initialAutoAssignDone = false;
        private bool _missionExclusionCached = false;
        private bool _missionExcluded = false;

        public override MissionBehaviorType BehaviorType => MissionBehaviorType.Other;

        public override void OnBehaviorInitialize()
        {
            base.OnBehaviorInitialize();
            OrderOfBattlePatch.OrderOfBattleRanThisMission = false;
            _initialAutoAssignDone = false;
            _missionExclusionCached = false;
            _missionExcluded = false;
        }

        public override void OnDeploymentFinished()
        {
            base.OnDeploymentFinished();
            try
            {
                CheckAndAssignCaptains();
                ApplyDismountInfantryCaptains();
            }
            catch (Exception ex)
            {
                SuiteLogger.Error("Exception in OnDeploymentFinished:", ex);
            }
        }

        public override void AfterStart()
        {
            base.AfterStart();
            try
            {
                CheckAndAssignCaptains();
                ApplyDismountInfantryCaptains();
            }
            catch (Exception ex)
            {
                SuiteLogger.Error("Exception in AfterStart:", ex);
            }
        }

        public override void OnAgentRemoved(Agent affectedAgent, Agent affectorAgent, AgentState agentState, KillingBlow blow)
        {
            base.OnAgentRemoved(affectedAgent, affectorAgent, agentState, blow);

            try
            {
                if (!Settings.Instance.ModEnabled || !Settings.Instance.SmartCaptainEnabled || !Settings.Instance.MidBattleSuccession)
                    return;

                if (ShouldSkipMission())
                    return;

                if (affectedAgent == null || !affectedAgent.IsHero)
                    return;

                Formation formation = affectedAgent.Formation;
                if (formation == null || formation.CountOfUnits <= 0 || formation.Captain != affectedAgent)
                    return;

                // Only the player's own team: never hand enemy or allied formations a successor.
                if (formation.Team == null || !formation.Team.IsPlayerTeam)
                    return;

                if (Settings.Instance.RequirePlayerGeneral && !formation.Team.IsPlayerGeneral)
                    return;

                Agent nextCaptain = null;
                float bestScore = -1f;
                FormationClass fClass = formation.PhysicalClass;
                FormationWeaponMix mix = CaptainScoringEngine.AnalyzeFormation(formation);

                formation.ApplyActionOnEachUnit(agent =>
                {
                    if (agent != null && agent.IsActive() && agent.IsHero && agent != affectedAgent)
                    {
                        if (!Settings.Instance.OptimizeMainHero && agent.IsMainAgent)
                            return;

                        Hero hero = (agent.Character as CharacterObject)?.HeroObject;
                        bool hasBanner = agent.Banner != null || hero?.BannerItem.Item != null;
                        float score = CaptainScoringEngine.ScoreHeroOrAgent(hero, agent, fClass, mix, hasBanner);
                        if (score >= 0f && score > bestScore)
                        {
                            bestScore = score;
                            nextCaptain = agent;
                        }
                    }
                });

                if (nextCaptain == null && affectedAgent.Team != null)
                {
                    foreach (Agent teamAgent in affectedAgent.Team.ActiveAgents)
                    {
                        if (teamAgent != null && teamAgent.IsActive() && teamAgent.IsHero && teamAgent != affectedAgent)
                        {
                            // Pulling a hero from another formation moves them; never move the player's own agent that way.
                            if (teamAgent.IsMainAgent)
                                continue;

                            if (teamAgent.Formation != null && teamAgent.Formation.Captain == teamAgent)
                                continue;

                            Hero hero = (teamAgent.Character as CharacterObject)?.HeroObject;
                            bool hasBanner = teamAgent.Banner != null || hero?.BannerItem.Item != null;
                            float score = CaptainScoringEngine.ScoreHeroOrAgent(hero, teamAgent, fClass, mix, hasBanner);
                            if (score >= 0f && score > bestScore)
                            {
                                bestScore = score;
                                nextCaptain = teamAgent;
                            }
                        }
                    }
                }

                if (nextCaptain != null)
                {
                    if (nextCaptain.Formation != formation)
                    {
                        nextCaptain.Formation = formation;
                    }
                    formation.Captain = nextCaptain;

                    if (Settings.Instance.DismountMountedInfantryCaptains
                        && CaptainScoringEngine.NormalizeFormationClass(fClass) == FormationClass.Infantry
                        && nextCaptain.HasMount)
                    {
                        if (!nextCaptain.IsMainAgent || Settings.Instance.DismountPlayerIfInfantryCaptain)
                        {
                            DismountAgentSafe(nextCaptain);
                        }
                    }

                    SuiteLogger.DebugLog($"Succession: {affectedAgent.Name} -> {nextCaptain.Name} ({formation.PhysicalClass}).");
                    SuiteDiagnostics.Record(
                        "SmartCaptain",
                        $"Succession: {affectedAgent.Name} -> {nextCaptain.Name}",
                        $"Formation: {formation.PhysicalClass}");

                    try
                    {
                        string message = SuiteLocalization.Select(
                            $"{affectedAgent.Name} fell! {nextCaptain.Name} has assumed command of the {formation.PhysicalClass} formation.",
                            $"{affectedAgent.Name} düştü! {nextCaptain.Name}, {formation.PhysicalClass} formasyonunun komutasını devraldı.");
                        InformationManager.DisplayMessage(new InformationMessage(message, Color.FromUint(0xFFFFD700)));
                    }
                    catch { }
                }
            }
            catch (Exception ex)
            {
                SuiteLogger.Error("Exception in OnAgentRemoved:", ex);
            }
        }

        protected override void OnEndMission()
        {
            base.OnEndMission();
            OrderOfBattlePatch.OrderOfBattleRanThisMission = false;
            _initialAutoAssignDone = false;
            _missionExclusionCached = false;
            _missionExcluded = false;
        }

        internal static bool IsExcludedMission(Mission mission)
        {
            if (mission == null)
                return true;

            if (!Settings.Instance.ExcludeCivilianAndArenaMissions)
                return false;

            if (!mission.IsFieldBattle
                && !mission.IsSiegeBattle
                && !mission.IsNavalBattle
                && !mission.IsNavalRaidBattle
                && !mission.HasMissionBehavior<BattleDeploymentMissionController>())
                return true;

            if (mission.MissionBehaviors != null)
            {
                for (int i = 0; i < mission.MissionBehaviors.Count; i++)
                {
                    var behavior = mission.MissionBehaviors[i];
                    if (behavior == null) continue;

                    string typeName = behavior.GetType().Name;
                    if (typeName == "HideoutMissionController" ||
                        typeName == "HideoutAmbushMissionController" ||
                        typeName == "TournamentFightMissionController" ||
                        typeName == "ArenaPracticeFightMissionController" ||
                        typeName == "ArenaDuelMissionController")
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private bool ShouldSkipMission()
        {
            if (!Settings.Instance.ExcludeCivilianAndArenaMissions)
                return (Mission.Current ?? Mission) == null;

            if (!_missionExclusionCached)
            {
                _missionExcluded = IsExcludedMission(Mission.Current ?? Mission);
                _missionExclusionCached = true;
            }

            return _missionExcluded;
        }

        private void CheckAndAssignCaptains()
        {
            if (_initialAutoAssignDone)
                return;

            if (!Settings.Instance.ModEnabled || !Settings.Instance.SmartCaptainEnabled || !Settings.Instance.AutoAssignOnDeployment)
                return;

            if (ShouldSkipMission())
                return;

            // If Order of Battle already ran, preserve player/OOB assignments.
            if (OrderOfBattlePatch.OrderOfBattleRanThisMission)
            {
                _initialAutoAssignDone = true;
                return;
            }

            Team playerTeam = Mission?.PlayerTeam;
            if (playerTeam == null)
                return;

            if (Settings.Instance.RequirePlayerGeneral && !playerTeam.IsPlayerGeneral)
                return;

            var targetFormations = new List<Formation>();
            foreach (var formation in playerTeam.FormationsIncludingEmpty)
            {
                if (formation != null && formation.CountOfUnits > 0 && formation.Captain == null)
                {
                    targetFormations.Add(formation);
                }
            }

            if (targetFormations.Count == 0)
                return;

            var candidateAgents = new List<Agent>();
            foreach (var agent in playerTeam.ActiveAgents)
            {
                if (agent != null && agent.IsActive() && agent.IsHero)
                {
                    if (agent.Formation != null && agent.Formation.Captain == agent)
                        continue;

                    candidateAgents.Add(agent);
                }
            }

            if (candidateAgents.Count == 0)
                return;

            // Only lock out later attempts once troops and heroes have actually spawned. AfterStart usually
            // runs before deployment spawns agents, so locking there would skip the OnDeploymentFinished pass.
            _initialAutoAssignDone = true;

            var matched = FormationMatcher.MatchMission(candidateAgents, targetFormations);
            foreach (var kvp in matched)
            {
                Formation form = kvp.Key;
                Agent captain = kvp.Value;
                if (form != null && captain != null)
                {
                    if (captain.Formation != form)
                    {
                        captain.Formation = form;
                    }
                    form.Captain = captain;
                }
            }

            SuiteLogger.DebugLog($"Mission fallback assigned {matched.Count} captain(s).");

            if (matched.Count > 0)
            {
                SuiteDiagnostics.Record(
                    "SmartCaptain",
                    $"Fallback assigned {matched.Count} formation captain(s)",
                    $"Formations evaluated: {targetFormations.Count}");

                if (Settings.Instance.ShowCaptainAssignmentSummary)
                {
                    try
                    {
                        string summary = SuiteLocalization.Select(
                            $"[Smart Captain] Assigned {matched.Count} formation captain(s).",
                            $"[Smart Captain] {matched.Count} formasyon komutanı atandı.");
                        InformationManager.DisplayMessage(new InformationMessage(summary, Color.FromUint(0xFF8CE68C)));
                    }
                    catch { }
                }
            }
        }

        private void ApplyDismountInfantryCaptains()
        {
            if (!Settings.Instance.ModEnabled || !Settings.Instance.SmartCaptainEnabled || !Settings.Instance.DismountMountedInfantryCaptains)
                return;

            if (ShouldSkipMission())
                return;

            Team playerTeam = Mission?.PlayerTeam;
            if (playerTeam == null)
                return;

            if (Settings.Instance.RequirePlayerGeneral && !playerTeam.IsPlayerGeneral)
                return;

            foreach (var formation in playerTeam.FormationsIncludingEmpty)
            {
                if (formation != null && formation.CountOfUnits > 0
                    && CaptainScoringEngine.NormalizeFormationClass(formation.PhysicalClass) == FormationClass.Infantry)
                {
                    Agent captain = formation.Captain;
                    if (captain != null && captain.IsActive() && captain.HasMount)
                    {
                        if (captain.IsMainAgent && !Settings.Instance.DismountPlayerIfInfantryCaptain)
                            continue;

                        DismountAgentSafe(captain);
                    }
                }
            }
        }

        private static void DismountAgentSafe(Agent agent)
        {
            try
            {
                var mount = agent.MountAgent;
                if (mount != null)
                {
                    agent.Mount(null);
                    if (Settings.Instance.FadeOutDismountedCaptainMounts)
                    {
                        mount.FadeOut(false, true);
                    }
                }
            }
            catch (Exception ex)
            {
                SuiteLogger.Error("Exception dismounting infantry captain:", ex);
            }
        }
    }
}
