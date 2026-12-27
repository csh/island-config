using System;
using UnityEngine;
using UnityEngine.PostProcessing;
using Object = UnityEngine.Object;

namespace IslandConfig.Menu;

/// <summary>Gives the UI colours that look correct after the full-screen colour grade of the game.</summary>
internal static class ScreenColors
{
    private static ScreenGrade _grade;

    /// <summary>If the grade is not known, this method returns the colour without a change.</summary>
    public static Color ForUi(Color32 wanted)
    {
        var color = _grade?.FindInput(wanted) ?? wanted;
        color.a = wanted.a;
        return color;
    }

    /// <summary>
    /// Reads the grade of the last camera, because the game draws all menus before that camera.
    /// The main menu and the world have different grades, so the panel calls this method each time it opens.
    /// </summary>
    public static void Calibrate()
    {
        try
        {
            var lut = FindLut();
            _grade = lut ? new ScreenGrade(Read(lut), lut.height) : null;
        }
        catch (Exception exception)
        {
            _grade = null;
            IslandConfigPlugin.Logger.LogWarning($"Could not read the colour grade of the game: {exception.Message}");
        }
    }

    private static RenderTexture FindLut()
    {
        RenderTexture lut = null;
        var depth = float.MinValue;
        foreach (var camera in Camera.allCameras)
        {
            if (camera.targetTexture || camera.depth < depth ||
                !camera.TryGetComponent<PostProcessingBehaviour>(out var effects) || !effects.enabled ||
                !effects.profile || !effects.profile.colorGrading.enabled)
            {
                continue;
            }

            var candidate = effects.profile.colorGrading.bakedLut;
            if (!candidate || !candidate.IsCreated() || candidate.width != candidate.height * candidate.height) continue;
            lut = candidate;
            depth = camera.depth;
        }

        return lut;
    }

    private static float[] Read(RenderTexture lut)
    {
        var previous = RenderTexture.active;
        var copy = new Texture2D(lut.width, lut.height, TextureFormat.RGBAFloat, false, true);
        try
        {
            RenderTexture.active = lut;
            copy.ReadPixels(new Rect(0, 0, lut.width, lut.height), 0, 0, false);
            return copy.GetRawTextureData<float>().ToArray();
        }
        finally
        {
            RenderTexture.active = previous;
            Object.Destroy(copy);
        }
    }
}
