# VindurMarine.Nmea0183

`VindurMarine.Nmea0183` provides pure NMEA 0183 sentence parsing and formatting,
field helpers, and common SI-to-display-unit conversions for .NET 10. It has no
runtime dependencies beyond .NET.

```csharp
using VindurMarine.Nmea0183;

var sentence = Nmea0183Codec.Sentence("GP", "RMC", "123519", "A");
if (Nmea0183Codec.TryParse(sentence, out var parsed))
{
    Console.WriteLine($"{parsed.Talker}{parsed.Type}: {string.Join(',', parsed.Fields)}");
}
```

Parsing validates a two-letter talker, a three-character sentence type and
the XOR checksum. It accepts `$` and `!`
prefixes, preserves empty comma-delimited fields, and accepts an optional final
CRLF. The maximum length is 82 ASCII characters including CRLF. Formatting
leaves the final CRLF to the transport. The coordinate helpers accept finite
latitudes from −90° to 90° and longitudes from −180° to 180°.
This package does not perform state lookup, freshness or quality
checks, sentence scheduling, or I/O.

[Source and attribution](https://github.com/vindur-marine/vindur-dotnet/blob/main/NOTICE) · [Apache-2.0](https://github.com/vindur-marine/vindur-dotnet/blob/main/LICENSE)
