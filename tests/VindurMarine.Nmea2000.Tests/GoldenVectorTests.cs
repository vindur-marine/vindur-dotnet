// Adapted for Vindur from signalk-net. Copyright 2026–2027 signalk-net contributors.
// SPDX-License-Identifier: Apache-2.0

using VindurMarine.Nmea2000.Lookups;
using VindurMarine.Nmea2000.Pgns;
using VindurMarine.Nmea2000.Runtime;

namespace VindurMarine.Nmea2000.Tests;

public class GoldenVectorTests
{
    private static readonly N2kDecoder Decoder = new(PgnRegistry.Default);

    // PGN 127250 Vessel Heading: SID(8) heading(16,u,0.0001) deviation(16,s,0.0001)
    //   variation(16,s,0.0001) reference(2 lookup) reserved(6).
    // SID=0; heading raw 0x1234=4660 -> 0.4660 rad; deviation/variation = signed
    //   max-positive (0x7FFF) = unknown -> null; reference low-2-bits = 01 = Magnetic.
    private static readonly byte[] HeadingFrame = [0x00, 0x34, 0x12, 0xFF, 0x7F, 0xFF, 0x7F, 0xFD];

    [Fact]
    public void VesselHeading_127250_decodes_known_values()
    {
        var h = Decoder.Decode(127250, HeadingFrame).Should().BeOfType<VesselHeading>().Subject;
        h.Sid.Should().Be(0);
        h.Heading.Should().BeApproximately(0.4660, 1e-9);
        h.Deviation.Should().BeNull();
        h.Variation.Should().BeNull();
        h.Reference.Should().Be(DirectionReference.Magnetic);
    }

    [Fact]
    public void VesselHeading_127250_roundtrips_byte_exact()
    {
        var h = (VesselHeading)Decoder.Decode(127250, HeadingFrame);
        N2kEncoder.Encode(h).Should().Equal(HeadingFrame);
    }

    [Fact]
    public void Unknown_pgn_decodes_to_UnknownPgn_and_roundtrips()
    {
        var data = new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 };
        var msg = Decoder.Decode(999999, data);
        msg.Should().BeOfType<UnknownPgn>();
        N2kEncoder.Encode(msg).Should().Equal(data);
    }
}
