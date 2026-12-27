using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IslandConfig.Menu;

/// <summary>The widgets of the game that the panel copies.</summary>
internal sealed class Templates
{
    public Templates(PauseMenu menu)
    {
        var list = Widgets.Require(menu._multiplayerGroup.transform, "Content/Settings List");
        Text = Widgets.Require(list, "Invite Code Label").GetComponent<TMP_Text>();
        InputFrame = Widgets.Require(list, "Invite Code Toggle").GetComponent<Image>();
        Button = menu.pauseGroup.GetComponentsInChildren<Button>(true).First(button => button.name.Trim() == "Settings Button");
        Toggle = menu.vsyncToggle;
        Slider = menu.mainVolumeSlider;
        Dropdown = menu.resolutionDropdown;
        Swatch = Widgets.Require(menu._multiplayerGroup.transform, "Content/Current Players Page/ButtonListViewport").GetComponent<Image>();
    }

    public TMP_Text Text { get; }
    public Image InputFrame { get; }
    public Button Button { get; }
    public Toggle Toggle { get; }
    public Slider Slider { get; }
    public TMP_Dropdown Dropdown { get; }
    public Image Swatch { get; }
}
