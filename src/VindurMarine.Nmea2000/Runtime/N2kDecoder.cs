// Adapted for Vindur Marine. See the repository NOTICE for original copyright and attribution.
// SPDX-License-Identifier: Apache-2.0

namespace VindurMarine.Nmea2000.Runtime;

public sealed class N2kDecoder(PgnRegistry registry)
{
    public IPgnMessage Decode(int pgn, ReadOnlyMemory<byte> data)
    {
        var candidates = registry.For(pgn);
        foreach (var c in candidates)
        {
            if (Matches(c, data.Span))
            {
                return c.Decode(new BitReader(data));
            }
        }

        return new UnknownPgn(pgn, data.ToArray());
    }

    /// <summary>Decode a reassembled message (convenience over <see cref="Decode(int, ReadOnlyMemory{byte})"/>).</summary>
    public IPgnMessage Decode(N2kMessage message) => Decode(message.Pgn, message.Data);

    private static bool Matches(PgnEntry entry, ReadOnlySpan<byte> data)
    {
        if (entry.Matches.Count == 0)
        {
            return true;
        }

        var reader = new BitReader(data.ToArray());
        foreach (var m in entry.Matches)
        {
            if (m.BitOffset + m.BitLength > reader.BitLength)
            {
                return false;
            }

            if (reader.PeekUnsigned(m.BitOffset, m.BitLength) != m.Value)
            {
                return false;
            }
        }

        return true;
    }
}
