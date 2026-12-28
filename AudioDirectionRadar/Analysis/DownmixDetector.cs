// SPDX-FileCopyrightText: 2026 Michał Maciak (pirAACi)
// SPDX-License-Identifier: GPL-3.0-only
using AudioDirectionRadar.Audio;

namespace AudioDirectionRadar.Analysis;

/// <summary>
/// The real downmix-detection heuristic that distinguishes a genuine discrete
/// surround stream (category A) from an endpoint that merely <i>reports</i>
/// surround while carrying a stereo/upmixed signal (category B). It does not
/// trust the reported channel count — it verifies it (specification §6).
///
/// <para>
/// Feed it frames with <see cref="Accumulate"/> while the user plays a surround
/// test signal, then call <see cref="Evaluate"/>. Accumulation is allocation
/// free and runs on the capture thread.
/// </para>
/// </summary>
public sealed class DownmixDetector
{
    // Minimum amount of audio (in samples) before a verdict is meaningful.
    private readonly double _seconds;
    private const double SilenceFloor = 0.0008;       // linear RMS treated as silence
    private const double SurroundQuietRatio = 0.06;   // surround vs front energy
    private const double DuplicateCorrelation = 0.985; // ≈ identical channels

    private readonly ChannelLayout _layout;
    private readonly int _sampleRate;
    private readonly double[] _sumSquares;

    // Pearson accumulators for the diagnostic channel pairs.
    private readonly (int A, int B)[] _pairs;
    private readonly double[] _pairXy;
    private readonly double[] _pairXx;
    private readonly double[] _pairYy;

    private long _sampleCount;

    public DownmixDetector(ChannelLayout layout, int sampleRate, double seconds = 1.5)
    {
        _seconds = seconds;
        _layout = layout;
        _sampleRate = sampleRate;
        _sumSquares = new double[layout.ChannelCount];

        // Sprawdzaj również duplikaty między bokami, tyłem i kanałem centralnym.
        var pairs = new List<(int, int)>();
        for (int a = 0; a < layout.ChannelCount; a++)
            for (int b = 0; b < a; b++)
                if (Directional(a) && Directional(b))
                    pairs.Add((a, b));
        _pairs = pairs.ToArray();
        _pairXy = new double[_pairs.Length];
        _pairXx = new double[_pairs.Length];
        _pairYy = new double[_pairs.Length];
    }

    private bool Directional(int ch) => _layout.IndexToPosition[ch] is not
        (SpeakerPosition.LowFrequency or SpeakerPosition.None);

    /// <summary>True once enough audio has been collected for a verdict.</summary>
    public bool HasEnoughData => Volatile.Read(ref _sampleCount) >= (long)(_seconds * _sampleRate);

    /// <summary>Fraction of the required window collected so far, clamped to [0,1].</summary>
    public double Progress =>
        Math.Clamp(Volatile.Read(ref _sampleCount) / (_seconds * _sampleRate), 0d, 1d);

    /// <summary>Accumulates statistics for one frame. Allocation free.</summary>
    public void Accumulate(AudioFrame frame)
    {
        int count = frame.FrameCount;
        int channels = Math.Min(frame.ChannelCount, _sumSquares.Length);

        for (int ch = 0; ch < channels; ch++)
        {
            var samples = frame.Channel(ch);
            double sum = 0d;
            for (int i = 0; i < count; i++)
            {
                float s = samples[i];
                sum += s * (double)s;
            }
            _sumSquares[ch] += sum;
        }

        for (int p = 0; p < _pairs.Length; p++)
        {
            var (a, b) = _pairs[p];
            var sa = frame.Channel(a);
            var sb = frame.Channel(b);
            double xy = 0d, xx = 0d, yy = 0d;
            for (int i = 0; i < count; i++)
            {
                double x = sa[i];
                double y = sb[i];
                xy += x * y;
                xx += x * x;
                yy += y * y;
            }
            _pairXy[p] += xy;
            _pairXx[p] += xx;
            _pairYy[p] += yy;
        }

        Interlocked.Add(ref _sampleCount, count);
    }

    /// <summary>Clears all accumulated statistics.</summary>
    public void Reset()
    {
        Array.Clear(_sumSquares);
        Array.Clear(_pairXy);
        Array.Clear(_pairXx);
        Array.Clear(_pairYy);
        _sampleCount = 0;
    }

    /// <summary>
    /// Produces a verdict from the accumulated statistics. <paramref name="isVirtualDevice"/>
    /// tells the detector whether a 7.1-capable endpoint is VB-CABLE (Topology B)
    /// rather than real hardware (Topology A) — this cannot be inferred from the
    /// audio alone.
    /// </summary>
    public CapabilityResult Evaluate(AudioDeviceInfo device, bool isVirtualDevice)
    {
        var rms = new float[_layout.ChannelCount];
        double n = Math.Max(_sampleCount, 1);
        for (int ch = 0; ch < _layout.ChannelCount; ch++)
            rms[ch] = (float)Math.Sqrt(_sumSquares[ch] / n);

        var topology = ChannelMapper.ClassifyTopology(_layout);
        bool stereo = _layout.ChannelCount == 2;
        bool surround = topology is InputTopology.RealSurround51 or InputTopology.RealSurround71;
        var missing = new List<string>();
        double front = 0, rear = 0, maxCorrelation = 0;
        for (int i = 0; i < rms.Length; i++)
        {
            if (!Directional(i))
                continue;
            var position = _layout.IndexToPosition[i];
            if (rms[i] < SilenceFloor)
                missing.Add(ChannelMapper.Label(position, i));
            if (position is SpeakerPosition.FrontLeft or SpeakerPosition.FrontRight)
                front = Math.Max(front, rms[i]);
            if (position is SpeakerPosition.SideLeft or SpeakerPosition.SideRight or SpeakerPosition.BackLeft or SpeakerPosition.BackRight)
                rear = Math.Max(rear, rms[i]);
        }

        for (int p = 0; p < _pairs.Length; p++)
        {
            var (a, b) = _pairs[p];
            if (rms[a] < SilenceFloor || rms[b] < SilenceFloor)
                continue;
            double denom = Math.Sqrt(_pairXx[p] * _pairYy[p]);
            if (denom > 1e-12)
                maxCorrelation = Math.Max(maxCorrelation, Math.Abs(_pairXy[p] / denom));
        }

        bool hasRear = rear >= SilenceFloor && rear >= front * SurroundQuietRatio;
        bool repeated = maxCorrelation > DuplicateCorrelation;
        bool known = _layout.Has(SpeakerPosition.FrontCenter) && _layout.Has(SpeakerPosition.LowFrequency)
            && _layout.IndexToPosition.All(p => p != SpeakerPosition.None)
            && _layout.ChannelCount == (topology == InputTopology.RealSurround71 ? 8 : 6);
        bool verified = surround && known && HasEnoughData && missing.Count == 0 && hasRear && !repeated;
        bool spatial = stereo && device.SampleRate == 48000 && device.BitsPerSample == 16;
        string format = topology == InputTopology.RealSurround71 ? "7.1" : "5.1";
        var fallback = surround ? InputTopology.Stereo : topology;
        var confidence = CapabilityConfidence.Low;
        string verdict, hint;
        if (stereo)
        {
            confidence = CapabilityConfidence.High;
            verdict = "Urządzenie udostępnia stereo.";
            hint = "Radar rozróżnia lewo i prawo. " + (spatial
                ? "Jeśli oczekujesz 7.1, sprawdź, czy w Windows wyłączono dźwięk przestrzenny."
                : "Aby rozróżnić przód i tył, wybierz wyjście 5.1 lub 7.1.");
        }
        else if (!surround || !known)
        {
            verdict = "Niestandardowy układ kanałów.";
            hint = "Sprawdź konfigurację głośników w systemie Windows.";
        }
        else if (!HasEnoughData || (front < SilenceFloor && rear < SilenceFloor))
        {
            verdict = "Za mało sygnału do oceny.";
            hint = "Włącz test głośników w Windows i spróbuj ponownie.";
        }
        else if (verified)
        {
            confidence = CapabilityConfidence.High;
            verdict = $"Wykryto różne sygnały we wszystkich kanałach kierunkowych {format}.";
            hint = isVirtualDevice ? "Do odsłuchu wirtualnego wyjścia wybierz słuchawki." :
                "Możesz korzystać z radaru przestrzennego.";
        }
        else if (repeated || !hasRear)
        {
            confidence = CapabilityConfidence.Medium;
            verdict = repeated ? "Część kanałów powiela ten sam sygnał." : "Brak wyraźnego sygnału z boku lub z tyłu.";
            hint = $"Format {format} nie został potwierdzony. Sprawdź każdy głośnik osobno i wyłącz powielanie stereo.";
        }
        else
        {
            verdict = $"Nie potwierdzono wszystkich kierunków {format}.";
            hint = "Odtwórz test każdego głośnika i powtórz pomiar.";
        }
        if (surround && missing.Count > 0)
            hint += $" Bez sygnału — {string.Join(", ", missing)}.";

        return new CapabilityResult
        {
            RecommendedTopology = verified ? (isVirtualDevice ? InputTopology.VirtualSurround : topology) : fallback,
            Confidence = confidence,
            SurroundChannelsActive = hasRear,
            ChannelsIndependent = verified || (stereo && !repeated && missing.Count == 0 && HasEnoughData),
            MaxPairCorrelation = maxCorrelation,
            ChannelRms = rms,
            PossibleSpatialSoundConflict = spatial,
            Verdict = verdict,
            Recommendation = hint
        };
    }
}
