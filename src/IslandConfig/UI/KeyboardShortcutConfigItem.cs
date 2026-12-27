using BepInEx.Configuration;

namespace IslandConfig.UI
{
    /// <summary>A key, with optional modifier keys. The player presses the keys to change it.</summary>
    public class KeyboardShortcutConfigItem : BepInConfigWrapper<KeyboardShortcut>
    {
        public KeyboardShortcutConfigItem(ConfigEntry<KeyboardShortcut> configEntry) : base(configEntry)
        {
        }
    }
}
