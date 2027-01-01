// Adapted for Vindur Marine. See the repository NOTICE for original copyright and attribution.
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.Text;

namespace VindurMarine.YachtDevices;

/// <summary>A Yacht Devices RAW record with its CAN identifier, payload, and optional report metadata.</summary>
/// <param name="CanId">The 29-bit CAN identifier.</param>
/// <param name="Data">The record's one-to-eight payload bytes.</param>
/// <param name="Timestamp">The original UTC time-of-day in <c>HH:mm:ss.fff</c> form, if present.</param>
/// <param name="Direction">The report direction (<c>R</c> or <c>T</c>), if present.</param>
public readonly record struct RawRecord(uint CanId, byte[] Data, string? Timestamp, char? Direction);

/// <summary>Parses and formats Yacht Devices RAW commands and reports.</summary>
public static class RawCodec
{
    /// <summary>The maximum accepted RAW line length, including an optional final CRLF.</summary>
    public const int MaxLength = 128;

    private const uint MaxCanId = 0x1FFFFFFF;
    private const string TimestampFormat = "HH:mm:ss.fff";

    /// <summary>Parses a command or report line. Transmit reports are retained, not filtered.</summary>
    /// <param name="line">A RAW line, optionally ending in CRLF.</param>
    /// <param name="record">The parsed record when the method returns <see langword="true"/>.</param>
    /// <returns><see langword="true"/> when the complete line contains a valid record.</returns>
    public static bool TryParse(string? line, out RawRecord record)
    {
        record = default;
        // Numeric TryParse accepts trailing NUL characters, even with hex styles.
        if (line is null || line.Length == 0 || line.Length > MaxLength || line.Contains('\0'))
        {
            return false;
        }

        var content = line.AsSpan();
        if (content.EndsWith("\r\n", StringComparison.Ordinal))
        {
            content = content[..^2];
        }

        if (content.IsEmpty || content[0] == ' ' || content[^1] == ' ')
        {
            return false;
        }

        // At most eleven fields: timestamp, direction, identifier and eight bytes.
        // An extra slot makes overflow distinguishable from a full record.
        Span<Range> tokens = stackalloc Range[12];
        var count = content.Split(tokens, ' ', StringSplitOptions.RemoveEmptyEntries);

        var idIndex = 0;
        string? timestamp = null;
        char? direction = null;
        if (count >= 4
            && IsTimestamp(content[tokens[0]])
            && IsDirection(content[tokens[1]]))
        {
            timestamp = content[tokens[0]].ToString();
            direction = content[tokens[1]][0];
            idIndex = 2;
        }

        if (count - idIndex < 2 || count - idIndex > 9)
        {
            return false;
        }

        var idToken = content[tokens[idIndex]];
        if (idToken.Length != 8
            || !uint.TryParse(idToken, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var canId)
            || canId > MaxCanId)
        {
            return false;
        }

        var data = new byte[count - idIndex - 1];
        for (var i = 0; i < data.Length; i++)
        {
            var dataToken = content[tokens[idIndex + i + 1]];
            if (dataToken.Length != 2
                || !byte.TryParse(dataToken, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out data[i]))
            {
                return false;
            }
        }

        record = new RawRecord(canId, data, timestamp, direction);
        return true;
    }

    /// <summary>Formats a command line without a line terminator.</summary>
    /// <param name="canId">A 29-bit CAN identifier.</param>
    /// <param name="data">One to eight payload bytes.</param>
    public static string FormatCommand(uint canId, ReadOnlySpan<byte> data)
    {
        Validate(canId, data);
        return FormatData(canId, data);
    }

    /// <summary>Formats a report line with a UTC time-of-day and direction, without a line terminator.</summary>
    /// <param name="canId">A 29-bit CAN identifier.</param>
    /// <param name="data">One to eight payload bytes.</param>
    /// <param name="utc">The report time. It is converted to UTC before formatting.</param>
    /// <param name="direction">The report direction, either <c>R</c> or <c>T</c>.</param>
    public static string FormatReport(uint canId, ReadOnlySpan<byte> data, DateTimeOffset utc, char direction)
    {
        Validate(canId, data);
        if (!IsDirection(direction))
        {
            throw new ArgumentOutOfRangeException(nameof(direction), direction, "Direction must be 'R' or 'T'.");
        }

        var utcTime = utc.ToUniversalTime().ToString(TimestampFormat, CultureInfo.InvariantCulture);
        return string.Concat(utcTime, " ", direction, " ", FormatData(canId, data));
    }

    private static bool IsTimestamp(ReadOnlySpan<char> token)
        => TimeOnly.TryParseExact(token, TimestampFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out _);

    private static bool IsDirection(ReadOnlySpan<char> token)
        => token.Length == 1 && IsDirection(token[0]);

    private static bool IsDirection(char direction)
        => direction is 'R' or 'T';

    private static void Validate(uint canId, ReadOnlySpan<byte> data)
    {
        if (canId > MaxCanId)
        {
            throw new ArgumentOutOfRangeException(nameof(canId), canId, "CAN identifier must fit in 29 bits.");
        }

        if (data.Length is < 1 or > 8)
        {
            throw new ArgumentOutOfRangeException(nameof(data), data.Length, "RAW records require one to eight data bytes.");
        }
    }

    private static string FormatData(uint canId, ReadOnlySpan<byte> data)
    {
        var result = new StringBuilder(8 + (data.Length * 3) - 1);
        result.Append(canId.ToString("X8", CultureInfo.InvariantCulture));
        foreach (var value in data)
        {
            result.Append(' ');
            result.Append(value.ToString("X2", CultureInfo.InvariantCulture));
        }

        return result.ToString();
    }
}
