#!/bin/bash
set -eu
cd "$(dirname "$0")"
./build.sh
app=build/CodexDock.app
version=$(/usr/libexec/PlistBuddy -c 'Print :CFBundleShortVersionString' "$app/Contents/Info.plist")
codesign --verify --deep --strict "$app"
lipo "$app/Contents/MacOS/CodexDock" -verify_arch arm64 x86_64
stage=$(mktemp -d)
trap 'rm -rf "$stage"' EXIT
mkdir "$stage/root"
ditto "$app" "$stage/root/CodexDock.app"
pkgbuild --analyze --root "$stage/root" "$stage/components.plist"
/usr/libexec/PlistBuddy -c 'Set :0:BundleIsRelocatable false' "$stage/components.plist"
pkgbuild --root "$stage/root" --component-plist "$stage/components.plist" --install-location /Applications --identifier com.youer1016.CodexDock.pkg --version "$version" "build/CodexDock-$version.pkg"
