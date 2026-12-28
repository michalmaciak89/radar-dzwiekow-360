// SPDX-FileCopyrightText: 2026 Michał Maciak (pirAACi)
// SPDX-License-Identifier: GPL-3.0-only
using System.IO;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace AudioDirectionRadar.Analysis;

/// <summary>
/// Dopasowuje ciągi kolejnych okien widma. Każdy kierunek ma osobny
/// stan dopasowania, wspólne są tylko wzorzec i bufor roboczy FFT.
/// </summary>
public sealed class TargetSoundDetector : IDisposable
{
    internal const int MaxTemplateFrames = 96;
    internal int TemplateCount => _templates.Length;
    internal bool Varies { get; private set; }
    internal const int SequenceWindows = 10;
    internal int MatchLength => Math.Min(TemplateCount, SequenceWindows);
    private const float FingerprintSilenceFloor = 0.01f;

    private readonly int _sampleRate;
    private readonly int _bands;

    /// <summary>Window size of one analysis frame in samples.</summary>
    internal int FftSize { get; }

    /// <summary>Hop between consecutive analysis frames in samples.</summary>
    internal int Hop { get; }

    /// <summary>Number of spectral bands per feature vector.</summary>
    internal int Bands => _bands;

    /// <summary>Feature extractor shared by all matchers (used sequentially).</summary>
    internal AudioFeatureExtractor Extractor { get; }

    private float[][] _templates = Array.Empty<float[]>();
    private TargetMatcher? _monoMatcher;

    public bool IsLoaded => _templates.Length > 0;
    public string? LoadedName { get; private set; }

    /// <summary>Similarity required to declare a match, in [0,1].</summary>
    public float Threshold { get; set; } = 0.62f;

    /// <summary>
    /// How long a detected marker is held at its peak before it fades, in seconds.
    /// Lets a short sound stay visible on the radar instead of flashing away.
    /// </summary>
    public double HoldSeconds { get; set; } = 2.0;

    /// <summary>Hold duration expressed in analysis windows (hop-sized steps).</summary>
    internal int HoldWindows => Math.Max(1, (int)Math.Round(HoldSeconds * _sampleRate / Hop));

    /// <summary>Most recent similarity on the built-in mono matcher, in [0,1].</summary>
    public float LastSimilarity => _monoMatcher?.Similarity ?? 0f;

    /// <summary>True when the built-in mono matcher currently exceeds the threshold.</summary>
    public bool LastDetected => IsLoaded && LastSimilarity >= Threshold;

    public TargetSoundDetector(int sampleRate, int fftSize = 1024, int bands = 24)
    {
        _sampleRate = sampleRate;
        FftSize = fftSize;
        Hop = fftSize / 2;
        _bands = bands;
        Extractor = new AudioFeatureExtractor(sampleRate, fftSize, bands);
    }

    /// <summary>
    /// Loads a sound file, resamples it to the capture rate, downmixes to mono,
    /// and builds the template set. Off the hot path — allocation is fine.
    /// </summary>
    public void Load(string path)
    {
        float[] mono = ReadMonoResampled(path, _sampleRate);

        var frames = new List<float[]>();
        int pos = 0;
        while (pos + FftSize <= mono.Length && frames.Count < MaxTemplateFrames)
        {
            var feature = new float[_bands];
            float rms = Extractor.Extract(mono.AsSpan(pos, FftSize), feature, FingerprintSilenceFloor);
            // Keep only frames that actually contain the sound, so leading/trailing
            // silence does not become part of the spectral signature.
            if (rms >= FingerprintSilenceFloor)
                frames.Add(feature);
            pos += Hop;
        }

        // Nie uznawaj ciszy za poprawny wzorzec. Dla cichych nagrań
        // stosuj tę samą dolną granicę co podczas nasłuchu.
        if (frames.Count < 3)
        {
            frames.Clear();
            for (int i = 0; i + FftSize <= mono.Length && frames.Count < MaxTemplateFrames; i += Hop)
            {
                var feature = new float[_bands];
                if (Extractor.Extract(mono.AsSpan(i, FftSize), feature, 0.005f) >= 0.005f)
                    frames.Add(feature);
            }
        }
        _templates = frames.Count >= 3 ? frames.ToArray() : Array.Empty<float[]>();
        Varies = _templates.Any(f => Similarity(_templates[0], f) < 0.80f);
        LoadedName = Path.GetFileName(path);
        _monoMatcher = new TargetMatcher(this);
    }

    /// <summary>Removes the loaded target.</summary>
    public void Unload()
    {
        _templates = Array.Empty<float[]>();
        _monoMatcher = null;
        LoadedName = null;
    }

    /// <summary>Resets the built-in mono matcher.</summary>
    public void Reset() => _monoMatcher?.Reset();

    /// <summary>Creates an independent matcher over the shared templates.</summary>
    public TargetMatcher CreateMatcher() => new(this);

    /// <summary>Feeds the built-in mono matcher (used by tests and the mono path).</summary>
    public void ProcessMono(ReadOnlySpan<float> mono) => _monoMatcher?.Process(mono);

    internal float Score(int index, ReadOnlySpan<float> feature) => Similarity(_templates[index], feature);

    internal static float Similarity(ReadOnlySpan<float> a, ReadOnlySpan<float> b)
    {
        float dot = 0;
        for (int i = 0; i < a.Length; i++)
            dot += a[i] * b[i];
        return Math.Clamp(dot, 0, 1);
    }

    internal static float[] ReadMonoResampled(string path, int targetSampleRate)
    {
        using var reader = new AudioFileReader(path);
        ISampleProvider source = reader;
        if (reader.WaveFormat.SampleRate != targetSampleRate)
            source = new WdlResamplingSampleProvider(reader, targetSampleRate);

        int channels = source.WaveFormat.Channels;
        var buffer = new float[targetSampleRate * channels];
        var mono = new List<float>(targetSampleRate);
        int read;
        while ((read = source.Read(buffer, 0, buffer.Length)) > 0)
        {
            for (int i = 0; i + channels <= read; i += channels)
            {
                float sum = 0f;
                for (int c = 0; c < channels; c++)
                    sum += buffer[i + c];
                mono.Add(sum / channels);
            }
        }
        return mono.ToArray();
    }

    public void Dispose()
    {
        // Nothing unmanaged; present for symmetry with the other analyzers.
    }
}

/// <summary>
/// Tracks the target similarity for a single audio stream (e.g. one direction).
/// Accumulates samples into analysis windows, scores each against the shared
/// templates, and holds a short decaying peak so a brief match registers without
/// flickering. Allocation free on the hot path.
/// </summary>
public sealed class TargetMatcher
{
    // Per-window decay of the held similarity once the hold expires.
    private const float Decay = 0.85f;

    // Dla każdej pozycji wzorca pamiętamy długość dopasowanej sekwencji
    // i sumę podobieństw. Przejście od końca zachowuje stan poprzedniego okna.
    private readonly int[] _runs = new int[TargetSoundDetector.MaxTemplateFrames];
    private readonly float[] _scores = new float[TargetSoundDetector.MaxTemplateFrames];
    private readonly float[] _history;
    private int _historyIndex;

    // Minimum window RMS (full-scale, ≈ -46 dBFS) for a frame to be eligible to
    // match. The feature vector is amplitude-invariant, so near-silent channels —
    // hiss, room tone, faint bleed of the target into a neighbouring speaker — can
    // otherwise produce a high cosine score and a false marker in a "silent"
    // direction. Gating by energy rejects those without affecting an audible target.
    private const float MinDetectionRms = 0.005f;

    private readonly TargetSoundDetector _owner;
    private readonly float[] _window;
    private readonly float[] _feature;
    private int _windowFill;
    private float _similarity;
    private float _level;
    private int _holdCountdown;

    internal TargetMatcher(TargetSoundDetector owner)
    {
        _owner = owner;
        _window = new float[owner.FftSize];
        _feature = new float[owner.Bands];
        _history = new float[TargetSoundDetector.SequenceWindows * owner.Bands];
    }

    /// <summary>Current held similarity in [0,1].</summary>
    public float Similarity => _similarity;

    /// <summary>
    /// Window RMS captured at the matched peak (full-scale). Reflects how loud the
    /// target actually is in this direction, so the directional interpolation can
    /// weight by real energy rather than the amplitude-invariant similarity.
    /// </summary>
    public float Level => _level;

    /// <summary>Clears windowing and similarity state.</summary>
    public void Reset()
    {
        _windowFill = 0;
        _similarity = 0f;
        _level = 0f;
        _holdCountdown = 0;
        Array.Clear(_runs);
        Array.Clear(_scores);
        Array.Clear(_history);
        _historyIndex = 0;
    }

    private float MatchSequence(float rms)
    {
        if (rms < MinDetectionRms)
        {
            Array.Clear(_runs);
            Array.Clear(_scores);
            return 0;
        }
        int length = _owner.MatchLength;
        var oldest = _history.AsSpan(_historyIndex * _feature.Length, _feature.Length);
        _feature.CopyTo(oldest);
        _historyIndex = (_historyIndex + 1) % length;

        // Zmienny wzorzec wymaga również zmiany w słyszanym sygnale.
        // Pojedynczy stały ton może idealnie pasować do części nagrania.
        bool varied = !_owner.Varies;
        for (int k = 0; !varied && k < length; k++)
            varied = TargetSoundDetector.Similarity(_feature,
                _history.AsSpan(k * _feature.Length, _feature.Length)) < 0.96f;

        float best = 0;
        for (int t = _owner.TemplateCount - 1; t >= 0; t--)
        {
            float score = _owner.Score(t, _feature);
            if (score < _owner.Threshold)
            {
                _runs[t] = 0;
                _scores[t] = 0;
                continue;
            }
            int count = _runs[t] = t == 0 ? 1 : _runs[t - 1] + 1;
            float total = _scores[t] = t == 0 ? score : _scores[t - 1] + score;
            if (count >= length && varied)
                best = Math.Max(best, total / count);
        }
        return best;
    }

    /// <summary>Feeds a block of mono samples and updates <see cref="Similarity"/>.</summary>
    public void Process(ReadOnlySpan<float> mono)
    {
        if (!_owner.IsLoaded)
            return;

        int fft = _owner.FftSize;
        int hop = _owner.Hop;
        int i = 0;
        while (i < mono.Length)
        {
            int toCopy = Math.Min(fft - _windowFill, mono.Length - i);
            mono.Slice(i, toCopy).CopyTo(_window.AsSpan(_windowFill));
            _windowFill += toCopy;
            i += toCopy;

            if (_windowFill < fft)
                break;

            float frameRms = _owner.Extractor.Extract(_window, _feature, MinDetectionRms);
            // Energy gate: a near-silent window cannot host the target, so don't even
            // score it. This is the main defence against false markers in quiet
            // directions (the feature is amplitude-invariant, so hiss can score high).
            float frameScore = MatchSequence(frameRms);
            if (frameScore > 0 && frameScore >= _owner.Threshold)
            {
                if (frameScore > _similarity)
                {
                    _similarity = frameScore;
                    _level = frameRms;
                }
                _holdCountdown = _owner.HoldWindows;
            }

            // Hold the marker at its confirmed peak, then fade once the hold ends.
            if (_holdCountdown > 0)
            {
                _holdCountdown--;
            }
            else
            {
                _similarity *= Decay;
                _level *= Decay;
            }

            Array.Copy(_window, hop, _window, 0, fft - hop);
            _windowFill = fft - hop;
        }
    }
}
