// SPDX-FileCopyrightText: 2026 Michał Maciak (pirAACi)
// SPDX-License-Identifier: GPL-3.0-only
using AudioDirectionRadar.Audio;

namespace AudioDirectionRadar.Output;

/// <summary>
/// Renders a multi-channel surround frame down to a binaural stereo signal using
/// the cues from <see cref="HrtfDataset"/> (ITD via per-ear delay lines, ILD via
/// per-ear gain, contralateral head-shadow via a one-pole low-pass). This lets a
/// user hear surround on ordinary headphones from a virtual 7.1 endpoint —
/// optional Tryb A (specification §7, §9). Allocation free on the hot path.
/// </summary>
public sealed class BinauralRenderer
{
    // Contralateral (shadowed-ear) low-pass cutoff.
    private const double ShadowCutoffHz = 2200.0;

    private readonly ChannelLayout _layout;
    private readonly int _maxDelay;

    // Per-channel circular delay lines (one shared line per channel; each ear
    // reads it at its own delay).
    private readonly float[][] _delayLines;
    private readonly int[] _writePos;

    // Per-channel cue and shadow-filter state.
    private readonly HrtfCue[] _cues;
    private readonly bool[] _spatialise;
    private readonly float _shadowCoeff;
    // Każde źródło ma własną historię filtra dla dalszego ucha.
    private readonly float[] _shadow;
    private readonly float _outputGain;
    private readonly int _lfeIndex;

    public BinauralRenderer(ChannelLayout layout, int sampleRate)
    {
        _layout = layout;
        var dataset = new HrtfDataset(sampleRate);
        _maxDelay = dataset.MaxDelaySamples;
        _lfeIndex = layout.IndexOf(SpeakerPosition.LowFrequency);

        int channels = layout.ChannelCount;
        _shadow = new float[channels];
        _delayLines = new float[channels][];
        _writePos = new int[channels];
        _cues = new HrtfCue[channels];
        _spatialise = new bool[channels];

        int lineLength = _maxDelay + 8;
        int spatialCount = 0;
        for (int ch = 0; ch < channels; ch++)
        {
            _delayLines[ch] = new float[lineLength];
            double angle = HrtfDataset.AngleForPosition(layout.IndexToPosition[ch]);
            if (ch == _lfeIndex || double.IsNaN(angle))
            {
                _spatialise[ch] = false;
            }
            else
            {
                _spatialise[ch] = true;
                _cues[ch] = dataset.GetCue(angle);
                spatialCount++;
            }
        }

        // One-pole low-pass coefficient for the head shadow.
        double x = Math.Exp(-2.0 * Math.PI * ShadowCutoffHz / sampleRate);
        _shadowCoeff = (float)x;

        // Normalise so summing several channels does not clip, with headroom.
        _outputGain = 1f / (float)Math.Sqrt(Math.Max(spatialCount, 1)) * 0.9f;
    }

    /// <summary>
    /// Renders <paramref name="frame"/> into interleaved stereo float samples in
    /// <paramref name="stereoOut"/> (L,R,L,R…). Returns the number of stereo
    /// frames written. <paramref name="stereoOut"/> must hold at least
    /// <c>frame.FrameCount * 2</c> samples.
    /// </summary>
    public int Render(AudioFrame frame, float[] stereoOut)
    {
        int count = frame.FrameCount;
        int channels = frame.ChannelCount;

        for (int i = 0; i < count; i++)
        {
            float left = 0f;
            float right = 0f;

            for (int ch = 0; ch < channels; ch++)
            {
                float sample = frame.Channel(ch)[i];

                if (ch == _lfeIndex)
                {
                    // Route LFE equally to both ears at reduced level.
                    float lfe = sample * 0.5f;
                    left += lfe;
                    right += lfe;
                    continue;
                }

                if (!_spatialise[ch])
                {
                    // Unspatialised channel: centre it.
                    left += sample * 0.5f;
                    right += sample * 0.5f;
                    continue;
                }

                var line = _delayLines[ch];
                int pos = _writePos[ch];
                line[pos] = sample;

                var cue = _cues[ch];
                float l = ReadDelayed(line, pos, cue.LeftDelaySamples) * cue.LeftGain;
                float r = ReadDelayed(line, pos, cue.RightDelaySamples) * cue.RightGain;

                if (cue.LeftShadowed)
                {
                    _shadow[ch] = l + _shadowCoeff * (_shadow[ch] - l);
                    l = _shadow[ch];
                }
                if (cue.RightShadowed)
                {
                    _shadow[ch] = r + _shadowCoeff * (_shadow[ch] - r);
                    r = _shadow[ch];
                }

                left += l;
                right += r;

                _writePos[ch] = pos + 1 >= line.Length ? 0 : pos + 1;
            }

            left *= _outputGain;
            right *= _outputGain;

            // Soft limiter (tanh) to tame the occasional summed transient.
            stereoOut[2 * i] = (float)Math.Tanh(left);
            stereoOut[2 * i + 1] = (float)Math.Tanh(right);
        }

        return count;
    }

    private static float ReadDelayed(float[] line, int writePos, int delay)
    {
        // Defensive: never let the delay exceed the buffer, so the read stays in
        // bounds even if the cue and the buffer size ever disagree.
        if (delay >= line.Length)
            delay = line.Length - 1;
        int idx = writePos - delay;
        if (idx < 0)
            idx += line.Length;
        return line[idx];
    }
}
