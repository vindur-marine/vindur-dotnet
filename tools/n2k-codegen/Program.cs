// Adapted for Vindur from signalk-net. Copyright 2026–2027 signalk-net contributors.
// SPDX-License-Identifier: Apache-2.0

using VindurMarine.N2kCodegen;
using VindurMarine.N2kCodegen.Model;

var input = ArgValue("--input") ?? Path.Combine(AppContext.BaseDirectory, "data", "canboat.xml");
var output = ArgValue("--output")
    ?? Path.Combine(FindRepoRoot(), "src", "VindurMarine.Nmea2000", "Generated");

Console.WriteLine($"Reading {input}");
var db = CanboatParser.Parse(input);
Directory.CreateDirectory(output);

// Skip fallback/range PGNs and PGNs with no fields (pure fallbacks).
var usable = db.Pgns.Where(p => !p.Fallback && p.Fields.Count > 0).ToList();

// Unique class names (PascalCase Id; suffix _<pgn> on collision).
var used = new HashSet<string>();
var named = new List<(PgnDef Pgn, string ClassName)>();
foreach (var p in usable)
{
    var name = Naming.Pascal(p.Id);
    if (!used.Add(name)) { name = $"{name}_{p.Pgn}"; used.Add(name); }
    named.Add((p, name));
}

// Clean previous generated files.
foreach (var old in Directory.GetFiles(output, "*.g.cs")) File.Delete(old);

File.WriteAllText(Path.Combine(output, "Lookups.g.cs"),
    LookupEmitter.Emit(db.Lookups, db.BitLookups));

foreach (var (pgn, className) in named)
    File.WriteAllText(Path.Combine(output, $"Pgn{pgn.Pgn}_{className}.g.cs"),
        PgnEmitter.Emit(pgn, className));

File.WriteAllText(Path.Combine(output, "PgnRegistry.g.cs"), RegistryEmitter.Emit(named));

Console.WriteLine($"Generated {named.Count} PGNs, {db.Lookups.Count} lookups -> {output}");

static string? ArgValue(string flag)
{
    var args = Environment.GetCommandLineArgs();
    var i = Array.IndexOf(args, flag);
    return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
}

static string FindRepoRoot()
{
    var dir = AppContext.BaseDirectory;
    // `.git` is a directory in a normal clone and a file in a git worktree; accept both.
    while (dir is not null
           && !Directory.Exists(Path.Combine(dir, ".git"))
           && !File.Exists(Path.Combine(dir, ".git")))
        dir = Path.GetDirectoryName(dir);
    return dir ?? throw new InvalidOperationException("repo root (.git) not found; pass --output");
}
