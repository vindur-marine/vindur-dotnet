// Adapted for Vindur from signalk-net. Copyright 2026–2027 signalk-net contributors.
// SPDX-License-Identifier: Apache-2.0

using VindurMarine.N2kCodegen;
using VindurMarine.N2kCodegen.Model;

namespace VindurMarine.N2kCodegen.Tests;

public class RegistryEmitterTests
{
    [Fact]
    public void Emits_entries_with_match_specs()
    {
        var pgns = new[]
        {
            (new PgnDef(127250, "vesselHeading", "", false, true, false, 8,
                new[] { new FieldDef(1, "sid", "SID", 8, 0, 1, false, "NUMBER", null, null, null, null) }, null, null), "VesselHeading"),
            (new PgnDef(126720, "x", "", true, true, false, null,
                new[] { new FieldDef(1, "mfg", "Mfg", 11, 0, 1, false, "LOOKUP", "MANUFACTURER_CODE", null, null, 1857L) }, null, null), "X"),
        };
        var src = RegistryEmitter.Emit(pgns);
        src.Should().Contain("public static PgnRegistry Build()");
        src.Should().Contain("new PgnEntry(127250, \"vesselHeading\", false,");
        src.Should().Contain("r => VesselHeading.Decode(r)");
        src.Should().Contain("new MatchSpec(0, 11, 1857)");
    }
}
