using System.Globalization;
using BepInEx.Configuration;
using UnityEngine;

namespace IslandConfig.UI
{
    /// <summary>A colour that the player edits as a hexadecimal text, for example #FF8800.</summary>
    public class ColorConfigItem : BepInConfigWrapper<Color>, ITextSetting
    {
        public ColorConfigItem(ConfigEntry<Color> configEntry) : base(configEntry)
        {
        }

        string ITextSetting.Text => "#" + TomlTypeConverter.ConvertToString(Value, typeof(Color));

        bool ITextSetting.TrySetText(string text)
        {
            if (!TryParse(text.StartsWith("#") ? text : "#" + text, out var color)) return false;
            Value = color;
            return true;
        }

        /// <summary>Reads #RRGGBB or #RRGGBBAA.</summary>
        internal static bool TryParse(string text, out Color32 color)
        {
            color = default;
            if (text is null || text.Length is not (7 or 9) || text[0] != '#') return false;
            if (!uint.TryParse(text.Substring(1), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var hex)) return false;
            if (text.Length == 7) hex = (hex << 8) | 0xFF;
            color = new Color32((byte)(hex >> 24), (byte)(hex >> 16), (byte)(hex >> 8), (byte)hex);
            return true;
        }
    }
}
