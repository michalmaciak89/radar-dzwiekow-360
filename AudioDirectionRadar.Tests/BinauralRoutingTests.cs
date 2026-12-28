// SPDX-FileCopyrightText: 2026 Michał Maciak (pirAACi)
// SPDX-License-Identifier: GPL-3.0-only
using AudioDirectionRadar.Output;
using Xunit;

namespace AudioDirectionRadar.Tests;

public class BinauralRoutingTests
{
    [Theory]
    [InlineData("physical-a", "PHYSICAL-A", "Headphones", true)]
    [InlineData("physical-a", "physical-b", "Headphones", false)]
    [InlineData("vb-cable", "physical-b", "Headphones", false)]
    [InlineData("physical-a", "vb-cable", "CABLE Input", true)]
    public void OutputMustBePhysicalAndDistinctFromLoopback(string captureId, string outputId,
        string outputName, bool conflict)
    {
        Assert.Equal(conflict, BinauralOutputService.GetOutputConflict(captureId, outputId, outputName) is not null);
    }
}
