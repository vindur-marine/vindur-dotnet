// Adapted for Vindur from signalk-net. Copyright 2026–2027 signalk-net contributors.
// SPDX-License-Identifier: Apache-2.0

using System.Text;
using VindurMarine.N2kCodegen.Model;

namespace VindurMarine.N2kCodegen;

public static class PgnEmitter
{
    // Members the generated record already defines; field properties must not collide with these.
    private static readonly string[] RecordMembers =
        ["Equals", "GetHashCode", "ToString", "Deconstruct", "EqualityContract", "GetType"];

    public static string Emit(PgnDef pgn, string className)
    {
        var fields = pgn.Fields.OrderBy(f => f.Order).ToList();

        // Cutoff: bail to a raw Tail at the first dynamic/variable field or a 2nd repeating set.
        int? cutoff = null;
        foreach (var f in fields)
            if (FieldMapping.Map(f).IsTail) { cutoff = f.Order; break; }
        if (pgn.Repeat2 is { } r2) cutoff = Lower(cutoff, r2.StartField);

        // Repeating set 1: only emit a structured repeat when there is a usable count
        // field *before* the block. Otherwise (e.g. count implied by remaining length)
        // route the repeating region onward into the lossless raw Tail.
        RepeatDef? rep = null;
        if (pgn.Repeat1 is { } r1 && (cutoff is null || r1.StartField < cutoff))
        {
            var countOk = r1.CountField > 0
                && fields.Any(f => f.Order == r1.CountField && f.Order < r1.StartField)
                && (cutoff is null || r1.CountField < cutoff);
            if (countOk)
            {
                rep = r1;
                // A fixed field after the row block is pushed to the Tail.
                var afterRow = r1.StartField + r1.Size;
                if (fields.Any(f => f.Order >= afterRow && (cutoff is null || f.Order < cutoff)))
                    cutoff = Lower(cutoff, afterRow);
            }
            else
            {
                cutoff = Lower(cutoff, r1.StartField);
            }
        }

        var emitted = cutoff is { } cut ? fields.Where(f => f.Order < cut).ToList() : fields;
        List<FieldDef> rowFields = new();
        var leading = emitted;
        if (rep is not null)
        {
            leading = emitted.Where(f => f.Order < rep.StartField).ToList();
            rowFields = emitted.Where(f => f.Order >= rep.StartField && f.Order < rep.StartField + rep.Size).ToList();
        }

        var hasTail = cutoff is not null;
        var repeatName = rep is not null ? RepeatName(pgn, rep) : null;

        // Reserve names that the record itself defines so field properties never collide
        // (CS0102 duplicate member, CS0542 member == enclosing type).
        var reserved = new HashSet<string>(RecordMembers, StringComparer.Ordinal)
        {
            className, "Pgn", "PgnId", "Decode", "Encode", "Tail",
        };
        if (repeatName is not null) reserved.Add(repeatName);
        var names = AssignNames(leading, reserved);

        var sb = GeneratedSource.Start();
        sb.AppendLine("#nullable enable");
        sb.AppendLine("using VindurMarine.Nmea2000.Lookups;");
        sb.AppendLine("using VindurMarine.Nmea2000.Runtime;");
        sb.AppendLine();
        sb.AppendLine("namespace VindurMarine.Nmea2000.Pgns;");
        sb.AppendLine();
        sb.AppendLine($"/// <summary>{Escape(pgn.Description)} (PGN {pgn.Pgn}).</summary>");
        sb.AppendLine($"public sealed record {className} : IPgnMessage");
        sb.AppendLine("{");
        sb.AppendLine($"    public int Pgn => {pgn.Pgn};");
        sb.AppendLine($"    public string PgnId => \"{pgn.Id}\";");
        sb.AppendLine();

        foreach (var f in leading)
        {
            var m = FieldMapping.Map(f);
            if (m.IsProperty) sb.AppendLine($"    public {m.CSharpType} {names[f.Order]} {{ get; init; }}");
        }
        if (rep is not null)
            sb.AppendLine($"    public IReadOnlyList<{className}Row> {repeatName} {{ get; init; }} = [];");
        if (hasTail)
            sb.AppendLine("    public byte[]? Tail { get; init; }");
        sb.AppendLine();

        // ---- Decode ----
        sb.AppendLine($"    public static {className} Decode(BitReader r)");
        sb.AppendLine("    {");
        foreach (var f in leading)
        {
            var m = FieldMapping.Map(f);
            if (m.IsProperty) sb.AppendLine($"        var f{f.Order} = {m.ReadExpr};");
            else sb.AppendLine($"        {m.ReadExpr};");
        }
        if (rep is not null)
        {
            var countLocal = $"f{rep.CountField}";
            sb.AppendLine($"        var rows = new List<{className}Row>();");
            sb.AppendLine($"        for (var i = 0; i < (int)({countLocal} ?? 0); i++) rows.Add({className}Row.Decode(r));");
        }
        if (hasTail) sb.AppendLine("        var tail = r.ReadBinary(r.RemainingBits);");
        sb.Append($"        return new {className} {{ ");
        var inits = leading.Where(f => FieldMapping.Map(f).IsProperty)
            .Select(f => $"{names[f.Order]} = f{f.Order}").ToList();
        if (rep is not null) inits.Add($"{repeatName} = rows");
        if (hasTail) inits.Add("Tail = tail");
        sb.AppendLine(string.Join(", ", inits) + " };");
        sb.AppendLine("    }");
        sb.AppendLine();

        // ---- Encode ----
        sb.AppendLine("    public void Encode(BitWriter w)");
        sb.AppendLine("    {");
        foreach (var f in leading)
        {
            var m = FieldMapping.Map(f);
            sb.AppendLine($"        {string.Format(m.WriteStmtFormat, m.IsProperty ? names[f.Order] : "")};");
        }
        if (rep is not null)
            sb.AppendLine($"        foreach (var row in {repeatName}) row.Encode(w);");
        if (hasTail)
            sb.AppendLine("        w.WriteBinary(Tail ?? [], (Tail?.Length ?? 0) * 8);");
        else if (pgn.Length is { } len)
            sb.AppendLine($"        w.PadTo({len});");
        sb.AppendLine("    }");

        // ---- nested Row record ----
        if (rep is not null)
        {
            sb.AppendLine();
            EmitRow(sb, className + "Row", rowFields);
        }

        sb.AppendLine("}");
        return sb.ToString();
    }

    private static void EmitRow(StringBuilder sb, string rowName, List<FieldDef> rowFields)
    {
        var reserved = new HashSet<string>(RecordMembers, StringComparer.Ordinal) { rowName, "Decode", "Encode" };
        var names = AssignNames(rowFields, reserved);

        sb.AppendLine($"    public sealed record {rowName}");
        sb.AppendLine("    {");
        foreach (var f in rowFields)
        {
            var m = FieldMapping.Map(f);
            if (m.IsProperty) sb.AppendLine($"        public {m.CSharpType} {names[f.Order]} {{ get; init; }}");
        }
        sb.AppendLine();
        sb.AppendLine($"        public static {rowName} Decode(BitReader r)");
        sb.AppendLine("        {");
        foreach (var f in rowFields)
        {
            var m = FieldMapping.Map(f);
            if (m.IsProperty) sb.AppendLine($"            var f{f.Order} = {m.ReadExpr};");
            else sb.AppendLine($"            {m.ReadExpr};");
        }
        var inits = rowFields.Where(f => FieldMapping.Map(f).IsProperty)
            .Select(f => $"{names[f.Order]} = f{f.Order}");
        sb.AppendLine($"            return new {rowName} {{ {string.Join(", ", inits)} }};");
        sb.AppendLine("        }");
        sb.AppendLine();
        sb.AppendLine("        public void Encode(BitWriter w)");
        sb.AppendLine("        {");
        foreach (var f in rowFields)
        {
            var m = FieldMapping.Map(f);
            sb.AppendLine($"            {string.Format(m.WriteStmtFormat, m.IsProperty ? names[f.Order] : "")};");
        }
        sb.AppendLine("        }");
        sb.AppendLine("    }");
    }

    /// <summary>Assign a unique, collision-free C# property name to each property field
    /// (keyed by field Order). Seeds <paramref name="reserved"/> so field names never clash
    /// with the record's own members or enclosing type; on collision, suffixes with the order.</summary>
    private static Dictionary<int, string> AssignNames(IEnumerable<FieldDef> fields, HashSet<string> reserved)
    {
        var used = new HashSet<string>(reserved, StringComparer.Ordinal);
        var map = new Dictionary<int, string>();
        foreach (var f in fields)
        {
            if (!FieldMapping.Map(f).IsProperty) continue;
            var baseName = Naming.Pascal(f.Id);
            if (baseName.Length == 0) baseName = "Field";
            var final = baseName;
            var suffix = f.Order;
            while (!used.Add(final)) final = $"{baseName}_{suffix++}";
            map[f.Order] = final;
        }

        return map;
    }

    private static string RepeatName(PgnDef pgn, RepeatDef rep)
    {
        // Name the list after the repeating block's first field.
        var first = pgn.Fields.First(f => f.Order == rep.StartField);
        return Naming.Pascal(first.Id) + "List";
    }

    /// <summary>Lower an optional cutoff toward <paramref name="candidate"/> (min of the two).</summary>
    private static int Lower(int? current, int candidate) => current is { } c ? Math.Min(c, candidate) : candidate;

    private static string Escape(string s) => s.Replace("\\", "\\\\").Replace("\"", "\\\"");
}
