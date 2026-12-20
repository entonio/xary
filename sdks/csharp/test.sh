#!/bin/sh
set -eu
cd "$(dirname "$0")"
dotnet run --project Xary.Tests
