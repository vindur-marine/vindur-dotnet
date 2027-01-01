# Vindur Marine libraries for .NET

Five .NET 10 libraries for reading and writing marine data. Choose a codec
for a wire format or use the Linux transport to exchange CAN frames.

| Package | API |
| --- | --- |
| [VindurMarine.Nmea2000](src/VindurMarine.Nmea2000/README.md) | Typed NMEA 2000 PGN records, lookups, encoding, decoding, CAN identifiers and fast-packet assembly and fragmentation |
| [VindurMarine.Can](src/VindurMarine.Can/README.md) | `CanFrame` with an identifier, payload, extended-frame flag and bus name |
| [VindurMarine.YachtDevices](src/VindurMarine.YachtDevices/README.md) | Parse and format Yacht Devices RAW commands and timestamped receive and transmit reports |
| [VindurMarine.SocketCan](src/VindurMarine.SocketCan/README.md) | Read and send classical CAN frames on Linux, with optional controller diagnostics |
| [VindurMarine.Nmea0183](src/VindurMarine.Nmea0183/README.md) | Format and parse checksummed NMEA 0183 sentences, coordinates, UTC times and display units |

The codecs and frame model have no runtime package dependencies. The SocketCAN
transport uses `VindurMarine.Can` and `SocketCANSharp` and requires Linux for I/O.

## Upstream projects and license

Thanks to **Kees Verruijt and the CANboat contributors** for the
[CANboat v6.2.0 definitions](https://github.com/canboat/canboat/blob/v6.2.0/docs/canboat.xml)
that make the typed codec possible. We keep the original XML intact and generate
C# records, lookups and the registry from it.

The [CANboat analyzer](https://github.com/canboat/canboat/tree/v6.2.0/analyzer)
and [canboatjs](https://github.com/canboat/canboatjs) served as references for
field encoding and special values. The Linux transport uses Derek Will's
[SocketCANSharp](https://github.com/derek-will/SocketCANSharp) under the
[BSD 3-Clause license](src/VindurMarine.SocketCan/NOTICE). Applications control
routing, filtering and mapping to higher-level data models.

See [NOTICE](NOTICE) for attribution and changes, and [LICENSE](LICENSE) for
the Apache License, Version 2.0. Each package includes the license, its own
README and the notices relevant to that library.

## Read a vessel heading

```csharp
using VindurMarine.Nmea2000.Pgns;
using VindurMarine.Nmea2000.Runtime;

byte[] payload = [0, 0x34, 0x12, 0xff, 0x7f, 0xff, 0x7f, 0xfd];
var decoder = new N2kDecoder(PgnRegistry.Default);
if (decoder.Decode(127250, payload) is VesselHeading { Heading: double radians })
    Console.WriteLine($"Heading: {radians} radians");
```

The decoder accepts a complete PGN payload. Reassemble fast packets first.
An unknown PGN is returned as `UnknownPgn` with the original bytes. Check
nullable fields for unavailable values before using a measurement.

## Build, test and pack

Use the .NET 10 SDK. The verification scripts use a POSIX shell, `diff` and `unzip`.

```sh
dotnet test VindurMarine.slnx -c Release
sh scripts/verify-codegen.sh
dotnet pack VindurMarine.slnx -c Release -o artifacts/packages
sh scripts/verify-packages.sh
```

To test a package locally, add `artifacts/packages` as a local NuGet source
in the consuming project and reference the exact version you packed. The
verification script restores each package in isolation using an empty cache.
Only the SocketCAN example needs NuGet.org for its dependencies. It tests
frame conversion without opening an interface.

To regenerate the committed sources after an intentional definition change,
run `dotnet run -c Release --project tools/n2k-codegen`. Review the generated
diff, update the upstream version and credits, and run the tests again.
