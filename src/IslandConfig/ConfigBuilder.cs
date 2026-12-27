using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using IslandConfig.UI;

namespace IslandConfig
{
    public class ConfigBuilder
    {
        internal readonly IDictionary<ConfigEntryBase, BepInConfigWrapper> Configs =
            new Dictionary<ConfigEntryBase, BepInConfigWrapper>();

        public ConfigBuilder WithCheckbox(ConfigEntry<bool> configEntry, string section = null, string label = null,
            string description = null)
        {
            return Add(configEntry, new CheckboxConfigItem(configEntry), section, label, description);
        }

        public ConfigBuilder WithDropdown<T>(ConfigEntry<T> configEntry, string section = null, string label = null,
            string description = null) where T : IEquatable<T>
        {
            return Add(configEntry, new DropdownConfigItem<T>(configEntry), section, label, description);
        }
        
        public ConfigBuilder WithEnumDropdown<T>(ConfigEntry<T> configEntry, string section = null, string label = null,
            string description = null) where T : Enum
        {
            return Add(configEntry, new EnumDropdownConfigItem<T>(configEntry), section, label, description);
        }

        public ConfigBuilder WithTextInput(ConfigEntry<string> configEntry, string section = null, string label = null,
            string description = null)
        {
            return Add(configEntry, new TextConfigItem(configEntry), section, label, description);
        }

        /// <summary>Shows a text field for a hexadecimal colour and a preview of that colour.</summary>
        public ConfigBuilder WithColor(ConfigEntry<UnityEngine.Color> configEntry, string section = null, string label = null,
            string description = null)
        {
            return Add(configEntry, new ColorConfigItem(configEntry), section, label, description);
        }

        /// <summary>Shows a button that records the keys that the player presses.</summary>
        public ConfigBuilder WithKeyboardShortcut(ConfigEntry<KeyboardShortcut> configEntry, string section = null, string label = null,
            string description = null)
        {
            return Add(configEntry, new KeyboardShortcutConfigItem(configEntry), section, label, description);
        }

        #region Numeric text inputs

        public ConfigBuilder WithNumericInput(ConfigEntry<byte> configEntry, string section = null, string label = null,
            string description = null)
        {
            return Add(configEntry, new ByteTextInput(configEntry), section, label, description);
        }

        public ConfigBuilder WithNumericInput(ConfigEntry<short> configEntry, string section = null, string label = null,
            string description = null)
        {
            return Add(configEntry, new ShortTextInput(configEntry), section, label, description);
        }

        public ConfigBuilder WithNumericInput(ConfigEntry<int> configEntry, string section = null, string label = null,
            string description = null)
        {
            return Add(configEntry, new IntTextInput(configEntry), section, label, description);
        }

        public ConfigBuilder WithNumericInput(ConfigEntry<long> configEntry, string section = null, string label = null,
            string description = null)
        {
            return Add(configEntry, new LongTextInput(configEntry), section, label, description);
        }

        public ConfigBuilder WithNumericInput(ConfigEntry<float> configEntry, string section = null, string label = null,
            string description = null)
        {
            return Add(configEntry, new FloatTextInput(configEntry), section, label, description);
        }

        public ConfigBuilder WithNumericInput(ConfigEntry<double> configEntry, string section = null, string label = null,
            string description = null)
        {
            return Add(configEntry, new DoubleTextInput(configEntry), section, label, description);
        }

        public ConfigBuilder WithNumericInput(ConfigEntry<decimal> configEntry, string section = null, string label = null,
            string description = null)
        {
            return Add(configEntry, new DecimalTextInput(configEntry), section, label, description);
        }

        #endregion

        #region Numeric sliders

        public ConfigBuilder WithSlider(ConfigEntry<byte> configEntry, string section = null, string label = null,
            string description = null)
        {
            return Add(configEntry, new ByteSliderConfigItem(configEntry), section, label, description);
        }

        public ConfigBuilder WithSlider(ConfigEntry<short> configEntry, string section = null, string label = null,
            string description = null)
        {
            return Add(configEntry, new ShortSliderConfigItem(configEntry), section, label, description);
        }

        public ConfigBuilder WithSlider(ConfigEntry<int> configEntry, string section = null, string label = null,
            string description = null)
        {
            return Add(configEntry, new IntSliderConfigItem(configEntry), section, label, description);
        }

        public ConfigBuilder WithSlider(ConfigEntry<long> configEntry, string section = null, string label = null,
            string description = null)
        {
            return Add(configEntry, new LongSliderConfigItem(configEntry), section, label, description);
        }

        public ConfigBuilder WithSlider(ConfigEntry<float> configEntry, string section = null, string label = null,
            string description = null)
        {
            return Add(configEntry, new FloatSliderConfigItem(configEntry), section, label, description);
        }

        public ConfigBuilder WithSlider(ConfigEntry<double> configEntry, string section = null, string label = null,
            string description = null)
        {
            return Add(configEntry, new DoubleSliderConfigItem(configEntry), section, label, description);
        }

        public ConfigBuilder WithSlider(ConfigEntry<decimal> configEntry, string section = null, string label = null,
            string description = null)
        {
            return Add(configEntry, new DecimalSliderConfigItem(configEntry), section, label, description);
        }

        #endregion

        private ConfigBuilder Add(ConfigEntryBase configEntry, BepInConfigWrapper wrapper, string section, string label,
            string description)
        {
            if (!string.IsNullOrEmpty(section)) wrapper.Section = section;
            if (!string.IsNullOrEmpty(label)) wrapper.Name = label;
            if (!string.IsNullOrEmpty(description)) wrapper.Description = description;
            if (Configs.TryGetValue(configEntry, out var previous)) previous.Dispose();
            Configs[configEntry] = wrapper;
            return this;
        }
    }
}
