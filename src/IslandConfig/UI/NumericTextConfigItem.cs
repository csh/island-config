using System;
using System.Globalization;
using BepInEx.Configuration;

namespace IslandConfig.UI
{
    public abstract class NumericTextConfigItem<T> : BepInConfigWrapper<T>, ITextSetting where T : IConvertible
    {
        protected NumericTextConfigItem(ConfigEntry<T> configEntry) : base(configEntry)
        {
        }

        string ITextSetting.Text => Convert.ToString(Value, CultureInfo.InvariantCulture);

        bool ITextSetting.TrySetText(string text)
        {
            if (!TryParse(text, out var value)) return false;
            var limits = ConfigEntry.Description?.AcceptableValues;
            Value = limits is null ? value : (T)limits.Clamp(value);
            return true;
        }

        public bool ValidateInput(string value) => TryParse(value, out _);

        private static bool TryParse(string text, out T value)
        {
            value = default;
            // The invariant culture reads a comma as a group separator, so "1,5" would become 15.
            if (string.IsNullOrWhiteSpace(text) || text.Contains(",")) return false;
            try
            {
                value = (T)Convert.ChangeType(text.Trim(), typeof(T), CultureInfo.InvariantCulture);
                return true;
            }
            catch (Exception exception) when (exception is FormatException or OverflowException)
            {
                return false;
            }
        }
    }

    public class FloatTextInput : NumericTextConfigItem<float>
    {
        public FloatTextInput(ConfigEntry<float> configEntry) : base(configEntry)
        {
        }
    }

    public class DoubleTextInput : NumericTextConfigItem<double>
    {
        public DoubleTextInput(ConfigEntry<double> configEntry) : base(configEntry)
        {
        }
    }

    public class DecimalTextInput : NumericTextConfigItem<decimal>
    {
        public DecimalTextInput(ConfigEntry<decimal> configEntry) : base(configEntry)
        {
        }
    }

    public class ByteTextInput : NumericTextConfigItem<byte>
    {
        public ByteTextInput(ConfigEntry<byte> configEntry) : base(configEntry)
        {
        }
    }

    public class ShortTextInput : NumericTextConfigItem<short>
    {
        public ShortTextInput(ConfigEntry<short> configEntry) : base(configEntry)
        {
        }
    }

    public class IntTextInput : NumericTextConfigItem<int>
    {
        public IntTextInput(ConfigEntry<int> configEntry) : base(configEntry)
        {
        }
    }

    public class LongTextInput : NumericTextConfigItem<long>
    {
        public LongTextInput(ConfigEntry<long> configEntry) : base(configEntry)
        {
        }
    }
}
