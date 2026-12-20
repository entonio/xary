#!/bin/sh
set -eu
cd "$(dirname "$0")"
npm test
cp ../../LICENSE ../../README.md .
npm login
npm publish --access public
