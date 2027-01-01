# VindurMarine.Nmea2000

Encode and decode NMEA 2000 messages in .NET 10. The library includes typed
records for 535 PGN definitions, 220 lookups, CAN identifier helpers and
fast-packet assembly and fragmentation. It has no runtime dependencies beyond .NET.

```csharp
using VindurMarine.Nmea2000.Pgns;
using VindurMarine.Nmea2000.Runtime;

byte[] payload = [0, 0x34, 0x12, 0xff, 0x7f, 0xff, 0x7f, 0xfd];
var decoder = new N2kDecoder(PgnRegistry.Default);
var message = decoder.Decode(127250, payload);
if (message is VesselHeading { Heading: double radians })
    Console.WriteLine($"Heading: {radians} radians");

byte[] encoded = N2kEncoder.Encode(message);
```

Supply the complete PGN payload after fast-packet reassembly. Check nullable
fields before using a measurement. Unknown PGNs retain their original bytes in
`UnknownPgn`.

The generated code uses [CANboat v6.2.0](https://github.com/canboat/canboat/blob/v6.2.0/docs/canboat.xml)
definitions by Kees Verruijt and the CANboat contributors. The CANboat analyzer
and [canboatjs](https://github.com/canboat/canboatjs) informed field handling.

[Source and attribution](https://github.com/vindur-marine/vindur-dotnet/blob/main/NOTICE) · [Apache-2.0](https://github.com/vindur-marine/vindur-dotnet/blob/main/LICENSE)
