// Adapted for Vindur Marine. See the repository NOTICE for original copyright and attribution.
// SPDX-License-Identifier: Apache-2.0

namespace VindurMarine.Nmea2000.Runtime;

/// <summary>Reassembles NMEA 2000 fast-packet payloads from 8-byte CAN frames.
/// Not thread-safe; use one instance per consuming loop.</summary>
public sealed class FastPacketAssembler
{
    /// <summary>Upper bound on concurrently-tracked incomplete reassemblies. A never-completed
    /// sequence (lost frame, device reboot mid-sequence) would otherwise leak its <see cref="State"/>
    /// (and its <c>byte[]</c>) forever. When the cap is hit we evict the oldest partial — a bounded
    /// FIFO eviction, which needs no clock (the runtime injects no time source) and is the minimal
    /// approach that fits the existing style. 256 covers every plausible PGN+source combination in
    /// flight at once with ample headroom.</summary>
    public const int MaxPartials = 256;

    private sealed class State
    {
        public int Total;
        public byte[] Buffer = [];
        public int Filled;
        public int NextFrame;
        public int Seq;
        public long Inserted; // monotonic insertion order, for oldest-first eviction
    }

    private readonly Dictionary<(int Pgn, int Source), State> _partial = new();
    private long _seq;

    /// <summary>Test/diagnostic: number of incomplete reassemblies currently tracked.</summary>
    public int PartialCount => _partial.Count;

    /// <summary>Feed one frame. Returns the complete payload when finished, else null.</summary>
    public byte[]? Add(int pgn, int source, ReadOnlySpan<byte> frame)
    {
        // A fast-packet frame is always 2 header bytes (frame-0) or 1 index byte (continuation)
        // plus data. Anything shorter than the frame-0 header is malformed — drop it rather than
        // index out of range on a short/truncated line.
        if (frame.Length < 2)
        {
            return null;
        }

        var key = (pgn, source);
        var frameIndex = frame[0] & 0x1F;
        var seq = frame[0] >> 5; // 3-bit sequence counter, distinguishes interleaved messages

        if (frameIndex == 0)
        {
            int total = frame[1];
            var st = new State { Total = total, Buffer = new byte[total], NextFrame = 1, Seq = seq };
            // frame-0 carries up to 6 data bytes; never read past the frame we were handed.
            var take = Math.Min(Math.Min(6, total), frame.Length - 2);
            for (var i = 0; i < take; i++)
            {
                st.Buffer[st.Filled++] = frame[2 + i];
            }

            if (st.Filled >= total)
            {
                _partial.Remove(key);
                return st.Buffer;
            }

            // A fresh frame-0 always restarts reassembly for this key (natural restart).
            Store(key, st);
            return null;
        }

        // Continuation: accept only if it matches the in-flight sequence AND the expected index.
        // Otherwise it belongs to a different (interleaved) message — drop it rather than corrupt
        // the buffer. Per canboat, frames of one fast-packet message share the same 3-bit seq id.
        if (!_partial.TryGetValue(key, out var s) || frameIndex != s.NextFrame || seq != s.Seq)
        {
            return null;
        }

        s.NextFrame++;
        // continuation frame carries up to 7 data bytes after the index byte; bound by frame.Length.
        for (var i = 1; i < frame.Length && i < 8 && s.Filled < s.Total; i++)
        {
            s.Buffer[s.Filled++] = frame[i];
        }

        if (s.Filled >= s.Total)
        {
            _partial.Remove(key);
            return s.Buffer;
        }

        return null;
    }

    private void Store((int Pgn, int Source) key, State st)
    {
        st.Inserted = _seq++;
        _partial[key] = st;

        // Bounded FIFO eviction: if we exceed the cap, drop the oldest-inserted incomplete partial
        // so a flood of never-completed sequences can't grow memory without limit.
        while (_partial.Count > MaxPartials)
        {
            var oldestKey = key;
            var oldestInserted = long.MaxValue;
            foreach (var (k, v) in _partial)
            {
                if (v.Inserted < oldestInserted)
                {
                    oldestInserted = v.Inserted;
                    oldestKey = k;
                }
            }

            _partial.Remove(oldestKey);
        }
    }
}
