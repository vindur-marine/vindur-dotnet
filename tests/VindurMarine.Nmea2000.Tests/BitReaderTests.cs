// Adapted for Vindur from signalk-net. Copyright 2026–2027 signalk-net contributors.
// SPDX-License-Identifier: Apache-2.0

using VindurMarine.Nmea2000.Runtime;

namespace VindurMarine.Nmea2000.Tests;

public class BitReaderTests
{
    [Fact]
    public void ReadUnsigned_is_little_endian_across_bytes()
    {
        var r = new BitReader(new byte[] { 0x34, 0x12 });
        r.ReadUnsigned(16).Should().Be(0x1234UL);
    }

    [Fact]
    public void ReadUnsigned_reads_sub_byte_fields_lsb_first()
    {
        // byte 0b1010_0110 = 0xA6: low 2 bits = 0b10 = 2, next 3 bits = 0b001 = 1
        var r = new BitReader(new byte[] { 0xA6 });
        r.ReadUnsigned(2).Should().Be(2UL);
        r.ReadUnsigned(3).Should().Be(1UL);
    }

    [Fact]
    public void ReadSigned_sign_extends()
    {
        var r = new BitReader(new byte[] { 0xFE }); // 8-bit 0xFE = -2
        r.ReadSigned(8).Should().Be(-2);
    }

    [Fact]
    public void ReadUnsignedOrNull_returns_null_for_all_ones()
    {
        var r = new BitReader(new byte[] { 0xFF, 0xFF });
        r.ReadUnsignedOrNull(16).Should().BeNull();
    }

    [Fact]
    public void ReadSignedOrNull_nulls_max_positive_not_minus_one()
    {
        new BitReader(new byte[] { 0xFF, 0x7F }).ReadSignedOrNull(16).Should().BeNull(); // 0x7FFF = max pos
        new BitReader(new byte[] { 0xFF, 0xFF }).ReadSignedOrNull(16).Should().Be(-1);   // valid
    }

    [Fact]
    public void ReadScaledOrNull_applies_resolution()
    {
        // 0x0001 unsigned * 0.0001 = 0.0001
        new BitReader(new byte[] { 0x01, 0x00 }).ReadScaledOrNull(16, signed: false, res: 0.0001)
            .Should().BeApproximately(0.0001, 1e-12);
    }

    [Fact]
    public void PeekUnsigned_does_not_advance()
    {
        var r = new BitReader(new byte[] { 0xAB, 0xCD });
        r.PeekUnsigned(8, 8).Should().Be(0xCDUL);
        r.Position.Should().Be(0);
    }

    [Fact]
    public void ReadStringFix_trims_padding()
    {
        var r = new BitReader(new byte[] { (byte)'H', (byte)'i', 0x00, 0xFF, (byte)'@' });
        r.ReadStringFix(5).Should().Be("Hi");
    }
}
