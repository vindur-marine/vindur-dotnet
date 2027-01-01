// Adapted for Vindur Marine. See the repository NOTICE for original copyright and attribution.
// SPDX-License-Identifier: Apache-2.0

namespace VindurMarine.Nmea2000.Runtime;

/// <summary>Writes NMEA 2000 fields little-endian, sub-byte aware. Bits are appended
/// sequentially; <see cref="PadTo"/> fills the rest of the payload with 0xFF (the
/// NMEA 2000 reserved/pad convention) so encodes match real frames byte-for-byte.</summary>
public sealed class BitWriter
{
    private readonly List<byte> _bytes = [];
    private int _bit; // total bits written

    public int Position => _bit;

    public void WriteUnsigned(ulong value, int bits)
    {
        if (bits is < 0 or > 64) throw new ArgumentOutOfRangeException(nameof(bits));
        for (var i = 0; i < bits; i++)
        {
            var b = _bit + i;
            var byteIdx = b >> 3;
            while (_bytes.Count <= byteIdx) _bytes.Add(0);
            if (((value >> i) & 1) != 0) _bytes[byteIdx] |= (byte)(1 << (b & 7));
        }

        _bit += bits;
    }

    public void WriteSigned(long value, int bits)
        => WriteUnsigned(bits >= 64 ? (ulong)value : (ulong)value & ((1UL << bits) - 1), bits);

    public void WriteUnsignedOrNull(ulong? value, int bits)
        => WriteUnsigned(value ?? Sentinels.MaxUnsigned(bits), bits);

    public void WriteSignedOrNull(long? value, int bits)
    {
        if (value is null) { WriteUnsigned(Sentinels.MaxPositiveSigned(bits), bits); return; }
        WriteSigned(value.Value, bits);
    }

    public void WriteScaledOrNull(double? value, int bits, bool signed, double res)
    {
        if (value is null)
        {
            WriteUnsigned(signed ? Sentinels.MaxPositiveSigned(bits) : Sentinels.MaxUnsigned(bits), bits);
            return;
        }

        var raw = (long)Math.Round(value.Value / res);
        if (signed) WriteSigned(raw, bits); else WriteUnsigned((ulong)raw, bits);
    }

    public void WriteLookupOrNull(long? value, int bits)
        => WriteUnsigned(value is null ? Sentinels.MaxUnsigned(bits) : (ulong)value.Value, bits);

    public void WriteReserved(int bits) => WriteUnsigned(Sentinels.MaxUnsigned(bits), bits);

    public void WriteSpare(int bits) => WriteUnsigned(0, bits);

    public void WriteBytes(ReadOnlySpan<byte> bytes)
    {
        foreach (var b in bytes) WriteUnsigned(b, 8);
    }

    public void WriteBinary(byte[] bytes, int bits)
    {
        for (var i = 0; i < bytes.Length; i++) WriteUnsigned(bytes[i], Math.Min(8, bits - i * 8));
    }

    public void WriteStringFix(string value, int byteCount)
    {
        var raw = System.Text.Encoding.UTF8.GetBytes(value);
        for (var i = 0; i < byteCount; i++) WriteUnsigned(i < raw.Length ? raw[i] : (byte)0xFF, 8);
    }

    public void WriteStringLz(string value)
    {
        var raw = System.Text.Encoding.UTF8.GetBytes(value);
        WriteUnsigned((ulong)raw.Length, 8);
        WriteBytes(raw);
        WriteUnsigned(0, 8); // terminator
    }

    public void WriteStringLau(string value, bool ascii = true)
    {
        var raw = ascii ? System.Text.Encoding.ASCII.GetBytes(value) : System.Text.Encoding.Unicode.GetBytes(value);
        WriteUnsigned((ulong)(raw.Length + 2), 8);
        WriteUnsigned(ascii ? 1UL : 0UL, 8);
        WriteBytes(raw);
    }

    public void WriteDateOrNull(DateOnly? value)
        => WriteUnsigned(value is null ? 0xFFFF : (ulong)(value.Value.DayNumber - new DateOnly(1970, 1, 1).DayNumber), 16);

    /// <summary>Pad the payload up to <paramref name="byteLength"/> bytes with <paramref name="fill"/>.</summary>
    public void PadTo(int byteLength, byte fill = 0xFF)
    {
        if (_bit % 8 != 0) // finish the current partial byte with fill bits
        {
            var pad = 8 - (_bit % 8);
            WriteUnsigned((ulong)(fill & ((1 << pad) - 1)), pad);
        }

        while (_bytes.Count < byteLength) _bytes.Add(fill);
        _bit = _bytes.Count * 8;
    }

    public byte[] ToArray() => _bytes.ToArray();
}
