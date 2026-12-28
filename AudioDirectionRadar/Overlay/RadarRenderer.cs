// SPDX-FileCopyrightText: 2026 Michał Maciak (pirAACi)
// SPDX-License-Identifier: GPL-3.0-only
using SkiaSharp;

namespace AudioDirectionRadar.Overlay;

/// <summary>
/// Center-panel text and flags handed to the renderer each frame.
/// </summary>
public sealed class RadarVisualState
{
    public string ModeName { get; set; } = "—";
    public string DeviceName { get; set; } = "—";
    public int ChannelCount { get; set; }
    public int SampleRate { get; set; }
    public string CaptureStatus { get; set; } = "Zatrzymano";
    public bool ShowFps { get; set; }
    public bool ShowDebug { get; set; }
    public bool ShowCenterInfo { get; set; } = true;
    public double Fps { get; set; }
}

/// <summary>
/// Draws the radar with SkiaSharp on the CPU into whatever <see cref="SKCanvas"/>
/// the overlay window backs with a <c>WriteableBitmap</c>. CPU Skia comfortably
/// sustains 60 FPS for this scene and sidesteps the WPF transparency/airspace
/// problems that GPU paths hit in a transparent window (specification §3 note).
/// Stateless apart from a small pulse phase, so it is cheap to call every frame.
/// </summary>
public sealed class RadarRenderer
{
    private static readonly SKColor Background = new(8, 12, 20, 235);
    private static readonly SKColor RingColor = new(60, 90, 120, 180);
    private static readonly SKColor GridColor = new(40, 60, 85, 150);
    private static readonly SKColor LabelColor = new(150, 190, 220, 255);
    private static readonly SKColor TextColor = new(190, 220, 245, 255);
    private static readonly SKColor TargetColor = new(255, 90, 110, 255);

    private readonly SKTypeface _typeface =
        SKTypeface.FromFamilyName("Segoe UI", SKFontStyle.Normal) ?? SKTypeface.Default;
    private readonly SKTypeface _typefaceBold =
        SKTypeface.FromFamilyName("Segoe UI", SKFontStyle.Bold) ?? SKTypeface.Default;

    private double _pulsePhase;

    /// <summary>
    /// Renders one frame. <paramref name="snapshot"/> may be null before the first
    /// analysis result, in which case only the empty radar chrome is drawn.
    /// </summary>
    public void Render(SKCanvas canvas, int width, int height, RadarSnapshot? snapshot, RadarVisualState state)
    {
        canvas.Clear(SKColors.Transparent);

        float cx = width / 2f;
        float cy = height / 2f;
        float radius = Math.Min(width, height) / 2f - Math.Clamp(Math.Min(width, height) * 0.065f, 14f, 26f);

        _pulsePhase += 0.06;
        if (_pulsePhase > Math.Tau)
            _pulsePhase -= Math.Tau;
        float pulse = 0.5f + 0.5f * (float)Math.Sin(_pulsePhase);

        DrawBackground(canvas, cx, cy, radius);
        DrawGrid(canvas, cx, cy, radius);

        if (snapshot is not null)
            DrawDirections(canvas, cx, cy, radius, snapshot, pulse);

        DrawCardinalLabels(canvas, cx, cy, radius, state.ChannelCount == 2);
        DrawCenterPanel(canvas, cx, cy, radius, snapshot, state);

        if (snapshot is not null && snapshot.TargetCount > 0)
        {
            Span<SKRect> labels = stackalloc SKRect[RadarSnapshot.MaxTargets];
            int count = 0;
            foreach (var target in snapshot.Targets)
                DrawTargetMarker(canvas, cx, cy, radius, target, pulse, labels, ref count);
        }
    }

    private static void DrawBackground(SKCanvas canvas, float cx, float cy, float radius)
    {
        using var fill = new SKPaint
        {
            IsAntialias = true,
            Shader = SKShader.CreateRadialGradient(
                new SKPoint(cx, cy), radius,
                new[] { new SKColor(16, 24, 38, 235), Background },
                new[] { 0f, 1f }, SKShaderTileMode.Clamp)
        };
        canvas.DrawCircle(cx, cy, radius, fill);

        using var rim = new SKPaint
        {
            IsAntialias = true,
            Style = SKPaintStyle.Stroke,
            StrokeWidth = 2f,
            Color = new SKColor(90, 140, 180, 220)
        };
        canvas.DrawCircle(cx, cy, radius, rim);
    }

    private static void DrawGrid(SKCanvas canvas, float cx, float cy, float radius)
    {
        using var ring = new SKPaint
        {
            IsAntialias = true,
            Style = SKPaintStyle.Stroke,
            StrokeWidth = 1f,
            Color = RingColor
        };
        for (int i = 1; i <= 3; i++)
            canvas.DrawCircle(cx, cy, radius * i / 4f, ring);

        using var spoke = new SKPaint
        {
            IsAntialias = true,
            Style = SKPaintStyle.Stroke,
            StrokeWidth = 1f,
            Color = GridColor
        };
        // Eight spokes every 45°, matching the surround speaker positions.
        for (int a = 0; a < 360; a += 45)
        {
            double rad = (a - 90) * Math.PI / 180.0;
            float x = cx + radius * (float)Math.Cos(rad);
            float y = cy + radius * (float)Math.Sin(rad);
            canvas.DrawLine(cx, cy, x, y, spoke);
        }
    }

    private void DrawCardinalLabels(SKCanvas canvas, float cx, float cy, float radius, bool stereo)
    {
        using var paint = new SKPaint
        {
            IsAntialias = true,
            Color = LabelColor,
            TextSize = Math.Clamp(radius * .1f, 9.5f, 17f),
            Typeface = _typefaceBold,
            TextAlign = SKTextAlign.Center
        };
        float offset = radius + (cx - radius) * .5f;
        float baseline = paint.TextSize * .35f;
        if (!stereo)
        {
            canvas.DrawText("PRZÓD", cx, cy - offset + baseline, paint);
            canvas.DrawText("TYŁ", cx, cy + offset + baseline, paint);
        }
        canvas.DrawText("P", cx + offset, cy + baseline, paint);
        canvas.DrawText("L", cx - offset, cy + baseline, paint);
    }

    private static void DrawDirections(SKCanvas canvas, float cx, float cy, float radius,
        RadarSnapshot snapshot, float pulse)
    {
        const float sweep = 36f; // wedge width in degrees
        foreach (var dir in snapshot.Directions)
        {
            float intensity = (float)Math.Clamp(dir.Intensity, 0d, 1d);
            if (intensity <= 0f)
                continue;

            float wedgeRadius = radius * (0.25f + 0.72f * intensity);
            SKColor color = IntensityColor(intensity, pulse);

            float startAngle = (float)dir.AngleDegrees - 90f - sweep / 2f;
            var rect = new SKRect(cx - wedgeRadius, cy - wedgeRadius, cx + wedgeRadius, cy + wedgeRadius);

            using var path = new SKPath();
            path.MoveTo(cx, cy);
            path.ArcTo(rect, startAngle, sweep, false);
            path.Close();

            using var glow = new SKPaint
            {
                IsAntialias = true,
                Style = SKPaintStyle.Fill,
                Color = color.WithAlpha((byte)(70 * intensity)),
                MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 8f * intensity + 2f)
            };
            canvas.DrawPath(path, glow);

            using var fill = new SKPaint
            {
                IsAntialias = true,
                Style = SKPaintStyle.Fill,
                Color = color.WithAlpha((byte)(150 + 80 * intensity))
            };
            canvas.DrawPath(path, fill);

            // Leading arc accent at the wedge's outer edge.
            using var arc = new SKPaint
            {
                IsAntialias = true,
                Style = SKPaintStyle.Stroke,
                StrokeWidth = 2.5f,
                Color = color
            };
            canvas.DrawArc(rect, startAngle, sweep, false, arc);
        }
    }

    private static SKColor IntensityColor(float intensity, float pulse)
    {
        // Cyan (calm) → amber → red (hot), with a subtle pulse on the alpha.
        byte r = (byte)(60 + 195 * intensity);
        byte g = (byte)(220 - 120 * intensity);
        byte b = (byte)(200 - 170 * intensity);
        byte a = (byte)(200 + 55 * pulse * intensity);
        return new SKColor(r, g, b, a);
    }

    private void DrawCenterPanel(SKCanvas canvas, float cx, float cy, float radius,
        RadarSnapshot? snapshot, RadarVisualState state)
    {
        bool small = radius < 115;
        bool stereo = state.ChannelCount == 2;
        bool warning = snapshot?.Warning != null || stereo;
        float hub = radius * (small ? .34f : .31f);
        using var paint = new SKPaint
        {
            IsAntialias = true, Color = new SKColor(11, 20, 32, 250),
            TextAlign = SKTextAlign.Center, Typeface = _typefaceBold
        };
        canvas.DrawCircle(cx, cy, hub, paint);
        paint.Style = SKPaintStyle.Stroke;
        paint.StrokeWidth = 1.4f;
        paint.Color = new SKColor(73, 113, 141);
        canvas.DrawCircle(cx, cy, hub, paint);
        paint.Style = SKPaintStyle.Fill;

        if (state.ShowCenterInfo || warning || state.ShowFps)
        {
            bool off = state.ChannelCount == 0;
            string title = off ? (small ? "Pauza" : state.CaptureStatus)
                : stereo ? "Stereo" : state.ModeName.Length <= 5 ? state.ModeName : $"{state.ChannelCount} kan.";
            string sub = stereo ? (small ? "L / P" : "tylko lewo/prawo")
                : warning ? (small ? "≈" : "orientacyjnie")
                : off ? "" : snapshot == null ? "Brak danych" : "Nasłuch";
            bool hasTitle = state.ShowCenterInfo;
            bool hasSub = warning || (!small && hasTitle && !off);
            float step = Math.Clamp(hub * .38f, 10, 21);
            int lines = (hasTitle ? 1 : 0) + (hasSub ? 1 : 0) + (state.ShowFps ? 1 : 0);
            float y = cy - step * (lines - 1) / 2;
            void Line(string text, SKColor color, float size)
            {
                paint.Color = color;
                paint.TextSize = size;
                float width = paint.MeasureText(text);
                float limit = 1.84f * MathF.Sqrt(Math.Max(0, hub * hub - (y - cy) * (y - cy)));
                if (width > limit) paint.TextSize *= limit / width;
                canvas.DrawText(text, cx, y + paint.TextSize * .34f, paint);
                y += step;
            }

            if (hasTitle) Line(title, TextColor, Math.Clamp(hub * .38f, 10, 22));
            paint.Typeface = _typeface;
            float secondary = Math.Clamp(hub * .27f, 9, 15);
            if (hasSub) Line(sub, warning ? new SKColor(255, 208, 122) : LabelColor, secondary);
            if (state.ShowFps) Line($"{state.Fps:0} kl./s", LabelColor, secondary);
        }

        if (state.ShowDebug && snapshot != null && cx >= 210)
        {
            paint.TextSize = 10;
            paint.TextAlign = SKTextAlign.Left;
            paint.Color = new SKColor(146, 233, 193);
            var rms = snapshot.ChannelRms;
            for (int i = 0; i < rms.Length; i++)
            {
                int col = i / 8;
                canvas.DrawText($"{i + 1}  {rms[i]:0.000}", col == 0 ? 5 : 2 * cx - 52, 13 + 12 * (i % 8), paint);
            }
        }
    }

    private void DrawTargetMarker(SKCanvas canvas, float cx, float cy, float radius, TargetMarker target,
        float pulse, Span<SKRect> labels, ref int count)
    {
        double angle = (target.AngleDegrees - 90) * Math.PI / 180;
        float dx = (float)Math.Cos(angle), dy = (float)Math.Sin(angle);
        float x = cx + radius * .84f * dx, y = cy + radius * .84f * dy;
        using var paint = new SKPaint { IsAntialias = true, Color = new SKColor(33, 11, 25) };
        float dot = Math.Clamp(radius * .058f, 4, 12);
        canvas.DrawCircle(x, y, dot + 2, paint);
        paint.Color = TargetColor;
        canvas.DrawCircle(x, y, dot, paint);
        paint.Style = SKPaintStyle.Stroke;
        paint.StrokeWidth = 1.6f;
        canvas.DrawCircle(x, y, dot * (1.45f + pulse * .32f), paint);

        // Na małym radarze pozostaje kontrastowy punkt. Pełny wynik widać w panelu.
        if (radius < 115) return;
        paint.Style = SKPaintStyle.Fill;
        paint.TextSize = Math.Clamp(radius * .075f, 10, 15);
        paint.TextAlign = SKTextAlign.Center;
        paint.Typeface = _typefaceBold;
        string text = $"Cel {target.Confidence * 100:0}%";
        float w = paint.MeasureText(text) / 2 + 5, h = paint.TextSize * .8f;
        float tx = Math.Clamp(cx + dx * radius * .58f, w + 3, 2 * cx - w - 3);
        float ty = Math.Clamp(cy + dy * radius * .58f, h + 3, 2 * cy - h - 3);
        var box = new SKRect(tx - w, ty - h, tx + w, ty + h);
        for (int i = 0; i < count; i++)
            if (labels[i].IntersectsWith(box)) return;
        labels[count++] = box;
        paint.Color = new SKColor(38, 13, 26, 245);
        canvas.DrawRoundRect(box, 4, 4, paint);
        paint.Color = new SKColor(255, 161, 178);
        canvas.DrawText(text, tx, ty + paint.TextSize * .34f, paint);
    }
}
