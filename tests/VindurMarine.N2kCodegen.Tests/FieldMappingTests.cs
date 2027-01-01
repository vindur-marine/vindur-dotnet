// Adapted for Vindur from signalk-net. Copyright 2026–2027 signalk-net contributors.
// SPDX-License-Identifier: Apache-2.0

using VindurMarine.N2kCodegen;
using VindurMarine.N2kCodegen.Model;

namespace VindurMarine.N2kCodegen.Tests;

public class FieldMappingTests
{
    private static FieldDef F(string type, int bits = 16, double res = 1, bool signed = false,
        string? lookup = null) =>
        new(1, "x", "X", bits, 0, res, signed, type, lookup, null, null, null);

    [Fact]
    public void Scaled_number_maps_to_double()
    {
        var m = FieldMapping.Map(F("NUMBER", res: 0.0001));
        m.CSharpType.Should().Be("double?");
        m.ReadExpr.Should().Be("r.ReadScaledOrNull(16, signed: false, res: 0.0001)");
    }

    [Fact]
    public void Unsigned_count_maps_to_ulong()
    {
        FieldMapping.Map(F("NUMBER", bits: 8, res: 1)).CSharpType.Should().Be("ulong?");
    }

    [Fact]
    public void Lookup_maps_to_enum()
    {
        var m = FieldMapping.Map(F("LOOKUP", bits: 2, lookup: "DIRECTION_REFERENCE"));
        m.CSharpType.Should().Be("global::VindurMarine.Nmea2000.Lookups.DirectionReference?");
    }

    [Fact]
    public void Reserved_has_no_property()
    {
        FieldMapping.Map(F("RESERVED", bits: 6)).IsProperty.Should().BeFalse();
    }

    [Fact]
    public void Dynamic_field_triggers_tail()
    {
        FieldMapping.Map(F("VARIABLE")).IsTail.Should().BeTrue();
    }
}
