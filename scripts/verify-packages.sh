#!/bin/sh
set -eu
cd "$(dirname "$0")/.."
feed="$PWD/artifacts/packages"
tmp=$(mktemp -d)
trap 'rm -rf "$tmp"' EXIT

for id in VindurMarine.Nmea2000 VindurMarine.Can; do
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
  else
    cat > "$dir/Program.cs" <<'CS'
using VindurMarine.Can;
if (typeof(CanFrame).Assembly.GetName().Name != "VindurMarine.Can") return 1;
var frame = new CanFrame(1, [42], false, "can0");
return frame.Data[0] == 42 && frame.Bus == "can0" ? 0 : 1;
CS
  fi

  # Only this one package may satisfy the consumer's dependencies.
  mkdir "$dir/feed"
  cp "$file" "$dir/feed/"
  dotnet restore "$dir/Consumer.csproj" --packages "$dir/cache" --source "$dir/feed"
  dotnet run --no-restore --project "$dir/Consumer.csproj" -c Release
  echo "Verified standalone $id $version"
done
