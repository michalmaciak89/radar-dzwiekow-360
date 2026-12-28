// SPDX-FileCopyrightText: 2026 Michał Maciak (pirAACi)
// SPDX-License-Identifier: GPL-3.0-only
using AudioDirectionRadar.Audio;

namespace AudioDirectionRadar.Analysis;

/// <summary>
/// Groups directional candidates into four fixed zones — FRONT, REAR, SIDE-LEFT,
/// SIDE-RIGHT — and emits one vector-sum (interpolated) marker per active zone.
///
/// <para>
/// Unlike free-form adjacency clustering, the front and rear speaker trios can
/// never be torn apart or absorbed by an active side: a balanced front (or rear)
/// pair always reads as a single coherent FRONT/REAR marker, while the angle still
/// interpolates smoothly <i>within</i> the zone (e.g. 315°↔0°↔45° across the front).
/// This is what makes "merge symmetric front/rear" reliable under interpolation
/// even when sides are active at the same time.
/// </para>
///
/// <para>
/// Shared by the surround directional path (weighted by energy) and the target path
/// (weighted by energy × similarity). Allocation-free; reused every frame.
/// </para>
/// </summary>
internal sealed class ZoneClusterer
{
    private const int Front = 0;
    private const int Rear = 1;
    private const int SideLeft = 2;
    private const int SideRight = 3;
    private const int ZoneCount = 4;

    private readonly double[] _sumX = new double[ZoneCount];
    private readonly double[] _sumY = new double[ZoneCount];
    private readonly double[] _maxReport = new double[ZoneCount];
    private readonly SpeakerPosition[] _dominant = new SpeakerPosition[ZoneCount];
    private readonly bool[] _active = new bool[ZoneCount];

    /// <summary>Clears all zone accumulators before a new frame.</summary>
    public void Begin()
    {
        Array.Clear(_sumX);
        Array.Clear(_sumY);
        Array.Clear(_maxReport);
        Array.Clear(_active);
        for (int i = 0; i < ZoneCount; i++)
            _dominant[i] = SpeakerPosition.None;
    }

    /// <summary>
    /// Adds one active candidate to its zone. <paramref name="angleWeight"/> drives
    /// the zone centroid (energy, or energy × similarity); <paramref name="reportValue"/>
    /// is surfaced on the marker (intensity or match confidence). Non-positive
    /// weights are ignored.
    /// </summary>
    public void Add(double angleDegrees, double angleWeight, double reportValue, SpeakerPosition position)
    {
        if (angleWeight <= 0)
            return;
        int z = ZoneOf(position);
        double rad = angleDegrees * Math.PI / 180.0;
        _sumX[z] += angleWeight * Math.Sin(rad);
        _sumY[z] += angleWeight * Math.Cos(rad);
        if (reportValue > _maxReport[z])
        {
            _maxReport[z] = reportValue;
            _dominant[z] = position;
        }
        _active[z] = true;
    }

    /// <summary>
    /// Writes one cluster per active zone into <paramref name="output"/> (at most
    /// four) and returns the count. The angle is the energy-weighted centroid; the
    /// value is the loudest/most-confident member of the zone.
    /// </summary>
    public int Build(Span<DirectionClusterer.Cluster> output)
    {
        int n = 0;
        for (int z = 0; z < ZoneCount; z++)
        {
            if (!_active[z])
                continue;
            double angle = Math.Atan2(_sumX[z], _sumY[z]) * 180.0 / Math.PI;
            if (angle < 0)
                angle += 360.0;
            output[n++] = new DirectionClusterer.Cluster(angle, _maxReport[z], _dominant[z]);
        }
        return n;
    }

    /// <summary>
    /// Maps a speaker position to its zone. Front-of-centre channels fold into the
    /// front trio; back-centre into the rear trio. <see cref="SpeakerPosition.None"/>
    /// (the generic single-matcher fallback on the target path) is treated as front;
    /// callers on the surround path filter out None/LFE before adding.
    /// </summary>
    private static int ZoneOf(SpeakerPosition position) => position switch
    {
        SpeakerPosition.FrontLeft or SpeakerPosition.FrontLeftOfCenter or SpeakerPosition.FrontCenter
            or SpeakerPosition.FrontRightOfCenter or SpeakerPosition.FrontRight => Front,
        SpeakerPosition.BackLeft or SpeakerPosition.BackCenter or SpeakerPosition.BackRight => Rear,
        SpeakerPosition.SideLeft => SideLeft,
        SpeakerPosition.SideRight => SideRight,
        _ => Front
    };
}
