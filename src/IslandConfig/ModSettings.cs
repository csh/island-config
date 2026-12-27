using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx;
using IslandConfig.UI;

namespace IslandConfig
{
    /// <summary>The settings of one mod, for the time that the menu is open.</summary>
    internal sealed class ModSettings
    {
        private readonly bool _ownsSettings;

        public ModSettings(BepInPlugin plugin, List<BepInConfigWrapper> settings, bool ownsSettings)
        {
            Guid = plugin.GUID;
            Name = plugin.Name;
            Settings = settings;
            _ownsSettings = ownsSettings;
        }

        public string Guid { get; }
        public string Name { get; }
        public IReadOnlyList<BepInConfigWrapper> Settings { get; }
        public bool IsDirty => Settings.Any(setting => setting.IsDirty);

        public void Save()
        {
            foreach (var setting in Settings)
            {
                try
                {
                    setting.Commit();
                }
                catch (Exception exception)
                {
                    IslandConfigPlugin.Logger?.LogError($"{Name} could not accept the new value of \"{setting.Name}\": {exception}");
                }
            }
        }

        public void Revert()
        {
            foreach (var setting in Settings) setting.Cancel();
        }

        /// <summary>Drops the pending values, and the settings that exist only for this window.</summary>
        public void Release()
        {
            Revert();
            if (!_ownsSettings) return;
            foreach (var setting in Settings) setting.Dispose();
        }
    }
}
