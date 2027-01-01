// Adapted for Vindur Marine. See the repository NOTICE for original copyright and attribution.
// SPDX-License-Identifier: Apache-2.0

namespace VindurMarine.Nmea2000.Runtime;

/// <summary>A decoded/encodable NMEA 2000 message. Generated PGN records implement this
/// and additionally expose a <c>static T Decode(BitReader)</c> factory referenced by the registry.</summary>
public interface IPgnMessage
{
    int Pgn { get; }
    string PgnId { get; }
    void Encode(BitWriter writer);
}

/// <summary>A field value that must equal <see cref="Value"/> at a fixed bit position for a
/// candidate PGN definition to apply (canboat <c>&lt;Match&gt;</c>).</summary>
public sealed record MatchSpec(int BitOffset, int BitLength, ulong Value);

/// <summary>One candidate definition for a PGN number.</summary>
public sealed record PgnEntry(
    int Pgn,
    string Id,
    bool IsFast,
    IReadOnlyList<MatchSpec> Matches,
    Func<BitReader, IPgnMessage> Decode);

/// <summary>Result for a PGN with no registered definition. Round-trips its raw bytes.</summary>
public sealed record UnknownPgn(int Pgn, byte[] Data) : IPgnMessage
{
    public string PgnId => "unknown";

    public void Encode(BitWriter writer) => writer.WriteBytes(Data);
}
