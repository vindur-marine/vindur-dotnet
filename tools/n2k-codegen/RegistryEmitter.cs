// Adapted for Vindur from signalk-net. Copyright 2026–2027 signalk-net contributors.
// SPDX-License-Identifier: Apache-2.0

using System.Text;
using VindurMarine.N2kCodegen.Model;

namespace VindurMarine.N2kCodegen;

public static class RegistryEmitter
{
    public static string Emit(IReadOnlyList<(PgnDef Pgn, string ClassName)> entries)
    {
        var sb = GeneratedSource.Start();
        sb.AppendLine("#nullable enable");
        sb.AppendLine("using VindurMarine.Nmea2000.Pgns;");
        sb.AppendLine();
        sb.AppendLine("namespace VindurMarine.Nmea2000.Runtime;");
        sb.AppendLine();
        sb.AppendLine("internal static class GeneratedRegistry");
        sb.AppendLine("{");
        sb.AppendLine("    public static PgnRegistry Build() => new(new PgnEntry[]");
        sb.AppendLine("    {");
        foreach (var (pgn, className) in entries)
        {
            var matches = pgn.Fields.Where(f => f.Match is not null)
                .Select(f => $"new MatchSpec({f.BitOffset}, {f.BitLength}, {f.Match})");
            var matchArr = matches.Any() ? $"new[] {{ {string.Join(", ", matches)} }}" : "System.Array.Empty<MatchSpec>()";
            var isFast = pgn.IsFast ? "true" : "false";
            sb.AppendLine($"        new PgnEntry({pgn.Pgn}, \"{pgn.Id}\", {isFast}, {matchArr}, r => {className}.Decode(r)),");
        }
        sb.AppendLine("    });");
        sb.AppendLine("}");
        return sb.ToString();
    }
}
