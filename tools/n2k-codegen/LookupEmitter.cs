// Adapted for Vindur from signalk-net. Copyright 2026–2027 signalk-net contributors.
// SPDX-License-Identifier: Apache-2.0

using System.Text;
using VindurMarine.N2kCodegen.Model;

namespace VindurMarine.N2kCodegen;

public static class LookupEmitter
{
    public static string Emit(IReadOnlyList<LookupDef> lookups, IReadOnlyList<BitLookupDef> bitLookups)
    {
        var sb = GeneratedSource.Start();
        sb.AppendLine("#nullable enable");
        sb.AppendLine("using System.ComponentModel;");
        sb.AppendLine();
        sb.AppendLine("namespace VindurMarine.Nmea2000.Lookups;");

        foreach (var l in lookups)
            EmitEnum(sb, Naming.Pascal(l.Name), l.Pairs, flags: false);
        foreach (var b in bitLookups)
            EmitEnum(sb, Naming.Pascal(b.Name), b.Pairs, flags: true);

        return sb.ToString();
    }

    private static void EmitEnum(StringBuilder sb, string typeName, IReadOnlyList<EnumPair> pairs, bool flags)
    {
        sb.AppendLine();
        if (flags) sb.AppendLine("[System.Flags]");
        sb.AppendLine($"public enum {typeName} : long");
        sb.AppendLine("{");
        var used = new HashSet<string>();
        foreach (var p in pairs)
        {
            var name = Naming.EnumMember(p.Name);
            while (!used.Add(name)) name = $"{name}_{p.Value}";
            var value = flags ? (1L << (int)p.Value) : p.Value;
            sb.AppendLine($"    [Description(\"{p.Name.Replace("\\", "\\\\").Replace("\"", "\\\"")}\")]");
            sb.AppendLine($"    {name} = {value},");
        }
        sb.AppendLine("}");
    }
}
