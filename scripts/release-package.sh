#!/bin/sh
set -eu
cd "$(dirname "$0")/.."

# Use project metadata for the filename. Never interpolate a tag into a path.
for name in VindurMarine.Nmea2000 VindurMarine.Can VindurMarine.YachtDevices VindurMarine.SocketCan VindurMarine.Nmea0183; do
  case "$1" in "$name"-v*) ;; *) continue ;; esac
  version=$(dotnet msbuild "src/$name/$name.csproj" -getProperty:Version)
  if [ "$1" = "$name-v$version" ]; then
    file="$name.$version.nupkg"
    test -f "artifacts/packages/$file"
    echo "$file"
    exit 0
  fi
done

echo 'Use a release tag matching the package and its project version, e.g. VindurMarine.Can-v0.1.0.' >&2
exit 1
