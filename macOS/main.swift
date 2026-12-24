import LocalAuthentication
import UserNotifications
import Cocoa
import WebKit
import CryptoKit
import Network
import ServiceManagement
import Carbon
typealias J = [String:Any]
let fm = FileManager.default, env = ProcessInfo.processInfo.environment
let home = URL(fileURLWithPath:env["CODEX_HOME"] ?? fm.homeDirectoryForCurrentUser.path+"/.codex")
let auth = home.appendingPathComponent("auth.json")
let defaults = UserDefaults.standard
func json(_ d:Data)->J { (try? JSONSerialization.jsonObject(with:d)) as? J ?? [:] }
func encode(_ j:J)throws->Data { try JSONSerialization.data(withJSONObject:j) }
func base(_ d:Data)->String { d.base64EncodedString().replacingOccurrences(of:"+",with:"-").replacingOccurrences(of:"/",with:"_").replacingOccurrences(of:"=",with:"") }
func claims(_ token:String)->J {
    let parts = token.components(separatedBy:".")
    guard parts.count==3 else{return [:]}
    let s = parts[1].replacingOccurrences(of:"-",with:"+").replacingOccurrences(of:"_",with:"/")
    return json(Data(base64Encoded:s+String(repeating:"=",count:(4-s.count%4)%4)) ?? Data())
}
enum Failure:Error {case invalid, keychain(OSStatus), http(Int), changed}
struct Login {
    var raw:J, tokens:J
    let id:String, email:String, account:String
    init(_ data:Data)throws {
        raw=json(data)
        guard let t=raw["tokens"] as? J, let access=t["access_token"] as? String, !access.isEmpty else{throw Failure.invalid}
        tokens=t
        let c=claims(t["id_token"] as? String ?? "")
        let a=(claims(access)["https://api.openai.com/auth"] as? J) ?? [:]
        account=t["account_id"] as? String ?? a["chatgpt_account_id"] as? String ?? ""
        email=c["email"] as? String ?? account
        guard !account.isEmpty else{throw Failure.invalid}
        id=base(Data(SHA256.hash(data:Data((account+"|"+(a["chatgpt_user_id"] as? String ?? email)).utf8))))
    }
    static func query(_ id:String)->J {
        [kSecClass as String:kSecClassGenericPassword,kSecAttrService as String:"com.youer1016.CodexDock",kSecAttrAccount as String:id]
    }
    // Only retain credentials in this process. Never persist them in preferences.
    private static var authorized=[String:Login]()
    static func forget(_ id:String){authorized.removeValue(forKey:id)}
    static func accessQuery(_ id:String,interactive:Bool)->J {
        var q=query(id)
        if !interactive {
            let context=LAContext()
            context.interactionNotAllowed=true
            q[kSecUseAuthenticationContext as String]=context
        }
        return q
    }
    func save(interactive:Bool=true)throws {
        if let old=Self.authorized[id],NSDictionary(dictionary:old.raw).isEqual(to:raw){return}
        let q=Self.accessQuery(id,interactive:interactive), data=[kSecValueData as String:try encode(raw)]
        var code=SecItemUpdate(q as CFDictionary,data as CFDictionary)
        if code==errSecItemNotFound { code=SecItemAdd(Self.query(id).merging(data){$1} as CFDictionary,nil) }
        guard code==0 else{throw Failure.keychain(code)}
        Self.authorized[id]=self
    }
    static func load(_ id:String,interactive:Bool=true)throws->Login {
        if let saved=authorized[id]{return saved}
        var q=accessQuery(id,interactive:interactive), result:CFTypeRef?
        q[kSecReturnData as String]=true
        let code=SecItemCopyMatching(q as CFDictionary,&result)
        guard let data=result as? Data else{throw Failure.keychain(code)}
        let saved=try Login(data)
        guard saved.id==id else{throw Failure.invalid}
        authorized[id]=saved
        return saved
    }
    func activate()throws {
        try fm.createDirectory(at:home,withIntermediateDirectories:true)
        try encode(raw).write(to:auth,options:.atomic)
        try fm.setAttributes([.posixPermissions:0o600],ofItemAtPath:auth.path)
    }
}
let client="app_EMoamEEZ73f0CkXaXp7hrann", redirect="http://localhost:1455/auth/callback"
func form(_ fields:[String:String])->String {
    var c=URLComponents()
    c.queryItems=fields.map{URLQueryItem(name:$0.key,value:$0.value)}
    return (c.percentEncodedQuery ?? "").replacingOccurrences(of:"+",with:"%2B")
}
func fetch(_ request:URLRequest)async throws->J {
    let (d,r)=try await URLSession(configuration:.ephemeral).data(for:request)
    let status=(r as? HTTPURLResponse)?.statusCode ?? 0
    guard status==200 else{throw Failure.http(status)}
    return json(d)
}
func exchange(_ fields:[String:String])async throws->J {
    var r=URLRequest(url:URL(string:"https://auth.openai.com/oauth/token")!)
    r.httpMethod="POST"
    r.httpBody=Data(form(fields.merging(["client_id":client]){$1}).utf8)
    r.setValue("application/x-www-form-urlencoded",forHTTPHeaderField:"Content-Type")
    return try await fetch(r)
}
func usage(_ l:Login,details:Bool=false)async throws->J {
    var r=URLRequest(url:URL(string:"https://chatgpt.com/backend-api/wham/"+(details ? "rate-limit-reset-credits":"usage"))!,timeoutInterval:details ? 6:30)
    r.setValue("Bearer "+(l.tokens["access_token"] as? String ?? ""),forHTTPHeaderField:"Authorization")
    r.setValue(l.account,forHTTPHeaderField:"ChatGPT-Account-Id")
    return try await fetch(r)
}
func heat()->[String:[String:Int]] {
    var days=[String:[String:Int]]()
    let fmt=ISO8601DateFormatter(), day=DateFormatter()
    fmt.formatOptions=[.withInternetDateTime,.withFractionalSeconds]
    day.dateFormat="yyyy-MM-dd"
    let root=home.appendingPathComponent("sessions")
    guard let files=fm.enumerator(at:root,includingPropertiesForKeys:[.contentModificationDateKey]) else{return days}
    for case let file as URL in files where file.pathExtension=="jsonl" {
        guard let m=try? file.resourceValues(forKeys:[.contentModificationDateKey]).contentModificationDate,m.timeIntervalSinceNow > -85*86400,
              let f=fopen(file.path,"r") else{continue}
        var line:UnsafeMutablePointer<CChar>?, size=0, last = -1
        defer{free(line);fclose(f)}
        while getline(&line,&size,f)>0,let p=line {
            guard strstr(p,"token_count") != nil else{continue}
            let j=json(Data(bytes:p,count:strlen(p)))
            guard let payload=j["payload"] as? J,payload["type"] as? String=="token_count",let info=payload["info"] as? J,let total=info["total_token_usage"] as? J,let n=total["total_tokens"] as? Int,let d=fmt.date(from:j["timestamp"] as? String ?? "") else{continue}
            let secondary=(payload["rate_limits"] as? J)?["secondary"] as? J
            let anchor=(secondary?["resets_at"] as? Int ?? 0)%604800
            let initial=(info["last_token_usage"] as? J)?["total_tokens"] as? Int ?? n
            days[String(anchor),default:[:]][day.string(from:d),default:0]+=last<0 ? initial : max(0,n-last)
            last=n
        }
    }
    return days
}
class Panel:NSWindow {override var canBecomeKey:Bool{true}}
@MainActor class Dock:NSObject,NSApplicationDelegate,WKScriptMessageHandler {
    let status=NSStatusBar.system.statusItem(withLength:18)
    let panel=Panel(contentRect:NSRect(x:0,y:0,width:436,height:580),styleMask:.borderless,backing:.buffered,defer:false)
    let web=WKWebView()
    var rows=json(defaults.data(forKey:"cache") ?? Data())["rows"] as? [J] ?? []
    var prefs=defaults.dictionary(forKey:"prefs") ?? [:]
    var busy=Set<String>(), listener:NWListener?, state="", verifier=""
    var hot:EventHotKeyRef?
    var current:Login? {try? Login(Data(contentsOf:auth))}
    func bindKey(){
        if let h=hot {UnregisterEventHotKey(h);hot=nil}
        let key=defaults.integer(forKey:"keyCode")
        if key == -1{return}
        let mods=defaults.integer(forKey:"mods")
        let result=RegisterEventHotKey(UInt32(mods==0 ? kVK_ANSI_C : key),UInt32(mods==0 ? optionKey|shiftKey : mods),EventHotKeyID(signature:1234,id:1),GetApplicationEventTarget(),0,&hot)
        if result != noErr {send("Hotkey unavailable")}
    }
    static func cornerMask(_ radius:CGFloat)->NSImage {
        let side=radius*2+2
        let img=NSImage(size:NSSize(width:side,height:side),flipped:false){ rect in
            NSColor.black.setFill()
            NSBezierPath(roundedRect:rect,xRadius:radius,yRadius:radius).fill()
            return true
        }
        img.capInsets=NSEdgeInsets(top:radius,left:radius,bottom:radius,right:radius)
        img.resizingMode = .stretch
        img.isTemplate=false
        return img
    }
    var recording=false
    func applicationDidFinishLaunching(_ n:Notification){
        let icon=NSImage(named:"bar") ?? NSImage(named:"icon")
        icon?.size=NSSize(width:18,height:18)
        status.button?.image=icon
        status.button?.imagePosition = .imageOnly
        status.button?.imageScaling = .scaleProportionallyDown
        status.button?.target=self
        status.button?.action=#selector(toggle)
        panel.isOpaque=false
        panel.backgroundColor = .clear
        panel.hasShadow=true
        panel.isRestorable=false
        panel.isReleasedWhenClosed=false
        panel.collectionBehavior=[.moveToActiveSpace,.fullScreenAuxiliary]
        let radius:CGFloat=14
        let glass=NSVisualEffectView(frame:panel.contentLayoutRect)
        glass.material = .popover
        glass.blendingMode = .behindWindow
        glass.state = .active
        glass.maskImage=Self.cornerMask(radius)
        panel.contentView=glass
        web.frame=glass.bounds
        web.autoresizingMask=[.width,.height]
        web.setValue(false,forKey:"drawsBackground")
        glass.addSubview(web)
        web.wantsLayer=true
        web.layer?.cornerRadius=radius
        web.layer?.masksToBounds=true
        web.configuration.userContentController.add(self,name:"dock")
        let root=Bundle.main.resourceURL!
        web.loadFileURL(root.appendingPathComponent("index.html"),allowingReadAccessTo:root)
        var spec=EventTypeSpec(eventClass:OSType(kEventClassKeyboard),eventKind:UInt32(kEventHotKeyPressed))
        InstallEventHandler(GetApplicationEventTarget(),{_,_,_ in
            DispatchQueue.main.async{dock.toggle()}
            return noErr
        },1,&spec,nil,nil)
        bindKey()
        NSEvent.addLocalMonitorForEvents(matching:.keyDown){ e in
            if self.recording {
                let flags=e.modifierFlags
                var mods=0,label=""
                if flags.contains(.control){mods |= controlKey;label+="⌃"}
                if flags.contains(.option){mods |= optionKey;label+="⌥"}
                if flags.contains(.shift){mods |= shiftKey;label+="⇧"}
                if flags.contains(.command){mods |= cmdKey;label+="⌘"}
                let clear=e.keyCode==51
                if clear || (mods != 0 && e.keyCode != 53) {
                    defaults.set(clear ? -1 : Int(e.keyCode),forKey:"keyCode")
                    defaults.set(mods,forKey:"mods")
                    defaults.set(clear ? "—" : label+(e.charactersIgnoringModifiers ?? "").uppercased(),forKey:"keyName")
                    self.recording=false
                    self.send();self.bindKey()
                }else if e.keyCode==53 {self.recording=false;self.send()}
                return nil
            }
            if e.modifierFlags.contains(.command),let key=e.charactersIgnoringModifiers,["v","c","x","a"].contains(key){
                let sel=["v":"paste:","c":"copy:","x":"cut:","a":"selectAll:"][key]!
                NSApp.sendAction(NSSelectorFromString(sel),to:nil,from:nil)
                return nil
            }
            return e
        }
        Timer.scheduledTimer(withTimeInterval:60,repeats:true){_ in
            DispatchQueue.main.async {self.pulse()}
        }
    }
    func applicationDidResignActive(_ n:Notification){
        recording=false
        if !switching && panel.level == .normal && NSApp.modalWindow==nil {panel.orderOut(nil)}
    }
    var checking=false
    var failedCheck=false
    var lastAttempt:TimeInterval=0
    func checkRelease(_ manual:Bool=false){
        guard !checking,!CommandLine.arguments.contains("--smoke-test") else{return}
        let now=Date().timeIntervalSince1970
        if !manual && (now-defaults.double(forKey:"checkedAt")<21600 || now-lastAttempt<1800){return}
        lastAttempt=now
        checking=true
        failedCheck=false
        if manual{send()}
        Task{
            defer{checking=false;send()}
            do{
                var req=URLRequest(url:URL(string:"https://api.github.com/repos/youer1016/CodexDock/releases/latest")!,timeoutInterval:15)
                req.setValue("CodexDock-macOS",forHTTPHeaderField:"User-Agent")
                let j=try await fetch(req)
                guard let tag=j["tag_name"] as? String,tag.range(of:"^v?[0-9]+([.][0-9]+){1,3}$",options:.regularExpression) != nil else{throw Failure.invalid}
                defaults.set(tag.trimmingCharacters(in:CharacterSet(charactersIn:"v")),forKey:"release")
                defaults.set(now,forKey:"checkedAt")
            }catch{failedCheck=true}
        }
    }
    func pulse(){
        checkRelease()
        web.evaluateJavaScript("tick(); true"){_,_ in}
    }
    var wanted:CGFloat=400
    func position(){
        guard let screen=status.button?.window?.screen ?? NSScreen.main else{return}
        let f=screen.visibleFrame.insetBy(dx:6,dy:6)
        let anchor=status.button?.window?.frame ?? .zero
        let x=anchor.width>0 && anchor.midX>screen.frame.minX+40 && anchor.midX<=screen.frame.maxX ? anchor.midX : f.maxX
        let h=min(wanted,f.height)
        let rect=NSRect(x:max(f.minX,min(x-218,f.maxX-436)),y:f.maxY-h,width:436,height:h).integral
        if panel.frame != rect {panel.setFrame(rect,display:true);panel.invalidateShadow()}
    }
    func applicationDidChangeScreenParameters(_ n:Notification){if panel.isVisible{position()}}
    func applicationShouldHandleReopen(_ sender:NSApplication,hasVisibleWindows flag:Bool)->Bool{
        if !panel.isVisible{toggle()}
        return true
    }
    @objc func toggle(){
        if panel.isVisible{panel.orderOut(nil);return}
        position()
        NSApp.activate(ignoringOtherApps:true)
        panel.makeKeyAndOrderFront(nil)
        panel.invalidateShadow()
        send()
    }
    func send(_ msg:String=""){
        let data:J=["stage":stage,"version":Bundle.main.infoDictionary?["CFBundleShortVersionString"] as? String ?? "1.3.3","latest":defaults.string(forKey:"release") ?? "","checking":checking,"failedCheck":failedCheck,"switching":switching,"shortcut":defaults.string(forKey:"keyName") ?? "⌥⇧C","rows":rows,"prefs":prefs,"active":current?.id ?? "","busy":Array(busy),"msg":msg,"login":!state.isEmpty,"startup":SMAppService.mainApp.status == .enabled,"running":!desktop.running.isEmpty]
        web.callAsyncJavaScript("render(data)",arguments:["data":data],in:nil,in:.page,completionHandler:nil)
    }
    func persist(){
        defaults.set(try? encode(["rows":rows]),forKey:"cache")
        send()
    }
    func store(_ l:Login,interactive:Bool=true)throws{
        try l.save(interactive:interactive)
        if !rows.contains(where:{$0["id"] as? String==l.id}){
            rows.append(["id":l.id,"email":l.email,"workspace":String(l.account.prefix(6))])
        }
        persist()
    }
    let desktop=Desktop(identifier:"com.openai.codex")
    var switching=false
    var stage=""
    func progress(_ text:String){
        stage=text
        NSLog("CodexDock switch: %@",text)
        send()
    }
    func confirmForce() -> Bool {
        NSApp.activate(ignoringOtherApps:true)
        let alert=NSAlert()
        alert.alertStyle = .warning
        alert.messageText="客户端仍在运行"
        alert.informativeText="正常退出未完成。强制退出可能丢失未保存的工作，并中断正在执行的任务。取消将保留当前账号。"
        alert.addButton(withTitle:"取消切换")
        alert.addButton(withTitle:"强制退出并切换")
        return alert.runModal() == .alertSecondButtonReturn
    }
    func switchAccount(_ id:String)async throws{
        guard !switching,index(id) != nil else{return}
        switching=true
        let level=panel.level
        panel.level = .floating
        progress("正在等待额度刷新完成…")
        defer{switching=false;panel.level=level;stage="";send()}
        let original=current?.id
        for _ in 0..<150 {
            if !busy.contains(id) && !busy.contains(original ?? "") {break}
            try await Task.sleep(nanoseconds:200000000)
        }
        guard !busy.contains(id),!busy.contains(original ?? "") else{throw DesktopError.busy}
        guard current?.id==original else{throw Failure.changed}
        progress("正在检查钥匙串授权…")
        let target=try Login.load(id)
        guard target.id==id else{throw Failure.invalid}
        // Resolve Keychain permissions while the original client is still open.
        let previous=try fm.fileExists(atPath:auth.path) ? Data(contentsOf:auth) : nil
        if let bytes=previous {try store(Login(bytes))}
        let change = {
            guard self.current?.id==original else{throw Failure.changed}
            let latest=try fm.fileExists(atPath:auth.path) ? Data(contentsOf:auth) : nil
            if let bytes=latest,latest != previous {try self.store(Login(bytes))}
            guard (try? Data(contentsOf:auth))==latest else{throw Failure.changed}
            try target.activate()
            guard self.current?.id==id else{throw Failure.changed}
        }
        if prefs["restart"] as? Bool != false {
            try await desktop.restart(progress:progress,allowForce:confirmForce,changing:change)
        } else {try change()}
        guard current?.id==id else{throw Failure.changed}
        progress("已确认登录文件切换完成")
        try? await Task.sleep(nanoseconds:800_000_000)
        Task{
            try? await Task.sleep(nanoseconds:4000000000)
            if current?.id==id {refresh(id)}
            else if !switching {send("登录文件已被其他进程更改，请重新检查当前账号。")}
        }
    }
    func refresh(_ id:String,interactive:Bool=true){
        guard !switching else{return}
        guard busy.insert(id).inserted else{return}
        send()
        Task{
            defer{busy.remove(id);persist()}
            do{
                let active=current
                var l:Login
                if let active=active,active.id==id {l=active}
                else {l=try Login.load(id,interactive:interactive)}
                var result:J
                do{result=try await usage(l)}
                catch Failure.http(401){
                    guard let token=l.tokens["refresh_token"] as? String else{throw Failure.invalid}
                    let update=try await exchange(["grant_type":"refresh_token","refresh_token":token])
                    guard update["access_token"] is String else{throw Failure.invalid}
                    l.tokens.merge(update){$1}
                    l.raw["tokens"]=l.tokens
                    l.raw["last_refresh"]=ISO8601DateFormatter().string(from:Date())
                    guard rows.contains(where:{$0["id"] as? String==id}) else{return}
                    if current?.id==id {
                        guard current?.tokens["refresh_token"] as? String==token else{throw Failure.changed}
                        try l.activate()
                    }
                    try l.save(interactive:interactive)
                    result=try await usage(l)
                }
                guard let i=index(id),let limits=result["rate_limit"] as? J else{throw Failure.invalid}
                if let summary=result["rate_limit_reset_credits"] as? J,let count=summary["available_count"] as? Int{
                    let changed=rows[i]["cards"] as? Int != count
                    rows[i]["cards"]=count
                    let now=Date().timeIntervalSince1970
                    if changed || now-(rows[i]["cardsAt"] as? Double ?? 0)>3600 {
                        Task{
                            guard let detail=try? await usage(l,details:true),let cards=detail["credits"] as? [J],let idx=index(id) else{return}
                            var records=rows[idx]["records"] as? [J] ?? []
                            for card in cards {
                                guard let key=card["id"] as? String else{continue}
                                var record:J=["id":base(Data(SHA256.hash(data:Data(key.utf8))))]
                                for field in ["granted_at","expires_at","redeemed_at","used_at","status"] {
                                    if let v=card[field],v is String || v is NSNumber {record[field]=v}
                                }
                                records.removeAll{$0["id"] as? String==record["id"] as? String}
                                records.append(record)
                            }
                            rows[idx]["records"]=Array(records.suffix(200))
                            rows[idx]["cardsAt"]=now
                            persist()
                        }
                    }
                }else{rows[i]["cards"]=nil}
                // Keep observed changes separate from confirmed grants and redemptions.
                let observed=Date().timeIntervalSince1970
                if let prior=rows[i]["limits"] as? J {
                    let changed=["primary_window","secondary_window"].contains{key in
                        guard let a=prior[key] as? J,let b=limits[key] as? J,
                              let reset=a["reset_at"] as? Double,reset>observed+60,
                              let before=a["used_percent"] as? Double,let after=b["used_percent"] as? Double else{return false}
                        return before>=5 && after<=1 && a["limit_window_seconds"] as? Int == b["limit_window_seconds"] as? Int
                    }
                    if changed{
                        let times=rows[i]["observations"] as? [Double] ?? []
                        rows[i]["observations"]=Array((times+[observed]).suffix(60))
                    }
                }
                rows[i]["plan"]=result["plan_type"]
                rows[i]["limits"]=limits
                rows[i]["time"]=Date().timeIntervalSince1970
                rows[i]["error"]=nil
                if let latest=current,latest.id==id {try latest.save(interactive:interactive)}
            }catch Failure.keychain(errSecInteractionNotAllowed){
                if let i=index(id){rows[i]["error"]="🔒 ↻"}
            }catch{if let i=index(id){rows[i]["error"]=String(describing:error)}}
        }
    }
    func index(_ id:String)->Int? {rows.firstIndex{$0["id"] as? String==id}}
    func login(){
        listener?.cancel()
        state=UUID().uuidString
        verifier=UUID().uuidString+UUID().uuidString
        let query=form(["client_id":client,"redirect_uri":redirect,"response_type":"code","scope":"openid profile email offline_access","code_challenge":base(Data(SHA256.hash(data:Data(verifier.utf8)))),"code_challenge_method":"S256","state":state,"originator":"codex_cli_rs","codex_cli_simplified_flow":"true","id_token_add_organizations":"true"])
        let params=NWParameters.tcp
        params.requiredLocalEndpoint = .hostPort(host:"127.0.0.1",port:1455)
        listener=try? NWListener(using:params)
        listener?.newConnectionHandler={ c in
            c.start(queue:.main)
            c.receive(minimumIncompleteLength:1,maximumLength:32768){data,_,_,_ in
                let path=String(decoding:data ?? Data(),as:UTF8.self).split(separator:" ").dropFirst().first ?? ""
                let ok=MainActor.assumeIsolated { self.callback("http://localhost:1455"+path) }
                c.send(content:Data(("HTTP/1.1 200 OK\r\nConnection: close\r\n\r\n"+(ok ? "Return to CodexDock." : "Invalid callback")).utf8),completion:.contentProcessed{_ in c.cancel()})
            }
        }
        listener?.start(queue:.main)
        NSWorkspace.shared.open(URL(string:"https://auth.openai.com/oauth/authorize?"+query)!)
        send()
    }
    func callback(_ url:String)->Bool {
        let q=URLComponents(string:url)?.queryItems ?? []
        guard !state.isEmpty,url.hasPrefix(redirect+"?"),q.first(where:{$0.name=="state"})?.value==state,let code=q.first(where:{$0.name=="code"})?.value else{return false}
        listener?.cancel()
        state=""
        let secret=verifier
        Task{
            do{
                var t=try await exchange(["code":code,"code_verifier":secret,"grant_type":"authorization_code","redirect_uri":redirect])
                let first=try Login(encode(["tokens":t]))
                t["account_id"]=first.account
                let l=try Login(encode(["tokens":t,"auth_mode":"chatgpt","last_refresh":ISO8601DateFormatter().string(from:Date())]))
                try store(l);refresh(l.id)
            }catch{send(String(describing:error))}
        }
        return true
    }
    func userContentController(_ controller:WKUserContentController,didReceive m:WKScriptMessage){
        guard m.frameInfo.isMainFrame,let a=m.body as? [String],a.count==3 else{return}
        let id=a[1],value=a[2]
        do{
            switch a[0] {
            case "ready":
                if CommandLine.arguments.contains("--smoke-test"){
                    let script=try String(contentsOfFile:Bundle.main.path(forResource:"smoke",ofType:"js")!)
                    web.evaluateJavaScript(script){v,e in
                        if CommandLine.arguments.contains("--soak"),v as? String=="PASS" {
                            self.position()
                            DispatchQueue.main.asyncAfter(deadline:.now()+68){
                                self.web.evaluateJavaScript("minutes"){value,_ in
                                    print("timer",value ?? "nil")
                                    exit((value as? Int ?? 0)>0 ? 0:1)
                                }
                            }
                            return
                        }
                        print(v ?? e ?? "failed")
                        exit(e == nil && v as? String=="PASS" ? 0:1)
                    }
                    return
                }
                checkRelease()
                if prefs["autosave"] as? Bool == true,let l=current{try? store(l,interactive:false)}
                send()
                for row in rows {if let key=row["id"] as? String {refresh(key,interactive:false)}}
            case "save":
                let l=try Login(Data(contentsOf:auth));try store(l);refresh(l.id)
            case "import":
                let p=NSOpenPanel();p.allowedContentTypes=[.json];p.allowsMultipleSelection=true
                if p.runModal() == .OK {for url in p.urls{let l=try Login(Data(contentsOf:url));try store(l);refresh(l.id)}}
            case "login":login()
            case "cancel":listener?.cancel();state="";send()
            case "callback":if !callback(id){throw Failure.invalid}
            case "autoRefresh":if index(id) != nil{refresh(id,interactive:false)}
            case "refresh":if index(id) != nil{refresh(id)}
            case "switch":
                Task{
                    do{try await switchAccount(id)}
                    catch Failure.keychain(let code) {
                        if !panel.isVisible {toggle()}
                        let reason=SecCopyErrorMessageString(code,nil) as String? ?? String(code)
                        send("钥匙串访问失败，未完成切换。"+reason)
                    }
                    catch let e as DesktopError {
                        if !panel.isVisible {toggle()}
                        send(e.rawValue)
                    }
                    catch {
                        if !panel.isVisible {toggle()}
                        if case Failure.changed = error {send("切换期间登录文件发生变化，请核对当前账号。")}
                        else {send(String(describing:error))}
                    }
                }
            case "height":
                if let h=Double(id),h.isFinite {wanted=max(280,ceil(h));if panel.isVisible{position()}}
            case "rename":if let i=index(id){rows[i]["alias"]=value;persist()}
            case "delete":
                if let i=index(id),!busy.contains(id){
                    let code=SecItemDelete(Login.query(id) as CFDictionary)
                    guard code==0 || code==errSecItemNotFound else{throw Failure.keychain(code)}
                    if let entries=prefs["entries"] as? [J]{
                        prefs["entries"]=entries.filter{$0["account"] as? String != id}
                        defaults.set(prefs,forKey:"prefs")
                    }
                    Login.forget(id)
                    rows.remove(at:i);persist()
                }
            case "notify":
                let center=UNUserNotificationCenter.current()
                center.requestAuthorization(options:[.alert,.sound]){allowed,_ in
                    if allowed && !id.isEmpty {
                        let content=UNMutableNotificationContent()
                        content.title="CodexDock"
                        content.body=id
                        content.sound = .default
                        center.add(UNNotificationRequest(identifier:UUID().uuidString,content:content,trigger:nil))
                    }
                }
            case "prefs":prefs=json(Data(id.utf8));defaults.set(prefs,forKey:"prefs")
            case "startup":
                if id=="1"{try SMAppService.mainApp.register()}else{try SMAppService.mainApp.unregister()}
                send()
            case "heat":
                Task{let h=await Task.detached(priority:.utility){heat()}.value
                    web.callAsyncJavaScript("buckets=h;draw()",arguments:["h":h],in:nil,in:.page,completionHandler:nil)}
            case "record":recording=true
            case "pin":panel.level=id=="1" ? .floating : .normal
            case "hide":panel.orderOut(nil)
            case "folder":NSWorkspace.shared.open(home)
            case "github":NSWorkspace.shared.open(URL(string:"https://github.com/youer1016/CodexDock")!)
            case "checkRelease":checkRelease(true)
            case "repo":NSWorkspace.shared.open(URL(string:"https://github.com/youer1016/CodexDock/releases")!)
            case "open":
                guard let url=desktop.location else{send(DesktopError.missing.rawValue);return}
                Task {
                    do {try await desktop.launch(url);send()}
                    catch {send(DesktopError.launch.rawValue)}
                }
            case "quit":NSApp.terminate(nil)
            default:break
            }
        }catch{send(String(describing:error))}
    }
}
umask(0o077)
let app=NSApplication.shared
let dock=MainActor.assumeIsolated { Dock() }
app.delegate=dock
app.run()
