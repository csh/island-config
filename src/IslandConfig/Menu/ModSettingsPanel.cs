using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using IslandConfig.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace IslandConfig.Menu;

/// <summary>
/// The Mod Settings window: a list of mods with a search field on the left, the settings of one mod on the right.
/// It is a copy of the Multiplayer Settings panel of the game.
/// </summary>
internal sealed class ModSettingsPanel
{
    private const float BodyWidth = 1100f;
    private const float BodyHeight = 520f;
    private const float ListWidth = 240f;
    private const float InfoHeight = 74f;
    private const string Hint = "Point to a setting to see its description.";
    private static readonly Color HeaderColor = new Color32(0xB4, 0xAA, 0x95, 0xFF);

    private static ModSettingsPanel _current;
    private static string _selectedGuid = IslandConfigPluginInfo.Guid;

    private readonly PauseMenu _menu;
    private readonly GameObject _root;
    private readonly Templates _templates;
    private readonly Dictionary<ModSettings, Button> _modButtons = new();
    private List<ModSettings> _mods = new();
    private ModSettings _selected;
    private TMP_InputField _search;
    private ScrollRect _modList;
    private ScrollRect _settingList;
    private TMP_Text _infoTitle;
    private TMP_Text _infoText;
    private TMP_Text _emptyText;
    private Button _save;
    private Button _revert;
    private GameObject _prompt;
    private int _fieldFrame = -10;
    private bool _escapeHandled;

    private static bool IsOpen => _current != null && _current._root && _current._root.activeSelf;

    public static void Open(PauseMenu menu)
    {
        try
        {
            if (_current == null || !_current._root || _current._menu != menu)
            {
                Destroy();
                _current = new ModSettingsPanel(menu);
            }

            _current.Show();
        }
        catch (Exception exception)
        {
            IslandConfigPlugin.Logger.LogError($"Could not open the mod settings: {exception}");
            Destroy();
            menu.SetSettingsActive(false);
            menu.pauseGroup.SetActive(true);
            if (menu.PlayAndLogo) menu.PlayAndLogo.SetActive(true);
        }
    }

    public static void Destroy()
    {
        if (_current == null) return;
        if (IsOpen) _current.Close();
        if (_current._root) Object.Destroy(_current._root);
        if (_current._prompt) Object.Destroy(_current._prompt);
        _current = null;
    }

    public static void Tick()
    {
        if (!IsOpen) return;
        _current.TrackEscape();
        _current.RefreshState();
    }

    private ModSettingsPanel(PauseMenu menu)
    {
        _menu = menu;
        _templates = new Templates(menu);
        _root = Widgets.CloneInactive(menu._multiplayerGroup, "Mod Settings Group");
        try
        {
            Build();
        }
        catch
        {
            Object.Destroy(_root);
            if (_prompt) Object.Destroy(_prompt);
            throw;
        }
    }

    private void Build()
    {
        var root = _root.transform;
        foreach (var events in _root.GetComponents<ActivationEvents>()) Object.DestroyImmediate(events);
        Widgets.SetText(Widgets.Require(root, "Background/Name"), "Mod Settings");
        Widgets.SetAction(Widgets.Require(root, "Back Button").GetComponent<Button>(), GoBack);
        var hotkey = root.Find("Back Hotkey");
        if (hotkey && hotkey.TryGetComponent<Button>(out var hotkeyButton)) Widgets.SetAction(hotkeyButton, GoBack);

        Enlarge(root);

        // The widgets of the game have a size of approximately 100 by 20 and a scale of 0.1, so the body does too.
        var content = Widgets.Require(root, "Content");
        var body = Widgets.CreateArea(content, "Body");
        Widgets.Place(body, new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), new Vector2(BodyWidth, BodyHeight), 0.1f);

        BuildMaster(content, body);
        BuildDetail(content, body);
        BuildPrompt();

        foreach (var name in new[] { "Settings List", "Tabs" }) Object.DestroyImmediate(Widgets.Require(content, name).gameObject);
    }

    /// <summary>
    /// Gives the panel the height of the Settings panel of the game, and makes it a little wider than that panel.
    /// The bottom edge moves less than the top edge.
    /// </summary>
    private static void Enlarge(Transform root)
    {
        const float width = 16f, top = 9f, bottom = 4f, middle = (top - bottom) / 2f;
        var background = Widgets.Require(root, "Background/Background");
        Change(background, middle, new Vector2(10f + width, top + bottom));
        Change(Widgets.Require(background, "Text Bubble (3)"), top - middle, new Vector2(width, 0f));
        var page = Widgets.Require(background, "Text Bubble (2)");
        Change(page, 0f, new Vector2(width, top + bottom));
        foreach (Transform layer in page)
        {
            if (layer.name is "Text Bubble (4)" or "Text Bubble (5)") Change(layer, 0f, new Vector2(width, top + bottom));
            // The other layers are shadows with a rotation, so their height goes along the width of the panel.
            else layer.localScale = Vector3.Scale(layer.localScale, new Vector3(1f, 1f + width / 100f, 1f));
        }

        foreach (var name in new[] { "Background/Text Bubble", "Background/Name" }) Change(Widgets.Require(root, name), top, Vector2.zero);
        foreach (var name in new[] { "Back Button", "Back Hotkey" })
        {
            var button = root.Find(name);
            if (button) Change(button, -bottom, Vector2.zero);
        }

        static void Change(Transform target, float up, Vector2 size)
        {
            var rect = (RectTransform)target;
            rect.anchoredPosition += new Vector2(0f, up);
            rect.sizeDelta += size;
        }
    }

    private void BuildMaster(Transform content, Transform body)
    {
        _search = Widgets.CreateInput(_templates.InputFrame, _templates.Text, body, "Search", "Search mods...");
        Widgets.Place(_search, new Vector2(0f, 1f), Vector2.zero, new Vector2(ListWidth, 30f));
        _search.onValueChanged.AddListener(_ => ShowMods());

        _modList = TakeList(Widgets.Require(content, "Banned Players Page"), body, "Mod List", 4f);
        Widgets.Place(_modList, new Vector2(0f, 1f), new Vector2(0f, -36f), new Vector2(ListWidth - 22f, BodyHeight - 36f));
    }

    private void BuildDetail(Transform content, Transform body)
    {
        const float left = ListWidth + 16f;
        const float width = BodyWidth - left;
        const float actionWidth = 112f;
        _settingList = TakeList(Widgets.Require(content, "Current Players Page"), body, "Setting List", 2f);
        Widgets.Place(_settingList, new Vector2(0f, 1f), new Vector2(left, 0f), new Vector2(width - 22f, BodyHeight - InfoHeight - 10f));

        _emptyText = Widgets.CreateLabel(_templates.Text, _settingList.viewport, "Empty Text", "", 16f, TextAlignmentOptions.Center);
        Widgets.Fill(_emptyText);

        var info = Widgets.CreateImage(body, "Description", _settingList.viewport.GetComponent<Image>());
        Widgets.Place(info, new Vector2(0f, 0f), new Vector2(left, 0f), new Vector2(width - actionWidth - 10f, InfoHeight));
        _infoTitle = Widgets.CreateLabel(_templates.Text, info.transform, "Title", "", 15f, TextAlignmentOptions.TopLeft);
        _infoTitle.color = HeaderColor;
        Widgets.Fill(_infoTitle, 10f, 0f, 10f, 5f);
        _infoText = Widgets.CreateLabel(_templates.Text, info.transform, "Text", Hint, 13f, TextAlignmentOptions.TopLeft);
        _infoText.enableWordWrapping = true;
        _infoText.enableAutoSizing = true;
        _infoText.fontSizeMin = 9f;
        _infoText.fontSizeMax = 13f;
        Widgets.Fill(_infoText, 10f, 4f, 10f, 24f);

        _save = CreateButton(body, "Save", new Vector2(0f, InfoHeight - 34f), new Vector2(actionWidth, 34f), Save);
        _revert = CreateButton(body, "Revert", Vector2.zero, new Vector2(actionWidth, 34f), Revert);
    }

    /// <summary>Uses a player list of the copied panel, with its scrollbar.</summary>
    private static ScrollRect TakeList(Transform page, Transform parent, string name, float spacing)
    {
        page.SetParent(parent, false);
        page.name = name;
        page.gameObject.SetActive(true);
        var scroll = page.GetComponent<ScrollRect>();
        var frame = Widgets.Require(page, "ButtonListViewport/Background");
        Object.DestroyImmediate(frame.gameObject);
        foreach (var row in scroll.content.Cast<Transform>().ToArray()) Object.DestroyImmediate(row.gameObject);

        scroll.horizontal = false;
        scroll.content.anchorMin = new Vector2(0f, 1f);
        scroll.content.anchorMax = scroll.content.pivot = Vector2.one;
        scroll.content.offsetMin = scroll.content.offsetMax = Vector2.zero;
        scroll.content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        var layout = scroll.content.GetComponent<VerticalLayoutGroup>();
        layout.childControlWidth = layout.childControlHeight = layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        layout.childScaleWidth = layout.childScaleHeight = false;
        layout.childAlignment = TextAnchor.UpperLeft;
        layout.spacing = spacing;
        layout.padding = new RectOffset(4, 4, 4, 4);
        return scroll;
    }

    private Button CreateButton(Transform parent, string text, Vector2 position, Vector2 size, UnityAction action)
    {
        var button = Widgets.Clone(_templates.Button, parent, text + " Button");
        Widgets.Place(button, new Vector2(1f, 0f), position, size);
        Widgets.SetText(button, text);
        button.onClick = new Button.ButtonClickedEvent();
        button.onClick.AddListener(action);
        return button;
    }

    /// <summary>The prompt is a copy of the Reset Position prompt of the game.</summary>
    private void BuildPrompt()
    {
        _prompt = Widgets.CloneInactive(_menu.resetPositionConfirmationWindow, "Unsaved Changes Prompt");
        var prompt = _prompt.transform;
        prompt.SetParent(_root.transform.parent, false);
        Widgets.SetText(Widgets.Require(prompt, "Title"), "Unsaved Changes");
        Widgets.SetText(Widgets.Require(prompt, "WARNING TEXT"), "You have changes that are not saved.\nDo you want to discard them?");

        var discard = Widgets.Require(prompt, "Confirm").GetComponent<Button>();
        var timer = discard.transform.Find("Timer&Greyout");
        if (timer) Object.DestroyImmediate(timer.gameObject);
        discard.interactable = true;
        Widgets.SetText(discard, "Discard");
        Widgets.SetAction(discard, Close);

        var keep = Widgets.Require(prompt, "Cancel Button").GetComponent<Button>();
        Widgets.SetText(keep, "Keep Editing");
        Widgets.SetAction(keep, () => _prompt.SetActive(false));

        // This image prevents clicks on the panel behind the prompt.
        var shade = Widgets.CreateImage(prompt, "Shade");
        shade.color = new Color(0f, 0f, 0f, 0.6f);
        shade.raycastTarget = true;
        Widgets.Place(shade, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(8000f, 8000f));
        shade.transform.SetAsFirstSibling();
    }

    private void Show()
    {
        ScreenColors.Calibrate();
        _mods = IslandConfig.CollectMods();
        _menu.SetSettingsActive(true);
        _menu.settingsGroup.SetActive(false);
        _menu.resetPositionConfirmationWindow.SetActive(false);
        _menu.pauseGroup.SetActive(false);
        if (_menu.PlayAndLogo) _menu.PlayAndLogo.SetActive(false);
        _root.SetActive(true);
        _prompt.transform.SetAsLastSibling();

        _search.SetTextWithoutNotify("");
        ShowMods();
        Select(_mods.FirstOrDefault(mod => mod.Guid == _selectedGuid) ?? _mods.FirstOrDefault());
    }

    private void ShowMods()
    {
        Clear(_modList);
        _modButtons.Clear();
        var search = _search.text.Trim();
        foreach (var mod in _mods.Where(mod => mod.Name.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0))
        {
            var button = Widgets.Clone(_templates.Button, _modList.content, mod.Name);
            button.gameObject.AddComponent<LayoutElement>().preferredHeight = 30f;
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(() => Select(mod));
            var text = button.GetComponentInChildren<TMP_Text>(true);
            text.enableAutoSizing = false;
            text.fontSize = 15f;
            text.enableWordWrapping = false;
            text.overflowMode = TextOverflowModes.Ellipsis;
            Widgets.SetText(button, mod.Name);
            _modButtons[mod] = button;
        }

        _modList.verticalNormalizedPosition = 1f;
        RefreshState();
    }

    private void Select(ModSettings mod)
    {
        SettingRow.StopRecording();
        Clear(_settingList);
        ShowInfo(null);
        _selected = mod;
        _emptyText.text = mod is null ? "No installed mod has settings." : "";
        if (mod is null) return;

        _selectedGuid = mod.Guid;
        foreach (var section in mod.Settings.GroupBy(setting => setting.Section).OrderBy(group => group.Key, StringComparer.OrdinalIgnoreCase))
        {
            AddHeader(section.Key);
            foreach (var setting in section) SettingRow.Create(_settingList.content, _templates, setting, ShowInfo);
        }

        _settingList.verticalNormalizedPosition = 1f;
        RefreshState();
    }

    private void AddHeader(string text)
    {
        var area = Widgets.CreateArea(_settingList.content, text);
        area.gameObject.AddComponent<LayoutElement>().preferredHeight = 34f;
        var label = Widgets.CreateLabel(_templates.Text, area, "Name", text, 19f, TextAlignmentOptions.BottomLeft);
        label.color = HeaderColor;
        Widgets.Fill(label, 10f, 5f, 10f);
        var line = Widgets.CreateImage(area, "Line");
        line.color = new Color32(0x7D, 0x68, 0x51, 0xFF);
        Widgets.Fill(line, 10f, 2f, 10f);
        line.rectTransform.anchorMax = new Vector2(1f, 0f);
        line.rectTransform.offsetMax = new Vector2(-10f, 3.5f);
    }

    private void ShowInfo(BepInConfigWrapper setting)
    {
        _infoTitle.text = setting?.Name ?? "";
        _infoText.text = setting?.Description ?? Hint;
    }

    /// <summary>Compares the values each frame, because a mod can also change its settings while the panel is open.</summary>
    private void RefreshState()
    {
        var dirty = false;
        foreach (var mod in _mods)
        {
            var modDirty = mod.IsDirty;
            dirty |= modDirty;
            if (!_modButtons.TryGetValue(mod, out var button)) continue;
            // The pressed sprite shows the selected mod.
            button.interactable = true;
            button.image.overrideSprite = mod == _selected ? button.spriteState.highlightedSprite : null;
            var text = button.GetComponentInChildren<TMP_Text>(true);
            var name = modDirty ? mod.Name + " *" : mod.Name;
            if (text.text != name) text.text = name;
        }

        _save.interactable = _revert.interactable = dirty;
    }

    private void Save()
    {
        foreach (var mod in _mods) mod.Save();
    }

    private void Revert()
    {
        foreach (var mod in _mods) mod.Revert();
    }

    private void RequestClose()
    {
        if (_mods.Any(mod => mod.IsDirty)) _prompt.SetActive(true);
        else Close();
    }

    private void Close()
    {
        Hide();
        _menu.pauseGroup.SetActive(true);
        if (_menu.PlayAndLogo) _menu.PlayAndLogo.SetActive(true);
    }

    private void Hide()
    {
        if (ViridianDropdownTracker.IsDropDownOpen) ViridianDropdownTracker.CloseDropDown();
        SettingRow.StopRecording();
        _prompt.SetActive(false);
        _root.SetActive(false);
        _menu.SetSettingsActive(false);
        Clear(_settingList);
        Clear(_modList);
        _modButtons.Clear();
        foreach (var mod in _mods) mod.Release();
        _mods = new List<ModSettings>();
        _selected = null;
    }

    private static bool IsEscapeActive => Keyboard.current != null &&
                                          (Keyboard.current.escapeKey.isPressed || Keyboard.current.escapeKey.wasReleasedThisFrame);

    private static bool IsTyping
    {
        get
        {
            var selected = EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
            return selected && selected.TryGetComponent<TMP_InputField>(out var input) && input.isFocused;
        }
    }

    /// <summary>Remembers which key press belongs to a text field, because the game can report that press later.</summary>
    private void TrackEscape()
    {
        if (!IsEscapeActive) _escapeHandled = false;
        else if (Time.frameCount - _fieldFrame <= 2) _escapeHandled = true;
        if (IsTyping) _fieldFrame = Time.frameCount;
    }

    /// <summary>
    /// Goes back by one step. Escape also clicks the Back button, because the game links that button to the key.
    /// </summary>
    private void GoBack()
    {
        if (IsEscapeActive)
        {
            // One key press can arrive by more than one path, and also when the player releases the key.
            if (_escapeHandled) return;
            _escapeHandled = true;
            // The text field handles the key itself and restores its old text. It can lose the focus before this call.
            if (IsTyping || Time.frameCount - _fieldFrame <= 2) return;
        }

        if (SettingRow.IsRecording) SettingRow.StopRecording();
        else if (ViridianDropdownTracker.IsDropDownOpen) ViridianDropdownTracker.CloseDropDown();
        else if (_prompt.activeSelf) _prompt.SetActive(false);
        else RequestClose();
    }

    private static void Clear(ScrollRect list)
    {
        foreach (var row in list.content.Cast<Transform>().ToArray())
        {
            // Unity destroys the object at the end of the frame, so remove it from the layout now.
            row.gameObject.SetActive(false);
            row.SetParent(null, false);
            Object.Destroy(row.gameObject);
        }
    }

    [HarmonyPatch(typeof(PauseMenu))]
    internal static class PauseMenuPatches
    {
        [HarmonyPatch(nameof(PauseMenu.OnEscape))]
        [HarmonyPrefix]
        private static bool OnEscape(InputAction.CallbackContext value)
        {
            if (!IsOpen) return true;
            if (value.performed) _current.GoBack();
            return false;
        }

        // The copied gamepad "back" input still calls this method.
        [HarmonyPatch(nameof(PauseMenu.MultiplayerSettingsClose))]
        [HarmonyPrefix]
        private static bool MultiplayerSettingsClose()
        {
            if (!IsOpen) return true;
            _current.GoBack();
            return false;
        }

        // The main menu sends Escape only while a settings page is open.
        [HarmonyPatch(nameof(PauseMenu.UpdateCurrentTab))]
        [HarmonyPostfix]
        private static void UpdateCurrentTab(PauseMenu __instance)
        {
            if (IsOpen && _current._menu == __instance) __instance.CurrentTab = PauseMenu.SettingsTab.Gameplay;
        }

        // The game can end the pause itself, for example when the player dies.
        [HarmonyPatch(nameof(PauseMenu.UnPauseGame))]
        [HarmonyPostfix]
        private static void UnPauseGame()
        {
            if (IsOpen) _current.Hide();
        }
    }
}
