// Adapted for Vindur Marine. See the repository NOTICE for original copyright and attribution.
// SPDX-License-Identifier: Apache-2.0

namespace VindurMarine.Nmea2000.Runtime;

/// <summary>Encode/decode the NMEA 2000 / J1939 29-bit extended CAN identifier.</summary>
public static class CanId
{
    public static (int Pgn, int Source, int Destination, int Priority) Decode(uint id)
    {
        var priority = (int)((id >> 26) & 0x7);
        var dp = (int)((id >> 24) & 0x1);
        var pf = (int)((id >> 16) & 0xFF);
        var ps = (int)((id >> 8) & 0xFF);
        var source = (int)(id & 0xFF);
        if (pf < 240) // PDU1 — addressed
        {
            return ((dp << 16) | (pf << 8), source, ps, priority);
        }

        return ((dp << 16) | (pf << 8) | ps, source, 255, priority); // PDU2 — broadcast
    }

    public static uint Encode(int pgn, int source, int destination, int priority)
    {
        var dp = (pgn >> 16) & 0x1;
        var pf = (pgn >> 8) & 0xFF;
        var ps = pf < 240 ? destination & 0xFF : pgn & 0xFF; // PDU1: dest in PS; PDU2: PS from PGN
        return ((uint)(priority & 0x7) << 26) | ((uint)dp << 24) | ((uint)pf << 16)
             | ((uint)ps << 8) | (uint)(source & 0xFF);
    }
}
