#!/bin/sh
set -eu
cd "$(dirname "$0")/.."

for name in VindurMarine.Nmea2000 VindurMarine.Can VindurMarine.YachtDevices VindurMarine.SocketCan VindurMarine.Nmea0183; do
  version=$(dotnet msbuild "src/$name/$name.csproj" -getProperty:Version)
  file=$(sh scripts/release-package.sh "$name-v$version")
  test "$file" = "$name.$version.nupkg"
  test -f "artifacts/packages/$file"
done

for bad in '' 'v0.1.0' 'Other-v0.1.0' 'Other.Can-v0.1.0' 'Other.Nmea2000-v0.1.0' \
    'VindurMarine.Can-v99999.0.0' 'VindurMarine.Can-v*' 'VindurMarine.Nmea2000-v../'; do
  if sh scripts/release-package.sh "$bad" 2>/dev/null; then
    echo "Unexpected package selection for $bad" >&2
    exit 1
  fi
done
