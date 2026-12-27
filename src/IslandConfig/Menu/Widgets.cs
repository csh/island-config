using System;
using System.Collections.Generic;
using System.Linq;
using IslandConfig.UI;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace IslandConfig.Menu;

/// <summary>Makes copies of the menu widgets of the game, so that the panel keeps the style of the game.</summary>
internal static class Widgets
{
    public static T Clone<T>(T source, Transform parent, string name) where T : Component
    {
        var copy = Object.Instantiate(source, parent, false);
        copy.name = name;
        RemoveLocalization(copy.gameObject);
        return copy;
    }

    /// <summary>Makes a copy that stays inactive, so that no script of the copy runs before the setup is complete.</summary>
    public static GameObject CloneInactive(GameObject source, string name)
    {
        var wasActive = source.activeSelf;
        source.SetActive(false);
        var copy = Object.Instantiate(source, source.transform.parent, false);
        source.SetActive(wasActive);
        copy.name = name;
        RemoveLocalization(copy);
        // The source can already have the UI scale of the game. The copy applies that scale again.
        if (source.TryGetComponent<UIScaler>(out var scaler) && scaler.relativeScale != Vector3.zero)
        {
            copy.transform.localScale = scaler.relativeScale;
        }

        return copy;
    }

    /// <summary>The localization components would replace the new text with the original text.</summary>
    public static void RemoveLocalization(GameObject root)
    {
        foreach (var component in root.GetComponentsInChildren<I2.Loc.Localize>(true)) Object.DestroyImmediate(component);
        foreach (var component in root.GetComponentsInChildren<I2.Loc.LocalizeDropdown>(true)) Object.DestroyImmediate(component);
    }

    public static Transform Require(Transform root, string path)
    {
        var child = root.Find(path);
        return child ? child : throw new InvalidOperationException($"The game menu has no '{path}' below '{root.name}'.");
    }

    public static void SetText(Component root, string text)
    {
        var label = root.GetComponentInChildren<TMP_Text>(true);
        if (!label) return;
        label.richText = false;
        label.text = text;
    }

    /// <summary>Replaces the action of a copied button, but keeps its click sound.</summary>
    public static void SetAction(Button button, UnityAction action)
    {
        for (var i = 0; i < button.onClick.GetPersistentEventCount(); i++)
        {
            var method = button.onClick.GetPersistentMethodName(i);
            if (method is "PlaySoundByTag2D" or "Click") continue;
            button.onClick.SetPersistentListenerState(i, UnityEventCallState.Off);
        }

        button.onClick.AddListener(action);
    }

    /// <summary>Puts a widget at a point of its parent. The anchor is also the pivot.</summary>
    public static void Place(Component component, Vector2 anchor, Vector2 position, Vector2 size, float scale = 1f)
    {
        var rect = (RectTransform)component.transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        rect.localScale = Vector3.one * scale;
    }

    /// <summary>Lets a widget fill its parent, or the part of the parent between two horizontal anchors.</summary>
    public static void Fill(Component component, float left = 0f, float bottom = 0f, float right = 0f, float top = 0f,
        float from = 0f, float to = 1f)
    {
        var rect = (RectTransform)component.transform;
        rect.localScale = Vector3.one;
        rect.anchorMin = new Vector2(from, 0f);
        rect.anchorMax = new Vector2(to, 1f);
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, -top);
    }

    public static RectTransform CreateArea(Transform parent, string name)
    {
        var area = new GameObject(name, typeof(RectTransform)) { layer = parent.gameObject.layer };
        area.transform.SetParent(parent, false);
        return (RectTransform)area.transform;
    }

    public static Image CreateImage(Transform parent, string name, Image style = null)
    {
        var image = CreateArea(parent, name).gameObject.AddComponent<Image>();
        image.raycastTarget = false;
        if (!style) return image;
        image.sprite = style.sprite;
        image.type = style.type;
        image.material = style.material;
        image.color = style.color;
        image.pixelsPerUnitMultiplier = style.pixelsPerUnitMultiplier;
        return image;
    }

    public static TMP_Text CreateLabel(TMP_Text style, Transform parent, string name, string text, float size,
        TextAlignmentOptions alignment)
    {
        var label = Clone(style, parent, name);
        label.enableAutoSizing = false;
        label.fontSize = size;
        label.alignment = alignment;
        label.margin = Vector4.zero;
        label.enableWordWrapping = false;
        label.overflowMode = TextOverflowModes.Ellipsis;
        label.color = Color.white;
        label.raycastTarget = false;
        // Names and descriptions come from other mods.
        label.richText = false;
        label.text = text;
        return label;
    }

    /// <summary>The menus of the game have no text field, so this method makes one with the frame and the font of the game.</summary>
    public static TMP_InputField CreateInput(Image frame, TMP_Text style, Transform parent, string name, string placeholder)
    {
        var background = CreateImage(parent, name, frame);
        background.gameObject.SetActive(false);
        background.raycastTarget = true;

        var viewport = CreateArea(background.transform, "Text Area");
        viewport.gameObject.AddComponent<RectMask2D>();
        Fill(viewport, 8f, 2f, 8f, 2f);
        var text = CreateLabel(style, viewport, "Text", "", 14f, TextAlignmentOptions.MidlineLeft);
        text.overflowMode = TextOverflowModes.Overflow;
        Fill(text);
        var hint = CreateLabel(style, viewport, "Placeholder", placeholder, 14f, TextAlignmentOptions.MidlineLeft);
        hint.color = new Color(1f, 1f, 1f, 0.4f);
        Fill(hint);

        var input = background.gameObject.AddComponent<TMP_InputField>();
        input.targetGraphic = background;
        input.textViewport = viewport;
        input.textComponent = text;
        input.placeholder = hint;
        input.fontAsset = text.font;
        input.pointSize = 14f;
        input.richText = false;
        input.customCaretColor = true;
        input.caretColor = Color.white;
        input.selectionColor = new Color32(0x2A, 0x77, 0x97, 0xC0);
        background.gameObject.AddComponent<ViridianSelectable>();
        background.gameObject.SetActive(true);
        return input;
    }

    public static Toggle CreateToggle(Toggle source, Transform parent, string name)
    {
        var toggle = Clone(source, parent, name);
        toggle.onValueChanged = new Toggle.ToggleEvent();
        foreach (var label in toggle.GetComponentsInChildren<TMP_Text>(true)) Object.DestroyImmediate(label.gameObject);
        if (toggle.targetGraphic) Place(toggle.targetGraphic, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(20f, 20f), 1.1f);
        return toggle;
    }

    public static Slider CreateSlider(Slider source, Transform parent, string name, ISliderSetting setting)
    {
        var slider = Clone(source, parent, name);
        // The source slider sets the audio volume, so the copy needs new events.
        slider.onValueChanged = new Slider.SliderEvent();
        slider.wholeNumbers = false;
        // The order prevents a moment in which the minimum is larger than the maximum.
        slider.minValue = float.MinValue;
        slider.maxValue = setting.Max;
        slider.minValue = setting.Min;

        // The game uses this component to move a slider with the gamepad.
        var extension = slider.GetComponent<SliderExtension>();
        extension.onValueChanged = new UnityEvent<float>();
        extension.customLabels = new SliderExtension.ValueStringsDict();
        extension.incrementAmount = setting.Step;
        extension.appendLeft = extension.appendRight = SliderAppend.None;
        foreach (var label in slider.transform.Cast<Transform>().Where(child => child.GetComponent<TMP_Text>()).ToArray())
        {
            Object.DestroyImmediate(label.gameObject);
        }

        return slider;
    }

    public static TMP_Dropdown CreateDropdown(TMP_Dropdown source, Transform parent, string name, List<string> options)
    {
        var dropdown = Clone(source, parent, name);
        dropdown.onValueChanged = new TMP_Dropdown.DropdownEvent();
        foreach (var child in dropdown.transform.Cast<Transform>().ToArray())
        {
            // The game keeps the title of the setting in the dropdown.
            if (child.GetComponent<TMP_Text>() && child != dropdown.captionText.transform) Object.DestroyImmediate(child.gameObject);
        }

        dropdown.captionText.richText = dropdown.itemText.richText = false;
        dropdown.captionText.enableWordWrapping = dropdown.itemText.enableWordWrapping = false;
        dropdown.captionText.overflowMode = dropdown.itemText.overflowMode = TextOverflowModes.Ellipsis;
        dropdown.interactable = true;
        dropdown.ClearOptions();
        dropdown.AddOptions(options);
        return dropdown;
    }
}
