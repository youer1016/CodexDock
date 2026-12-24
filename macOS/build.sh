#!/bin/bash
set -eu
cd "$(dirname "$0")"
app="${1:-build/CodexDock.app}"
res="$app/Contents/Resources"
mkdir -p "$res" "$app/Contents/MacOS"
sips -s format png ../AppIcon.ico --out "$res/icon.png" >/dev/null
sips -c 226 226 "$res/icon.png" --out "$res/bar.png" >/dev/null
sips -s format icns "$res/icon.png" --out "$res/AppIcon.icns" >/dev/null
cp additions.js glass.css smoke.js index.html "$res"
python3 - "$res" <<'PY'
import json,re,sys
s=open('../Strings.cs').read()
rows=re.findall(r'\{ "([\w]+)", "((?:[^"\\]|\\.)*)" \}',s)
langs=[]
for k,v in rows:
 if k=='tab_accounts': langs.append({})
 if langs: langs[-1][k]=v
assert len(langs)==5
open(sys.argv[1]+'/strings.js','w').write('const strings='+json.dumps(langs))
PY
cat > "$app/Contents/Info.plist" <<PLIST
<plist version="1.0"><dict>
<key>CFBundleIdentifier</key><string>com.youer1016.CodexDock</string>
<key>CFBundleExecutable</key><string>CodexDock</string>
<key>CFBundleName</key><string>CodexDock</string>
<key>CFBundleVersion</key><string>11</string>
<key>CFBundleShortVersionString</key><string>1.3.8</string>
<key>CFBundlePackageType</key><string>APPL</string>
<key>CFBundleIconFile</key><string>AppIcon</string>
<key>LSUIElement</key><true/>
<key>LSMinimumSystemVersion</key><string>13.0</string>
</dict></plist>
PLIST
extra=()
dir="$(xcode-select -p)/usr/include/swift"
if [[ -f "$dir/bridging.modulemap" ]] && grep -q SwiftBridging "$dir/module.modulemap" 2>/dev/null; then
 mkdir -p build
 touch build/empty
 echo "{version: 0, roots: [{type: file, name: '$dir/module.modulemap', external-contents: '$PWD/build/empty'}]}" > build/overlay.json
 extra=(-vfsoverlay "$PWD/build/overlay.json")
fi
mkdir -p build
for arch in arm64 x86_64; do
 swiftc ${extra[@]+"${extra[@]}"} -target "$arch-apple-macos13.0" Desktop.swift main.swift -o "build/CodexDock-$arch"
done
lipo -create build/CodexDock-arm64 build/CodexDock-x86_64 -output "$app/Contents/MacOS/CodexDock"
codesign --force -s - "$app"
