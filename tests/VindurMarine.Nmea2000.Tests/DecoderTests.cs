// Adapted for Vindur from signalk-net. Copyright 2026–2027 signalk-net contributors.
// SPDX-License-Identifier: Apache-2.0

using VindurMarine.Nmea2000.Runtime;

namespace VindurMarine.Nmea2000.Tests;

public class DecoderTests
{
    // Minimal hand-built message for the test (mirrors the codegen shape).
    private sealed record Ping(int Value) : IPgnMessage
    {
        public int Pgn => 9999;

        public string PgnId => "ping";

        public void Encode(BitWriter w)
        {
            w.WriteUnsigned((ulong)Value, 8);
            w.PadTo(8);
        }

        public static Ping Decode(BitReader r) => new((int)r.ReadUnsigned(8));
    }

    private static PgnRegistry Reg() => new(new[]
    {
        new PgnEntry(9999, "ping", IsFast: false, Matches: [], r => Ping.Decode(r)),
    });

    [Fact]
    public void Decode_resolves_and_decodes()
    {
        var msg = new N2kDecoder(Reg()).Decode(9999, new byte[] { 42, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF });
        msg.Should().BeOfType<Ping>().Which.Value.Should().Be(42);
    }

    [Fact]
    public void Decode_unknown_pgn_returns_UnknownPgn()
    {
        var data = new byte[] { 1, 2, 3 };
        new N2kDecoder(Reg()).Decode(1234, data).Should().BeOfType<UnknownPgn>()
            .Which.Data.Should().Equal(data);
    }

    [Fact]
    public void Match_picks_the_specific_definition_over_generic()
    {
        var reg = new PgnRegistry(new[]
        {
            new PgnEntry(7, "specific", false, [new MatchSpec(0, 8, 0xAB)], _ => new Ping(1)),
            new PgnEntry(7, "generic", false, [], _ => new Ping(2)),
        });
        ((Ping)new N2kDecoder(reg).Decode(7, new byte[] { 0xAB })).Value.Should().Be(1);
        ((Ping)new N2kDecoder(reg).Decode(7, new byte[] { 0x01 })).Value.Should().Be(2);
    }

    [Fact]
    public void Encoder_roundtrips()
    {
        var bytes = N2kEncoder.Encode(new Ping(42));
        bytes[0].Should().Be(42);
        ((Ping)new N2kDecoder(Reg()).Decode(9999, bytes)).Value.Should().Be(42);
    }
}
