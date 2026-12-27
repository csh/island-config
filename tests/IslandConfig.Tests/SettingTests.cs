using System;
using System.Globalization;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using IslandConfig.UI;
using UnityEngine;
using Xunit;

namespace IslandConfig.Tests;

public sealed class SettingTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("island-config").FullName;
    private readonly ConfigFile _config;

    public enum Speed { Slow, Fast, Quick = Fast }

    [Flags]
    public enum Sides { None, Left, Right }

    public SettingTests()
    {
        // ConfigFile reads this path one time, before the first use.
        typeof(Paths).GetProperty(nameof(Paths.BepInExConfigPath))!.SetValue(null, Path.Combine(_folder, "BepInEx.cfg"));
        _config = new ConfigFile(Path.Combine(_folder, "test.cfg"), false);
    }

    public void Dispose() => Directory.Delete(_folder, true);

    private ConfigEntry<T> Bind<T>(T value, AcceptableValueBase limits = null) =>
        _config.Bind("Section", "Key", value, new ConfigDescription("Text", limits));

    private static BepInConfigWrapper Wrap(ConfigEntryBase entry) => ConfigGenerator.Wrap(entry);

    [Fact]
    public void A_range_makes_a_slider()
    {
        Assert.IsType<IntSliderConfigItem>(Wrap(Bind(5, new AcceptableValueRange<int>(0, 10))));
    }

    [Fact]
    public void A_number_without_a_range_makes_a_text_field() => Assert.IsType<FloatTextInput>(Wrap(Bind(5f)));

    [Fact]
    public void A_list_of_values_makes_a_dropdown()
    {
        var item = Assert.IsType<DropdownConfigItem<string>>(Wrap(Bind("b", new AcceptableValueList<string>("a", "b"))));
        Assert.Equal(new[] { "a", "b" }, ((IDropdownDefinition)item).Labels);
        Assert.Equal(1, ((IDropdownDefinition)item).SelectedIndex);
    }

    [Fact]
    public void An_enum_makes_a_dropdown_without_duplicates()
    {
        var item = (IDropdownDefinition)Wrap(Bind(Speed.Fast));
        Assert.Equal(2, item.Labels.Count);
        Assert.Equal(1, item.SelectedIndex);
    }

    [Fact]
    public void An_enum_with_flags_accepts_more_than_one_name()
    {
        var entry = Bind(Sides.None);
        var item = Wrap(entry);
        Assert.True(((ITextSetting)item).TrySetText("Left, Right"));
        item.Commit();
        Assert.Equal(Sides.Left | Sides.Right, entry.Value);
    }

    [Fact]
    public void A_type_without_a_widget_uses_the_text_of_the_config_file()
    {
        var entry = Bind((ushort)7);
        var item = Wrap(entry);
        Assert.Equal("7", ((ITextSetting)item).Text);
        Assert.False(((ITextSetting)item).TrySetText("many"));
        Assert.True(((ITextSetting)item).TrySetText("9"));
        Assert.True(item.IsDirty);
        item.Commit();
        Assert.Equal(9, entry.Value);
    }

    [Fact]
    public void A_shortcut_has_its_own_widget() =>
        Assert.IsType<KeyboardShortcutConfigItem>(Wrap(Bind(new KeyboardShortcut(KeyCode.F6))));

    [Fact]
    public void An_empty_shortcut_stays_empty_after_a_reload()
    {
        var entry = Bind(new KeyboardShortcut(KeyCode.F6, KeyCode.LeftControl));
        var item = new KeyboardShortcutConfigItem(entry) { Value = KeyboardShortcut.Empty };
        item.Commit();
        Assert.Equal(KeyCode.None, entry.Value.MainKey);
        entry.SetSerializedValue(entry.GetSerializedValue());
        Assert.Equal(KeyCode.None, entry.Value.MainKey);
        Assert.False(item.IsDirty);
    }

    [Fact]
    public void Only_commit_changes_the_setting()
    {
        var entry = Bind(true);
        var item = new CheckboxConfigItem(entry) { Value = false };
        Assert.True(entry.Value);
        Assert.True(item.IsDirty);
        item.Commit();
        Assert.False(entry.Value);
        Assert.False(item.IsDirty);
    }

    [Fact]
    public void Cancel_restores_the_saved_value()
    {
        var item = new CheckboxConfigItem(Bind(true)) { Value = false };
        item.Cancel();
        Assert.True(item.Value);
        Assert.False(item.IsDirty);
    }

    [Fact]
    public void An_external_change_shows_only_without_a_pending_value()
    {
        var entry = Bind("a");
        var item = new TextConfigItem(entry);
        entry.Value = "b";
        Assert.Equal("b", item.Value);
        item.Value = "mine";
        entry.Value = "c";
        Assert.Equal("mine", item.Value);
        Assert.True(item.IsDirty);
    }

    [Fact]
    public void A_disposed_item_ignores_the_setting()
    {
        var entry = Bind("a");
        var item = new TextConfigItem(entry);
        item.Dispose();
        entry.Value = "b";
        Assert.Equal("a", item.Value);
    }

    [Theory]
    [InlineData("1.5", true, 1.5f)]
    [InlineData("1,5", false, 1f)]
    [InlineData("-", false, 1f)]
    [InlineData("", false, 1f)]
    public void Numbers_use_the_invariant_culture(string text, bool correct, float expected)
    {
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("de-DE");
        try
        {
            var item = new FloatTextInput(Bind(1f));
            Assert.Equal(correct, ((ITextSetting)item).TrySetText(text));
            Assert.Equal(expected, item.Value);
            item.Value = 2.5f;
            Assert.Equal("2.5", ((ITextSetting)item).Text);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void The_text_of_a_slider_stays_in_the_range()
    {
        var item = new IntSliderConfigItem(Bind(5, new AcceptableValueRange<int>(0, 10)));
        Assert.True(((ITextSetting)item).TrySetText("99"));
        Assert.Equal(10, item.Value);
    }

    [Theory]
    [InlineData(0.0699999f, 0.07f)]
    [InlineData(0.33333f, 0.333f)]
    [InlineData(5f, 0.995f)]
    [InlineData(-5f, 0.005f)]
    public void A_slider_moves_in_steps_and_reaches_both_ends(float position, float expected)
    {
        var item = new FloatSliderConfigItem(Bind(0.5f, new AcceptableValueRange<float>(0.005f, 0.995f)));
        item.FloatValue = position;
        Assert.Equal(expected, item.Value, 4);
    }

    [Fact]
    public void A_slider_handles_the_largest_range()
    {
        var item = new LongSliderConfigItem(Bind(0L, new AcceptableValueRange<long>(long.MinValue, long.MaxValue)));
        item.FloatValue = item.Max;
        Assert.Equal(long.MaxValue, item.Value);
        item.FloatValue = item.Max * 0.999999f;
        Assert.True(item.Value > 0);
    }

    [Fact]
    public void A_slider_without_a_range_is_only_a_text_field() =>
        Assert.False(new FloatSliderConfigItem(Bind(1f)).HasRange);

    [Theory]
    [InlineData("#FF8800", true, 0xFF)]
    [InlineData("#FF880080", true, 0x80)]
    [InlineData("FF8800", false, 0)]
    [InlineData("#XX8800", false, 0)]
    [InlineData(null, false, 0)]
    public void A_colour_text_needs_all_digits(string text, bool correct, byte alpha)
    {
        Assert.Equal(correct, ColorConfigItem.TryParse(text, out var color));
        if (!correct) return;
        Assert.Equal((0xFF, 0x88, 0x00, alpha), (color.r, color.g, color.b, color.a));
    }

    [Theory]
    [InlineData("", "A colour such as #FF8800.", true)]
    [InlineData("", "Format: #RRGGBB", true)]
    [InlineData("#FF8800", "", true)]
    [InlineData("", "The name of the player", false)]
    [InlineData("", "See issue #123456789", false)]
    public void A_text_setting_can_be_a_colour(string value, string description, bool expected)
    {
        var entry = _config.Bind("Section", "Colour", value, description);
        Assert.Equal(expected, new TextConfigItem(entry).IsColor);
    }

    [Fact]
    public void The_builder_keeps_the_custom_names()
    {
        var entry = Bind(true);
        var builder = new ConfigBuilder().WithCheckbox(entry, "Group", "Label", "Help");
        var item = builder.Configs[entry];
        Assert.Equal(("Group", "Label", "Help"), (item.Section, item.Name, item.Description));
    }
}
