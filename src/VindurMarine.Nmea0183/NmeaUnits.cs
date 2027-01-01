namespace VindurMarine.Nmea0183;

/// <summary>Converts SI values to common NMEA 0183 display units.</summary>
public static class NmeaUnits
{
    private const double KnotsPerMetrePerSecond = 3600.0 / 1852.0;

    public static double ToKnots(double metresPerSecond) => metresPerSecond * KnotsPerMetrePerSecond;

    public static double ToDegrees(double radians) => radians * (180.0 / Math.PI);

    /// <summary>Wraps degrees into the range [0, 360).</summary>
    public static double NormalizeDegrees(double degrees)
    {
        var normalized = degrees % 360.0;
        return normalized < 0 ? normalized + 360.0 : normalized;
    }

    public static double KelvinToCelsius(double kelvin) => kelvin - 273.15;

    public static double ToDegreesPerMinute(double radiansPerSecond) => ToDegrees(radiansPerSecond) * 60.0;
}
