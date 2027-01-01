// Adapted for Vindur from signalk-net. Copyright 2026–2027 signalk-net contributors.
// SPDX-License-Identifier: Apache-2.0

using VindurMarine.Nmea2000.Runtime;

namespace VindurMarine.Nmea2000.Tests;

public class FastPacketTests
{
    [Fact]
    public void Reassembles_two_frame_payload()
    {
        var fp = new FastPacketAssembler();
        // total length 9: frame0 carries 6 bytes [1..6], frame1 carries [7,8,9]
        var f0 = new byte[] { 0x00, 0x09, 1, 2, 3, 4, 5, 6 };
        var f1 = new byte[] { 0x01, 7, 8, 9, 0xFF, 0xFF, 0xFF, 0xFF };
        fp.Add(pgn: 129029, source: 5, f0).Should().BeNull();
        fp.Add(pgn: 129029, source: 5, f1).Should().Equal(1, 2, 3, 4, 5, 6, 7, 8, 9);
    }

    [Fact]
    public void Single_frame_within_first_packet()
    {
        var fp = new FastPacketAssembler();
        var f0 = new byte[] { 0x00, 0x06, 1, 2, 3, 4, 5, 6 };
        fp.Add(126992, 3, f0).Should().Equal(1, 2, 3, 4, 5, 6);
    }

    [Fact] // C6: a short / 0-data frame for a fast PGN must not throw.
    public void Short_frame_does_not_throw_and_returns_null()
    {
        var fp = new FastPacketAssembler();
        Action zeroData = () => fp.Add(129029, 5, ReadOnlySpan<byte>.Empty);
        Action oneByte = () => fp.Add(129029, 5, new byte[] { 0x00 });
        zeroData.Should().NotThrow();
        oneByte.Should().NotThrow();
        fp.Add(129029, 5, ReadOnlySpan<byte>.Empty).Should().BeNull();
        fp.Add(129029, 5, new byte[] { 0x00 }).Should().BeNull();
    }

    [Fact] // C6: a short continuation frame must not throw / corrupt either.
    public void Short_continuation_frame_does_not_throw()
    {
        var fp = new FastPacketAssembler();
        var f0 = new byte[] { 0x00, 0x09, 1, 2, 3, 4, 5, 6 };
        fp.Add(129029, 5, f0).Should().BeNull();
        // continuation frame with only the index byte (no data) — must not throw.
        Action shortCont = () => fp.Add(129029, 5, new byte[] { 0x01 });
        shortCont.Should().NotThrow();
    }

    [Fact] // C4: two interleaved sequences (different seq ids) must not cross-contaminate.
    public void Interleaved_sequences_do_not_cross_contaminate()
    {
        var fp = new FastPacketAssembler();
        // Sequence A: seq=0 (top 3 bits of frame[0]). total 9 -> frame0 [1..6], frame1 [7,8,9].
        var a0 = new byte[] { 0x00, 0x09, 1, 2, 3, 4, 5, 6 };
        var a1 = new byte[] { 0x01, 7, 8, 9, 0xFF, 0xFF, 0xFF, 0xFF };
        // Sequence B: seq=1 (0x20 | index). total 9 -> frame0 [11..16], frame1 [17,18,19].
        var b0 = new byte[] { 0x20, 0x09, 11, 12, 13, 14, 15, 16 };
        var b1 = new byte[] { 0x21, 17, 18, 19, 0xFF, 0xFF, 0xFF, 0xFF };

        fp.Add(129029, 5, a0).Should().BeNull();
        fp.Add(129029, 5, b0).Should().BeNull();
        // B's continuation completes B cleanly (not contaminated by A's buffer).
        fp.Add(129029, 5, b1).Should().Equal(11, 12, 13, 14, 15, 16, 17, 18, 19);
    }

    [Fact] // C4: a continuation frame from the wrong sequence is dropped, not appended.
    public void Continuation_from_wrong_sequence_is_dropped()
    {
        var fp = new FastPacketAssembler();
        var a0 = new byte[] { 0x00, 0x09, 1, 2, 3, 4, 5, 6 };       // seq 0, expects frame1 next
        var bWrong = new byte[] { 0x21, 7, 8, 9, 0, 0, 0, 0 };      // seq 1, index 1 — wrong seq
        var a1 = new byte[] { 0x01, 7, 8, 9, 0xFF, 0xFF, 0xFF, 0xFF }; // seq 0, index 1 — correct

        fp.Add(129029, 5, a0).Should().BeNull();
        fp.Add(129029, 5, bWrong).Should().BeNull();               // dropped, must not corrupt A
        fp.Add(129029, 5, a1).Should().Equal(1, 2, 3, 4, 5, 6, 7, 8, 9);
    }

    [Fact] // eviction: a flood of never-completed sequences must not grow unbounded.
    public void Never_completed_sequences_do_not_accumulate_unbounded()
    {
        var fp = new FastPacketAssembler();
        // Open a large number of distinct, never-completed partials (each a fresh PGN+source key,
        // total>6 so frame0 alone never completes). Far more than the eviction cap.
        for (var i = 0; i < 10_000; i++)
        {
            var f0 = new byte[] { 0x00, 0x20, 1, 2, 3, 4, 5, 6 }; // total 32, frame0 fills 6 -> incomplete
            fp.Add(pgn: 129029, source: i, f0).Should().BeNull();
        }

        fp.PartialCount.Should().BeLessThanOrEqualTo(FastPacketAssembler.MaxPartials);
    }
}
