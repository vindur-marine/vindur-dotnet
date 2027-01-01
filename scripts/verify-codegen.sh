#!/bin/sh
set -eu
cd "$(dirname "$0")/.."
tmp=$(mktemp -d)
trap 'rm -rf "$tmp"' EXIT

dotnet run -c Release --project tools/n2k-codegen -- --output "$tmp"
diff -ru src/VindurMarine.Nmea2000/Generated "$tmp"

for file in "$tmp"/*.g.cs; do
  if ! grep -q 'CANboat.*Kees Verruijt.*Apache-2.0' "$file"; then
    echo "Missing CANboat attribution in $(basename "$file")" >&2
    exit 1
  fi
done
