// Adapted for Vindur from signalk-net. Copyright 2026–2027 signalk-net contributors.
// SPDX-License-Identifier: Apache-2.0

using System.Text;

namespace VindurMarine.N2kCodegen;

public static class Naming
{
    /// <summary>PascalCase a free-form canboat name into a valid C# type/member identifier.</summary>
    /// <remarks>
    /// Separators (anything non-alphanumeric) start a new word and uppercase the next
    /// letter. Within a word the original case is preserved so camelCase boundaries are
    /// kept (e.g. <c>vesselHeading</c> → <c>VesselHeading</c>), except a run of capitals
    /// after the word's first letter is lowercased so acronyms collapse to title case
    /// (e.g. <c>AC RMS voltage</c> → <c>AcRmsVoltage</c>).
    /// </remarks>
    public static string Pascal(string input)
    {
        var sb = new StringBuilder();
        var atWordStart = true;   // next alnum begins a word → force uppercase
        var prevWasUpper = false; // tracks the original-case of the previous source char
        foreach (var c in input)
        {
            if (char.IsLetterOrDigit(c))
            {
                char emitted;
                if (atWordStart)
                    emitted = char.ToUpperInvariant(c);
                else if (char.IsUpper(c) && prevWasUpper)
                    emitted = char.ToLowerInvariant(c); // collapse acronym tails (AC, RMS) to title case
                else
                    emitted = c;                        // preserve original case (keeps camelCase boundaries)
                sb.Append(emitted);
                prevWasUpper = char.IsUpper(c);         // base the run on the source char, not the emitted one
                atWordStart = false;
            }
            else
            {
                atWordStart = true; // separator: next char capitalised
                prevWasUpper = false;
            }
        }
        var s = sb.ToString();
        if (s.Length == 0) return "_";
        if (char.IsDigit(s[0])) s = "_" + s;
        return s;
    }

    /// <summary>Enum member name (Pascal + reserved-word/empty safety).</summary>
    public static string EnumMember(string input)
    {
        var s = Pascal(input);
        return s.Length == 0 ? "_" : s;
    }
}
