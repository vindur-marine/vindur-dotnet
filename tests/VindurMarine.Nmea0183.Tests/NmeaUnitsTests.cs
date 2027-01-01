// Adapted for Vindur. Copyright 2026–2027 the original contributors.
// SPDX-License-Identifier: Apache-2.0

using VindurMarine.Nmea0183;

namespace VindurMarine.Nmea0183.Tests;

public sealed class NmeaUnitsTests
{
    [Fact]
    public void ToKnots_converts_metres_per_second()
    {
        NmeaUnits.ToKnots(1.0).Should().BeApproximately(1.943844, 1e-5);
    }

    [Fact]
    public void ToDegrees_converts_radians_without_normalising()
    {
        NmeaUnits.ToDegrees(Math.PI).Should().BeApproximately(180.0, 1e-9);
        NmeaUnits.ToDegrees(-Math.PI / 2).Should().BeApproximately(-90.0, 1e-9);
    }

    [Fact]
    public void NormalizeDegrees_wraps_into_0_to_360()
    {
        NmeaUnits.NormalizeDegrees(-10.0).Should().BeApproximately(350.0, 1e-9);
        NmeaUnits.NormalizeDegrees(370.0).Should().BeApproximately(10.0, 1e-9);
        NmeaUnits.NormalizeDegrees(0.0).Should().BeApproximately(0.0, 1e-9);
    }

    [Fact]
    public void KelvinToCelsius_subtracts_zero_point()
    {
        NmeaUnits.KelvinToCelsius(283.15).Should().BeApproximately(10.0, 1e-9);
    }

    [Fact]
    public void ToDegreesPerMinute_converts_radians_per_second()
    {
        NmeaUnits.ToDegreesPerMinute(1.0).Should().BeApproximately(3437.7468, 1e-3);
    }

    [Fact]
    public void NmeaFields_formats_shared_display_units()
    {
        NmeaFields.Heading(-Math.PI / 18).Should().Be("350.0");
        NmeaFields.Knots(1.0).Should().Be("1.9");
        NmeaFields.Kmh(1.0).Should().Be("3.6");
        NmeaFields.Celsius(283.15).Should().Be("10.0");
        NmeaFields.DegreesPerMinute(Math.PI / 180).Should().Be("60.0");
    }
}
