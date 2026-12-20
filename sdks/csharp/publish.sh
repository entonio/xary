#!/bin/sh
set -eu
cd "$(dirname "$0")"
: "${NUGET_API_KEY:?set NUGET_API_KEY first}"
./test.sh
rm -rf out
dotnet pack Xary -c Release -o out
dotnet nuget push out/*.nupkg --api-key "$NUGET_API_KEY" --source https://api.nuget.org/v3/index.json
