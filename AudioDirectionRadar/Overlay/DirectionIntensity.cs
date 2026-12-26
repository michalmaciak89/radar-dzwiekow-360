using AudioDirectionRadar.Audio;

namespace AudioDirectionRadar.Overlay;

/// <summary>
/// One radar direction and its current normalised intensity. Angle is measured
/// in degrees clockwise from straight ahead (0° = front, 90° = right, 180° =
/// behind, 270° = left), matching the on-screen radar. Multiple of these can be
/// active at once — the radar never collapses to a single "loudest" direction
/// (specification §8).
/// </summary>
public readonly record struct DirectionIntensity(
    double AngleDegrees,
    double Intensity,
    SpeakerPosition Source);
