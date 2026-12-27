using System;
using System.Globalization;
using BepInEx.Configuration;

namespace IslandConfig.UI
{
    internal interface ISliderSetting : ITextSetting
    {
        /// <summary>A setting without a range has no useful slider, so the menu shows only the text field.</summary>
        bool HasRange { get; }

        bool IsWholeNumberType { get; }
        float Min { get; }
        float Max { get; }

        /// <summary>The distance between two slider positions. The text field accepts the values between them.</summary>
        float Step { get; }

        float FloatValue { get; set; }
    }

    public abstract class NumericSliderConfigItem<T> : NumericTextConfigItem<T>, ISliderSetting where T : IComparable, IConvertible
    {
        private readonly double _min;
        private readonly double _max;
        private readonly double _step;

        protected NumericSliderConfigItem(ConfigEntry<T> configEntry, bool isWholeNumberType) : base(configEntry)
        {
            IsWholeNumberType = isWholeNumberType;
            switch (configEntry.Description?.AcceptableValues)
            {
                case AcceptableValueRange<T> range:
                    HasRange = true;
                    _min = Convert.ToDouble(range.MinValue, CultureInfo.InvariantCulture);
                    _max = Convert.ToDouble(range.MaxValue, CultureInfo.InvariantCulture);
                    _step = Math.Pow(10, Math.Floor(Math.Log10((_max - _min) / (isWholeNumberType ? 500 : 100))));
                    if (isWholeNumberType) _step = Math.Max(1, _step);
                    break;
                case null:
                    break;
                default:
                    throw new ArgumentException(
                        $"{configEntry.Definition.Key} has incorrect constraint type, expected {nameof(AcceptableValueRange<T>)}",
                        nameof(configEntry));
            }
        }

        public bool HasRange { get; }
        public bool IsWholeNumberType { get; }
        public float Min => (float)_min;
        public float Max => (float)_max;
        float ISliderSetting.Step => (float)_step;

        public float FloatValue
        {
            get => Convert.ToSingle(CurrentBoxedValue, CultureInfo.InvariantCulture);
            set
            {
                if (!HasRange) return;
                // The minimum and the maximum are correct positions, also if they are not a multiple of the step.
                if (value <= Min)
                {
                    Value = ((AcceptableValueRange<T>)ConfigEntry.Description.AcceptableValues).MinValue;
                    return;
                }

                if (value >= Max)
                {
                    Value = ((AcceptableValueRange<T>)ConfigEntry.Description.AcceptableValues).MaxValue;
                    return;
                }

                var digits = Math.Clamp((int)-Math.Round(Math.Log10(_step)), 0, 15);
                var rounded = Math.Round(Math.Round(value / _step) * _step, digits);
                Value = (T)Convert.ChangeType(Math.Clamp(rounded, _min, _max), typeof(T), CultureInfo.InvariantCulture);
            }
        }
    }

    public class FloatSliderConfigItem : NumericSliderConfigItem<float>
    {
        public FloatSliderConfigItem(ConfigEntry<float> configEntry) : base(configEntry, false)
        {
        }
    }

    public class DoubleSliderConfigItem : NumericSliderConfigItem<double>
    {
        public DoubleSliderConfigItem(ConfigEntry<double> configEntry) : base(configEntry, false)
        {
        }
    }

    public class DecimalSliderConfigItem : NumericSliderConfigItem<decimal>
    {
        public DecimalSliderConfigItem(ConfigEntry<decimal> configEntry) : base(configEntry, false)
        {
        }
    }

    public class ByteSliderConfigItem : NumericSliderConfigItem<byte>
    {
        public ByteSliderConfigItem(ConfigEntry<byte> configEntry) : base(configEntry, true)
        {
        }
    }

    public class ShortSliderConfigItem : NumericSliderConfigItem<short>
    {
        public ShortSliderConfigItem(ConfigEntry<short> configEntry) : base(configEntry, true)
        {
        }
    }

    public class IntSliderConfigItem : NumericSliderConfigItem<int>
    {
        public IntSliderConfigItem(ConfigEntry<int> configEntry) : base(configEntry, true)
        {
        }
    }

    public class LongSliderConfigItem : NumericSliderConfigItem<long>
    {
        public LongSliderConfigItem(ConfigEntry<long> configEntry) : base(configEntry, true)
        {
        }
    }
}
