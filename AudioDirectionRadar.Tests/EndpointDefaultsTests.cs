// SPDX-FileCopyrightText: 2026 Michał Maciak (pirAACi)
// SPDX-License-Identifier: GPL-3.0-only
using AudioDirectionRadar.Setup;
using Xunit;

namespace AudioDirectionRadar.Tests;

public class EndpointDefaultsTests
{
    private static readonly EndpointDefaults Previous = new("speakers", "headphones", "headset");

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void RollbackRestoresEachOriginalRoleAndNormalStopUsesPreference(bool rollback)
    {
        var applied = new List<EndpointDefaults>();
        Assert.True(Previous.Restore("preferred", rollback, endpoints =>
        {
            applied.Add(endpoints);
            return true;
        }));
        Assert.Equal(rollback ? Previous : EndpointDefaults.All("preferred"), Assert.Single(applied));
    }

    [Fact]
    public void RollbackTriesConfiguredOutputIfOriginalDeviceIsGone()
    {
        var applied = new List<EndpointDefaults>();
        Assert.True(Previous.Restore("fallback", true, endpoints =>
        {
            applied.Add(endpoints);
            return endpoints.Console == "fallback";
        }));
        Assert.Equal(new[] { Previous, EndpointDefaults.All("fallback") }, applied);
    }
}
