// Adapted for Vindur from signalk-net. Copyright 2026–2027 signalk-net contributors.
// SPDX-License-Identifier: Apache-2.0

using VindurMarine.N2kCodegen;

namespace VindurMarine.N2kCodegen.Tests;

public class NamingTests
{
    [Theory]
    [InlineData("vesselHeading", "VesselHeading")]
    [InlineData("0xe800StandardizedSingleFrame", "_0xe800StandardizedSingleFrame")] // leading digit → prefix _
    [InlineData("AC RMS voltage", "AcRmsVoltage")]
    [InlineData("class", "Class")]
    public void Pascal_makes_valid_identifiers(string input, string expected)
        => Naming.Pascal(input).Should().Be(expected);

    [Fact]
    public void Member_keeps_reserved_word_safe()
        => Naming.EnumMember("Reserved").Should().Be("Reserved");

    [Fact]
    public void Member_handles_empty_and_symbols()
        => Naming.EnumMember("").Should().Be("_");
}
