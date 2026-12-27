using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Configuration;
using IslandConfig.UI;
using UnityEngine;

namespace IslandConfig
{
    internal static class ConfigGenerator
    {
        internal static IEnumerable<BepInConfigWrapper> Generate(BepInPlugin plugin, ConfigFile config)
        {
            foreach (var pair in config)
            {
                BepInConfigWrapper wrapper;
                try
                {
                    wrapper = Wrap(pair.Value);
                }
                catch (Exception exception)
                {
                    // One wrong setting must not hide the other settings.
                    IslandConfigPlugin.Logger?.LogError($"Could not show the setting \"{pair.Key}\" of {plugin.Name}: {exception}");
                    continue;
                }

                if (wrapper is null)
                {
                    IslandConfigPlugin.Logger?.LogWarning(
                        $"The setting \"{pair.Key}\" of {plugin.Name} has the type {pair.Value.SettingType.FullName}, which is not supported.");
                    continue;
                }

                yield return wrapper;
            }
        }

        internal static BepInConfigWrapper Wrap(ConfigEntryBase entry)
        {
            foreach (var (_, providers) in IslandConfig.CustomConfigElements)
            {
                if (providers.TryGetValue(entry.SettingType, out var factory)) return factory(entry);
            }

            var type = entry.SettingType;
            if (type.IsEnum && !type.IsDefined(typeof(FlagsAttribute), false))
            {
                return Create(typeof(EnumDropdownConfigItem<>), entry);
            }

            if (HasConstraint(entry, typeof(AcceptableValueList<>))) return Create(typeof(DropdownConfigItem<>), entry);
            var ranged = HasConstraint(entry, typeof(AcceptableValueRange<>));
            return entry switch
            {
                ConfigEntry<bool> value => new CheckboxConfigItem(value),
                ConfigEntry<string> value => new TextConfigItem(value),
                ConfigEntry<Color> value => new ColorConfigItem(value),
                ConfigEntry<KeyboardShortcut> value => new KeyboardShortcutConfigItem(value),
                ConfigEntry<int> value => ranged ? new IntSliderConfigItem(value) : new IntTextInput(value),
                ConfigEntry<byte> value => ranged ? new ByteSliderConfigItem(value) : new ByteTextInput(value),
                ConfigEntry<long> value => ranged ? new LongSliderConfigItem(value) : new LongTextInput(value),
                ConfigEntry<short> value => ranged ? new ShortSliderConfigItem(value) : new ShortTextInput(value),
                ConfigEntry<float> value => ranged ? new FloatSliderConfigItem(value) : new FloatTextInput(value),
                ConfigEntry<double> value => ranged ? new DoubleSliderConfigItem(value) : new DoubleTextInput(value),
                ConfigEntry<decimal> value => ranged ? new DecimalSliderConfigItem(value) : new DecimalTextInput(value),
                _ => TomlTypeConverter.CanConvert(type) ? new SerializedConfigItem(entry) : null
            };
        }

        private static bool HasConstraint(ConfigEntryBase entry, Type constraint)
        {
            for (var type = entry.Description?.AcceptableValues?.GetType(); type != null; type = type.BaseType)
            {
                if (type.IsGenericType && type.GetGenericTypeDefinition() == constraint) return true;
            }

            return false;
        }

        private static BepInConfigWrapper Create(Type item, ConfigEntryBase entry) =>
            (BepInConfigWrapper)Activator.CreateInstance(item.MakeGenericType(entry.SettingType), entry);
    }
}
