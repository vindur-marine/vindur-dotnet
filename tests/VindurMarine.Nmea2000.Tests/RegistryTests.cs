// Adapted for Vindur from signalk-net. Copyright 2026–2027 signalk-net contributors.
// SPDX-License-Identifier: Apache-2.0

using VindurMarine.Nmea2000.Runtime;

namespace VindurMarine.Nmea2000.Tests;

public class RegistryTests
{
    [Fact]
    public void Default_registry_has_many_pgns()
        => PgnRegistry.Default.Count.Should().BeGreaterThan(200);

    [Fact]
    public void Knows_vessel_heading()
        => PgnRegistry.Default.For(127250).Should().NotBeEmpty();

    [Fact]
    public void Knows_a_fast_packet_pgn()
        => PgnRegistry.Default.For(129540).Should().NotBeEmpty(); // GNSS Sats in View (fast, repeating)

    [Fact]
    public void Unknown_pgn_has_no_entries()
        => PgnRegistry.Default.For(1).Should().BeEmpty();
}
