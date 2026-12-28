// SPDX-FileCopyrightText: 2026 Michał Maciak (pirAACi)
// SPDX-License-Identifier: GPL-3.0-only
using AudioDirectionRadar.Audio;
using Xunit;

namespace AudioDirectionRadar.Tests;

public class CaptureSessionTests
{
    [Fact]
    public async Task StopDiscardsQueuedRestartEvenWhenNextStartSelectsSameDevice()
    {
        using var gate = new SemaphoreSlim(0, 1);
        var first = new CaptureSession("headphones");
        var restarted = new List<string>();
        var stale = first.RestartAfterAsync(TimeSpan.Zero, gate, () =>
        {
            restarted.Add("old");
            return Task.CompletedTask;
        });
        first.End();
        var next = new CaptureSession("headphones");
        var current = next.RestartAfterAsync(TimeSpan.Zero, gate, () =>
        {
            restarted.Add("new");
            return Task.CompletedTask;
        });
        gate.Release();
        await Task.WhenAll(stale, current);
        Assert.Equal("new", Assert.Single(restarted));
    }

    [Fact]
    public async Task BurstRestartsOnlyOnceAndLaterChangesStillWork()
    {
        using var gate = new SemaphoreSlim(0, 1);
        var session = new CaptureSession(null);
        int restarts = 0;
        Task Restart()
        {
            restarts++;
            return Task.CompletedTask;
        }

        var first = session.RestartAfterAsync(TimeSpan.Zero, gate, Restart);
        var duplicate = session.RestartAfterAsync(TimeSpan.Zero, gate, Restart);
        gate.Release();
        await Task.WhenAll(first, duplicate);
        Assert.Equal(1, restarts);
        await session.RestartAfterAsync(TimeSpan.Zero, gate, Restart);
        Assert.Equal(2, restarts);
    }
}
