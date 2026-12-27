using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace IslandConfig.Menu;

/// <summary>Adds the Mod Settings button below the Settings button, in the pause menu and in the main menu.</summary>
internal static class MenuButton
{
    private const string Name = "Mod Settings Button";

    private static readonly List<Action> Undo = new();
    private static PauseMenu _menu;
    private static Button _button;

    /// <summary>Looks for a menu without the button. This also works when ScriptEngine loads the plugin late.</summary>
    public static void Tick()
    {
        var menu = PauseMenu.Instance;
        if (!menu || menu == _menu || !menu.pauseGroup || !menu.pauseGroup.activeInHierarchy) return;
        // The opening animation starts with a scale of zero, and then the positions are not usable.
        if (Mathf.Approximately(menu.pauseGroup.transform.lossyScale.y, 0f)) return;

        Undo.Clear();
        _menu = menu;
        try
        {
            Add(menu);
        }
        catch (Exception exception)
        {
            IslandConfigPlugin.Logger.LogError($"Could not add the {Name}: {exception}");
        }
    }

    public static void Remove()
    {
        if (_button) Object.DestroyImmediate(_button.gameObject);
        foreach (var action in Undo) action();
        Undo.Clear();
        _menu = null;
    }

    private static void Add(PauseMenu menu)
    {
        var buttons = menu.pauseGroup.GetComponentsInChildren<Button>(true);
        var settings = buttons.FirstOrDefault(button => button.name.Trim() == "Settings Button") ??
                       throw new InvalidOperationException("The menu has no Settings button.");
        var background = (RectTransform)Widgets.Require(menu.mainPauseDialg.transform, "Background");
        var list = (RectTransform)settings.transform.parent;
        var credits = buttons.FirstOrDefault(button => button.name.Trim() == "Credits Button");

        _button = Widgets.Clone(settings, list, Name);
        _button.onClick = new Button.ButtonClickedEvent();
        _button.onClick.AddListener(() => ModSettingsPanel.Open(menu));
        Widgets.SetText(_button, "Mod Settings");

        if (credits && credits.gameObject.activeInHierarchy) AddToMainMenu(menu, background, list, settings, credits);
        else AddToPauseMenu(background, list, settings);
    }

    private static void AddToPauseMenu(RectTransform background, RectTransform list, Button settings)
    {
        _button.transform.SetSiblingIndex(settings.transform.GetSiblingIndex() + 1);
        Grow(list, 35f);
        Grow(background, 40f);
    }

    /// <summary>
    /// The Credits button of the main menu is not in the list with the other buttons. The new button gets the
    /// position of the Credits button, and the buttons below it move down by one row.
    /// </summary>
    private static void AddToMainMenu(PauseMenu menu, RectTransform background, RectTransform list, Button settings, Button credits)
    {
        Canvas.ForceUpdateCanvases();
        _button.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        var row = settings.transform.position - credits.transform.position;
        var position = credits.transform.position;

        // The background grows to both sides, so the full group moves up by half a row.
        Grow(background, background.InverseTransformVector(row).y);
        Move(list, row / 2f);
        Move(credits.transform, -row / 2f);
        foreach (Transform child in list)
        {
            if (child.name == "Save Buttons")
            {
                foreach (Transform button in child)
                {
                    if (button.GetComponent<Button>()) Move(button, -row);
                }
            }
        }

        var social = menu.pauseGroup.transform.parent.GetComponentsInChildren<Transform>(true)
            .FirstOrDefault(child => child.name == "Social Buttons");
        if (social) Move(social, -row / 2f);
        _button.transform.position = position + row / 2f;
    }

    private static void Grow(RectTransform rect, float height)
    {
        var change = new Vector2(0f, height);
        rect.sizeDelta += change;
        Undo.Add(() =>
        {
            if (rect) rect.sizeDelta -= change;
        });
    }

    private static void Move(Transform target, Vector3 offset)
    {
        var change = target.parent.InverseTransformVector(offset);
        target.localPosition += change;
        Undo.Add(() =>
        {
            if (target) target.localPosition -= change;
        });
    }
}
