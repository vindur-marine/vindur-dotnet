// Adapted for Vindur Marine. See the repository NOTICE for original copyright and attribution.
// SPDX-License-Identifier: Apache-2.0

namespace VindurMarine.Can;

/// <summary>
/// A single CAN frame. <see cref="CanId"/> has flag bits masked off;
/// <see cref="Extended"/> marks 29-bit ids (false = 11-bit standard).
/// <see cref="Bus"/> is the originating interface name, e.g. "can0", stamped by the
/// transport so a parser can bind profiles to a bus.
/// </summary>
public sealed record CanFrame(uint CanId, byte[] Data, bool Extended, string Bus);
