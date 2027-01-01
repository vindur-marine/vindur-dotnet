// Adapted for Vindur from signalk-net. Copyright 2026–2027 signalk-net contributors.
// SPDX-License-Identifier: Apache-2.0

using VindurMarine.N2kCodegen;
using VindurMarine.N2kCodegen.Model;

namespace VindurMarine.N2kCodegen.Tests;

public class PgnEmitterTests
{
    private static PgnDef Heading() => new(
        127250, "vesselHeading", "Vessel Heading", IsFast: false, Complete: true, Fallback: false, Length: 8,
        Fields: new[]
        {
            new FieldDef(1, "sid", "SID", 8, 0, 1, false, "NUMBER", null, null, null, null),
            new FieldDef(2, "heading", "Heading", 16, 8, 0.0001, false, "NUMBER", null, null, "rad", null),
            new FieldDef(3, "reference", "Reference", 2, 24, 1, false, "LOOKUP", "DIRECTION_REFERENCE", null, null, null),
            new FieldDef(4, "reserved", "Reserved", 6, 26, 1, false, "RESERVED", null, null, null, null),
        },
        Repeat1: null, Repeat2: null);

    [Fact]
    public void Emits_record_with_decode_and_encode()
    {
        var src = PgnEmitter.Emit(Heading(), "VesselHeading");
        src.Should().Contain("public sealed record VesselHeading : IPgnMessage");
        src.Should().Contain("public int Pgn => 127250;");
        src.Should().Contain("public double? Heading { get; init; }");
        src.Should().Contain("public global::VindurMarine.Nmea2000.Lookups.DirectionReference? Reference { get; init; }");
        src.Should().Contain("public static VesselHeading Decode(BitReader r)");
        src.Should().Contain("public void Encode(BitWriter w)");
        src.Should().Contain("w.WriteReserved(6)");
        src.Should().Contain("w.PadTo(8)");
    }

    [Fact]
    public void Emits_repeating_row_record()
    {
        var pgn = new PgnDef(129540, "gnssSatsInView", "GNSS Sats in View", true, true, false, null,
            Fields: new[]
            {
                new FieldDef(1, "sid", "SID", 8, 0, 1, false, "NUMBER", null, null, null, null),
                new FieldDef(2, "satsInView", "Sats in View", 8, 8, 1, false, "NUMBER", null, null, null, null),
                new FieldDef(3, "prn", "PRN", 8, 16, 1, false, "NUMBER", null, null, null, null),
                new FieldDef(4, "elevation", "Elevation", 16, 24, 0.0001, false, "NUMBER", null, null, "rad", null),
            },
            Repeat1: new RepeatDef(Size: 2, StartField: 3, CountField: 2), Repeat2: null);
        var src = PgnEmitter.Emit(pgn, "GnssSatsInView");
        src.Should().Contain("record GnssSatsInViewRow");
        src.Should().Contain("IReadOnlyList<GnssSatsInViewRow>");
    }
}
