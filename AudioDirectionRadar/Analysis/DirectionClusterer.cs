// SPDX-FileCopyrightText: 2026 Michał Maciak (pirAACi)
// SPDX-License-Identifier: GPL-3.0-only
using AudioDirectionRadar.Audio;

namespace AudioDirectionRadar.Analysis;

/// <summary>
/// Circular clustering of directional candidates into vector-sum (interpolated)
/// markers. Adjacent active candidates merge into one cluster whose angle is the
/// weighted centroid, so a source sitting between two speakers lands between them
/// and a clearly dominant one pulls the marker onto itself. Gap- and span-limits
/// keep well-separated sources as distinct clusters (the multi-source guarantee).
///
/// <para>
/// Shared by the ambient directional path (weighted by per-channel energy) and the
/// target path (weighted by energy × similarity), so both behave identically.
/// Allocation-free: counts are tiny (≤ channel count) and all buffers are reused.
/// </para>
/// </summary>
internal sealed class DirectionClusterer
{
    /// <summary>
    /// Merge window (max gap between adjacent members and max arc one cluster may
    /// span). 95° is wide enough that the 90°-apart front (FL 315° + FR 45°, across
    /// 0°) and rear (BL 225° + BR 135°, across 180°) pairs interpolate to a phantom
    /// centre just like the 45°-apart side pairs — so interpolation behaves uniformly
    /// around the whole ring — while sources more than a quadrant apart stay distinct.
    /// </summary>
    public const double DefaultMergeDegrees = 95.0;

    /// <summary>
    /// One candidate direction. <paramref name="AngleWeight"/> drives the centroid
    /// (energy, or energy × similarity); <paramref name="ReportValue"/> is the value
    /// surfaced on the resulting marker (intensity or match confidence).
    /// </summary>
    internal readonly record struct Candidate(
        double Angle, double AngleWeight, double ReportValue, SpeakerPosition Position);

    /// <summary>One emitted cluster: interpolated angle, surfaced value, dominant source.</summary>
    internal readonly record struct Cluster(double Angle, double ReportValue, SpeakerPosition Dominant);

    private readonly Candidate[] _candidates;
    private int _count;

    public DirectionClusterer(int capacity) => _candidates = new Candidate[Math.Max(capacity, 1)];

    /// <summary>Clears the candidate buffer before a new frame.</summary>
    public void Begin() => _count = 0;

    /// <summary>
    /// Records one active candidate. Non-positive angle weights and overflow past
    /// the capacity are ignored.
    /// </summary>
    public void Add(double angleDegrees, double angleWeight, double reportValue, SpeakerPosition position)
    {
        if (angleWeight <= 0 || _count >= _candidates.Length)
            return;
        _candidates[_count++] = new Candidate(Normalize360(angleDegrees), angleWeight, reportValue, position);
    }

    /// <summary>
    /// Groups the accumulated candidates and writes one cluster per group into
    /// <paramref name="output"/>; returns the number written. <paramref name="output"/>
    /// must be at least as long as the number of candidates added.
    /// <paramref name="mergeDegrees"/> is both the max gap between adjacent members
    /// and the max arc a single cluster may span (see <see cref="DefaultMergeDegrees"/>).
    /// </summary>
    public int Build(Span<Cluster> output, double mergeDegrees = DefaultMergeDegrees)
    {
        int n = _count;
        if (n == 0)
            return 0;
        if (n == 1)
        {
            var only = _candidates[0];
            output[0] = new Cluster(only.Angle, only.ReportValue, only.Position);
            return 1;
        }

        // Insertion sort by angle ascending (n is tiny → cheaper and allocation-free
        // versus Array.Sort with a comparer).
        for (int i = 1; i < n; i++)
        {
            var key = _candidates[i];
            int j = i - 1;
            while (j >= 0 && _candidates[j].Angle > key.Angle)
            {
                _candidates[j + 1] = _candidates[j];
                j--;
            }
            _candidates[j + 1] = key;
        }

        // Put the cluster seam at the largest angular gap so wrap-around (e.g.
        // 315°↔45° across the front) needs no special case.
        int seamStart = 0;
        double largestGap = -1;
        for (int i = 0; i < n; i++)
        {
            int next = (i + 1) % n;
            double gap = _candidates[next].Angle - _candidates[i].Angle;
            if (next == 0)
                gap += 360.0; // wrap gap from the last candidate back to the first
            if (gap > largestGap)
            {
                largestGap = gap;
                seamStart = next;
            }
        }

        // Walk the ring from the seam, unwrapping angles so they increase
        // monotonically, breaking clusters on a wide gap or an over-wide span.
        int produced = 0;
        double sumX = 0, sumY = 0, maxReport = 0;
        double clusterStart = 0, prevAngle = 0;
        var dominant = SpeakerPosition.None;
        bool open = false;

        for (int k = 0; k < n; k++)
        {
            var cand = _candidates[(seamStart + k) % n];
            double angle = cand.Angle;
            if (open && angle < prevAngle)
                angle += 360.0;

            bool startNew = !open
                || (angle - prevAngle) > mergeDegrees
                || (angle - clusterStart) > mergeDegrees;

            if (startNew)
            {
                if (open)
                    output[produced++] = MakeCluster(sumX, sumY, maxReport, dominant);
                sumX = 0;
                sumY = 0;
                maxReport = 0;
                dominant = SpeakerPosition.None;
                clusterStart = angle;
                open = true;
            }

            double rad = angle * Math.PI / 180.0;
            sumX += cand.AngleWeight * Math.Sin(rad);
            sumY += cand.AngleWeight * Math.Cos(rad);
            if (cand.ReportValue > maxReport)
            {
                maxReport = cand.ReportValue;
                dominant = cand.Position;
            }
            prevAngle = angle;
        }

        if (open)
            output[produced++] = MakeCluster(sumX, sumY, maxReport, dominant);

        return produced;
    }

    /// <summary>
    /// Builds one cluster: angle is <c>atan2(ΣX, ΣY)</c> (X = right, Y = front,
    /// matching the radar's clockwise-from-front convention).
    /// </summary>
    private static Cluster MakeCluster(double sumX, double sumY, double reportValue, SpeakerPosition dominant)
    {
        double angle = Math.Atan2(sumX, sumY) * 180.0 / Math.PI;
        return new Cluster(Normalize360(angle), reportValue, dominant);
    }

    /// <summary>Wraps an angle in degrees into the [0, 360) range.</summary>
    private static double Normalize360(double degrees)
    {
        degrees %= 360.0;
        return degrees < 0 ? degrees + 360.0 : degrees;
    }
}
