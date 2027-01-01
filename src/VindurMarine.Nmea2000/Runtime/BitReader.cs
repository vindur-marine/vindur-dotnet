// Adapted for Vindur Marine. See the repository NOTICE for original copyright and attribution.
// SPDX-License-Identifier: Apache-2.0

namespace VindurMarine.Nmea2000.Runtime;

/// <summary>
/// Reads NMEA 2000 fields from a byte payload. Numbers are little-endian and
/// may start and end mid-byte. A running cursor advances by each field's bit
/// length (canboat's precomputed BitOffset is not trusted past variable fields).
/// </summary>
public sealed class BitReader
{
    private readonly byte[] _data;
    private int _bit;

    public BitReader(byte[] data) => _data = data;

    public BitReader(ReadOnlyMemory<byte> data) => _data = data.ToArray();

    public int Position => _bit;
    public int BitLength => _data.Length * 8;
    public int RemainingBits => BitLength - _bit;

    /// <summary>Read <paramref name="bits"/> (0..64) little-endian unsigned, advancing the cursor.</summary>
    public ulong ReadUnsigned(int bits)
    {
        var value = PeekUnsigned(_bit, bits);
        _bit += bits;
        return value;
    }

    /// <summary>Read <paramref name="bits"/> little-endian at an absolute bit offset without advancing.</summary>
    public ulong PeekUnsigned(int bitOffset, int bits)
    {
        if (bits is < 0 or > 64) throw new ArgumentOutOfRangeException(nameof(bits));
        if (bitOffset + bits > BitLength)
            throw new PgnDecodeException($"read of {bits} bits at {bitOffset} exceeds payload ({BitLength} bits)");
        ulong value = 0;
        for (var i = 0; i < bits; i++)
        {
            var b = bitOffset + i;
            var bitVal = (ulong)((_data[b >> 3] >> (b & 7)) & 1);
            value |= bitVal << i;
        }
        return value;
    }

    public long ReadSigned(int bits)
    {
        var raw = ReadUnsigned(bits);
        if (bits < 64 && (raw & (1UL << (bits - 1))) != 0)
            return (long)(raw | (~0UL << bits)); // sign-extend
        return (long)raw;
    }

    public void Skip(int bits) => _bit += bits;

    public ulong? ReadUnsignedOrNull(int bits)
    {
        var raw = ReadUnsigned(bits);
        return Sentinels.IsUnknownUnsigned(raw, bits) ? null : raw;
    }

    public long? ReadSignedOrNull(int bits)
    {
        var raw = ReadUnsigned(bits); // read-as-unsigned for sentinel test
        if (Sentinels.IsUnknownSigned(raw, bits)) return null;
        if (bits < 64 && (raw & (1UL << (bits - 1))) != 0) return (long)(raw | (~0UL << bits));
        return (long)raw;
    }

    public double? ReadScaledOrNull(int bits, bool signed, double res)
    {
        if (signed)
        {
            var v = ReadSignedOrNull(bits);
            return v is null ? null : v.Value * res;
        }

        var u = ReadUnsignedOrNull(bits);
        return u is null ? null : u.Value * res;
    }

    /// <summary>Lookups are read as unsigned with the unknown sentinel mapped to null.</summary>
    public long? ReadLookupOrNull(int bits)
    {
        var raw = ReadUnsigned(bits);
        return Sentinels.IsUnknownUnsigned(raw, bits) ? null : (long)raw;
    }

    public void ReadReserved(int bits) => _bit += bits;

    public void ReadSpare(int bits) => _bit += bits;

    public byte[] ReadBytes(int byteCount)
    {
        var result = new byte[byteCount];
        for (var i = 0; i < byteCount; i++) result[i] = (byte)ReadUnsigned(8);
        return result;
    }

    /// <summary>Binary field of <paramref name="bits"/> bits, packed LSB-first into bytes.</summary>
    public byte[] ReadBinary(int bits)
    {
        var bytes = new byte[(bits + 7) / 8];
        for (var i = 0; i < bytes.Length; i++)
            bytes[i] = (byte)ReadUnsigned(Math.Min(8, bits - i * 8));
        return bytes;
    }

    public string ReadStringFix(int byteCount)
    {
        var raw = ReadBytes(byteCount);
        var end = raw.Length;
        while (end > 0 && raw[end - 1] is 0x00 or 0xFF or (byte)'@' or (byte)' ') end--;
        return System.Text.Encoding.UTF8.GetString(raw, 0, end);
    }

    /// <summary>STRING_LZ: one length byte, then that many bytes, then a terminating zero.</summary>
    public string ReadStringLz()
    {
        var len = (int)ReadUnsigned(8);
        var s = System.Text.Encoding.UTF8.GetString(ReadBytes(len));
        Skip(8); // terminating zero
        return s;
    }

    /// <summary>STRING_LAU: length byte (incl. itself + control byte), control byte (0=UTF16, 1=ASCII), then data.</summary>
    public string ReadStringLau()
    {
        var len = (int)ReadUnsigned(8);
        var control = (int)ReadUnsigned(8);
        var dataLen = Math.Max(0, len - 2);
        var bytes = ReadBytes(dataLen);
        return control == 0
            ? System.Text.Encoding.Unicode.GetString(bytes)
            : System.Text.Encoding.ASCII.GetString(bytes);
    }

    /// <summary>DATE: 16-bit days since 1970-01-01; 0xFFFF → null.</summary>
    public DateOnly? ReadDateOrNull()
    {
        var raw = ReadUnsigned(16);
        return raw == 0xFFFF ? null : DateOnly.FromDayNumber((int)raw + new DateOnly(1970, 1, 1).DayNumber);
    }
}
