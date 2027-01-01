// Adapted for Vindur from signalk-net. Copyright 2026–2027 signalk-net contributors.
// SPDX-License-Identifier: Apache-2.0

using VindurMarine.N2kCodegen;
using VindurMarine.N2kCodegen.Model;

namespace VindurMarine.N2kCodegen.Tests;

public class LookupEmitterTests
{
    [Fact]
    public void Emits_enum_with_members_and_descriptions()
    {
        var def = new LookupDef("DIRECTION_REFERENCE", new[]
        {
            new EnumPair(0, "True"), new EnumPair(1, "Magnetic"), new EnumPair(2, "Error"),
        });
        var src = LookupEmitter.Emit(new[] { def }, Array.Empty<BitLookupDef>());
        src.Should().Contain("enum DirectionReference");
        src.Should().Contain("True = 0");
        src.Should().Contain("Magnetic = 1");
        src.Should().Contain("namespace VindurMarine.Nmea2000.Lookups");
    }

    [Fact]
    public void Deduplicates_colliding_member_names()
    {
        var def = new LookupDef("X", new[] { new EnumPair(0, "On"), new EnumPair(1, "on") });
        var src = LookupEmitter.Emit(new[] { def }, Array.Empty<BitLookupDef>());
        src.Should().Contain("On = 0");
        src.Should().Contain("On_1 = 1");
    }
}
