// Adapted for Vindur from signalk-net. Copyright 2026–2027 signalk-net contributors.
// SPDX-License-Identifier: Apache-2.0

namespace VindurMarine.N2kCodegen.Model;

public sealed record CanboatDb(
    string Version,
    IReadOnlyList<LookupDef> Lookups,
    IReadOnlyList<BitLookupDef> BitLookups,
    IReadOnlyList<PgnDef> Pgns);

public sealed record LookupDef(string Name, IReadOnlyList<EnumPair> Pairs);
public sealed record BitLookupDef(string Name, IReadOnlyList<EnumPair> Pairs);
public sealed record EnumPair(long Value, string Name);

public sealed record PgnDef(
    int Pgn,
    string Id,
    string Description,
    bool IsFast,
    bool Complete,
    bool Fallback,
    int? Length,
    IReadOnlyList<FieldDef> Fields,
    RepeatDef? Repeat1,
    RepeatDef? Repeat2);

public sealed record RepeatDef(int Size, int StartField, int CountField);

public sealed record FieldDef(
    int Order,
    string Id,
    string Name,
    int BitLength,
    int BitOffset,
    double Resolution,
    bool Signed,
    string FieldType,
    string? LookupName,
    string? BitLookupName,
    string? Unit,
    long? Match);
