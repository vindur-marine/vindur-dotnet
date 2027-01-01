#!/bin/sh
set -eu
cd "$(dirname "$0")/.."
feed="$PWD/artifacts/packages"
tmp=$(mktemp -d)
trap 'rm -rf "$tmp"' EXIT

for id in VindurMarine.Nmea2000 VindurMarine.Can VindurMarine.YachtDevices VindurMarine.SocketCan VindurMarine.Nmea0183; do
  project="src/$id/$id.csproj"
  version=$(dotnet msbuild "$project" -getProperty:Version)
  file="$feed/$id.$version.nupkg"
  test -f "$file" || { echo "Missing $id $version. Pack the solution first." >&2; exit 1; }
  if unzip -p "$file" | LC_ALL=C grep -aiqE 'signalk-net|helmbench'; then
    echo "Downstream application reference in $file" >&2
    exit 1
  fi
  unzip -p "$file" LICENSE | cmp - LICENSE
  for asset in NOTICE README.md; do
    unzip -p "$file" "$asset" | cmp - "src/$id/$asset"
  done

  dir="$tmp/$id"
  mkdir "$dir"
  cat > "$dir/Consumer.csproj" <<EOF
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><TargetFramework>net10.0</TargetFramework><OutputType>Exe</OutputType></PropertyGroup>
  <ItemGroup><PackageReference Include="$id" Version="[$version]" /></ItemGroup>
</Project>
EOF
  if [ "$id" = VindurMarine.Nmea2000 ]; then
    unzip -p "$file" NOTICE | grep -q 'Kees Verruijt'
    cat > "$dir/Program.cs" <<'CS'
using VindurMarine.Nmea2000.Runtime;
using VindurMarine.Nmea2000.Pgns;
if (typeof(N2kDecoder).Assembly.GetName().Name != "VindurMarine.Nmea2000") return 1;
byte[] bytes = [0, 0x34, 0x12, 0xff, 0x7f, 0xff, 0x7f, 0xfd];
var decoded = new N2kDecoder(PgnRegistry.Default).Decode(127250, bytes);
if (decoded is not VesselHeading { Heading: double h } || System.Math.Abs(h - 0.466) > 1e-8) return 1;
return System.Linq.Enumerable.SequenceEqual(N2kEncoder.Encode(decoded), bytes) ? 0 : 1;
CS
  elif [ "$id" = VindurMarine.Nmea0183 ]; then
    cat > "$dir/Program.cs" <<'CS'
using VindurMarine.Nmea0183;
var line = Nmea0183Codec.Sentence("II", "RMC", "123519", "A");
return line == "$IIRMC,123519,A*10" && Nmea0183Codec.TryParse(line, out var record)
    && record?.Type == "RMC" && !Nmea0183Codec.TryParse(line[..^2] + "00", out _) ? 0 : 1;
CS
  elif [ "$id" = VindurMarine.YachtDevices ]; then
    cat > "$dir/Program.cs" <<'CS'
using VindurMarine.YachtDevices;
return RawCodec.TryParse("01:03:04.005 T 19F51323 01 02", out var report)
    && report.Direction == 'T' && RawCodec.FormatCommand(report.CanId, report.Data) == "19F51323 01 02" ? 0 : 1;
CS
  elif [ "$id" = VindurMarine.SocketCan ]; then
    unzip -p "$file" NOTICE | grep -q 'Derek Will'
    cat > "$dir/Program.cs" <<'CS'
using VindurMarine.SocketCan;
var native = new SocketCANSharp.CanFdFrame(0x99F51323, [1, 2], 0);
return SocketCanFrameCodec.TryDecode(native, 16, "test", out var frame)
    && frame is { Extended: true, CanId: 0x19F51323, Data.Length: 2 }
    && SocketCanFrameCodec.Encode(frame).CanId == 0x99F51323 ? 0 : 1;
CS
  else
    cat > "$dir/Program.cs" <<'CS'
using VindurMarine.Can;
if (typeof(CanFrame).Assembly.GetName().Name != "VindurMarine.Can") return 1;
var frame = new CanFrame(1, [42], false, "can0");
return frame.Data[0] == 42 && frame.Bus == "can0" ? 0 : 1;
CS
  fi

  # Pin the package under test to this build. Only the SocketCAN consumer
  # needs published dependencies; all other restores are fully offline.
  mkdir "$dir/feed"
  cp "$file" "$dir/feed/"
  if [ "$id" = VindurMarine.SocketCan ]; then
    cat > "$dir/NuGet.Config" <<'XML'
<configuration>
  <packageSources>
    <clear />
    <add key="candidate" value="feed" />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
  <packageSourceMapping>
    <packageSource key="candidate"><package pattern="VindurMarine.SocketCan" /></packageSource>
    <packageSource key="nuget.org">
      <package pattern="VindurMarine.Can" />
      <package pattern="SocketCANSharp" />
    </packageSource>
  </packageSourceMapping>
</configuration>
XML
    dotnet restore "$dir/Consumer.csproj" --packages "$dir/cache" --configfile "$dir/NuGet.Config"
  else
    dotnet restore "$dir/Consumer.csproj" --packages "$dir/cache" --source "$dir/feed"
  fi
  dotnet run --no-restore --project "$dir/Consumer.csproj" -c Release
  echo "Verified $id $version"
done
