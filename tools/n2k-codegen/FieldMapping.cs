// Adapted for Vindur from signalk-net. Copyright 2026–2027 signalk-net contributors.
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using VindurMarine.N2kCodegen.Model;

namespace VindurMarine.N2kCodegen;

/// <summary>How one canboat field maps to C#: property type + read/write code. `P` is the property name placeholder.</summary>
public sealed record FieldEmit(
    bool IsProperty,
    bool IsTail,
    string CSharpType,
    string PropName,
    string ReadExpr,
    string WriteStmtFormat); // String.Format-style with {0} = property name

public static class FieldMapping
{
    public static FieldEmit Map(FieldDef f)
    {
        var prop = Naming.Pascal(f.Id);
        var bits = f.BitLength;
        string Res() => f.Resolution.ToString("R", CultureInfo.InvariantCulture);
        var sign = f.Signed ? "true" : "false";

        switch (f.FieldType)
        {
            case "RESERVED":
                return new(false, false, "", prop, $"r.ReadReserved({bits})", $"w.WriteReserved({bits})");
            case "SPARE":
                return new(false, false, "", prop, $"r.ReadSpare({bits})", $"w.WriteSpare({bits})");

            case "DYNAMIC_FIELD_KEY" or "DYNAMIC_FIELD_LENGTH" or "DYNAMIC_FIELD_VALUE" or "VARIABLE":
                return new(false, true, "", prop, "", "");

            case "LOOKUP":
            {
                // Fully-qualified: a lookup enum can share a name with a PGN record (e.g. SonichubControl),
                // and an unqualified reference inside that record would bind to the enclosing type.
                var t = "global::VindurMarine.Nmea2000.Lookups." + Naming.Pascal(f.LookupName ?? "Unknown") + "?";
                return new(true, false, t, prop,
                    $"({t})r.ReadLookupOrNull({bits})",
                    $"w.WriteLookupOrNull((long?){{0}}, {bits})");
            }
            case "BITLOOKUP":
            {
                var t = "global::VindurMarine.Nmea2000.Lookups." + Naming.Pascal(f.BitLookupName ?? "Unknown") + "?";
                return new(true, false, t, prop,
                    $"({t})(long?)r.ReadUnsignedOrNull({bits})",
                    $"w.WriteUnsignedOrNull((ulong?)(long?){{0}}, {bits})");
            }
            case "FLOAT":
                return new(true, false, "float?", prop,
                    "(float?)System.BitConverter.UInt32BitsToSingle((uint)r.ReadUnsigned(32))",
                    "w.WriteUnsigned(System.BitConverter.SingleToUInt32Bits({0} ?? 0f), 32)");
            case "DATE":
                return new(true, false, "System.DateOnly?", prop, "r.ReadDateOrNull()", "w.WriteDateOrNull({0})");
            case "STRING_FIX":
                return new(true, false, "string?", prop, $"r.ReadStringFix({bits / 8})", $"w.WriteStringFix({{0}} ?? \"\", {bits / 8})");
            case "STRING_LZ":
                return new(true, false, "string?", prop, "r.ReadStringLz()", "w.WriteStringLz({0} ?? \"\")");
            case "STRING_LAU":
                return new(true, false, "string?", prop, "r.ReadStringLau()", "w.WriteStringLau({0} ?? \"\")");
            case "BINARY" or "DECIMAL":
                return new(true, false, "byte[]?", prop, $"r.ReadBinary({bits})", $"w.WriteBinary({{0}} ?? [], {bits})");

            default: // NUMBER, TIME, DURATION, MMSI, PGN, FIELD_INDEX, INDIRECT_LOOKUP, ISO_NAME...
            {
                var scaled = f.Resolution != 1.0 || !string.IsNullOrEmpty(f.Unit);
                if (scaled)
                    return new(true, false, "double?", prop,
                        $"r.ReadScaledOrNull({bits}, signed: {sign}, res: {Res()})",
                        $"w.WriteScaledOrNull({{0}}, {bits}, signed: {sign}, res: {Res()})");
                if (f.Signed)
                    return new(true, false, "long?", prop,
                        $"r.ReadSignedOrNull({bits})", $"w.WriteSignedOrNull({{0}}, {bits})");
                return new(true, false, "ulong?", prop,
                    $"r.ReadUnsignedOrNull({bits})", $"w.WriteUnsignedOrNull({{0}}, {bits})");
            }
        }
    }
}
