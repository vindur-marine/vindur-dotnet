// Adapted for Vindur from signalk-net. Copyright 2026–2027 signalk-net contributors.
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.Xml.Linq;
using VindurMarine.N2kCodegen.Model;

namespace VindurMarine.N2kCodegen;

public static class CanboatParser
{
    public static CanboatDb Parse(string path)
    {
        var doc = XDocument.Load(path);
        var root = doc.Root!;

        var lookups = root.Element("LookupEnumerations")!.Elements("LookupEnumeration")
            .Select(e => new LookupDef(
                e.Attribute("Name")!.Value,
                e.Elements("EnumPair").Select(p => new EnumPair(
                    long.Parse(p.Attribute("Value")!.Value, CultureInfo.InvariantCulture),
                    p.Attribute("Name")!.Value)).ToList()))
            .ToList();

        var bitLookups = root.Element("LookupBitEnumerations")?.Elements("LookupBitEnumeration")
            .Select(e => new BitLookupDef(
                e.Attribute("Name")!.Value,
                e.Elements("BitPair").Select(p => new EnumPair(
                    long.Parse(p.Attribute("Bit")!.Value, CultureInfo.InvariantCulture),
                    p.Attribute("Name")!.Value)).ToList()))
            .ToList() ?? new List<BitLookupDef>();

        var pgns = root.Element("PGNs")!.Elements("PGNInfo").Select(ParsePgn).ToList();

        return new CanboatDb(root.Element("Version")?.Value ?? "unknown", lookups, bitLookups, pgns);
    }

    private static PgnDef ParsePgn(XElement e)
    {
        int? Int(string n) => e.Element(n) is { } x ? int.Parse(x.Value, CultureInfo.InvariantCulture) : null;
        RepeatDef? Repeat(string suffix)
        {
            if (e.Element($"RepeatingFieldSet{suffix}Size") is not { } sz) return null;
            // Some canboat repeating sets carry a Size + StartField but no CountField
            // (the count is implicit from the remaining payload). Default the count
            // field to 0 in that case rather than throwing; the emitter routes these
            // into the Tail fallback anyway.
            var startField = e.Element($"RepeatingFieldSet{suffix}StartField") is { } sf
                ? int.Parse(sf.Value, CultureInfo.InvariantCulture) : 0;
            var countField = e.Element($"RepeatingFieldSet{suffix}CountField") is { } cf
                ? int.Parse(cf.Value, CultureInfo.InvariantCulture) : 0;
            return new RepeatDef(int.Parse(sz.Value, CultureInfo.InvariantCulture), startField, countField);
        }

        var fields = e.Element("Fields")?.Elements("Field").Select(ParseField).ToList() ?? new List<FieldDef>();
        return new PgnDef(
            Pgn: int.Parse(e.Element("PGN")!.Value, CultureInfo.InvariantCulture),
            Id: e.Element("Id")!.Value,
            Description: e.Element("Description")?.Value ?? "",
            IsFast: e.Element("Type")?.Value == "Fast",
            Complete: e.Element("Complete")?.Value != "false",
            Fallback: e.Element("Fallback")?.Value == "true",
            Length: Int("Length"),
            Fields: fields,
            Repeat1: Repeat("1"),
            Repeat2: Repeat("2"));
    }

    private static FieldDef ParseField(XElement f)
    {
        double Res() => f.Element("Resolution") is { } r
            ? double.Parse(r.Value, CultureInfo.InvariantCulture) : 1.0;
        long? Match() => f.Element("Match") is { } m
            ? long.Parse(m.Value, CultureInfo.InvariantCulture) : null;
        return new FieldDef(
            Order: int.Parse(f.Element("Order")!.Value, CultureInfo.InvariantCulture),
            Id: f.Element("Id")!.Value,
            Name: f.Element("Name")?.Value ?? f.Element("Id")!.Value,
            BitLength: int.Parse(f.Element("BitLength")?.Value ?? "0", CultureInfo.InvariantCulture),
            BitOffset: int.Parse(f.Element("BitOffset")?.Value ?? "0", CultureInfo.InvariantCulture),
            Resolution: Res(),
            Signed: f.Element("Signed")?.Value == "true",
            FieldType: f.Element("FieldType")?.Value ?? "NUMBER",
            LookupName: f.Element("LookupEnumeration")?.Value,
            BitLookupName: f.Element("LookupBitEnumeration")?.Value,
            Unit: f.Element("Unit")?.Value,
            Match: Match());
    }
}
