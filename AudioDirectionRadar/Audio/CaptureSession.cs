// SPDX-FileCopyrightText: 2026 Michał Maciak (pirAACi)
// SPDX-License-Identifier: GPL-3.0-only
namespace AudioDirectionRadar.Audio;

/// <summary>Coalesces Windows endpoint notifications for one explicit capture session.</summary>
internal sealed class CaptureSession(string? deviceId)
{
    private int _pending;
    private bool _ended;

    public string? DeviceId { get; } = deviceId;

    // The owner ends the session under the same gate used to reopen WASAPI.
    public void End() => _ended = true;

    public async Task RestartAfterAsync(TimeSpan delay, SemaphoreSlim gate, Func<Task> restart)
    {
        if (Interlocked.Exchange(ref _pending, 1) != 0)
            return;

        await Task.Delay(delay).ConfigureAwait(false);
        await gate.WaitAsync().ConfigureAwait(false);
        try
        {
            if (!_ended)
                await restart().ConfigureAwait(false);
        }
        finally
        {
            Volatile.Write(ref _pending, 0);
            gate.Release();
        }
    }
}
