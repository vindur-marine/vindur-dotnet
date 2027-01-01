// Adapted for Vindur Marine. See the repository NOTICE for original copyright and attribution.
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;

namespace VindurMarine.Nmea0183;

/// <summary>Formats and parses NMEA 0183 sentences without transport I/O.</summary>
public static class Nmea0183Codec
{
    // NMEA 0183 permits 82 ASCII characters including the transport's CRLF.
    private const int MaxLineLength = 80;

    /// <summary>Returns the two-digit uppercase XOR checksum for a sentence body.</summary>
    public static string Checksum(string body)
    {
        ArgumentNullException.ThrowIfNull(body);
        return ComputeChecksum(body).ToString("X2", CultureInfo.InvariantCulture);
    }

    private static byte ComputeChecksum(ReadOnlySpan<char> body)
    {
        byte checksum = 0;
        foreach (var ch in body)
        {
            checksum ^= (byte)ch;
        }

        return checksum;
    }

    /// <summary>Composes a dollar-prefixed sentence without a trailing CRLF.</summary>
    /// <remarks>Null fields are emitted as empty fields.</remarks>
    public static string Sentence(string talker, string type, params string?[] fields)
        => Sentence('$', talker, type, fields);

    /// <summary>Composes a sentence with the specified prefix, without a trailing CRLF.</summary>
    /// <remarks>Null fields are emitted as empty fields. The prefix must be '$' or '!'.</remarks>
    public static string Sentence(char prefix, string talker, string type, params string?[] fields)
        => Compose(prefix, talker, type, fields);

    private static string Compose(char prefix, string talker, string type, IReadOnlyList<string?> fields)
    {
        ArgumentNullException.ThrowIfNull(talker);
        ArgumentNullException.ThrowIfNull(type);
        ArgumentNullException.ThrowIfNull(fields);
        if (prefix is not ('$' or '!'))
        {
            throw new ArgumentOutOfRangeException(nameof(prefix), "NMEA prefixes must be '$' or '!'.");
        }

        if (talker.Length != 2 || !IsAsciiLetters(talker) || type.Length != 3 || !IsAsciiLettersOrDigits(type))
            throw new ArgumentException("Expected a two-letter talker and three-character sentence type.");

        var body = new StringBuilder().Append(talker).Append(type);
        foreach (var field in fields)
        {
            // Reserve one comma, the prefix and the three-character checksum suffix.
            if ((field?.Length ?? 0) > MaxLineLength - body.Length - 5)
                throw new ArgumentException("NMEA sentence exceeds 82 characters including CRLF.", nameof(fields));
            if (field is not null && field.Any(ch => ch is < ' ' or > '~' or ',' or '*' or '$' or '!'))
                throw new ArgumentException("Fields must contain printable ASCII without sentence delimiters.", nameof(fields));
            body.Append(',').Append(field ?? string.Empty);
        }

        var text = body.ToString();
        return string.Concat(prefix, text, "*", Checksum(text));
    }

    /// <summary>Formats a parsed sentence using its prefix, delimiter, and fields.</summary>
    public static string Sentence(NmeaSentence sentence)
    {
        ArgumentNullException.ThrowIfNull(sentence);
        if (sentence.Delimiter != ',')
        {
            throw new ArgumentException("NMEA field delimiter must be ','.", nameof(sentence));
        }

        return Compose(sentence.Prefix, sentence.Talker, sentence.Type, sentence.Fields);
    }

    /// <summary>Parses a checksum-protected NMEA 0183 sentence.</summary>
    /// <remarks>A single terminal CRLF is accepted. The output does not include it.</remarks>
    public static bool TryParse(string? line, [NotNullWhen(true)] out NmeaSentence? sentence)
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

        if (input.Length is < 9 or > MaxLineLength || input[0] is not ('$' or '!'))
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
        if (body.ContainsAny('$', '!') || expectedChecksum != ComputeChecksum(body))
        {
            return false;
        }

        var delimiterIndex = body.IndexOf(',');
        var address = delimiterIndex < 0 ? body : body[..delimiterIndex];
        if (address.Length != 5)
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
    {
        if (!double.IsFinite(degrees) || Math.Abs(degrees) > 90)
            throw new ArgumentOutOfRangeException(nameof(degrees));

        return (FormatDegreesMinutes(Math.Abs(degrees), 2), degrees < 0 ? "S" : "N");
    }

    /// <summary>Longitude → (<c>dddmm.mmm</c>, E/W).</summary>
    public static (string field, string hemisphere) Longitude(double degrees)
    {
        if (!double.IsFinite(degrees) || Math.Abs(degrees) > 180)
            throw new ArgumentOutOfRangeException(nameof(degrees));

        return (FormatDegreesMinutes(Math.Abs(degrees), 3), degrees < 0 ? "W" : "E");
    }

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
