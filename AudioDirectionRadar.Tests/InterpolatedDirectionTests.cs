// SPDX-FileCopyrightText: 2026 Michał Maciak (pirAACi)
// SPDX-License-Identifier: GPL-3.0-only
using AudioDirectionRadar.Analysis;
using AudioDirectionRadar.Audio;
using AudioDirectionRadar.Overlay;
using Xunit;

namespace AudioDirectionRadar.Tests;

/// <summary>
/// Verifies the clustered/interpolated directional path (the option inspired by the
/// competitor radars): a sound between two speakers lands between them, a clearly
/// louder speaker pulls the marker onto itself, and well-separated sources stay as
/// distinct markers (the multi-source guarantee).
/// </summary>
public class InterpolatedDirectionTests
{
    private const int SampleRate = 48000;
    private const int FrameCount = 4800; // 100 ms blocks
    private const double SignalHz = 800; // comfortably inside the 150–2500 Hz band

    private const int Mask71 = (int)(SpeakerPosition.FrontLeft | SpeakerPosition.FrontRight |
                                     SpeakerPosition.FrontCenter | SpeakerPosition.LowFrequency |
                                     SpeakerPosition.BackLeft | SpeakerPosition.BackRight |
                                     SpeakerPosition.SideLeft | SpeakerPosition.SideRight);

    // 7.1 channel indices for Mask71 (ascending bit order): FL=0 FR=1 FC=2 LFE=3 BL=4 BR=5 SL=6 SR=7.
    private const int FL = 0, FR = 1, FC = 2, BL = 4, BR = 5, SL = 6, SR = 7;

    private static AnalysisParameters Params(float normalizationReference = 0.05f, bool collapse = true,
        float contrast = 1.0f) => new(
        Sensitivity: 1.0f,
        NoiseGate: 0.0005f,
        SmoothingAttack: 1.0f,   // settle in a single block so the test reads the steady value
        SmoothingRelease: 1.0f,
        BandLowHz: 150,
        BandHighHz: 2500,
        NormalizationReference: normalizationReference,
        CollapseSymmetricFront: collapse,
        InterpolateDirection: true,
        Contrast: contrast);

    private static DirectionIntensity[] RunSurround(AnalysisParameters parameters, Action<AudioFrame> fill)
    {
        var frame = TestSignals.MakeFrame(8, Mask71, SampleRate, FrameCount);
        fill(frame);

        using var analyzer = new SurroundAnalyzer(frame.Layout, SampleRate, FrameCount, parameters);
        var snapshot = new RadarSnapshot(16);
        // Run several blocks so the IIR band-pass reaches steady state before we read.
        for (int i = 0; i < 30; i++)
            analyzer.Analyze(frame, snapshot);
        return snapshot.Directions.ToArray();
    }

    private static double AngularDiff(double a, double b)
    {
        double d = Math.Abs(a - b) % 360.0;
        return d > 180.0 ? 360.0 - d : d;
    }

    [Fact]
    public void BalancedFrontPair_CollapsesToFront()
    {
        var dirs = RunSurround(Params(), f =>
        {
            TestSignals.FillSine(f, FL, SignalHz, 0.3);
            TestSignals.FillSine(f, FR, SignalHz, 0.3);
        });

        var dir = Assert.Single(dirs);
        Assert.True(AngularDiff(dir.AngleDegrees, 0) < 5,
            $"expected a phantom-centre marker near 0°, got {dir.AngleDegrees:0.0}°");
    }

    [Fact]
    public void FrontPair_PhantomCentres_RegardlessOfCollapseOption()
    {
        // Interpolation works uniformly around the ring: the 90°-apart front pair
        // phantom-centres to a single FRONT marker whether or not the separate
        // collapse option is set — so that option is redundant under interpolation.
        var dirs = RunSurround(Params(collapse: false), f =>
        {
            TestSignals.FillSine(f, FL, SignalHz, 0.3);
            TestSignals.FillSine(f, FR, SignalHz, 0.3);
        });

        var dir = Assert.Single(dirs);
        Assert.True(AngularDiff(dir.AngleDegrees, 0) < 5,
            $"expected a phantom-centre marker near 0° even with collapse off, got {dir.AngleDegrees:0.0}°");
    }

    [Fact]
    public void BalancedRearPair_CollapsesToRear()
    {
        var dirs = RunSurround(Params(), f =>
        {
            TestSignals.FillSine(f, BL, SignalHz, 0.3);
            TestSignals.FillSine(f, BR, SignalHz, 0.3);
        });

        var dir = Assert.Single(dirs);
        Assert.True(AngularDiff(dir.AngleDegrees, 180) < 5,
            $"expected a phantom-rear marker near 180°, got {dir.AngleDegrees:0.0}°");
    }

    [Fact]
    public void UnbalancedFrontPair_LeansTowardTheLouderSide()
    {
        // FL louder than FR → the single front marker sits between front-centre (0°)
        // and front-left (315°), i.e. in (315°, 360°), not snapped to either speaker.
        var dirs = RunSurround(Params(normalizationReference: 1.0f), f =>
        {
            TestSignals.FillSine(f, FL, SignalHz, 0.40);
            TestSignals.FillSine(f, FR, SignalHz, 0.10);
        });

        var dir = Assert.Single(dirs);
        Assert.True(dir.AngleDegrees > 315 && dir.AngleDegrees < 360,
            $"expected an interpolated front angle leaning left, got {dir.AngleDegrees:0.0}°");
    }

    [Fact]
    public void Drc_LiftsQuietSound_RelativeToLinear()
    {
        // A quiet source (normalised ≈ 0.2). DRC (gamma < 1) must raise its radar
        // intensity above the linear reading, so footsteps become more visible.
        void FillQuiet(AudioFrame f) => TestSignals.FillSine(f, SR, SignalHz, 0.28); // rms ≈ 0.2 at reference 1.0

        double linear = RunSurround(Params(normalizationReference: 1.0f, contrast: 1.0f), FillQuiet)[0].Intensity;
        double drc = RunSurround(Params(normalizationReference: 1.0f, contrast: 0.5f), FillQuiet)[0].Intensity;

        Assert.True(drc > linear + 0.05,
            $"DRC should lift the quiet sound: linear={linear:0.000}, drc={drc:0.000}");
        // Sub-unity input must stay within range.
        Assert.True(drc <= 1.0, $"DRC intensity out of range: {drc:0.000}");
    }

    [Fact]
    public void SingleSpeaker_PointsAtThatSpeaker()
    {
        var dirs = RunSurround(Params(), f => TestSignals.FillSine(f, SR, SignalHz, 0.3));

        var dir = Assert.Single(dirs);
        Assert.True(AngularDiff(dir.AngleDegrees, 90) < 5,
            $"expected ~90° (side-right), got {dir.AngleDegrees:0.0}°");
    }

    [Fact]
    public void FrontCornerAndSide_AreSeparateZones()
    {
        // FR (45°) is a FRONT speaker, SR (90°) is the SIDE — different zones, so they
        // are NOT merged into one interpolated dot. This is what keeps an active side
        // from being absorbed into (and tearing) the front trio.
        var dirs = RunSurround(Params(), f =>
        {
            TestSignals.FillSine(f, FR, SignalHz, 0.3);
            TestSignals.FillSine(f, SR, SignalHz, 0.3);
        });

        Assert.Equal(2, dirs.Length);
        Assert.Contains(dirs, d => AngularDiff(d.AngleDegrees, 45) < 5);  // front marker (only FR active)
        Assert.Contains(dirs, d => AngularDiff(d.AngleDegrees, 90) < 5);  // side-right marker
    }

    [Fact]
    public void FrontTrio_StaysCoherent_WhenBothSidesAreActive()
    {
        // The regression that motivated zones: a centred front sound (FL+FC+FR) plus
        // both sides active must NOT tear the front apart. The front trio collapses to
        // one FRONT marker at 0°, with the two sides as their own markers — four total,
        // and crucially exactly one of them at the front.
        var dirs = RunSurround(Params(), f =>
        {
            TestSignals.FillSine(f, FL, SignalHz, 0.3);
            TestSignals.FillSine(f, FC, SignalHz, 0.3);
            TestSignals.FillSine(f, FR, SignalHz, 0.3);
            TestSignals.FillSine(f, SL, SignalHz, 0.3);
            TestSignals.FillSine(f, SR, SignalHz, 0.3);
        });

        Assert.Equal(3, dirs.Length); // FRONT + side-left + side-right
        Assert.Single(dirs, d => AngularDiff(d.AngleDegrees, 0) < 5);   // one coherent front marker
        Assert.Contains(dirs, d => AngularDiff(d.AngleDegrees, 270) < 5);
        Assert.Contains(dirs, d => AngularDiff(d.AngleDegrees, 90) < 5);
    }

    [Fact]
    public void OppositeSources_StayAsTwoSeparateMarkers()
    {
        // FL (315°) and BR (135°) are 180° apart — far past the cluster gap, so the
        // multi-source case must produce two distinct markers, not one averaged dot.
        var dirs = RunSurround(Params(), f =>
        {
            TestSignals.FillSine(f, FL, SignalHz, 0.3);
            TestSignals.FillSine(f, BR, SignalHz, 0.3);
        });

        Assert.Equal(2, dirs.Length);
        Assert.Contains(dirs, d => AngularDiff(d.AngleDegrees, 315) < 5);
        Assert.Contains(dirs, d => AngularDiff(d.AngleDegrees, 135) < 5);
    }

    [Fact]
    public void DistinctZones_StayAsSeparateMarkers()
    {
        // Four speakers in four different zones: BL (rear), SL (side-left),
        // FR (front), SR (side-right). Each zone emits its own marker.
        var dirs = RunSurround(Params(), f =>
        {
            TestSignals.FillSine(f, BL, SignalHz, 0.3);
            TestSignals.FillSine(f, SL, SignalHz, 0.3);
            TestSignals.FillSine(f, FR, SignalHz, 0.3);
            TestSignals.FillSine(f, SR, SignalHz, 0.3);
        });

        Assert.Equal(4, dirs.Length);
        Assert.Contains(dirs, d => AngularDiff(d.AngleDegrees, 225) < 5); // rear (only BL)
        Assert.Contains(dirs, d => AngularDiff(d.AngleDegrees, 270) < 5); // side-left
        Assert.Contains(dirs, d => AngularDiff(d.AngleDegrees, 45) < 5);  // front (only FR)
        Assert.Contains(dirs, d => AngularDiff(d.AngleDegrees, 90) < 5);  // side-right
    }
}
