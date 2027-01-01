// Adapted for Vindur Marine. See the repository NOTICE for original copyright and attribution.
// SPDX-License-Identifier: Apache-2.0

namespace VindurMarine.Nmea2000.Runtime;

/// <summary>NMEA 2000 "value not available" detection. The unknown value is the
/// maximum positive representable value of a field of the given bit width.</summary>
public static class Sentinels
{
    public static bool IsUnknownUnsigned(ulong raw, int bits)
        => bits is >= 2 and <= 64 && raw == MaxUnsigned(bits);

    public static bool IsUnknownSigned(ulong raw, int bits)
        => bits is >= 2 and <= 64 && raw == MaxPositiveSigned(bits);

    public static ulong MaxUnsigned(int bits) => bits >= 64 ? ulong.MaxValue : (1UL << bits) - 1;

    public static ulong MaxPositiveSigned(int bits) => bits >= 64 ? long.MaxValue : (1UL << (bits - 1)) - 1;
}
