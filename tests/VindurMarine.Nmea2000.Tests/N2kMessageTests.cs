// Adapted for Vindur from signalk-net. Copyright 2026–2027 signalk-net contributors.
// SPDX-License-Identifier: Apache-2.0

using VindurMarine.Nmea2000.Runtime;

namespace VindurMarine.Nmea2000.Tests;

public class N2kMessageTests
{
    [Fact]
    public void Bus_defaults_null_and_is_settable_without_breaking_positional_ctor()
    {
        var m = new N2kMessage(127250, 12, 255, 2, new byte[] { 1, 2 });
        m.Bus.Should().BeNull();

        var stamped = m with { Bus = "gw1" };
        stamped.Bus.Should().Be("gw1");
        stamped.Pgn.Should().Be(127250);
        stamped.GatewayName.Should().BeNull();

        var identified = stamped with { GatewayName = "helm" };
        identified.Bus.Should().Be("gw1");
        identified.GatewayName.Should().Be("helm");
    }
}
