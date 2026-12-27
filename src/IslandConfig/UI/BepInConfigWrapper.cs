using System;
using System.Text;
using BepInEx.Configuration;

namespace IslandConfig.UI
{
    /// <summary>
    /// Holds the pending value of one setting. The setting itself changes only when the player saves.
    /// </summary>
    public abstract class BepInConfigWrapper : IDisposable
    {
        private object _pendingValue;
        private object _savedValue;
        private string _customName;
        private string _customSection;
        private string _customDescription;

        internal BepInConfigWrapper(ConfigEntryBase configEntry)
        {
            ConfigEntry = configEntry ?? throw new ArgumentNullException(nameof(configEntry));
            _pendingValue = _savedValue = configEntry.BoxedValue;
        }

        /// <summary>Tells the menu that the pending value or the saved value is different now.</summary>
        internal event Action Changed;

        protected ConfigEntryBase ConfigEntry { get; }

        protected object CurrentBoxedValue
        {
            get => _pendingValue;
            set
            {
                if (Equals(_pendingValue, value)) return;
                _pendingValue = value;
                Changed?.Invoke();
            }
        }

        internal string Name
        {
            get => _customName ?? ConfigEntry.Definition.Key;
            set => _customName = value;
        }

        internal string Section
        {
            get => _customSection ?? ConfigEntry.Definition.Section;
            set => _customSection = value;
        }

        internal string Description
        {
            get
            {
                var description = _customDescription ?? ConfigEntry.Description?.Description;
                var builder = new StringBuilder(string.IsNullOrEmpty(description)
                    ? "No description provided."
                    : description.Trim());

                var acceptable = ConfigEntry.Description?.AcceptableValues?.ToDescriptionString();
                if (!string.IsNullOrEmpty(acceptable))
                {
                    // BepInEx writes this text as a comment for the config file.
                    builder.AppendLine().Append(acceptable.TrimStart('#', ' '));
                }

                return builder.ToString();
            }
            set => _customDescription = value;
        }

        internal bool IsDirty => !Equals(CurrentBoxedValue, ConfigEntry.BoxedValue);

        internal bool IsDefault => Equals(CurrentBoxedValue, ConfigEntry.DefaultValue);

        internal void Commit()
        {
            if (!IsDirty) return;
            try
            {
                ConfigEntry.BoxedValue = CurrentBoxedValue;
            }
            finally
            {
                // BepInEx can clamp the value. An error in the handler of a mod can also stop our own handler.
                _savedValue = ConfigEntry.BoxedValue;
                _pendingValue = _savedValue;
                Changed?.Invoke();
            }
        }

        internal void Cancel() => CurrentBoxedValue = ConfigEntry.BoxedValue;

        internal void SetToDefault() => CurrentBoxedValue = ConfigEntry.DefaultValue;

        /// <summary>Another mod changed the setting. A pending change of the player stays.</summary>
        private protected void AcceptSavedValue()
        {
            var edited = !Equals(_pendingValue, _savedValue);
            _savedValue = ConfigEntry.BoxedValue;
            if (!edited) _pendingValue = _savedValue;
            Changed?.Invoke();
        }

        public abstract void Dispose();
    }

    public abstract class BepInConfigWrapper<T> : BepInConfigWrapper, IGenericConfigurable
    {
        private bool _disposed;

        protected BepInConfigWrapper(ConfigEntry<T> configEntry) : base(configEntry)
        {
            configEntry.SettingChanged += OnSettingChanged;
        }

        internal new ConfigEntry<T> ConfigEntry => (ConfigEntry<T>)base.ConfigEntry;

        internal T Value
        {
            get => (T)CurrentBoxedValue;
            set => CurrentBoxedValue = value;
        }

        private void OnSettingChanged(object sender, EventArgs e) => AcceptSavedValue();

        string IGenericConfigurable.Name => Name;
        string IGenericConfigurable.Section => Section;
        string IGenericConfigurable.Description => Description;

        event System.EventHandler IGenericConfigurable.SettingChanged
        {
            add => ConfigEntry.SettingChanged += value;
            remove => ConfigEntry.SettingChanged -= value;
        }

        void IGenericConfigurable.ResetToDefault() => SetToDefault();

        public override void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            ConfigEntry.SettingChanged -= OnSettingChanged;
            GC.SuppressFinalize(this);
        }
    }

    public interface IGenericConfigurable
    {
        string Name { get; }
        string Section { get; }
        string Description { get; }
        event System.EventHandler SettingChanged;
        void ResetToDefault();
    }
}
