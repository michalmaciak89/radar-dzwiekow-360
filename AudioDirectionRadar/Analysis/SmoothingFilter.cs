// SPDX-FileCopyrightText: 2026 Michał Maciak (pirAACi)
// SPDX-License-Identifier: GPL-3.0-only
namespace AudioDirectionRadar.Analysis;

/// <summary>
/// Exponential moving-average smoother with independent attack and release
/// coefficients per tracked value. Fast attack makes new sounds appear
/// immediately; slow release stops the radar from flickering between frames
/// (specification §8: "płynna animacja, stabilność, brak migotania").
/// </summary>
public sealed class SmoothingFilter
{
    private readonly float[] _state;
    private float _attack;
    private float _release;

    /// <param name="channels">Number of independent values to smooth.</param>
    /// <param name="attack">0..1 weight applied to the new value when rising.</param>
    /// <param name="release">0..1 weight applied to the new value when falling.</param>
    public SmoothingFilter(int channels, float attack = 0.6f, float release = 0.12f)
    {
        _state = new float[channels];
        SetCoefficients(attack, release);
    }

    /// <summary>Updates the attack/release weights, clamped to [0,1].</summary>
    public void SetCoefficients(float attack, float release)
    {
        _attack = Math.Clamp(attack, 0f, 1f);
        _release = Math.Clamp(release, 0f, 1f);
    }

    /// <summary>
    /// Smooths a single value for the given index and returns the new state.
    /// Rising values use the attack coefficient, falling values the release one.
    /// </summary>
    public float Process(int index, float value)
    {
        float prev = _state[index];
        float coeff = value > prev ? _attack : _release;
        float next = prev + coeff * (value - prev);
        _state[index] = next;
        return next;
    }

    /// <summary>Current smoothed value for an index without advancing it.</summary>
    public float Peek(int index) => _state[index];

    /// <summary>Resets all smoothed values to zero.</summary>
    public void Reset() => Array.Clear(_state);
}
