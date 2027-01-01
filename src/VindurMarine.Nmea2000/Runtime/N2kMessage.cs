// Adapted for Vindur Marine. See the repository NOTICE for original copyright and attribution.
// SPDX-License-Identifier: Apache-2.0

namespace VindurMarine.Nmea2000.Runtime;

/// <summary>A reassembled PGN payload and addressing from its CAN identifier.</summary>
public sealed record N2kMessage(int Pgn, int Source, int Destination, int Priority, byte[] Data)
{
    /// <summary>Optional transport bus name. This label is not encoded on the wire.</summary>
    public string? Bus { get; init; }

    /// <summary>Optional origin for distinguishing devices with the same address on different networks.</summary>
    public string? GatewayName { get; init; }
}
