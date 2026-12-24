#!/bin/bash
set -eu
cd "$(dirname "$0")"
tmp=$(mktemp -d)
trap 'rm -rf "$tmp"' EXIT
app="$tmp/Mock.app"
id="com.youer1016.CodexDock.test$(uuidgen)"
mkdir -p "$app/Contents/MacOS"
cat > "$app/Contents/Info.plist" <<PLIST
<plist version="1.0"><dict>
<key>CFBundleIdentifier</key><string>$id</string>
<key>CFBundleExecutable</key><string>Mock</string>
<key>CFBundlePackageType</key><string>APPL</string>
<key>LSUIElement</key><true/>
</dict></plist>
PLIST
cat > "$tmp/Mock.m" <<'OBJC'
#import <Cocoa/Cocoa.h>
@interface MockDelegate : NSObject <NSApplicationDelegate>
@end
@implementation MockDelegate
- (NSApplicationTerminateReply)applicationShouldTerminate:(NSApplication *)sender {
    static int attempts=0;
    if (++attempts==1) {
        [sender hide:nil];
        return NSTerminateCancel;
    }
    return NSTerminateNow;
}
@end
int main(){
    @autoreleasepool {
        [NSApplication sharedApplication];
        static MockDelegate *delegate;
        delegate=[MockDelegate new];
        NSApp.delegate=delegate;
        NSString *dir = NSBundle.mainBundle.bundlePath.stringByDeletingLastPathComponent;
        NSString *marker = [dir stringByAppendingPathComponent:@"account"];
        NSData *data = [NSData dataWithContentsOfFile:marker];
        [data writeToFile:[dir stringByAppendingPathComponent:@"observed"] atomically:YES];
        [NSTimer scheduledTimerWithTimeInterval:60 repeats:NO block:^(NSTimer *t){[NSApp terminate:nil];}];
        [NSApp run];
    }
}
OBJC
clang -framework Cocoa "$tmp/Mock.m" -o "$app/Contents/MacOS/Mock"
codesign -s - "$app"
cat > "$tmp/main.swift" <<'SWIFT'
import Cocoa
let app=NSApplication.shared
Task { @MainActor in
    let desktop=Desktop(identifier:CommandLine.arguments[1])
    let url=URL(fileURLWithPath:CommandLine.arguments[2])
    let dir=url.deletingLastPathComponent()
    let file=dir.appendingPathComponent("account")
    do {
        try Data("A".utf8).write(to:file)
        try await desktop.launch(url)
        guard let first=desktop.running.first else{throw DesktopError.missing}
        var stages=[String]()
        try await desktop.restart(progress:{stages.append($0)}) {
            precondition(first.isTerminated)
            try Data("B".utf8).write(to:file)
        }
        let actual=try String(contentsOf:dir.appendingPathComponent("observed"),encoding:.utf8)
        guard let second=desktop.running.first, second.processIdentifier != first.processIdentifier,actual=="B" else{throw DesktopError.launch}
        precondition(stages.count==4)
        print("Retry after window hidden PASS",first.processIdentifier,second.processIdentifier,actual)
        second.forceTerminate()
        exit(0)
    }catch{
        desktop.running.forEach{_=$0.terminate()}
        print(error)
        exit(1)
    }
}
app.run()
SWIFT
extra=()
if [[ -f build/overlay.json ]]; then extra=(-vfsoverlay "$PWD/build/overlay.json"); fi
swiftc ${extra[@]+"${extra[@]}"} Desktop.swift "$tmp/main.swift" -o "$tmp/check"
"$tmp/check" "$id" "$app"
