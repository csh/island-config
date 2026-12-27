using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BepInEx.Configuration;

namespace IslandConfig.UI
{
    public interface IDropdownDefinition : IGenericConfigurable
    {
        int SelectedIndex { get; set; }
        List<string> Labels { get; }
    }

    public class DropdownBaseItem<T> : BepInConfigWrapper<T>, IDropdownDefinition
    {
        protected readonly List<string> Labels;
        protected readonly List<T> Options;

        protected DropdownBaseItem(ConfigEntry<T> configEntry) : base(configEntry)
        {
            Labels = new List<string>();
            Options = new List<T>();
        }

        int IDropdownDefinition.SelectedIndex
        {
            get => Options.IndexOf(Value);
            set
            {
                if (value < 0 || value >= Options.Count) return;
                Value = Options[value];
            }
        }

        List<string> IDropdownDefinition.Labels => Labels;
    }

    public class EnumDropdownConfigItem<T> : DropdownBaseItem<T> where T : Enum
    {
        public EnumDropdownConfigItem(ConfigEntry<T> configEntry) : base(configEntry)
        {
            // Two names can have the same value.
            Options.AddRange(Enum.GetValues(typeof(T)).Cast<T>().Distinct()
                .Where(option => configEntry.Description?.AcceptableValues?.IsValid(option) ?? true));
            Labels.AddRange(Options.Select(option => option.ToString()));
        }
    }

    public class DropdownConfigItem<T> : DropdownBaseItem<T> where T : IEquatable<T>
    {
        public DropdownConfigItem(ConfigEntry<T> configEntry) : base(configEntry)
        {
            if (configEntry.Description?.AcceptableValues is not AcceptableValueList<T> list)
            {
                throw new ArgumentException($"Dropdown for \"{Section}/{Name}\" entry requires {nameof(AcceptableValueList<T>)}", nameof(configEntry));
            }

            Options.AddRange(list.AcceptableValues);
            Labels.AddRange(Options.Select(option => Convert.ToString(option, CultureInfo.InvariantCulture)));
        }
    }
}
