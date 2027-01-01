// Adapted for Vindur Marine. See the repository NOTICE for original copyright and attribution.
// SPDX-License-Identifier: Apache-2.0

namespace VindurMarine.Nmea2000.Runtime;

public static class N2kEncoder
{
    public static byte[] Encode(IPgnMessage message)
    {
        var w = new BitWriter();
        message.Encode(w);
        return w.ToArray();
    }
}
