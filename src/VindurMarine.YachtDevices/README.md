# VindurMarine.YachtDevices

`RawCodec` parses and formats Yacht Devices RAW command and report lines for
.NET 10. The library has no runtime dependencies beyond .NET.

```csharp
using VindurMarine.YachtDevices;

if (RawCodec.TryParse("01:03:04.005 R 19F51323 01 02", out var report))
{
    Console.WriteLine($"{report.Direction} {report.CanId:X8}: {Convert.ToHexString(report.Data)}");
}

var command = RawCodec.FormatCommand(0x19F51323, [0x01, 0x02]);
var nextReport = RawCodec.FormatReport(0x19F51323, [0x01, 0x02], DateTimeOffset.UtcNow, 'T');
```

The parser accepts an eight-digit hexadecimal identifier followed by one to eight
two-digit hexadecimal bytes. Reports may also include a UTC `HH:mm:ss.fff`
time-of-day and an uppercase `R` or `T` direction. Multiple spaces between
fields and one final CRLF are accepted; the line, including CRLF, cannot exceed
128 characters. Transmit (`T`) records are returned like receive records.

Formatting methods return lines without CRLF. Add the terminator required by
your transport. Identifiers must fit in 29 bits, and payloads must contain one
to eight bytes.

[Source and attribution](https://github.com/vindur-marine/vindur-dotnet/blob/main/NOTICE) · [Apache-2.0](https://github.com/vindur-marine/vindur-dotnet/blob/main/LICENSE)
