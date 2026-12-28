// SPDX-FileCopyrightText: 2026 Michał Maciak (pirAACi)
// SPDX-License-Identifier: GPL-3.0-only
using AudioDirectionRadar.Analysis;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AudioDirectionRadar.Tests;

public class TargetSoundLoaderTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task LaterSelectionWinsEvenIfFirstFinishesLast(bool firstFails)
    {
        using var finishFirst = new ManualResetEventSlim();
        var newest = new TargetSoundDetector(48000);
        var loader = new TargetSoundLoader(NullLogger.Instance, (path, rate) =>
        {
            if (path == "second.wav")
                return newest;
            finishFirst.Wait();
            if (firstFails)
                throw new FormatException("Obsolete file");
            return new TargetSoundDetector(rate);
        });

        var first = loader.SelectAsync("first.wav");
        try
        {
            await loader.SelectAsync("second.wav");
        }
        finally
        {
            finishFirst.Set();
            await first;
        }
        Assert.Same(newest, loader.Current);
        Assert.Null(loader.Error);
    }

    [Fact]
    public async Task ClearDuringLoadLeavesNoTarget()
    {
        using var finish = new ManualResetEventSlim();
        var loader = new TargetSoundLoader(NullLogger.Instance, (_, rate) =>
        {
            finish.Wait();
            return new TargetSoundDetector(rate);
        });
        var pending = loader.SelectAsync("sound.wav");
        loader.Clear();
        finish.Set();
        await pending;
        Assert.Null(loader.Current);
        Assert.Null(loader.Error);
    }

    [Fact]
    public async Task RateChangeSupersedesPendingFingerprintForSameFile()
    {
        using var finishOriginal = new ManualResetEventSlim();
        var resampled = new TargetSoundDetector(44100);
        var loader = new TargetSoundLoader(NullLogger.Instance, (_, rate) =>
        {
            if (rate == 44100)
                return resampled;
            finishOriginal.Wait();
            return new TargetSoundDetector(rate);
        });

        var original = loader.SelectAsync("sound.wav");
        try
        {
            await loader.SetSampleRateAsync(44100);
        }
        finally
        {
            finishOriginal.Set();
            await original;
        }
        Assert.Same(resampled, loader.Current);
    }
}
