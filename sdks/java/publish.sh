#!/bin/sh
set -eu
cd "$(dirname "$0")"
mvn -v | head -1 | grep -q 'Maven 3' || { echo "The Central plugin needs Maven 3.x" >&2; exit 1; }
./test.sh
mvn -P release clean deploy
echo "Now press Publish at https://central.sonatype.com/publishing/deployments"
