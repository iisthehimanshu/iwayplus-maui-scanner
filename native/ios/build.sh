#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"

NAME=IwayplusScannerNative
MIN_IOS=15.0
OUT=build
rm -rf "$OUT"

compile() {
  local sdk=$1 arch=$2 suffix=$3 dir="$OUT/$1-$2"
  mkdir -p "$dir"
  xcrun --sdk "$sdk" swiftc \
    -target "$arch-apple-ios$MIN_IOS$suffix" \
    -sdk "$(xcrun --sdk "$sdk" --show-sdk-path)" \
    -module-name "$NAME" -swift-version 5 -O -parse-as-library \
    -emit-library -static -o "$dir/lib$NAME.a" \
    Sources/*.swift
}

compile iphoneos arm64 ""
compile iphonesimulator arm64 "-simulator"
compile iphonesimulator x86_64 "-simulator"

mkdir -p "$OUT/simulator"
lipo -create \
  "$OUT/iphonesimulator-arm64/lib$NAME.a" \
  "$OUT/iphonesimulator-x86_64/lib$NAME.a" \
  -output "$OUT/simulator/lib$NAME.a"

xcodebuild -create-xcframework \
  -library "$OUT/iphoneos-arm64/lib$NAME.a" \
  -library "$OUT/simulator/lib$NAME.a" \
  -output "$OUT/$NAME.xcframework"
