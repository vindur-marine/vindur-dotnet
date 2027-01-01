// Adapted for Vindur from signalk-net. Copyright 2026–2027 signalk-net contributors.
// SPDX-License-Identifier: Apache-2.0

using VindurMarine.Nmea2000.Runtime;

namespace VindurMarine.Nmea2000.Tests;

public class FastPacketFragmenterTests
{
    [Fact]
    public void Fragments_then_reassembles_byte_exact()
    {
        var data = Enumerable.Range(0, 20).Select(i => (byte)i).ToArray(); // 20 bytes => 1 + ceil(14/7)=3 frames
        var frames = FastPacketFragmenter.Fragment(data, seq: 3);
        frames.Count.Should().Be(3);
        frames[0][0].Should().Be((byte)(3 << 5));   // seq in high bits, index 0
        frames[0][1].Should().Be(20);               // total length

        var asm = new FastPacketAssembler();
        byte[]? done = null;
        foreach (var f in frames)
        {
            done = asm.Add(pgn: 130000, source: 1, f) ?? done;
        }

        done.Should().Equal(data);
    }

    [Fact]
    public void Pads_last_frame_to_eight_with_0xFF()
    {
        var frames = FastPacketFragmenter.Fragment([1, 2, 3, 4, 5, 6, 7], seq: 0); // 7 bytes -> frame0(6)+frame1(1)
        frames[^1].Length.Should().Be(8);
        frames[^1][^1].Should().Be(0xFF);
    }

    [Fact]
    public void Registry_knows_fast_packet_pgns()
    {
        PgnRegistry.Default.IsFast(129540).Should().BeTrue();  // GNSS Sats in View (Fast)
        PgnRegistry.Default.IsFast(127250).Should().BeFalse(); // Vessel Heading (Single)
        PgnRegistry.Default.IsFast(1).Should().BeFalse();      // unknown -> single (safe default)
    }
}
