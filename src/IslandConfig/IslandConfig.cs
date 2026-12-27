using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using IslandConfig.UI;

namespace IslandConfig
{
    public static class IslandConfig
    {
        // The keys are weak, so that ScriptEngine can unload a plugin that does not call Unregister.
        private static readonly ConditionalWeakTable<PluginInfo, List<BepInConfigWrapper>> RegisteredConfigs = new();
        internal static readonly ConditionalWeakTable<PluginInfo, Dictionary<Type, Func<ConfigEntryBase, BepInConfigWrapper>>> CustomConfigElements = new();

        /// <summary>
        /// Returns the settings of each loaded plugin. The generated settings are new each time,
        /// because a plugin can bind more settings while the game runs.
        /// </summary>
        internal static List<ModSettings> CollectMods()
        {
            var mods = new List<ModSettings>();
            foreach (var plugin in Chainloader.PluginInfos.Values)
            {
                if (!plugin.Instance) continue;
                var generated = !RegisteredConfigs.TryGetValue(plugin, out var settings);
                if (generated)
                {
                    if (!PluginConfig.AutoGenerateUI.Value) continue;
                    settings = ConfigGenerator.Generate(plugin.Metadata, plugin.Instance.Config).ToList();
                }

                if (settings.Count > 0) mods.Add(new ModSettings(plugin.Metadata, settings, generated));
            }

            return mods.OrderBy(mod => mod.Name, StringComparer.OrdinalIgnoreCase).ToList();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        public static void Register(Action<ConfigBuilder> build)
        {
            var caller = Assembly.GetCallingAssembly();
            var plugin = FindPlugin(caller) ??
                         throw new InvalidOperationException($"Could not find a BaseUnityPlugin with [BepInPlugin] in {caller.FullName}");

            IslandConfigPlugin.Logger?.LogInfo(
                $"Registering config UI for plugin {plugin.Metadata.Name} ({plugin.Metadata.GUID}@{plugin.Metadata.Version})");

            var builder = new ConfigBuilder();
            build(builder);

            var settings = RegisteredConfigs.GetOrCreateValue(plugin);
            Dispose(settings);
            settings.AddRange(builder.Configs.Values);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        public static void RegisterCustomConfigProvider<T, TWrapper>(Func<ConfigEntry<T>, TWrapper> factory) where TWrapper : BepInConfigWrapper<T>
        {
            var plugin = FindPlugin(Assembly.GetCallingAssembly());
            if (plugin is null) return;
            CustomConfigElements.GetOrCreateValue(plugin)[typeof(T)] = entry => factory((ConfigEntry<T>)entry);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        public static void Unregister() => Unregister(Assembly.GetCallingAssembly());

        internal static void Unregister(Assembly caller)
        {
            // ScriptEngine removes the plugin from the Chainloader before it destroys it, so this also looks at the tables.
            foreach (var plugin in RegisteredConfigs.Select(pair => pair.Key).Where(plugin => BelongsTo(plugin, caller)).ToList())
            {
                if (RegisteredConfigs.TryGetValue(plugin, out var settings)) Dispose(settings);
                RegisteredConfigs.Remove(plugin);
            }

            foreach (var plugin in CustomConfigElements.Select(pair => pair.Key).Where(plugin => BelongsTo(plugin, caller)).ToList())
            {
                CustomConfigElements.Remove(plugin);
            }

            // Another plugin can use a wrapper type of the plugin that unloads.
            foreach (var (_, settings) in RegisteredConfigs)
            {
                foreach (var setting in settings.Where(setting => setting.GetType().Assembly == caller).ToList())
                {
                    setting.Dispose();
                    settings.Remove(setting);
                }
            }
        }

        private static bool BelongsTo(PluginInfo plugin, Assembly assembly) =>
            plugin.Instance is not null && plugin.Instance.GetType().Assembly == assembly;

        /// <summary>BepInEx sets the instance after Awake, so this method finds the plugin by its GUID.</summary>
        private static PluginInfo FindPlugin(Assembly assembly)
        {
            foreach (var type in GetTypes(assembly))
            {
                if (type.IsAbstract || !typeof(BaseUnityPlugin).IsAssignableFrom(type)) continue;
                var metadata = MetadataHelper.GetMetadata(type);
                if (metadata != null && Chainloader.PluginInfos.TryGetValue(metadata.GUID, out var plugin)) return plugin;
            }

            return null;
        }

        private static IEnumerable<Type> GetTypes(Assembly assembly)
        {
            try
            {
                return assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException exception)
            {
                // This occurs if a plugin has a class for an optional dependency that is not installed.
                return exception.Types.Where(type => type != null);
            }
        }

        private static void Dispose(List<BepInConfigWrapper> settings)
        {
            foreach (var setting in settings) setting.Dispose();
            settings.Clear();
        }
    }
}
