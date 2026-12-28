// SPDX-FileCopyrightText: 2026 Michał Maciak (pirAACi)
// SPDX-License-Identifier: GPL-3.0-only
namespace AudioDirectionRadar.Audio;

/// <summary>
/// The three input topologies the application recognises at runtime, plus a
/// generic fallback. The topology — not a hardcoded assumption about hardware —
/// decides which analyzer is used. See specification §2.
/// </summary>
public enum InputTopology
{
    /// <summary>Unknown / not yet detected.</summary>
    Unknown = 0,

    /// <summary>
    /// Topology A: a real hardware 7.1 endpoint (USB 7.1 card, sound card with
    /// 7.1 outputs, HDMI to a 7.1 LPCM receiver). Eight independent channels,
    /// hardware does the headphone downmix — no added monitoring latency.
    /// </summary>
    RealSurround71,

    /// <summary>
    /// Topology A (6 channels): a real hardware 5.1 endpoint.
    /// </summary>
    RealSurround51,

    /// <summary>
    /// Topology B: a virtual 7.1 endpoint (VB-CABLE) configured as the default
    /// output. Full radar is possible but monitoring requires re-routing the
    /// cable to real headphones in software, which adds latency.
    /// </summary>
    VirtualSurround,

    /// <summary>
    /// Topology C: a plain stereo endpoint (laptop audio, Bluetooth, stereo
    /// speakers/headphones). Loopback sees 2 channels — no reliable front/back.
    /// </summary>
    Stereo,

    /// <summary>
    /// Any other channel count that does not match the well-known layouts.
    /// </summary>
    Generic
}
