// Adapted for Vindur Marine. See the repository NOTICE for original copyright and attribution.
// SPDX-License-Identifier: Apache-2.0

namespace VindurMarine.Nmea2000.Runtime;

/// <summary>Splits a payload into ordered 8-byte fast-packet CAN frame payloads — the inverse of
/// <see cref="FastPacketAssembler"/>. Frame 0 = [seq&lt;&lt;5, totalLen, d0..d5]; frame i = [(seq&lt;&lt;5)|i, d..];
/// frames pad to 8 bytes with 0xFF. <paramref name="seq"/> is the 3-bit rolling sequence (0..7).</summary>
public static class FastPacketFragmenter
{
    public static IReadOnlyList<byte[]> Fragment(byte[] data, int seq)
    {
        var seqHi = (byte)((seq & 0x7) << 5);
        var frames = new List<byte[]>();

        var f0 = new byte[8];
        Array.Fill(f0, (byte)0xFF);
        f0[0] = seqHi;
        f0[1] = (byte)data.Length;
        var first = Math.Min(6, data.Length);
        Array.Copy(data, 0, f0, 2, first);
        frames.Add(f0);

        var pos = 6;
        var idx = 1;
        while (pos < data.Length)
        {
            var f = new byte[8];
            Array.Fill(f, (byte)0xFF);
            f[0] = (byte)(seqHi | (idx & 0x1F));
            var n = Math.Min(7, data.Length - pos);
            Array.Copy(data, pos, f, 1, n);
            frames.Add(f);
            pos += 7;
            idx++;
        }

        return frames;
    }
}
