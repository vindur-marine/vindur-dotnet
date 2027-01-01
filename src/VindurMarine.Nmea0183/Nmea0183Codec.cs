using System.Globalization;
using System.Text;

namespace VindurMarine.Nmea0183;

/// <summary>Formats and parses NMEA 0183 sentences without transport I/O.</summary>
public static class Nmea0183Codec
{
    /// <summary>Returns the two-digit uppercase XOR checksum for a sentence body.</summary>
    public static string Checksum(string body)
    {
        ArgumentNullException.ThrowIfNull(body);

        byte checksum = 0;
        foreach (var ch in body)
        {
            checksum ^= (byte)ch;
        }

        return checksum.ToString("X2", CultureInfo.InvariantCulture);
    }

    /// <summary>Composes a dollar-prefixed sentence without a trailing CRLF.</summary>
    /// <remarks>Null fields are emitted as empty fields.</remarks>
    public static string Sentence(string talker, string type, params string?[] fields)
        => Sentence('$', talker, type, fields);

    /// <summary>Composes a sentence with the specified prefix, without a trailing CRLF.</summary>
    /// <remarks>Null fields are emitted as empty fields. The prefix must be '$' or '!'.</remarks>
    public static string Sentence(char prefix, string talker, string type, params string?[] fields)
    {
        ArgumentNullException.ThrowIfNull(talker);
        ArgumentNullException.ThrowIfNull(type);
        ArgumentNullException.ThrowIfNull(fields);
        if (prefix is not ('$' or '!'))
        {
            throw new ArgumentOutOfRangeException(nameof(prefix), "NMEA prefixes must be '$' or '!'.");
        }

        var body = new StringBuilder().Append(talker).Append(type);
        foreach (var field in fields)
        {
            body.Append(',').Append(field ?? string.Empty);
        }

        return string.Concat(prefix, body.ToString(), "*", Checksum(body.ToString()));
    }

    /// <summary>Formats a parsed sentence using its prefix, delimiter, and fields.</summary>
    public static string Sentence(NmeaSentence sentence)
    {
        ArgumentNullException.ThrowIfNull(sentence);
        if (sentence.Prefix is not ('$' or '!'))
        {
            throw new ArgumentException("NMEA prefixes must be '$' or '!'.", nameof(sentence));
        }

        if (sentence.Delimiter != ',')
        {
            throw new ArgumentException("NMEA field delimiter must be ','.", nameof(sentence));
        }

        var body = new StringBuilder().Append(sentence.Talker).Append(sentence.Type);
        foreach (var field in sentence.Fields)
        {
            body.Append(sentence.Delimiter).Append(field);
        }

        return string.Concat(sentence.Prefix, body.ToString(), "*", Checksum(body.ToString()));
    }

    /// <summary>Parses a checksum-protected NMEA 0183 sentence.</summary>
    /// <remarks>A single terminal CRLF is accepted. The output does not include it.</remarks>
    public static bool TryParse(string? line, out NmeaSentence? sentence)
    {
        sentence = null;
        if (line is null)
        {
            return false;
        }

        var input = line.AsSpan();
        if (input.EndsWith("\r\n", StringComparison.Ordinal))
        {
            input = input[..^2];
        }

        if (input.Length < 7 || input[0] is not ('$' or '!'))
        {
            return false;
        }

        foreach (var ch in input)
        {
            if (ch is < ' ' or > '~')
            {
                return false;
            }
        }

        var checksumSeparator = input.IndexOf('*');
        if (checksumSeparator < 0 || input.Length != checksumSeparator + 3 || input[(checksumSeparator + 1)..].IndexOf('*') >= 0)
        {
            return false;
        }

        var checksumText = input[(checksumSeparator + 1)..];
        if (!byte.TryParse(checksumText, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var expectedChecksum))
        {
            return false;
        }

        var body = input[1..checksumSeparator];
        if (body.IsEmpty || !byte.TryParse(Checksum(body.ToString()), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var actualChecksum)
            || expectedChecksum != actualChecksum)
        {
            return false;
        }

        var delimiterIndex = body.IndexOf(',');
        var address = delimiterIndex < 0 ? body : body[..delimiterIndex];
        if (address.Length < 3)
        {
            return false;
        }

        var talker = address[..2];
        var type = address[2..];
        if (!IsAsciiLetters(talker) || !IsAsciiLettersOrDigits(type))
        {
            return false;
        }

        var fields = delimiterIndex < 0
            ? Array.Empty<string>()
            : body[(delimiterIndex + 1)..].ToString().Split(',', StringSplitOptions.None);
        sentence = new NmeaSentence(input[0], talker.ToString(), type.ToString(), ',', fields);
        return true;
    }

    /// <summary>Latitude → (<c>ddmm.mmm</c>, N/S).</summary>
    public static (string field, string hemisphere) Latitude(double degrees)
        => (FormatDegreesMinutes(Math.Abs(degrees), 2), degrees < 0 ? "S" : "N");

    /// <summary>Longitude → (<c>dddmm.mmm</c>, E/W).</summary>
    public static (string field, string hemisphere) Longitude(double degrees)
        => (FormatDegreesMinutes(Math.Abs(degrees), 3), degrees < 0 ? "W" : "E");

    /// <summary>UTC time as <c>hhmmss.ss</c> (hundredths of a second).</summary>
    public static string Time(DateTimeOffset time)
    {
        var utc = time.ToUniversalTime();
        return string.Format(CultureInfo.InvariantCulture, "{0:HHmmss}.{1:00}", utc, utc.Millisecond / 10);
    }

    /// <summary>UTC date as <c>ddmmyy</c>.</summary>
    public static string Date(DateTimeOffset time)
        => time.ToUniversalTime().ToString("ddMMyy", CultureInfo.InvariantCulture);

    /// <summary>Formats a number with fixed decimal places using invariant culture.</summary>
    public static string Fixed(double value, int decimals)
        => value.ToString("F" + decimals.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);

    private static bool IsAsciiLetters(ReadOnlySpan<char> value)
    {
        foreach (var ch in value)
        {
            if (ch is not (>= 'A' and <= 'Z') and not (>= 'a' and <= 'z'))
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsAsciiLettersOrDigits(ReadOnlySpan<char> value)
    {
        foreach (var ch in value)
        {
            if (ch is not (>= 'A' and <= 'Z') and not (>= 'a' and <= 'z') and not (>= '0' and <= '9'))
            {
                return false;
            }
        }

        return true;
    }

    private static string FormatDegreesMinutes(double absoluteDegrees, int degreeDigits)
    {
        var degrees = (int)absoluteDegrees;
        var minutes = Math.Round((absoluteDegrees - degrees) * 60.0, 3, MidpointRounding.AwayFromZero);
        if (minutes >= 60.0)
        {
            degrees += 1;
            minutes -= 60.0;
        }

        return degrees.ToString("D" + degreeDigits.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture)
            + minutes.ToString("00.000", CultureInfo.InvariantCulture);
    }
}
