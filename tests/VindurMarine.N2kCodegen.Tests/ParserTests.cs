// Adapted for Vindur from signalk-net. Copyright 2026–2027 signalk-net contributors.
// SPDX-License-Identifier: Apache-2.0

using VindurMarine.N2kCodegen;
using VindurMarine.N2kCodegen.Model;

namespace VindurMarine.N2kCodegen.Tests;

public class ParserTests
{
    private static CanboatDb Db() => CanboatParser.Parse(
        Path.Combine(AppContext.BaseDirectory, "data", "canboat.xml"));

    [Fact]
    public void Parses_version_and_some_pgns()
    {
        var db = Db();
        db.Version.Should().NotBeNullOrEmpty();
        db.Pgns.Should().NotBeEmpty();
        db.Lookups.Should().NotBeEmpty();
    }

    [Fact]
    public void Parses_vessel_heading_127250()
    {
        var p = Db().Pgns.First(p => p.Id == "vesselHeading");
        p.Pgn.Should().Be(127250);
        p.Fields.Should().Contain(f => f.Id == "heading" && f.BitLength == 16);
        p.Fields.First(f => f.Id == "heading").Resolution.Should().BeApproximately(0.0001, 1e-9);
    }

    [Fact]
    public void Parses_repeating_set_on_gnss_sats_129540()
    {
        var p = Db().Pgns.First(x => x.Id == "gnssSatsInView");
        p.Repeat1.Should().NotBeNull();
        p.Repeat1!.Size.Should().Be(7);
    }

    [Fact]
    public void Same_pgn_number_can_have_multiple_definitions()
    {
        Db().Pgns.Count(p => p.Pgn == 59392).Should().BeGreaterThan(1);
    }
}
