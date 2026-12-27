using System;
using BepInEx.Configuration;

namespace IslandConfig.UI
{
    /// <summary>
    /// Shows a setting in the format of its config file. This class is for types that have no better widget,
    /// for example a vector.
    /// </summary>
    internal sealed class SerializedConfigItem : BepInConfigWrapper, ITextSetting
    {
        private readonly ConfigFile _configFile;

        public SerializedConfigItem(ConfigEntryBase configEntry) : base(configEntry)
        {
            _configFile = configEntry.ConfigFile;
            _configFile.SettingChanged += OnSettingChanged;
        }

        public string Text => TomlTypeConverter.ConvertToString(CurrentBoxedValue, ConfigEntry.SettingType);

        public bool TrySetText(string text)
        {
            try
            {
                CurrentBoxedValue = TomlTypeConverter.ConvertToValue(text, ConfigEntry.SettingType);
                return true;
            }
            catch (Exception)
            {
                // The converters of other mods can throw all types of exceptions for a wrong text.
                return false;
            }
        }

        public override void Dispose() => _configFile.SettingChanged -= OnSettingChanged;

        private void OnSettingChanged(object sender, SettingChangedEventArgs e)
        {
            if (e.ChangedSetting == ConfigEntry) AcceptSavedValue();
        }
    }
}
