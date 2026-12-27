using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using IslandConfig.Menu;

namespace IslandConfig
{
    internal static class IslandConfigPluginInfo
    {
        public const string Guid = "com.smrkn.island-config";
        public const string Name = "IslandConfig";
        public const string Version = "0.2.0";
    }

    [BepInPlugin(IslandConfigPluginInfo.Guid, IslandConfigPluginInfo.Name, IslandConfigPluginInfo.Version)]
    internal class IslandConfigPlugin : BaseUnityPlugin
    {
        internal new static ManualLogSource Logger;

        private Harmony _harmony;

        private void Awake()
        {
            Logger = base.Logger;
            PluginConfig.Init(Config);
            _harmony = new Harmony(IslandConfigPluginInfo.Guid);
            _harmony.PatchAll(typeof(ModSettingsPanel.PauseMenuPatches));
            _harmony.PatchAll(typeof(ShortcutBlock));
        }

        private void LateUpdate()
        {
            MenuButton.Tick();
            ModSettingsPanel.Tick();
        }

        private void OnDestroy()
        {
            // ScriptEngine loads a new copy of the plugin, so the old copy must not leave objects in the menu.
            ModSettingsPanel.Destroy();
            MenuButton.Remove();
            _harmony?.UnpatchSelf();
            IslandConfig.Unregister(typeof(IslandConfigPlugin).Assembly);
        }
    }
}
