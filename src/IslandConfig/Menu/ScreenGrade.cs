using System;
using System.Collections.Generic;
using UnityEngine;

namespace IslandConfig.Menu;

/// <summary>
/// The game applies a colour grade to the full screen, menus included. The grade makes bright colours pale.
/// This class finds the colour that the UI must draw, so that the screen shows the wanted colour.
/// </summary>
internal sealed class ScreenGrade
{
    private readonly struct Sample
    {
        public readonly float R, G, B;
        public readonly (float L, float A, float B) Shown;

        public Sample(float r, float g, float b, (float, float, float) shown)
        {
            R = r;
            G = g;
            B = b;
            Shown = shown;
        }
    }

    private readonly float[] _lut;
    private readonly int _size;
    private readonly List<Sample> _samples = new();
    private readonly Dictionary<(byte, byte, byte), Color32> _cache = new();

    /// <param name="lut">Linear RGBA values of a strip: <c>size</c> slices, each <c>size</c> pixels wide and high.
    /// The inputs use the LogC curve of the Unity post-processing stack.</param>
    /// <param name="size">The number of steps for each channel.</param>
    public ScreenGrade(float[] lut, int size)
    {
        if (lut.Length != size * size * size * 4) throw new ArgumentException("The LUT has a wrong size.", nameof(lut));
        _lut = lut;
        _size = size;

        // The UI can only draw values from 0 to 1. The LUT also has values for brighter light.
        var limit = (int)Math.Floor(FromLinear(1f));
        var first = (int)Math.Ceiling(FromLinear(0f));
        for (var b = first; b <= limit; b++)
        for (var g = first; g <= limit; g++)
        for (var r = first; r <= limit; r++)
        {
            _samples.Add(new Sample(r, g, b, Shown(r, g, b)));
        }
    }

    /// <summary>Returns the colour that the screen shows when the UI draws <paramref name="input"/>.</summary>
    public Color32 Apply(Color32 input)
    {
        var (r, g, b) = Read(FromSrgb(input.r), FromSrgb(input.g), FromSrgb(input.b));
        return ToColor(ToSrgb(r), ToSrgb(g), ToSrgb(b));
    }

    /// <summary>Returns the colour to draw, so that the screen shows <paramref name="wanted"/> or the nearest match.</summary>
    public Color32 FindInput(Color32 wanted)
    {
        if (_cache.TryGetValue((wanted.r, wanted.g, wanted.b), out var known)) return known;

        var target = ToOklab(ToLinear(wanted.r), ToLinear(wanted.g), ToLinear(wanted.b));
        var best = _samples[0];
        var bestError = float.MaxValue;
        foreach (var sample in _samples)
        {
            var error = Distance(sample.Shown, target);
            if (error >= bestError) continue;
            bestError = error;
            best = sample;
        }

        // The samples have large steps, so look between them too.
        float r = best.R, g = best.G, b = best.B;
        float low = FromLinear(0f), high = FromLinear(1f);
        for (var step = 0.5f; step > 0.05f; step *= 0.5f)
        {
            bool improved;
            do
            {
                improved = false;
                for (var axis = 0; axis < 6; axis++)
                {
                    var move = axis % 2 == 0 ? step : -step;
                    var nextR = Clamp(axis / 2 == 0 ? r + move : r, low, high);
                    var nextG = Clamp(axis / 2 == 1 ? g + move : g, low, high);
                    var nextB = Clamp(axis / 2 == 2 ? b + move : b, low, high);
                    var error = Distance(Shown(nextR, nextG, nextB), target);
                    if (error >= bestError - 1e-7f) continue;
                    (r, g, b, bestError, improved) = (nextR, nextG, nextB, error, true);
                }
            } while (improved);
        }

        var result = ToColor(ToSrgb(ToLinearInput(r)), ToSrgb(ToLinearInput(g)), ToSrgb(ToLinearInput(b)));
        if (_cache.Count > 4096) _cache.Clear();
        _cache[(wanted.r, wanted.g, wanted.b)] = result;
        return result;
    }

    private (float, float, float) Shown(float r, float g, float b)
    {
        var (red, green, blue) = Read(r, g, b);
        return ToOklab(red, green, blue);
    }

    private (float R, float G, float B) Read(float r, float g, float b)
    {
        int r0 = Floor(r), g0 = Floor(g), b0 = Floor(b);
        float fr = r - r0, fg = g - g0, fb = b - b0;
        float red = 0f, green = 0f, blue = 0f;
        for (var corner = 0; corner < 8; corner++)
        {
            int dr = corner & 1, dg = (corner >> 1) & 1, db = corner >> 2;
            var weight = (dr == 1 ? fr : 1f - fr) * (dg == 1 ? fg : 1f - fg) * (db == 1 ? fb : 1f - fb);
            var index = ((g0 + dg) * _size * _size + (b0 + db) * _size + r0 + dr) * 4;
            red += _lut[index] * weight;
            green += _lut[index + 1] * weight;
            blue += _lut[index + 2] * weight;
        }

        return (Clamp(red, 0f, 1f), Clamp(green, 0f, 1f), Clamp(blue, 0f, 1f));
    }

    private int Floor(float value) => Math.Max(0, Math.Min(_size - 2, (int)value));

    private float FromSrgb(byte value) => FromLinear(ToLinear(value));

    // These two methods are the LogC curve of the post-processing stack.
    private float FromLinear(float value) =>
        (value > 0.011361f ? 0.244161f * MathF.Log10(5.555556f * value + 0.047996f) + 0.386036f
            : 5.301883f * value + 0.092819f) * (_size - 1);

    private float ToLinearInput(float position)
    {
        var value = position / (_size - 1);
        return value > 0.1530537f
            ? (MathF.Pow(10f, (value - 0.386036f) / 0.244161f) - 0.047996f) / 5.555556f
            : (value - 0.092819f) / 5.301883f;
    }

    private static float ToLinear(byte value)
    {
        var unit = value / 255f;
        return unit <= 0.04045f ? unit / 12.92f : MathF.Pow((unit + 0.055f) / 1.055f, 2.4f);
    }

    private static float ToSrgb(float value)
    {
        value = Clamp(value, 0f, 1f);
        return value <= 0.0031308f ? value * 12.92f : 1.055f * MathF.Pow(value, 1f / 2.4f) - 0.055f;
    }

    /// <summary>In the Oklab colour space, equal distances look equal to the eye.</summary>
    private static (float, float, float) ToOklab(float r, float g, float b)
    {
        var l = MathF.Cbrt(0.4122215f * r + 0.5363325f * g + 0.0514460f * b);
        var m = MathF.Cbrt(0.2119035f * r + 0.6806995f * g + 0.1073970f * b);
        var s = MathF.Cbrt(0.0883025f * r + 0.2817188f * g + 0.6299787f * b);
        return (0.2104543f * l + 0.7936178f * m - 0.0040720f * s,
            1.9779985f * l - 2.4285922f * m + 0.4505937f * s,
            0.0259040f * l + 0.7827718f * m - 0.8086758f * s);
    }

    private static Color32 ToColor(float r, float g, float b) => new Color(r, g, b);

    private static float Distance((float X, float Y, float Z) a, (float X, float Y, float Z) b)
    {
        float x = a.X - b.X, y = a.Y - b.Y, z = a.Z - b.Z;
        return x * x + y * y + z * z;
    }

    private static float Clamp(float value, float low, float high) => value < low ? low : value > high ? high : value;
}
