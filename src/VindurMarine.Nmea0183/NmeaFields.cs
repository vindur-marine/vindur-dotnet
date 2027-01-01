namespace VindurMarine.Nmea0183;

/// <summary>Formats common converted values as invariant NMEA display fields.</summary>
public static class NmeaFields
{
    /// <summary>Radians to compass degrees in [0, 360), with one decimal place.</summary>
    public static string Heading(double radians)
        => Nmea0183Codec.Fixed(NmeaUnits.NormalizeDegrees(NmeaUnits.ToDegrees(radians)), 1);

    /// <summary>Metres per second to knots, with one decimal place.</summary>
    public static string Knots(double metresPerSecond)
        => Nmea0183Codec.Fixed(NmeaUnits.ToKnots(metresPerSecond), 1);

    /// <summary>Metres per second to kilometres per hour, with one decimal place.</summary>
    public static string Kmh(double metresPerSecond)
        => Nmea0183Codec.Fixed(metresPerSecond * 3.6, 1);

    /// <summary>Kelvin to Celsius, with one decimal place.</summary>
    public static string Celsius(double kelvin)
        => Nmea0183Codec.Fixed(NmeaUnits.KelvinToCelsius(kelvin), 1);

    /// <summary>Radians per second to degrees per minute, with one decimal place.</summary>
    public static string DegreesPerMinute(double radiansPerSecond)
        => Nmea0183Codec.Fixed(NmeaUnits.ToDegreesPerMinute(radiansPerSecond), 1);
}
