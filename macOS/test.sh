#!/bin/bash
set -eu
cd "$(dirname "$0")"
./build.sh
tmp=$(mktemp -d)
trap 'rm -rf "$tmp"' EXIT
export CODEX_HOME="$tmp"
build/CodexDock.app/Contents/MacOS/CodexDock --smoke-test
sed -e '/^class Panel/,$d' -e 's/SecItemUpdate/fakeUpdate/g;s/SecItemCopyMatching/fakeRead/g;s/SecItemAdd/fakeAdd/g' main.swift > "$tmp/check.swift"
cat >> "$tmp/check.swift" <<'SWIFT'
var reads=0,writes=0
var fixture=Data()
func fakeRead(_ q:CFDictionary,_ result:inout CFTypeRef?)->OSStatus{
    reads+=1
    result=fixture as NSData
    return errSecSuccess
}
func fakeUpdate(_ q:CFDictionary,_ attrs:CFDictionary)->OSStatus{
    writes+=1
    return errSecSuccess
}
func fakeAdd(_ q:CFDictionary,_ result:UnsafeMutablePointer<CFTypeRef?>?)->OSStatus{fatalError()}
umask(0o077)
for account in ["A","B"] {
    let l=try Login(encode(["tokens":["access_token":"fake","account_id":account]]))
    fixture=try encode(l.raw)
    reads=0;writes=0
    precondition((Login.accessQuery(l.id,interactive:false)[kSecUseAuthenticationContext as String] as? LAContext)?.interactionNotAllowed==true)
    for _ in 0..<10 {let saved=try Login.load(l.id);try saved.save()}
    precondition(reads==1 && writes==0)
    var updated=l
    updated.raw["last_refresh"]="new"
    try updated.save();try updated.save()
    precondition(writes==1)
    Login.forget(l.id)
    _=try Login.load(l.id)
    precondition(reads==2)
    try l.activate()
    let saved=try Login(Data(contentsOf:auth))
    precondition(saved.id==l.id && saved.account==account)
    let attrs=try fm.attributesOfItem(atPath:auth.path)
    precondition(attrs[.posixPermissions] as? Int == 384)
}
let dir=home.appendingPathComponent("sessions")
try fm.createDirectory(at:dir,withIntermediateDirectories:true)
var logs=Data()
for n in [100,110] {
    let payload:J=["type":"token_count","rate_limits":["secondary":["resets_at":604810]],"info":["last_token_usage":["total_tokens":10],"total_token_usage":["total_tokens":n]]]
    logs.append(try encode(["timestamp":"2026-12-17T12:00:00.000Z","payload":payload]))
    logs.append(10)
}
try logs.write(to:dir.appendingPathComponent("test.jsonl"))
precondition(heat()["10"]?.values.first==20)
print("Auth and telemetry PASS")
SWIFT
extra=()
if [[ -f build/overlay.json ]]; then extra=(-vfsoverlay "$PWD/build/overlay.json"); fi
swiftc "${extra[@]}" "$tmp/check.swift" -o "$tmp/check"
"$tmp/check"
