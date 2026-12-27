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

        string ITextSetting.Text => Value ?? "";

        bool ITextSetting.TrySetText(string text)
        {
            Value = text;
            return true;
        }
    }
}
