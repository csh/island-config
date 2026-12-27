using System.Collections.Generic;
using System.Reflection;
using BepInEx.Configuration;
using HarmonyLib;

namespace IslandConfig.Menu;

/// <summary>
/// Turns off the shortcuts of all mods while the player records a new one. Without this, the recording of F6
/// would also start the action that already uses F6. A mod that reads the keys without
/// <see cref="KeyboardShortcut"/> still sees them.
/// </summary>
[HarmonyPatch]
internal static class ShortcutBlock
{
    private static IEnumerable<MethodBase> TargetMethods()
    {
        yield return AccessTools.Method(typeof(KeyboardShortcut), nameof(KeyboardShortcut.IsDown));
        yield return AccessTools.Method(typeof(KeyboardShortcut), nameof(KeyboardShortcut.IsPressed));
        yield return AccessTools.Method(typeof(KeyboardShortcut), nameof(KeyboardShortcut.IsUp));
    }

    [HarmonyPrefix]
    private static bool Prefix(ref bool __result)
    {
        if (!SettingRow.BlocksShortcuts) return true;
        __result = false;
        return false;
    }
}
