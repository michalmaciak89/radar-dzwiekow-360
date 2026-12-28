// SPDX-FileCopyrightText: 2026 Michał Maciak (pirAACi)
// SPDX-License-Identifier: GPL-3.0-only
using System.Diagnostics;
using System.IO;
using AudioDirectionRadar.Audio;
using AudioDirectionRadar.Diagnostics;
using AudioDirectionRadar.Output;
using AudioDirectionRadar.Overlay;
using AudioDirectionRadar.Setup;
using Microsoft.Extensions.Logging;

namespace AudioDirectionRadar.Analysis;

/// <summary>
/// Przetwarza bloki na wątku przechwytywania. Każdy czytelnik otrzymuje
/// własną kopię klatki. Producent nigdy nie czeka na zakończenie renderowania.
/// </summary>
public sealed class AnalysisEngine : IDisposable
{
    private const int MaxChannels = 16;

    private readonly ILogger<AnalysisEngine> _logger;
    private readonly AudioCaptureService? _capture;
    private readonly object _publication = new();
    private int _session;
    private int _builtSession;
    private readonly DebugMetrics _metrics;

    private readonly RadarSnapshot[] _buffers =
    {
        new(MaxChannels),
        new(MaxChannels)
    };
    private int _writeIndex;
    private RadarSnapshot? _published;

    private IAudioAnalyzer? _analyzer;
    private volatile DownmixDetector? _downmix;
    private readonly TargetSoundLoader _targets;

    // FL/FR (and BL/BR) target hits are merged into a single FRONT/REAR marker
    // when balanced — same phantom-centre rule the ambient radar uses.
    private const float SymmetryTolerance = 0.35f;

    // Per-direction target matchers, rebuilt when the detector or channel count changes.
    private (int Channel, SpeakerPosition Position, double Angle, TargetMatcher Matcher)[] _targetMatchers =
        Array.Empty<(int, SpeakerPosition, double, TargetMatcher)>();

    // Reused for the interpolated target path (InterpolateDirection). Zone clustering
    // keeps the front/rear trios coherent; angle weight is energy × similarity so the
    // marker lands where the target is actually loudest.
    private readonly ZoneClusterer _targetZones = new();
    private readonly DirectionClusterer.Cluster[] _targetClusterOut = new DirectionClusterer.Cluster[MaxChannels];
    private TargetSoundDetector? _matchersForDetector;
    private volatile bool _targetOnly;
    private int _targetVersion;
    private int _matchedVersion;

    // Format fingerprint to detect when a rebuild is needed.
    private int _builtChannels = -1;
    private int _builtMask = -1;
    private int _builtRate = -1;

    private AnalysisParameters _params = AnalysisParameters.Default;
    private sealed record ParameterUpdate(AnalysisParameters Value);
    private ParameterUpdate? _pending;

    private volatile bool _targetEnabled;
    private volatile float _targetThreshold = 0.62f;
    private double _targetHoldSeconds = 2.0;

    public AnalysisEngine(
        ILogger<AnalysisEngine> logger,
        AudioCaptureService? capture,
        DebugMetrics metrics)
    {
        _logger = logger;
        _capture = capture;
        _metrics = metrics;
        _targets = new TargetSoundLoader(logger, (path, rate) =>
        {
            var detector = new TargetSoundDetector(rate);
            detector.Load(path);
            if (!detector.IsLoaded)
                throw new InvalidDataException("Próbka jest zbyt krótka lub zbyt cicha.");
            return detector;
        });
    }

    public RadarSnapshot? CurrentSnapshot => ReadSnapshot(new RadarSnapshot(MaxChannels));

    public RadarSnapshot? ReadSnapshot(RadarSnapshot destination)
    {
        lock (_publication)
        {
            if (_published is null || Stopwatch.GetElapsedTime(_published.TimestampTicks).TotalSeconds > 0.6)
                return null;
            destination.CopyFrom(_published);
            return destination;
        }
    }

    public string CurrentModeName { get; private set; } = "—";

    public void Start()
    {
        ArgumentNullException.ThrowIfNull(_capture);
        _capture.FrameAvailable += OnFrameAvailable;
        _capture.StatusChanged += OnStatusChanged;
        _capture.DeviceChanged += OnDeviceChanged;
    }

    private void OnDeviceChanged(object? sender, AudioDeviceInfo device) => ResetSession();

    private void OnStatusChanged(object? sender, CaptureStatus status)
    {
        if (status != CaptureStatus.Running)
            ResetSession();
    }

    internal void ResetSession()
    {
        lock (_publication)
        {
            Interlocked.Increment(ref _session);
            _published = null;
            CurrentModeName = "—";
            _metrics.Reset();
            CancelCapabilityTest();
        }
    }

    public void UpdateParameters(AnalysisParameters parameters) =>
        Interlocked.Exchange(ref _pending, new ParameterUpdate(parameters));

    // --- Target sound --------------------------------------------------------

    public bool IsTargetLoaded => _targets.Current?.IsLoaded ?? false;
    public string? TargetName => _targets.Current?.LoadedName;
    public string? TargetLoadError => _targets.Error;
    public bool TargetEnabled => _targetEnabled;

    public void SetTargetEnabled(bool enabled)
    {
        if (_targetEnabled == enabled)
            return;
        _targetEnabled = enabled;
        InvalidateTargets();
    }

    private void InvalidateTargets()
    {
        lock (_publication)
        {
            Interlocked.Increment(ref _targetVersion);
            _published?.BeginTargets();
        }
    }

    /// <summary>
    /// When true (and a target is loaded and detection enabled), the radar shows
    /// only the target markers and suppresses the ambient directional activity.
    /// </summary>
    public void SetTargetOnly(bool enabled) => _targetOnly = enabled;

    public void SetTargetThreshold(float threshold)
    {
        _targetThreshold = Math.Clamp(threshold, 0f, 1f);
    }

    /// <summary>Sets how long a detected target marker is held before it fades.</summary>
    public void SetTargetHold(double seconds)
    {
        Volatile.Write(ref _targetHoldSeconds, Math.Clamp(seconds, 0.1, 10.0));
    }

    /// <summary>
    /// Loads a target sound. The fingerprint is built on a background thread (file
    /// I/O + FFT) so the capture thread is never blocked; the detector is swapped
    /// in atomically when ready.
    /// </summary>
    public void LoadTarget(string path) => _ = LoadTargetAsync(path);

    internal Task LoadTargetAsync(string path)
    {
        var loading = _targets.SelectAsync(path);
        InvalidateTargets();
        return loading;
    }

    public void ClearTarget()
    {
        _targets.Clear();
        InvalidateTargets();
    }

    // --- Capability test -----------------------------------------------------

    // Każda próba ma własny akumulator. Po publikacji ostatniej porcji
    // audio detektor jest tylko odczytywany, aż użytkownik rozpocznie nową próbę.
    public bool StartCapabilityTest()
    {
        lock (_publication)
        {
            if (_capture?.Status != CaptureStatus.Running || _capture.CurrentLayout is not { } layout ||
                _capture.CurrentDevice is not { } device)
                return false;
            _downmix = new DownmixDetector(layout, device.SampleRate, seconds: 8);
            return true;
        }
    }

    public void CancelCapabilityTest() => _downmix = null;
    public bool Testing => _downmix is not null;
    public double CapabilityProgress => _downmix?.Progress ?? 0;
    public bool CapabilityReady => _downmix?.HasEnoughData ?? false;

    public CapabilityResult? EvaluateCapability()
    {
        lock (_publication)
        {
            if (_downmix is not { HasEnoughData: true } test || _capture?.CurrentDevice is not { } device)
                return null;
            _downmix = null;
            return test.Evaluate(device, VirtualDeviceService.IsVirtualName(device.FriendlyName));
        }
    }

    // --- Hot path ------------------------------------------------------------

    private void OnFrameAvailable(object? sender, AudioFrame frame)
        => ProcessFrame(frame);

    internal void ProcessFrame(AudioFrame frame)
    {
        int session = Volatile.Read(ref _session);
        int targetVersion = Volatile.Read(ref _targetVersion);
        if (_builtSession != session)
        {
            _builtSession = session;
            _builtChannels = -1;
        }
        if (_matchedVersion != targetVersion)
        {
            _matchersForDetector = null;
            _matchedVersion = targetVersion;
        }
        if (Interlocked.Exchange(ref _pending, null) is { } pending && _params != pending.Value)
        {
            _params = pending.Value;
            _analyzer?.UpdateParameters(_params);
        }
        EnsureForFormat(frame);

        var analyzer = _analyzer;
        if (analyzer is null)
            return;

        var back = _buffers[_writeIndex];
        analyzer.Analyze(frame, back);

        back.BeginTargets();
        var target = _targets.Current;
        if (_targetEnabled && target is { IsLoaded: true })
        {
            EnsureTargetMatchers(frame, target);
            float threshold = target.Threshold = _targetThreshold;
            target.HoldSeconds = Volatile.Read(ref _targetHoldSeconds);

            // Update every matcher before grouping, so the collapse/interpolation
            // decision sees this frame's similarities.
            foreach (var entry in _targetMatchers)
                entry.Matcher.Process(frame.Channel(entry.Channel).AsSpan(0, frame.FrameCount));

            if (frame.ChannelCount == 2)
            {
                foreach (var entry in _targetMatchers)
                    if (entry.Matcher.Similarity >= threshold)
                        back.AddTarget(new TargetMarker(entry.Angle, entry.Matcher.Similarity));
            }
            else if (_params.InterpolateDirection)
            {
                EmitTargetsInterpolated(back, threshold);
            }
            else
            {
                bool collapse = _params.CollapseSymmetricFront;
                EmitTargetGroup(back, threshold, SpeakerPosition.FrontLeft, SpeakerPosition.FrontRight,
                    SpeakerPosition.FrontCenter, centreAngle: 0, collapse);
                EmitTargetGroup(back, threshold, SpeakerPosition.BackLeft, SpeakerPosition.BackRight,
                    SpeakerPosition.BackCenter, centreAngle: 180, collapse);

                // Sides and any unmapped/generic matchers are emitted at their own angle.
                foreach (var entry in _targetMatchers)
                {
                    if (IsFrontOrRearGroup(entry.Position))
                        continue;
                    if (entry.Matcher.Similarity >= threshold)
                        back.AddTarget(new TargetMarker(entry.Angle, entry.Matcher.Similarity));
                }
            }

            // Target-only mode: drop the ambient directions, keep just the markers.
            if (_targetOnly)
                back.BeginDirections();
        }
        else if (target is null && _matchersForDetector is not null)
        {
            _targetMatchers = Array.Empty<(int, SpeakerPosition, double, TargetMatcher)>();
            _matchersForDetector = null;
        }

        if (_downmix is { HasEnoughData: false } test && session == Volatile.Read(ref _session))
            test.Accumulate(frame);

        back.TimestampTicks = Stopwatch.GetTimestamp();
        // Podczas krótkiej kopii czytelnika można pominąć publikację jednej
        // klatki bez blokowania wątku audio. Żaden czytelnik nie trzyma bufora.
        if (!Monitor.TryEnter(_publication))
            return;
        try
        {
            if (session != _session)
                return;
            if (targetVersion != _targetVersion)
                back.BeginTargets();
            _published = back;
            _writeIndex ^= 1;
            CurrentModeName = analyzer.ModeName;
            _metrics.RecordBuffer(frame.FrameCount * 1000.0 / frame.SampleRate);
        }
        finally { Monitor.Exit(_publication); }
    }

    private void EnsureForFormat(AudioFrame frame)
    {
        var layout = frame.Layout;
        if (frame.ChannelCount == _builtChannels &&
            layout.ChannelMask == _builtMask &&
            frame.SampleRate == _builtRate)
        {
            return;
        }

        _analyzer?.Dispose();

        int maxBlock = Math.Max(frame.Capacity, frame.SampleRate / 4);
        var topology = ChannelMapper.ClassifyTopology(layout);
        _analyzer = topology switch
        {
            InputTopology.Stereo => new StereoAnalyzer(layout, frame.SampleRate, maxBlock, _params),
            InputTopology.RealSurround71 or InputTopology.RealSurround51 or InputTopology.VirtualSurround
                => new SurroundAnalyzer(layout, frame.SampleRate, maxBlock, _params),
            _ => new AmbientAnalyzer(layout, frame.SampleRate, maxBlock, _params)
        };

        _matchersForDetector = null; // także po zmianie maski przy niezmienionej liczbie kanałów

        _builtChannels = frame.ChannelCount;
        _builtMask = layout.ChannelMask;
        bool rateChanged = _builtRate != frame.SampleRate;
        _builtRate = frame.SampleRate;

        // Reload the target fingerprint at the new sample rate if one is loaded.
        if (rateChanged)
            _ = _targets.SetSampleRateAsync(frame.SampleRate);

        _logger.LogInformation(
            "Uruchomiono analizator {Mode} ({Channels} kan., {Rate} Hz).",
            _analyzer.ModeName, frame.ChannelCount, frame.SampleRate);
    }

    /// <summary>
    /// Odtwarza detektory przy zmianie sesji, formatu, maski lub wzorca.
    /// </summary>
    private void EnsureTargetMatchers(AudioFrame frame, TargetSoundDetector detector)
    {
        if (ReferenceEquals(detector, _matchersForDetector))
            return;

        var layout = frame.Layout;
        var list = new List<(int, SpeakerPosition, double, TargetMatcher)>();
        for (int ch = 0; ch < frame.ChannelCount; ch++)
        {
            var pos = layout.IndexToPosition[ch];
            double angle = frame.ChannelCount == 2
                ? (ch == 0 ? StereoAnalyzer.LeftAngle : StereoAnalyzer.RightAngle)
                : HrtfDataset.AngleForPosition(pos);
            if (double.IsNaN(angle))
                continue; // skip LFE / unmapped channels
            list.Add((ch, pos, angle, detector.CreateMatcher()));
        }

        // Generic layouts may expose no mappable positions — fall back to a single
        // matcher on channel 0 so detection still works (front marker).
        if (list.Count == 0 && frame.ChannelCount > 0)
            list.Add((0, SpeakerPosition.None, 0d, detector.CreateMatcher()));

        _targetMatchers = list.ToArray();
        _matchersForDetector = detector;
    }

    /// <summary>True for the positions handled by the FRONT/REAR collapse groups.</summary>
    private static bool IsFrontOrRearGroup(SpeakerPosition position) =>
        position is SpeakerPosition.FrontLeft or SpeakerPosition.FrontRight or SpeakerPosition.FrontCenter
                 or SpeakerPosition.BackLeft or SpeakerPosition.BackRight or SpeakerPosition.BackCenter;

    /// <summary>Current target similarity for a position, or -1 if no matcher tracks it.</summary>
    private float TargetSimilarityFor(SpeakerPosition position)
    {
        foreach (var entry in _targetMatchers)
            if (entry.Position == position)
                return entry.Matcher.Similarity;
        return -1f;
    }

    /// <summary>
    /// Emits target markers using the same vector-sum interpolation as the ambient
    /// radar, but weighted by <c>energy × similarity</c>. Similarity gates which
    /// directions take part (only confirmed matches) and sets each marker's
    /// confidence; the per-channel energy decides the angle, so a faint bleed of the
    /// target into a neighbouring speaker (high similarity, low energy) barely shifts
    /// the marker instead of dragging it to a false midpoint. Supersedes the
    /// FRONT/REAR collapse, exactly as interpolation does on the ambient path.
    /// </summary>
    private void EmitTargetsInterpolated(RadarSnapshot back, float threshold)
    {
        _targetZones.Begin();
        foreach (var entry in _targetMatchers)
        {
            float similarity = entry.Matcher.Similarity;
            if (similarity < threshold)
                continue;

            // Energy at the matched peak weights the angle; keep a tiny floor so a
            // confirmed match is never dropped if its level has decayed to ~0.
            double angleWeight = Math.Max(entry.Matcher.Level, 1e-4f) * similarity;
            _targetZones.Add(entry.Angle, angleWeight, similarity, entry.Position);
        }

        int count = _targetZones.Build(_targetClusterOut);
        for (int i = 0; i < count; i++)
        {
            var c = _targetClusterOut[i];
            back.AddTarget(new TargetMarker(c.Angle, c.ReportValue));
        }
    }

    /// <summary>
    /// Emits target markers for a left/right pair plus its centre, collapsing a
    /// balanced pair into one FRONT/REAR marker — the same phantom-centre rule the
    /// ambient radar uses, so target markers and ambient wedges agree.
    /// </summary>
    private void EmitTargetGroup(RadarSnapshot back, float threshold, SpeakerPosition left,
        SpeakerPosition right, SpeakerPosition centre, double centreAngle, bool collapse)
    {
        float l = TargetSimilarityFor(left);
        float r = TargetSimilarityFor(right);
        float c = TargetSimilarityFor(centre);
        bool lOn = l >= threshold;
        bool rOn = r >= threshold;
        bool cOn = c >= threshold;

        bool balanced = collapse && lOn && rOn
                        && Math.Abs(l - r) <= SymmetryTolerance * (l + r);

        if (balanced)
        {
            float merged = Math.Max(Math.Max(l, r), c < 0f ? 0f : c);
            back.AddTarget(new TargetMarker(centreAngle, merged));
            return;
        }

        if (cOn)
            back.AddTarget(new TargetMarker(centreAngle, c));
        if (lOn)
            back.AddTarget(new TargetMarker(HrtfDataset.AngleForPosition(left), l));
        if (rOn)
            back.AddTarget(new TargetMarker(HrtfDataset.AngleForPosition(right), r));
    }

    public void Dispose()
    {
        if (_capture != null)
        {
            _capture.FrameAvailable -= OnFrameAvailable;
            _capture.StatusChanged -= OnStatusChanged;
            _capture.DeviceChanged -= OnDeviceChanged;
        }
        _analyzer?.Dispose();
        _targets.Clear();
    }
}
