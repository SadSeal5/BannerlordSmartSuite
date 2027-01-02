using System;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;
using BannerlordSmartSuite.Core.Config;
using BannerlordSmartSuite.Core.Diagnostics;
using BannerlordSmartSuite.Core.Logging;
using BannerlordSmartSuite.Core.Plugins;

namespace BannerlordSmartSuite.Core
{
    public class CoreSubModule : MBSubModuleBase
    {
        private const string HarmonyId = "com.sadseal5.bannerlord.smartsuite";
        private Harmony _harmony;
        private KernelContext _kernelContext;

        protected override void OnSubModuleLoad()
        {
            base.OnSubModuleLoad();
            try
            {
                SuiteLogger.Log("Initializing BannerlordSmartSuite Core Kernel v1.6.0...");
                SuiteDiagnostics.IsEnabledProvider = () => Settings.Instance == null || (Settings.Instance.ModEnabled && Settings.Instance.DiagnosticsEnabled);
                _harmony = new Harmony(HarmonyId);
                _kernelContext = new KernelContext(_harmony);

                // Only load and patch enabled modules immediately if MCM has already loaded saved settings;
                // otherwise defer until OnBeforeInitialModuleScreenSetAsRoot so disabled DLLs are never loaded.
                if (Settings.TryGetLoadedInstance(out _))
                {
                    PluginManager.Instance.SyncEnabledPluginsAndPatches(_kernelContext);
                }
                else
                {
                    SuiteLogger.Log("Deferring module discovery until MCM settings are loaded.");
                }

                SuiteLogger.Log("BannerlordSmartSuite Core Kernel initialization complete.");
            }
            catch (Exception ex)
            {
                SuiteLogger.Error("Critical error during CoreSubModule.OnSubModuleLoad:", ex);
            }
        }

        protected override void OnBeforeInitialModuleScreenSetAsRoot()
        {
            base.OnBeforeInitialModuleScreenSetAsRoot();
            try
            {
                if (_kernelContext != null)
                {
                    PluginManager.Instance.SyncEnabledPluginsAndPatches(_kernelContext);
                }
            }
            catch (Exception ex)
            {
                SuiteLogger.Error("Error syncing plugins in OnBeforeInitialModuleScreenSetAsRoot:", ex);
            }
        }

        protected override void InitializeGameStarter(Game game, IGameStarter starterObject)
        {
            base.InitializeGameStarter(game, starterObject);
            if (starterObject is CampaignGameStarter campaignStarter)
            {
                try
                {
                    if (_kernelContext != null)
                    {
                        PluginManager.Instance.SyncEnabledPluginsAndPatches(_kernelContext);
                    }
                    PluginManager.Instance.RegisterCampaignBehaviors(campaignStarter);
                }
                catch (Exception ex)
                {
                    SuiteLogger.Error("Error during InitializeGameStarter campaign behavior registration:", ex);
                }
            }
        }

        public override void OnMissionBehaviorInitialize(Mission mission)
        {
            base.OnMissionBehaviorInitialize(mission);
            try
            {
                PluginManager.Instance.OnMissionBehaviorInitialize(mission);
            }
            catch (Exception ex)
            {
                SuiteLogger.Error("Error during OnMissionBehaviorInitialize:", ex);
            }
        }

        public override void OnGameEnd(Game game)
        {
            base.OnGameEnd(game);
            // Diagnostic entries describe one campaign; do not carry them into the next one loaded this session.
            SuiteDiagnostics.Clear();
        }

        protected override void OnSubModuleUnloaded()
        {
            try
            {
                PluginManager.Instance.OnSubModuleUnloaded();
                SuiteDiagnostics.Clear();
                SuiteDiagnostics.IsEnabledProvider = null;
                _harmony?.UnpatchAll(HarmonyId);
            }
            catch (Exception ex)
            {
                SuiteLogger.Error("Error during CoreSubModule.OnSubModuleUnloaded:", ex);
            }
            base.OnSubModuleUnloaded();
        }
    }
}
