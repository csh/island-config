using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using IslandConfig.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace IslandConfig.Menu;

/// <summary>One line of the settings list: a label, the widgets for the value and a reset button.</summary>
internal sealed class SettingRow : MonoBehaviour, IPointerEnterHandler
{
    private const float Height = 32f;
    private const float HintHeight = 20f;
    private const float LabelShare = 0.44f;
    private const float ValueWidth = 320f;
    private const float NumberWidth = 80f;
    private static readonly Color HintColor = new Color32(0xB4, 0xAA, 0x95, 0xFF);
    private static readonly Color UnsetColor = new(0f, 0f, 0f, 0.5f);
    private static readonly Color32 ErrorColor = new(0xFF, 0x7A, 0x5C, 0xFF);

    /// <summary>The row that waits for a key. Only one row can do this.</summary>
    private static SettingRow _recording;

    private readonly List<KeyCode> _heldKeys = new();
    private BepInConfigWrapper _setting;
    private Action<BepInConfigWrapper> _onHover;
    private Action _refresh;
    private TMP_Text _label;
    private LayoutElement _layout;
    private TMP_Text _shortcutText;
    private TMP_Text _shortcutHint;
    private Button _reset;

    private static int _recordingEndFrame = -10;

    public static bool IsRecording => _recording;

    /// <summary>The key that ends the recording is still active in that frame, so the block ends one frame later.</summary>
    public static bool BlocksShortcuts => _recording || Time.frameCount - _recordingEndFrame <= 1;

    public static void Create(Transform list, Templates templates, BepInConfigWrapper setting, Action<BepInConfigWrapper> onHover)
    {
        var area = Widgets.CreateArea(list, setting.Name);
        area.gameObject.SetActive(false);
        var layout = area.gameObject.AddComponent<LayoutElement>();
        layout.preferredHeight = Height;
        // An invisible image receives the pointer between the widgets.
        var hover = area.gameObject.AddComponent<Image>();
        hover.color = Color.clear;

        var row = area.gameObject.AddComponent<SettingRow>();
        row._setting = setting;
        row._layout = layout;
        row._onHover = onHover;
        row.Build(templates);
        setting.Changed += row.Refresh;
        area.gameObject.SetActive(true);
        row.Refresh();
    }

    public static void StopRecording()
    {
        var row = _recording;
        if (row) _recordingEndFrame = Time.frameCount;
        _recording = null;
        if (row) row.Refresh();
    }

    public void OnPointerEnter(PointerEventData eventData) => _onHover(_setting);

    private void OnDisable()
    {
        if (_recording == this) _recording = null;
    }

    private void OnDestroy()
    {
        if (_setting != null) _setting.Changed -= Refresh;
    }

    private void Refresh()
    {
        _refresh?.Invoke();
        _reset.gameObject.SetActive(!_setting.IsDefault);
        _label.text = _setting.IsDirty ? _setting.Name + " *" : _setting.Name;
    }

    private void Build(Templates templates)
    {
        // The row can become higher to show a hint, but the widgets stay in the first line.
        var line = Widgets.CreateArea(transform, "Line");
        Widgets.Fill(line);
        line.anchorMin = new Vector2(0f, 1f);
        line.offsetMin = new Vector2(0f, -Height);

        _label = Widgets.CreateLabel(templates.Text, line, "Label", _setting.Name, 15f, TextAlignmentOptions.MidlineLeft);
        Widgets.Fill(_label, left: 10f, right: 8f, to: LabelShare);
        var area = Widgets.CreateArea(line, "Value");
        Widgets.Fill(area, right: 66f, from: LabelShare);

        _reset = Widgets.Clone(templates.Button, line, "Reset Button");
        Widgets.Place(_reset, new Vector2(1f, 0.5f), new Vector2(-6f, 0f), new Vector2(54f, 24f));
        _reset.GetComponentInChildren<TMP_Text>(true).fontSize = 13f;
        Widgets.SetText(_reset, "Reset");
        Widgets.SetAction(_reset, _setting.SetToDefault);

        switch (_setting)
        {
            case CheckboxConfigItem item:
                BuildToggle(templates, area, item);
                break;
            case IDropdownDefinition item:
                BuildDropdown(templates, area, item);
                break;
            case KeyboardShortcutConfigItem item:
                BuildShortcut(templates, area, item);
                break;
            case ISliderSetting { HasRange: true } item:
                BuildSlider(templates, area, item);
                BuildText(templates, area, item, NumberWidth);
                break;
            case ITextSetting item:
                BuildText(templates, area, item, ValueWidth);
                break;
            default:
                var note = Widgets.CreateLabel(templates.Text, area, "Note", "Edit this setting in the config file", 13f,
                    TextAlignmentOptions.MidlineLeft);
                Widgets.Fill(note);
                break;
        }
    }

    private void BuildToggle(Templates templates, Transform area, CheckboxConfigItem item)
    {
        var toggle = Widgets.CreateToggle(templates.Toggle, area, "Toggle");
        Widgets.Place(toggle, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(24f, 24f));
        toggle.onValueChanged.AddListener(value => item.Value = value);
        _refresh = () => toggle.SetIsOnWithoutNotify(item.Value);
    }

    private void BuildDropdown(Templates templates, Transform area, IDropdownDefinition item)
    {
        var dropdown = Widgets.CreateDropdown(templates.Dropdown, area, "Dropdown", item.Labels);
        Widgets.Place(dropdown, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(ValueWidth, 28f));
        dropdown.captionText.fontSize = 15f;
        var arrow = dropdown.captionText.transform.Find("Dropdown Arrow");
        if (arrow) Widgets.Place(arrow, new Vector2(1f, 0.5f), new Vector2(0f, -1f), new Vector2(100f, 100f), 0.16f);
        dropdown.onValueChanged.AddListener(index => item.SelectedIndex = index);
        _refresh = () =>
        {
            dropdown.SetValueWithoutNotify(item.SelectedIndex);
            // The config file can contain a value that is not in the list.
            if (item.SelectedIndex < 0) dropdown.captionText.text = "-";
        };
    }

    private void BuildSlider(Templates templates, Transform area, ISliderSetting item)
    {
        var slider = Widgets.CreateSlider(templates.Slider, area, "Slider", item);
        Widgets.Place(slider, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(ValueWidth - NumberWidth - 12f, 20f));
        slider.onValueChanged.AddListener(value => item.FloatValue = value);
        _refresh += () => slider.SetValueWithoutNotify(item.FloatValue);
    }

    private void BuildText(Templates templates, Transform area, ITextSetting item, float width)
    {
        var isColor = item is ColorConfigItem or TextConfigItem { IsColor: true };
        var input = Widgets.CreateInput(templates.InputFrame, templates.Text, area, "Text Field", isColor ? "Not set (#RRGGBB)" : "");
        Widgets.Place(input, new Vector2(0f, 0.5f), new Vector2(ValueWidth - width, 0f), new Vector2(width, 28f));
        var swatch = Widgets.CreateImage(area, "Preview", templates.Swatch);
        Widgets.Place(swatch, new Vector2(0f, 0.5f), new Vector2(ValueWidth + 8f, 0f), new Vector2(28f, 24f));

        input.onValueChanged.AddListener(text =>
        {
            var correct = item.TrySetText(text);
            input.textComponent.color = correct ? Color.white : ScreenColors.ForUi(ErrorColor);
        });
        // This also removes a wrong text, so the field always shows the value that Save writes.
        input.onEndEdit.AddListener(_ => ShowText());
        _refresh += () =>
        {
            if (!input.isFocused) ShowText();
            ShowSwatch();
        };

        void ShowText()
        {
            input.SetTextWithoutNotify(item.Text);
            input.textComponent.color = Color.white;
        }

        void ShowSwatch()
        {
            var hasColor = ColorConfigItem.TryParse(item.Text, out var color);
            swatch.gameObject.SetActive(isColor || hasColor);
            swatch.color = hasColor ? ScreenColors.ForUi(color) : UnsetColor;
        }
    }

    private void BuildShortcut(Templates templates, Transform area, KeyboardShortcutConfigItem item)
    {
        var button = Widgets.Clone(templates.Button, area, "Shortcut Button");
        Widgets.Place(button, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(ValueWidth, 28f));
        _shortcutText = button.GetComponentInChildren<TMP_Text>(true);
        _shortcutText.enableWordWrapping = false;
        _shortcutText.enableAutoSizing = true;
        _shortcutText.fontSizeMin = 9f;
        _shortcutText.fontSizeMax = 15f;
        Widgets.SetAction(button, () =>
        {
            StopRecording();
            _heldKeys.Clear();
            _recording = this;
            Refresh();
        });
        _shortcutHint = Widgets.CreateLabel(templates.Text, transform, "Hint", "Esc: cancel    Backspace: remove", 12f,
            TextAlignmentOptions.Top);
        _shortcutHint.color = HintColor;
        Widgets.Fill(_shortcutHint, from: LabelShare, to: LabelShare);
        _shortcutHint.rectTransform.anchorMax = new Vector2(LabelShare, 0f);
        _shortcutHint.rectTransform.offsetMax = new Vector2(ValueWidth, HintHeight);

        _refresh = () =>
        {
            ShowHint(_recording == this);
            _shortcutText.text = _recording == this ? "Press the keys..."
                : item.Value.MainKey == KeyCode.None ? "Not set"
                : string.Join(" + ", item.Value.Modifiers.Append(item.Value.MainKey));
        };
    }

    private void ShowHint(bool show)
    {
        if (_shortcutHint.gameObject.activeSelf == show) return;
        _shortcutHint.gameObject.SetActive(show);
        _layout.preferredHeight = show ? Height + HintHeight : Height;
        if (!show) return;

        // The hint of the last visible row would be below the edge of the list.
        var list = GetComponentInParent<ScrollRect>();
        if (!list) return;
        LayoutRebuilder.ForceRebuildLayoutImmediate(list.content);
        var row = (RectTransform)transform;
        var bottom = list.viewport.InverseTransformPoint(row.TransformPoint(0f, row.rect.yMin, 0f)).y;
        var hidden = list.viewport.rect.yMin - bottom;
        if (hidden > 0f) list.content.anchoredPosition += new Vector2(0f, hidden);
    }

    private void Update()
    {
        if (_recording != this) return;
        if (UnityInput.Current.GetKeyDown(KeyCode.Backspace))
        {
            ((KeyboardShortcutConfigItem)_setting).Value = KeyboardShortcut.Empty;
            StopRecording();
            return;
        }

        foreach (var key in UnityInput.Current.SupportedKeyCodes)
        {
            // Escape cancels the recording. The left mouse button operates the menu.
            if (key is KeyCode.None or KeyCode.Escape or KeyCode.Mouse0) continue;
            if (UnityInput.Current.GetKeyDown(key) && !_heldKeys.Contains(key)) _heldKeys.Add(key);
            if (_heldKeys.Count == 0 || !UnityInput.Current.GetKeyUp(key) || !_heldKeys.Contains(key)) continue;

            // The last key is the main key. The keys that the player held before it are the modifiers.
            var main = _heldKeys[_heldKeys.Count - 1];
            ((KeyboardShortcutConfigItem)_setting).Value =
                new KeyboardShortcut(main, _heldKeys.Take(_heldKeys.Count - 1).ToArray());
            StopRecording();
            return;
        }
    }
}
