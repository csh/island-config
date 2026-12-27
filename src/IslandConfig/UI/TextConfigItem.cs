using System.Text.RegularExpressions;
using BepInEx.Configuration;

namespace IslandConfig.UI
{
    /// <summary>A setting that the player edits as text.</summary>
    internal interface ITextSetting
    {
        string Text { get; }

        /// <summary>Changes the pending value. Returns false if the text is not a correct value.</summary>
        bool TrySetText(string text);
    }

    public class TextConfigItem : BepInConfigWrapper<string>, ITextSetting
    {
        public TextConfigItem(ConfigEntry<string> configEntry) : base(configEntry)
        {
        }

        /// <summary>
        /// Many mods keep a colour as text. An empty value does not show this, so this also looks at the default
        /// value and at the description for an example such as #FF8800.
        /// </summary>
        internal bool IsColor =>
            ColorConfigItem.TryParse(Value, out _) ||
            ColorConfigItem.TryParse(ConfigEntry.DefaultValue as string, out _) ||
            Regex.IsMatch(ConfigEntry.Description?.Description ?? "", @"#(?:[0-9A-Fa-f]{6}|RRGGBB)(?:AA|[0-9A-Fa-f]{2})?\b", RegexOptions.IgnoreCase);

        string ITextSetting.Text => Value ?? "";

        bool ITextSetting.TrySetText(string text)
        {
            Value = text;
            return true;
        }
    }
}
