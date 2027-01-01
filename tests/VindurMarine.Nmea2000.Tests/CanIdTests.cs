// Adapted for Vindur from signalk-net. Copyright 2026–2027 signalk-net contributors.
// SPDX-License-Identifier: Apache-2.0

using VindurMarine.Nmea2000.Runtime;

namespace VindurMarine.Nmea2000.Tests;

public class CanIdTests
{
    [Fact]
    public void Decodes_pdu1_addressed()
    {
        // priority 6, dp 0, pf 0xEF(239<240 PDU1), ps 0x13(dest), sa 0x05
        uint id = (6u << 26) | (0u << 24) | (0xEFu << 16) | (0x13u << 8) | 0x05u;
        var (pgn, src, dst, prio) = CanId.Decode(id);
        prio.Should().Be(6);
        src.Should().Be(0x05);
        dst.Should().Be(0x13);
        pgn.Should().Be(0xEF00);
    }

    [Fact]
    public void Decodes_pdu2_broadcast()
    {
        // pf 0xF8 (248>=240 PDU2), ps 0x01 -> pgn includes ps; dest=255
        uint id = (3u << 26) | (0xF8u << 16) | (0x01u << 8) | 0x17u;
        var (pgn, src, dst, prio) = CanId.Decode(id);
        prio.Should().Be(3);
        src.Should().Be(0x17);
        dst.Should().Be(255);
        pgn.Should().Be(0xF801); // 0xF8<<8 | 0x01
    }

    [Theory]
    [InlineData(6, 0xEF00, 0x05, 0x13)] // PDU1
    [InlineData(3, 0xF801, 0x17, 255)]  // PDU2
    public void Encode_decode_roundtrips(int prio, int pgn, int src, int dst)
    {
        var id = CanId.Encode(pgn, src, dst, prio);
        var d = CanId.Decode(id);
        (d.Pgn, d.Source, d.Destination, d.Priority).Should().Be((pgn, src, dst, prio));
    }
}
