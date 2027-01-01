// Adapted for Vindur from signalk-net. Copyright 2026–2027 signalk-net contributors.
// SPDX-License-Identifier: Apache-2.0

using VindurMarine.Nmea2000.Runtime;

namespace VindurMarine.Nmea2000.Tests;

public class BitWriterTests
{
    [Fact]
    public void WriteUnsigned_is_little_endian()
    {
        var w = new BitWriter();
        w.WriteUnsigned(0x1234, 16);
        w.ToArray().Should().Equal(0x34, 0x12);
    }

    [Fact]
    public void WriteUnsigned_packs_sub_byte_fields_lsb_first()
    {
        var w = new BitWriter();
        w.WriteUnsigned(2, 2);
        w.WriteUnsigned(1, 3);
        // low 2 bits = 10b, next 3 = 001b -> 0b000_001_10 = 0x06
        w.ToArray().Should().Equal(0x06);
    }

    [Fact]
    public void WriteUnsignedOrNull_writes_all_ones_for_null()
    {
        var w = new BitWriter();
        w.WriteUnsignedOrNull(null, 16);
        w.ToArray().Should().Equal(0xFF, 0xFF);
    }

    [Theory]
    [InlineData(16, false, 0.0001, 0.0001)]
    [InlineData(16, true, 0.0001, -0.0003)]
    public void Scaled_roundtrips(int bits, bool signed, double res, double value)
    {
        var w = new BitWriter();
        w.WriteScaledOrNull(value, bits, signed, res);
        var r = new BitReader(w.ToArray());
        r.ReadScaledOrNull(bits, signed, res).Should().BeApproximately(value, res / 2);
    }

    [Fact]
    public void PadTo_fills_with_0xFF()
    {
        var w = new BitWriter();
        w.WriteUnsigned(0x01, 8);
        w.PadTo(4);
        w.ToArray().Should().Equal(0x01, 0xFF, 0xFF, 0xFF);
    }

    [Fact]
    public void Reserved_writes_all_ones_spare_writes_zero()
    {
        var w = new BitWriter();
        w.WriteSpare(4);
        w.WriteReserved(4);
        w.ToArray().Should().Equal(0xF0);
    }
}
