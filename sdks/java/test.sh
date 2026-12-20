#!/bin/sh
set -eu
cd "$(dirname "$0")"
mkdir -p target/check
if javac --help 2>&1 | grep -q -- '--release'; then
  javac --release 8 -d target/check src/main/java/xary/*.java src/test/java/xary/*.java
else
  javac -d target/check src/main/java/xary/*.java src/test/java/xary/*.java
fi
java -cp target/check xary.XaryTests
