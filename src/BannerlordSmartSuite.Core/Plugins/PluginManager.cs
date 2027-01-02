using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.MountAndBlade;
using BannerlordSmartSuite.Core.Config;
using BannerlordSmartSuite.Core.Logging;

namespace BannerlordSmartSuite.Core.Plugins
{
    public sealed class PluginManager
    {
        private const string BaseHarmonyId = "com.sadseal5.bannerlord.smartsuite";

        private static readonly Lazy<PluginManager> _instance = new Lazy<PluginManager>(() => new PluginManager());
        public static PluginManager Instance => _instance.Value;

        private static readonly Dictionary<string, Func<Settings, bool>> AssemblyEnableChecks =
            new Dictionary<string, Func<Settings, bool>>(StringComparer.OrdinalIgnoreCase)
            {
                ["BannerlordSmartSuite.SmartCaptain"] = s => s.ModEnabled && s.SmartCaptainEnabled,
                ["BannerlordSmartSuite.AutoSettlement"] = s => s.ModEnabled && s.AutoSettlementBuilderEnabled,
                ["BannerlordSmartSuite.SmartTroop"] = s => s.ModEnabled && s.SmartTroopUpgradeEnabled,
                ["BannerlordSmartSuite.AutoDualPerks"] = s => s.ModEnabled && s.AutoDualPerksEnabled,
                ["BannerlordSmartSuite.SmartGovernor"] = s => s.ModEnabled && s.SmartGovernorEnabled,
                ["BannerlordSmartSuite.SmartSteward"] = s => s.ModEnabled && s.SmartStewardEnabled,
                ["BannerlordSmartSuite.SmartCompanion"] = s => s.ModEnabled && s.SmartCompanionEnabled,
                ["BannerlordSmartSuite.Diagnostics"] = s => s.ModEnabled && s.DiagnosticsEnabled,
                ["BannerlordSmartSuite.SmartSmithing"] = s => s.ModEnabled && s.SmartSmithingEnabled,
                ["BannerlordSmartSuite.SmartTrade"] = s => s.ModEnabled && s.SmartTradeEnabled,
                ["BannerlordSmartSuite.SmartGarrison"] = s => s.ModEnabled && s.SmartGarrisonEnabled,
                ["BannerlordSmartSuite.SmartDiplomacy"] = s => s.ModEnabled && s.SmartDiplomacyEnabled,
                ["BannerlordSmartSuite.SmartArena"] = s => s.ModEnabled && s.SmartArenaEnabled,
                ["BannerlordSmartSuite.SmartRecruit"] = s => s.ModEnabled && s.SmartRecruitEnabled,
                ["BannerlordSmartSuite.SmartLogistics"] = s => s.ModEnabled && s.SmartLogisticsEnabled,
                ["BannerlordSmartSuite.SmartLoadout"] = s => s.ModEnabled && s.SmartLoadoutEnabled
            };

        private readonly object _sync = new object();
        private readonly List<ISmartSuitePlugin> _plugins = new List<ISmartSuitePlugin>();
        private readonly HashSet<string> _loadedAssemblyNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _loadedPluginIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, Harmony> _pluginHarmonies = new Dictionary<string, Harmony>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _initializedPatchIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public IReadOnlyList<ISmartSuitePlugin> Plugins
        {
            get
            {
                lock (_sync)
                {
                    return _plugins.ToArray();
                }
            }
        }

        private PluginManager()
        {
        }

        /// <summary>
        /// Checks whether a module DLL should be loaded under the given settings.
        /// Unknown external BannerlordSmartSuite.* extension DLLs follow ModEnabled.
        /// </summary>
        public static bool IsAssemblyEnabled(string assemblyName, Settings settings)
        {
            if (string.IsNullOrWhiteSpace(assemblyName) || settings == null)
            {
                return false;
            }

            if (AssemblyEnableChecks.TryGetValue(assemblyName, out Func<Settings, bool> check))
            {
                return check(settings);
            }

            return settings.ModEnabled;
        }

        /// <summary>
        /// Loads only currently enabled module DLLs, applies Harmony patches only for enabled modules,
        /// and removes Harmony patches for any previously loaded module that has been disabled.
        /// Disabled modules are never loaded into memory, never patched, and never registered.
        /// </summary>
        public void SyncEnabledPluginsAndPatches(IKernelContext context)
        {
            if (context == null)
            {
                return;
            }

            Settings settings = context.Settings ?? Settings.Instance;
            if (settings == null)
            {
                return;
            }

            lock (_sync)
            {
                DiscoverEnabledPluginsLocked(context, settings);
                SyncPatchesLocked();
            }
        }

        private void DiscoverEnabledPluginsLocked(IKernelContext context, Settings settings)
        {
            try
            {
                if (!settings.ModEnabled)
                {
                    SuiteLogger.Log("[PluginManager] ModEnabled is false; skipping module DLL loading.");
                    return;
                }

                string binDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
                if (string.IsNullOrEmpty(binDir) || !Directory.Exists(binDir))
                {
                    SuiteLogger.Error("[PluginManager] Assembly directory not found.");
                    return;
                }

                string[] dllFiles = Directory.GetFiles(binDir, "BannerlordSmartSuite.*.dll");
                Array.Sort(dllFiles, StringComparer.OrdinalIgnoreCase);

                Assembly[] loadedAssemblies = AppDomain.CurrentDomain.GetAssemblies();
                int loadedThisPass = 0;
                int skippedDisabled = 0;

                foreach (string dllPath in dllFiles)
                {
                    string fileName = Path.GetFileName(dllPath);
                    if (fileName.Equals("BannerlordSmartSuite.Core.dll", StringComparison.OrdinalIgnoreCase)
                        || fileName.Equals("BannerlordSmartSuite.Tests.dll", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    string asmName = Path.GetFileNameWithoutExtension(dllPath);
                    if (_loadedAssemblyNames.Contains(asmName))
                    {
                        continue;
                    }

                    if (!IsAssemblyEnabled(asmName, settings))
                    {
                        skippedDisabled++;
                        continue;
                    }

                    try
                    {
                        Assembly asm = loadedAssemblies
                            .FirstOrDefault(a => string.Equals(a.GetName().Name, asmName, StringComparison.OrdinalIgnoreCase));

                        if (asm == null)
                        {
                            asm = Assembly.LoadFrom(dllPath);
                        }

                        Type[] types;
                        try
                        {
                            types = asm.GetTypes();
                        }
                        catch (ReflectionTypeLoadException rtle)
                        {
                            types = rtle.Types.Where(t => t != null).ToArray();
                            string loaderDetails = rtle.LoaderExceptions != null
                                ? string.Join("; ", rtle.LoaderExceptions.Where(e => e != null).Select(e => e.Message))
                                : string.Empty;
                            SuiteLogger.Warn($"[PluginManager] Partial type load for {fileName}: {rtle.Message} ({loaderDetails})");
                        }

                        bool foundPlugin = false;
                        foreach (Type type in types)
                        {
                            if (!typeof(ISmartSuitePlugin).IsAssignableFrom(type) || type.IsInterface || type.IsAbstract)
                            {
                                continue;
                            }

                            try
                            {
                                var plugin = (ISmartSuitePlugin)Activator.CreateInstance(type);
                                if (_loadedPluginIds.Contains(plugin.Id))
                                {
                                    SuiteLogger.Warn($"[PluginManager] Skipping duplicate plugin Id '{plugin.Id}' from {fileName}.");
                                    continue;
                                }

                                plugin.Initialize(context);
                                _plugins.Add(plugin);
                                _loadedPluginIds.Add(plugin.Id);
                                foundPlugin = true;
                                loadedThisPass++;
                                SuiteLogger.Log($"[PluginManager] Loaded enabled plugin '{plugin.Name}' (v{plugin.Version}) from {fileName}.");
                            }
                            catch (Exception ex)
                            {
                                SuiteLogger.Error($"[PluginManager] Failed to instantiate plugin '{type.FullName}' from {fileName}:", ex);
                            }
                        }

                        if (foundPlugin)
                        {
                            _loadedAssemblyNames.Add(asmName);
                        }
                    }
                    catch (Exception ex)
                    {
                        SuiteLogger.Error($"[PluginManager] Failed to load assembly from {dllPath}:", ex);
                    }
                }

                if (loadedThisPass > 0 || skippedDisabled > 0)
                {
                    SuiteLogger.Log($"[PluginManager] Sync finished: loaded {loadedThisPass} new plugin(s), skipped {skippedDisabled} disabled module DLL(s). Active loaded plugins: {_plugins.Count}.");
                }
            }
            catch (Exception ex)
            {
                SuiteLogger.Error("[PluginManager] Critical exception during plugin discovery:", ex);
            }
        }

        private void SyncPatchesLocked()
        {
            foreach (ISmartSuitePlugin plugin in _plugins)
            {
                bool enabled = SafeIsEnabled(plugin);
                string harmonyId = BaseHarmonyId + "." + plugin.Id;

                if (!enabled)
                {
                    if (_pluginHarmonies.TryGetValue(plugin.Id, out Harmony existingHarmony))
                    {
                        try
                        {
                            existingHarmony.UnpatchAll(existingHarmony.Id);
                            SuiteLogger.Log($"[PluginManager] Unpatched disabled plugin '{plugin.Name}'.");
                        }
                        catch (Exception ex)
                        {
                            SuiteLogger.Error($"[PluginManager] Error unpatching '{plugin.Name}':", ex);
                        }
                        _pluginHarmonies.Remove(plugin.Id);
                    }
                    _initializedPatchIds.Remove(plugin.Id);
                    continue;
                }

                if (_initializedPatchIds.Contains(plugin.Id))
                {
                    continue;
                }

                try
                {
                    var pluginHarmony = new Harmony(harmonyId);
                    plugin.RegisterPatches(pluginHarmony);
                    _initializedPatchIds.Add(plugin.Id);

                    if (pluginHarmony.GetPatchedMethods().Any())
                    {
                        _pluginHarmonies[plugin.Id] = pluginHarmony;
                        SuiteLogger.Log($"[PluginManager] Harmony patches registered for enabled plugin '{plugin.Name}'.");
                    }
                }
                catch (Exception ex)
                {
                    SuiteLogger.Error($"[PluginManager] Error registering patches for '{plugin.Name}':", ex);
                }
            }
        }

        public void RegisterCampaignBehaviors(CampaignGameStarter starter)
        {
            List<ISmartSuitePlugin> snapshot;
            lock (_sync)
            {
                snapshot = new List<ISmartSuitePlugin>(_plugins);
            }

            foreach (ISmartSuitePlugin plugin in snapshot)
            {
                if (!SafeIsEnabled(plugin))
                {
                    SuiteLogger.Log($"[PluginManager] Skipping campaign behaviors for disabled plugin '{plugin.Name}'.");
                    continue;
                }

                try
                {
                    SuiteLogger.Log($"[PluginManager] Registering campaign behaviors for '{plugin.Name}'...");
                    plugin.RegisterCampaignBehaviors(starter);
                }
                catch (Exception ex)
                {
                    SuiteLogger.Error($"[PluginManager] Error registering campaign behaviors for '{plugin.Name}':", ex);
                }
            }
        }

        public void OnMissionBehaviorInitialize(Mission mission)
        {
            List<ISmartSuitePlugin> snapshot;
            lock (_sync)
            {
                snapshot = new List<ISmartSuitePlugin>(_plugins);
            }

            foreach (ISmartSuitePlugin plugin in snapshot)
            {
                if (!SafeIsEnabled(plugin))
                {
                    continue;
                }

                try
                {
                    plugin.OnMissionBehaviorInitialize(mission);
                }
                catch (Exception ex)
                {
                    SuiteLogger.Error($"[PluginManager] Error initializing mission behavior for '{plugin.Name}':", ex);
                }
            }
        }

        public void OnSubModuleUnloaded()
        {
            lock (_sync)
            {
                foreach (ISmartSuitePlugin plugin in _plugins)
                {
                    try
                    {
                        plugin.OnSubModuleUnloaded();
                    }
                    catch (Exception ex)
                    {
                        SuiteLogger.Error($"[PluginManager] Error during OnSubModuleUnloaded for '{plugin.Name}':", ex);
                    }
                }

                foreach (KeyValuePair<string, Harmony> kvp in _pluginHarmonies)
                {
                    try
                    {
                        kvp.Value.UnpatchAll(kvp.Value.Id);
                    }
                    catch (Exception ex)
                    {
                        SuiteLogger.Error($"[PluginManager] Error unpatching plugin '{kvp.Key}':", ex);
                    }
                }

                _pluginHarmonies.Clear();
                _initializedPatchIds.Clear();
                _loadedPluginIds.Clear();
                _loadedAssemblyNames.Clear();
                _plugins.Clear();
            }
        }

        private static bool SafeIsEnabled(ISmartSuitePlugin plugin)
        {
            if (plugin == null)
            {
                return false;
            }

            try
            {
                return plugin.IsEnabled;
            }
            catch (Exception ex)
            {
                SuiteLogger.Error($"[PluginManager] Error checking IsEnabled for '{plugin.Name}':", ex);
                return false;
            }
        }
    }

    public class KernelContext : IKernelContext
    {
        public Harmony Harmony { get; }

        // Read live: MCM may not have loaded the saved settings yet when the kernel is created in
        // OnSubModuleLoad, so caching Settings.Instance there could pin a defaults-only fallback.
        public Settings Settings => Settings.Instance;

        public KernelContext(Harmony harmony)
        {
            Harmony = harmony;
        }
    }
}
