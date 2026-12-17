#!/bin/bash
set -eu
cd "$(dirname "$0")"
./build.sh
tmp=$(mktemp -d)
trap 'rm -rf "$tmp"' EXIT
export CODEX_HOME="$tmp"
build/CodexDock.app/Contents/MacOS/CodexDock --smoke-test
sed '/^class Panel/,$d' main.swift > "$tmp/check.swift"
cat >> "$tmp/check.swift" <<'SWIFT'
umask(0o077)
for account in ["A","B"] {
    let l=try Login(encode(["tokens":["access_token":"fake","account_id":account]]))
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
