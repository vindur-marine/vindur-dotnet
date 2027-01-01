# Vindur Marine libraries for .NET

Two independent libraries for .NET 10. Each package can be used on its own
and has no runtime package dependencies.

| Package | API |
| --- | --- |
| [VindurMarine.Nmea2000](src/VindurMarine.Nmea2000/README.md) | Typed NMEA 2000 PGN records, lookups, encoding, decoding, CAN identifiers and fast-packet assembly and fragmentation |
| [VindurMarine.Can](src/VindurMarine.Can/README.md) | `CanFrame` with an identifier, payload, extended-frame flag and bus name |

## Upstream projects and license

Thanks to **Kees Verruijt and the CANboat contributors** for the
[CANboat v6.2.0 definitions](https://github.com/canboat/canboat/blob/v6.2.0/docs/canboat.xml)
that make the typed codec possible. We keep the original XML intact and generate
C# records, lookups and the registry from it.

The [CANboat analyzer](https://github.com/canboat/canboat/tree/v6.2.0/analyzer)
and [canboatjs](https://github.com/canboat/canboatjs) served as references for
field encoding and special values. Applications supply their own transport,
routing and mapping to higher-level data models.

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

To regenerate the committed sources after an intentional definition change,
run `dotnet run -c Release --project tools/n2k-codegen`. Review the generated
diff, update the upstream version and credits, and run the tests again.

## Releasing one package

Pull requests, pushes to `main` and manual workflow runs build and test both
packages. Download the `packages` artifact to review them. Publishing is off
by default. Each library has its own `<Version>` in its `.csproj`.

1. Protect the GitHub environment `nuget.org` with required reviewers. Restrict
   deployments to release tags and review the commit and package before approval.
2. In [NuGet.org Trusted Publishing](https://learn.microsoft.com/en-us/nuget/nuget-org/trusted-publishing),
   select the package owner. Trust `vindur-marine/vindur-dotnet`, workflow
   filename `nuget.yml`, environment `nuget.org`. Limit the policy to
   `VindurMarine.Nmea2000` and `VindurMarine.Can` (one per line). Allow new
   packages for the first publication.
3. Set `NUGET_USER` in that GitHub environment to the NuGet.org username that
   created the policy. After verifying the approval rules, set the repository
   variable `NUGET_PUBLISH_ENABLED` to `true`. No long-lived API key is needed.
4. Publish a stable GitHub release with a tag matching one project version, such
   as `VindurMarine.Nmea2000-v0.1.0` or `VindurMarine.Can-v0.1.0`. After environment approval,
   the workflow verifies the package digest and exchanges a GitHub OIDC token
   for a temporary NuGet API key. Only the selected package is pushed.
