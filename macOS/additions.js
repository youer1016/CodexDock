function tr(...words){return words[strings.indexOf(t)]||words[2]}
function newer(a,b){
 if(!a||!b)return false
 let x=a.split('.'),y=b.split('.')
 for(let i=0;i<Math.max(x.length,y.length);i++){
  let delta=Number(x[i]||0)-Number(y[i]||0)
  if(delta)return delta>0
 }
 return false
}
function updates(){
 let v=data.version||'1.3.3',has=newer(data.latest,v)
 let label=data.checking?t.btn_checking:data.failedCheck?fmt(t.upd_fail,'GitHub'):has?'↑ v'+esc(data.latest):data.latest?fmt(t.upd_latest,v):'GitHub Releases'
 return '<div class=row><div class=grow><b>CodexDock · macOS '+esc(v)+'</b><small>'+label+'</small></div>'+btn(has?'v'+esc(data.latest)+' ↗':t.btn_check_update,has?"post('repo')":"post('checkRelease')",has?'primary':'')+btn(github,"post('repo')")+'</div>'
}
function helpFile(importing){
 const text=importing?tr('选择一个或多个 Codex 的 auth.json 文件，导入已登录账号。只导入你信任的文件，请勿分享这些文件。','選擇一個或多個 Codex 的 auth.json 檔案以匯入帳號。請勿分享登入檔案。','Select one or more trusted Codex auth.json files to import signed-in accounts. Keep these files private.','信頼できる Codex の auth.json を選択してアカウントを追加します。共有しないでください。','신뢰하는 Codex auth.json 파일을 선택하세요. 파일을 공유하지 마세요.'):tr('先在 Codex 登录，再点「保存当前」。应用会读取当前 auth.json，将登录凭据保存到 Mac 钥匙串，方便以后切回。','先登入 Codex，再按「儲存目前」。登入資料會儲存到 Mac 鑰匙圈，方便切回。','Sign in to Codex first. Save Current reads the active auth.json and saves the login in Keychain for switching back later.','Codex にログイン後、現在の認証情報をキーチェーンに保存して切り替えに使います。','Codex에 로그인한 후 현재 계정을 키체인에 저장하여 다시 전환할 수 있습니다.')
 return text
}
function helpButton(){
 const tip=[t.btn_save_cur,helpFile(false),'',t.btn_import,helpFile(true)].join('\n')
 return '<button class=info aria-label="'+esc(tip)+'" data-tip="'+esc(tip)+'">i</button>'
}
function refreshAge(time){
 const label=tr('上次成功刷新额度','上次成功更新額度','Last quota refresh','利用枠の最終更新','마지막 한도 업데이트')
 const age=Math.max(0,now()-time)
 return '<span class=age data-tip="'+label+' · '+new Date(time*1000).toLocaleString(loc,{hour12:false})+'">'+(age<60?t.age_just_now:age<3600?fmt(t.age_mins,Math.floor(age/60)):duration(age/3600))+'</span>'
}
function cardText(){return tr('重置卡','重置卡','Resets','リセット券','초기화권')}
function kinds(){return [
 tr('系统额外重置','系統額外重置','Automatic reset','自動リセット','자동 초기화'),
 tr('重置卡发放','重置卡發放','Reset granted','付与','지급'),
 tr('重置卡使用','重置卡使用','Reset used','使用','사용'),
 tr('重置卡到期','重置卡到期','Reset expires','期限','만료')]}
function eventName(e){if(e.kind===4)return tr('观测到提前恢复 · 原因待确认','觀測到提前恢復 · 原因待確認','Early recovery observed · unconfirmed','早期回復を検出・未確認','조기 회복 관측 · 미확인')
 return e.kind==null?(e.w?t.cal_weekly:t.cal_5h):kinds()[e.kind]+(e.manual?' ✎':'')}
function eventTip(e){return nameOf(data.rows[e.i])+' · '+eventName(e)+' · '+key(e.date)+' '+e.date.toLocaleTimeString(loc,{hour:'2-digit',minute:'2-digit',hour12:false})}
function addCards(events,r,i){
 function push(kind,date,manual){
  if(!date)return
  let d=new Date(Number(date)>0?Number(date)*(Number(date)<1e11?1000:1):date)
  if(Number.isFinite(+d))events.push({i,kind,date:d,manual})
 }
 for(let c of r.records||[]){
  push(1,c.granted_at)
  let used=c.redeemed_at||c.used_at
  if(used)push(2,used)
  else if(c.status!=='redeemed'&&r.cards>0)push(3,c.expires_at)
 }
 for(let time of r.observations||[])push(4,time)
 for(let item of p.entries||[])if(item.account===r.id)push(item.kind,item.date,item.id)
}
function recordReset(){
 const dt=new Date(),day=chosen||key(dt)
 modal(dlgHead(tr('补记重置事件','補記重置事件','Log a reset','記録','기록'))+
 `<div class="reset-fields">
  <label>${tr('账号','帳號','Account','アカウント','계정')}
   <span class=picker><select id=account>${data.rows.map((r,i)=>'<option value="'+i+'" '+(r.id===(filterId||data.active)?'selected':'')+'>'+nameOf(r)+' · '+esc(r.email)+'</option>').join('')}</select></span>
  </label>
  <label>${tr('事件类型','事件類型','Event','種類','유형')}
   <span class=picker><select id=kind>${kinds().map(l=>'<option>'+l+'</option>').join('')}</select></span>
  </label>
  <label for=clockTime>${tr('发生时间','發生時間','Date and time','日時','일시')}
   <input id=when type=hidden value="${day}T${dt.toTimeString().slice(0,5)}">
  </label>
  <div class=stamp>
   <button id=dayButton aria-expanded=false onclick="toggleDays()">${day}</button>
   <input id=clockTime aria-label="HH:mm" value="${dt.toTimeString().slice(0,5)}" maxlength=5 pattern="[0-2][0-9]:[0-5][0-9]" required>
  </div>
  <div id=dayPicker hidden></div>
  <div class=actions>${btn(tr('取消','取消','Cancel','キャンセル','취소'),'modal()')}${btn(tr('保存','儲存','Save','保存','저장'),'saveReset()','primary')}</div>
 </div>`)

}
function toggleDays(){
 const box=q('#dayPicker')
 box.hidden=!box.hidden
 q('#dayButton').setAttribute('aria-expanded',String(!box.hidden))
 if(!box.hidden)renderDays(q('#when').value.slice(0,7))
}
function renderDays(monthKey){
 const first=new Date(monthKey+'-01T12:00:00')
 const adjacent=n=>key(new Date(first.getFullYear(),first.getMonth()+n,1)).slice(0,7)
 const arrow=(n,svg)=>btn(svg,"renderDays('"+adjacent(n)+"')",'cal-nav arrow')
 let html='<div class="row">'+arrow(-1,chevL)+'<b class=grow>'+first.toLocaleDateString(loc,{year:'numeric',month:'long'})+'</b>'+arrow(1,chevR)+'</div>'
 html+='<div class=day-grid>'+t.cal_weekdays.split(',').map(s=>'<span>'+s+'</span>').join('')+'<i></i>'.repeat(first.getDay())
 for(let d=new Date(first);d.getMonth()===first.getMonth();d.setDate(d.getDate()+1)){
  const day=key(d)
  html+=btn(d.getDate(),"pickDay('"+day+"')",day===q('#dayButton').textContent?'selected':'')
 }
 q('#dayPicker').innerHTML=html+'</div>'
}
function pickDay(day){
 q('#dayButton').textContent=day
 q('#when').value=day+q('#when').value.slice(10)
 toggleDays()
 q('#dayButton').focus()
}
function saveReset(){
 const time=q('#clockTime')
 if(!/^([01]\d|2[0-3]):[0-5]\d$/.test(time.value)){
  time.setCustomValidity('00:00 – 23:59');time.reportValidity();return
 }
 time.setCustomValidity('')
 q('#when').value=q('#dayButton').textContent+'T'+time.value
 let date=+new Date(q('#when').value),r=data.rows[q('#account').value]
 if(!date||!r)return
 let d=new Date(date),n=new Date()
 chosen=key(d);month=12*(d.getFullYear()-n.getFullYear())+d.getMonth()-n.getMonth()
 let item={account:r.id,kind:q('#kind').selectedIndex,date,id:Date.now()}
 modal();set('entries',[...(p.entries||[]),item])
}
function cardBadge(){
 let rows=data.rows.filter(r=>!filterId||r.id===filterId)
 if(!rows.length)return ''
 let count=rows.every(r=>Number.isInteger(r.cards))?rows.reduce((n,r)=>n+r.cards,0):'—'
 return btn('＋ '+tr('补记','補記','Log','記録','기록'),'recordReset()','cal-nav log-reset')+'<span class=card-count>'+cardText()+' · '+count+'</span>'
}
function polar(cx,cy,r,hr){let a=(hr/24*360-90)*Math.PI/180;return [+(cx+r*Math.cos(a)).toFixed(1),+(cy+r*Math.sin(a)).toFixed(1)]}
function arcSvg(cx,cy,r,h1,h2,col){
 let d=(h2-h1+24)%24
 if(d<0.05)return ''
 if(d>=23.95)return `<circle cx="${cx}" cy="${cy}" r="${r}" fill="none" stroke="${col}" stroke-width="4" stroke-opacity=".28"/>`
 let [x1,y1]=polar(cx,cy,r,h1),[x2,y2]=polar(cx,cy,r,h2)
 return `<path d="M${x1} ${y1} A${r} ${r} 0 ${d>12?1:0} 1 ${x2} ${y2}" fill="none" stroke="${col}" stroke-width="4" stroke-linecap="round" stroke-opacity=".28"/>`
}
function clockSvg(events,today){
 const cx=72,cy=72,tk=key(today),target=chosen||tk,isToday=!chosen,nowMs=today.getTime()
 const nowHr=today.getHours()+today.getMinutes()/60
 let list=isToday
  ?events.filter(e=>e.date.getTime()>=nowMs&&e.date.getTime()<=nowMs+86400000).sort((a,b)=>a.date-b.date)
  :events.filter(e=>key(e.date)===target).sort((a,b)=>a.date-b.date)
 let ticks='',arcs='',marks='',hand=''
 for(let h=0;h<24;h++){
  let major=h%6===0,[x1,y1]=polar(cx,cy,major?51:52.5,h),[x2,y2]=polar(cx,cy,55,h)
  ticks+=`<line x1="${x1}" y1="${y1}" x2="${x2}" y2="${y2}" stroke="var(--sub)" stroke-opacity="${major?.65:.25}" stroke-width="${major?1.4:.9}"/>`
 }
 if(isToday){
  let [hx,hy]=polar(cx,cy,47,nowHr)
  hand=`<line x1="${cx}" y1="${cy}" x2="${hx}" y2="${hy}" stroke="var(--fg)" stroke-width="1.6" stroke-linecap="round"/>`
 }
 list.forEach((e,idx)=>{
  let eh=e.date.getHours()+e.date.getMinutes()/60,r=46-(idx%4)*6,col=colors[e.i%5]
  let [mx,my]=polar(cx,cy,r,eh),tip=eventTip(e)
  const arc=isToday?arcSvg(cx,cy,r,nowHr,eh,col):`<line x1="${cx}" y1="${cy}" x2="${mx}" y2="${my}" stroke="${col}" stroke-opacity=".28" stroke-width="1.4"/>`
  arcs+=`<g data-tip="${tip}">${arc}</g>`
  marks+=`<g class=clock-point data-tip="${tip}"><circle cx="${mx}" cy="${my}" r="5.5" fill="transparent"/><circle cx="${mx}" cy="${my}" r="3.4" fill="${e.w===0?'var(--bg)':col}" stroke="${col}" stroke-width="${e.w===0?1.9:.5}"/></g>`
 })
 let lblTop=isToday?t.day_today.trim():target.slice(5)
 let lblMain=list.length?(isToday?duration((list[0].date-nowMs)/3600000):list[0].date.toLocaleTimeString(loc,{hour:'2-digit',minute:'2-digit',hour12:false})):today.toLocaleTimeString(loc,{hour:'2-digit',minute:'2-digit',hour12:false})
 return `<svg class=clock-svg viewBox="0 0 144 144">
  <circle cx="${cx}" cy="${cy}" r="55" fill="none" stroke="var(--line)" stroke-width="1"/>
  ${ticks}${arcs}${hand}${marks}
  <circle cx="${cx}" cy="${cy}" r="22" fill="var(--bg)" fill-opacity=".92" stroke="var(--line)" stroke-width=".8"/>
  <text x="${cx}" y="11" text-anchor="middle" font-size="8.5" fill="var(--sub)">00</text>
  <text x="135" y="${cy+3}" text-anchor="middle" font-size="8.5" fill="var(--sub)">06</text>
  <text x="${cx}" y="139" text-anchor="middle" font-size="8.5" fill="var(--sub)">12</text>
  <text x="9" y="${cy+3}" text-anchor="middle" font-size="8.5" fill="var(--sub)">18</text>
  <text x="${cx}" y="${cy-3}" text-anchor="middle" font-size="8.5" fill="var(--sub)">${lblTop}</text>
  <text x="${cx}" y="${cy+10}" text-anchor="middle" font-size="11" font-weight="600" fill="var(--fg)">${lblMain}</text>
 </svg>`
}
const hint=document.createElement('div')
hint.id='hint'
document.body.append(hint)
document.addEventListener('pointermove',ev=>{
 let node=ev.target.closest('[data-tip]')
 hint.classList.toggle('help-tip',!!node?.classList.contains('info'))
 if(node?.classList.contains('info')){
  if(!hint.querySelector('strong')||hint.textContent!==node.dataset.tip){
   hint.replaceChildren()
   for(const [i,line] of node.dataset.tip.split('\n').entries()){
    if(i)hint.append('\n')
    const part=document.createElement(i===0||i===3?'strong':'span')
    part.textContent=line
    hint.append(part)
   }
  }
 }else hint.textContent=node?.dataset.tip||''
 if(!hint.textContent)return
 hint.style.left=Math.max(6,Math.min(ev.clientX+10,innerWidth-hint.offsetWidth-6))+'px'
 hint.style.top=(ev.clientY>hint.offsetHeight+16?ev.clientY-hint.offsetHeight-10:ev.clientY+12)+'px'
})
document.addEventListener('scroll',()=>hint.textContent='',true)
document.documentElement.onpointerleave=()=>hint.textContent=''
