#!/bin/sh
set -eu
cd "$(dirname "$0")"
npm test
cp ../../LICENSE ../../README.md .
npm publish --access public
