// Adapted for Vindur Marine. See the repository NOTICE for original copyright and attribution.
// SPDX-License-Identifier: Apache-2.0

namespace VindurMarine.Nmea2000.Runtime;

public sealed class PgnRegistry
{
    private readonly Dictionary<int, List<PgnEntry>> _byPgn = new();

    public PgnRegistry(IEnumerable<PgnEntry> entries)
    {
        foreach (var e in entries)
        {
            if (!_byPgn.TryGetValue(e.Pgn, out var list))
            {
                _byPgn[e.Pgn] = list = [];
            }

            list.Add(e);
        }

        // Most-specific (most Match predicates) first so they win over generic defs.
        foreach (var list in _byPgn.Values)
        {
            list.Sort((a, b) => b.Matches.Count.CompareTo(a.Matches.Count));
        }
    }

    public int Count => _byPgn.Values.Sum(l => l.Count);

    public IReadOnlyList<int> Pgns => _byPgn.Keys.ToArray();

    public IReadOnlyList<PgnEntry> For(int pgn)
        => _byPgn.TryGetValue(pgn, out var list) ? list : [];

    /// <summary>Whether the PGN uses the fast-packet (multi-frame) protocol. Unknown → false
    /// (treated as single-frame — the safe default for reassembly).</summary>
    public bool IsFast(int pgn)
    {
        var entries = For(pgn);
        return entries.Count > 0 && entries[0].IsFast;
    }

    /// <summary>The full generated registry. Implemented by <c>PgnRegistry.g.cs</c> (Phase 5).</summary>
    public static PgnRegistry Default => GeneratedRegistry.Build();
}
