// SPDX-FileCopyrightText: 2026 Michał Maciak (pirAACi)
// SPDX-License-Identifier: GPL-3.0-only
using AudioDirectionRadar.Audio;
using AudioDirectionRadar.Overlay;

namespace AudioDirectionRadar.Analysis;

/// <summary>
/// Shared implementation of the ambient directional pipeline (specification §8):
/// <c>Band-Pass → RMS → Peak → Noise Gate → EMA → Normalisation</c>. Concrete
/// analyzers decide which channels map to which radar angles; this base owns the
/// DSP, the pre-allocated scratch buffers, and the per-channel smoothing so no
/// analyzer allocates on the capture thread.
/// </summary>
public abstract class DirectionalAnalyzerBase : IAudioAnalyzer
{
    /// <summary>Canonical radar angle (degrees clockwise from front) per position.</summary>
    protected static readonly IReadOnlyDictionary<SpeakerPosition, double> SpeakerAngles =
        new Dictionary<SpeakerPosition, double>
        {
            [SpeakerPosition.FrontCenter] = 0,
            [SpeakerPosition.FrontRight] = 45,
            [SpeakerPosition.FrontRightOfCenter] = 22.5,
            [SpeakerPosition.SideRight] = 90,
            [SpeakerPosition.BackRight] = 135,
            [SpeakerPosition.BackCenter] = 180,
            [SpeakerPosition.BackLeft] = 225,
            [SpeakerPosition.SideLeft] = 270,
            [SpeakerPosition.FrontLeftOfCenter] = 337.5,
            [SpeakerPosition.FrontLeft] = 315
        };

    protected readonly int SampleRate;
    protected readonly ChannelLayout Layout;

    private readonly BandPassFilter _bandPass;
    private readonly SmoothingFilter _smoothing;
    private readonly float[] _scratch;
    private readonly float[] _rms;
    private readonly float[] _peak;

    // Optional interpolated emission paths. Greedy ring clustering for generic
    // layouts; fixed-zone clustering for known surround layouts (front/rear never
    // tear). Output buffer is shared (same Cluster type) and sized to the channel
    // count so the hot path never allocates.
    private readonly DirectionClusterer _clusterer;
    private readonly ZoneClusterer _zones;
    private readonly DirectionClusterer.Cluster[] _clusterOut;

    private AnalysisParameters _params;

    /// <summary>Current user parameters, for analyzers that need extra options.</summary>
    protected AnalysisParameters CurrentParameters => _params;

    protected DirectionalAnalyzerBase(ChannelLayout layout, int sampleRate, int maxBlock, AnalysisParameters parameters)
    {
        Layout = layout;
        SampleRate = sampleRate;
        _params = parameters;
        _bandPass = new BandPassFilter(layout.ChannelCount, sampleRate, parameters.BandLowHz, parameters.BandHighHz);
        _smoothing = new SmoothingFilter(layout.ChannelCount, parameters.SmoothingAttack, parameters.SmoothingRelease);
        _scratch = new float[Math.Max(maxBlock, 1)];
        _rms = new float[layout.ChannelCount];
        _peak = new float[layout.ChannelCount];
        _clusterer = new DirectionClusterer(layout.ChannelCount);
        _zones = new ZoneClusterer();
        _clusterOut = new DirectionClusterer.Cluster[Math.Max(layout.ChannelCount, 1)];
    }

    public abstract string ModeName { get; }

    public void UpdateParameters(AnalysisParameters parameters)
    {
        if (parameters.BandLowHz != _params.BandLowHz || parameters.BandHighHz != _params.BandHighHz)
            _bandPass.Configure(SampleRate, parameters.BandLowHz, parameters.BandHighHz);
        _params = parameters;
        _smoothing.SetCoefficients(parameters.SmoothingAttack, parameters.SmoothingRelease);
    }

    /// <summary>
    /// Runs the band-pass → RMS/peak stage for every channel and records the raw
    /// per-channel diagnostics. Concrete analyzers then call
    /// <see cref="IntensityFor"/> for the channels they care about.
    /// </summary>
    protected void ComputeChannelEnergies(AudioFrame frame)
    {
        int count = Math.Min(frame.FrameCount, _scratch.Length);
        for (int ch = 0; ch < Layout.ChannelCount; ch++)
        {
            var src = frame.Channel(ch).AsSpan(0, count);
            var work = _scratch.AsSpan(0, count);
            _bandPass.Process(ch, src, work, count);
            RmsPeakCalculator.Compute(work, out float rms, out float peak);
            _rms[ch] = rms;
            _peak[ch] = peak;
        }
    }

    /// <summary>
    /// Turns a channel's band-passed RMS into a smoothed, gated, normalised
    /// intensity in [0,1]. Returns 0 for an out-of-range or sub-gate channel.
    /// </summary>
    protected float IntensityFor(int channelIndex)
    {
        if (channelIndex < 0 || channelIndex >= Layout.ChannelCount)
            return 0f;

        float rms = _rms[channelIndex];
        // Noise gate: silence anything below the floor so room tone / hiss does
        // not light up the radar.
        if (rms < _params.NoiseGate)
            rms = 0f;

        // Normalise against the reference RMS, apply sensitivity, then smooth.
        float normalised = rms / _params.NormalizationReference * _params.Sensitivity;
        if (normalised > 1f)
            normalised = 1f;

        // DRC: a gamma curve (<1) lifts quiet sounds — footsteps become visible —
        // while the top of the range barely moves, so loud sounds (gunfire) no
        // longer saturate the whole radar. Contrast = 1 is linear (off).
        if (_params.Contrast < 1f && normalised > 0f)
            normalised = MathF.Pow(normalised, _params.Contrast);

        return _smoothing.Process(channelIndex, normalised);
    }

    /// <summary>Clears the interpolation candidate buffer before a new frame.</summary>
    protected void BeginCandidates() => _clusterer.Begin();

    /// <summary>
    /// Records one active speaker as an interpolation candidate, weighted by its
    /// energy. Sub-zero intensities are ignored by the clusterer.
    /// </summary>
    protected void AddCandidate(double angleDegrees, float intensity, SpeakerPosition position) =>
        _clusterer.Add(angleDegrees, intensity, intensity, position);

    /// <summary>
    /// Emits one vector-sum (interpolated) direction per cluster of adjacent active
    /// speakers: a sound between two speakers lands between them; a clearly louder
    /// speaker pulls the marker onto itself. Interpolation applies uniformly around
    /// the whole ring — the front and rear L/R pairs phantom-centre exactly like the
    /// side pairs — so the separate front/rear collapse option is unnecessary here.
    /// See <see cref="DirectionClusterer"/>.
    /// </summary>
    protected void EmitClustered(RadarSnapshot output)
    {
        int count = _clusterer.Build(_clusterOut);
        for (int i = 0; i < count; i++)
        {
            var c = _clusterOut[i];
            output.AddDirection(new DirectionIntensity(c.Angle, c.ReportValue, c.Dominant));
        }
    }

    /// <summary>Clears the zone accumulators before adding this frame's candidates.</summary>
    protected void BeginZones() => _zones.Begin();

    /// <summary>Adds one active speaker to its zone (FRONT/REAR/SIDE), weighted by energy.</summary>
    protected void AddZoneCandidate(double angleDegrees, float intensity, SpeakerPosition position) =>
        _zones.Add(angleDegrees, intensity, intensity, position);

    /// <summary>
    /// Emits one interpolated marker per active zone. The front and rear trios each
    /// collapse to a single coherent marker (never torn or absorbed by a side), with
    /// the angle interpolated within the zone. See <see cref="ZoneClusterer"/>.
    /// </summary>
    protected void EmitZonal(RadarSnapshot output)
    {
        int count = _zones.Build(_clusterOut);
        for (int i = 0; i < count; i++)
        {
            var c = _clusterOut[i];
            output.AddDirection(new DirectionIntensity(c.Angle, c.ReportValue, c.Dominant));
        }
    }

    /// <summary>Writes the per-channel diagnostic metrics into the snapshot.</summary>
    protected void PublishChannelMetrics(RadarSnapshot output) =>
        output.SetChannelMetrics(_rms, _peak);

    public abstract void Analyze(AudioFrame frame, RadarSnapshot output);

    public void Reset()
    {
        _bandPass.Reset();
        _smoothing.Reset();
        Array.Clear(_rms);
        Array.Clear(_peak);
    }

    public virtual void Dispose() { }
}
