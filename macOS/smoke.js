(()=>{
 buckets={}
 const rows=['Studio Pro','Team Workspace','Backup Account'].map((alias,i)=>({
   id:String(i),alias,email:'test'+i+'@example.org',plan:'plus',time:now(),
   limits:{primary_window:{limit_window_seconds:18000,reset_at:now()+(i+1)*4200,used_percent:82-i*30},
           secondary_window:{limit_window_seconds:604800,reset_at:now()+480000,used_percent:36}}
 }))
 for(let lang=0;lang<5;lang++)for(let theme=1;theme<=2;theme++){
   render({rows,active:'0',busy:[],prefs:{lang,theme}})
   const hdrBtns=[...document.querySelectorAll('header .icon-btn')].map(b=>b.getBoundingClientRect())
   if(hdrBtns.length!==4||hdrBtns.some(r=>Math.abs(r.width-26)>1||Math.abs(r.height-26)>1))throw Error('header button size mismatch')
   for(let i=0;i<3;i++){
     go(i)
     if(i===2&&q(".toggle").offsetWidth<30)throw Error("CSS missing")
     if(i===0){menu(0);if([...document.querySelectorAll(".dialog button")].some(b=>b.scrollWidth>b.clientWidth))throw Error("dialog overflow");modal()}
     if(i===1){
       const tracks=[...document.querySelectorAll('.gantt-track')].map(e=>e.getBoundingClientRect())
       if(tracks.length!==3||tracks.some(r=>Math.abs(r.left-tracks[0].left)>0.5||Math.abs(r.width-tracks[0].width)>0.5))throw Error('gantt tracks misaligned')
     }
     const onTab=getComputedStyle(q('nav button.on'))
     if(onTab.boxShadow!=='none')throw Error('tab capsule shadow present')
     for(let el of document.querySelectorAll("nav,footer,.settings .row"))if(el.scrollWidth>el.clientWidth+1)throw Error("overflow "+lang+" "+el.innerText)
     if(document.body.innerText.includes('undefined')||q('main').scrollWidth>436)
       throw Error([lang,theme,i,q('main').scrollWidth,document.body.innerText])
   }
 }
 for(const used of [true,false])for(const threshold of [10,30])for(const w of [0,1]){
   p.used=used;p.threshold=threshold
   const limit=rows[0].limits[w?'secondary_window':'primary_window']
   for(const [left,color] of [[0,'ef2929'],[15,'ef2929'],[15.1,'ed9200'],[45,'ed9200'],[45.1,'16b84c'],[100,'16b84c']]){
     limit.used_percent=100-left
     for(const h of [1,limit.limit_window_seconds-1]){
       limit.reset_at=now()+h
       if(quota(rows[0],w).split('#'+color).length!==3)throw Error('usage color '+left)
     }
   }
 }
 rows[0].alias='demo-user7'
 rows[0].limits.primary_window.used_percent=8
 rows[0].limits.primary_window.reset_at=now()+11040
 rows[0].limits.secondary_window.used_percent=61
 render({rows,active:'0',busy:[],prefs:{lang:0}})
 go(0)
 if(q('header .summary').textContent!=='当前 demo-user7 · 5h 92% · 每周 39%'||q('header .summary').offsetHeight>20)throw Error('summary '+q('header').innerText)
 if(q('.quota-head').offsetHeight>22||!q('.quota-head small').textContent.includes('重置'))throw Error('reset layout '+q('.quota-head').innerText)
 for(const lang of [0,1,2,3,4])for(const used of [false,true])for(const left of [[100,42],[42,100],[100,100],[0,42],[42,0]]){
   const {primary_window:first,secondary_window:second}=rows[0].limits
   first.used_percent=100-left[0];second.used_percent=100-left[1]
   first.reset_at=now()+17880;second.reset_at=now()+252000
   render({rows,active:'0',busy:[],prefs:{lang,used}})
   const [a,b]=document.querySelectorAll('article:first-of-type .track')
   if(a.getBoundingClientRect().top!==b.getBoundingClientRect().top)throw Error('unaligned '+[lang,used,left])
   for(const head of document.querySelectorAll('.quota-head'))if(head.scrollWidth>head.clientWidth+1)throw Error('quota overflow')
 }
 rows[0].alias='Long Account Name · Research Workspace'
 rows[0].email='long-address-for-testing-1234567890@privaterelay.appleid.com'
 for(let lang=0;lang<5;lang++){
   render({rows,active:'0',busy:[],prefs:{lang}})
   go(0)
   if(!q('header .summary')||document.querySelectorAll('.quota-info').length!==6)throw Error('missing quota')
   for(const node of document.querySelectorAll('header,header small,article,article small,.quota-info span,article .grow')){
     if(node.scrollWidth>node.clientWidth+1||node.scrollHeight>node.clientHeight+1)throw Error('clipped '+lang+' '+node.innerText)
   }
 }
 if(!newer('1.10.0','1.9.8')||newer('1.3.0','1.3.3')||newer('1.3.3','1.3.3'))throw Error('version')
 rows[0].records=[{granted_at:now()-3600,redeemed_at:now()-600}]
 rows[0].observations=[now()-7200]
 render({rows,active:'0',busy:[],prefs:{lang:0},latest:'1.4.0',version:'1.3.3'})
 if(!q('.update-dot')||document.querySelectorAll('footer .info').length!==1)throw Error('badges')
 q('footer .info').dispatchEvent(new PointerEvent('pointermove',{bubbles:true,clientX:150,clientY:300}))
 if(document.querySelectorAll('#hint strong').length!==2)throw Error('help headings')
 if(q('.dialog')||![t.btn_save_cur,t.btn_import,'auth.json'].every(x=>q('#hint').textContent.includes(x)))throw Error('shared help')
 go(1)
 if(!q('.calendar-head b + .log-reset + .card-count'))throw Error('calendar order')
 if(!q('.today-icon svg')||!q('.today-icon').dataset.tip)throw Error('today icon')
 month=1;chosen='2030-01-01';q('.today-icon').click()
 if(month||chosen)throw Error('today navigation')
 const headings=[...document.querySelectorAll('main .box > .row:first-child > b')].map(el=>el.getBoundingClientRect().top-el.closest('.box').getBoundingClientRect().top)
 if(headings.length!==3||Math.max(...headings)-Math.min(...headings)>1)throw Error('section offsets '+headings)
 if(!q('.clock-svg path')||q('.clock-svg text').textContent!=='00')throw Error('clock arcs')
 let point=q('.clock-svg .clock-point')
 point.dispatchEvent(new PointerEvent('pointermove',{bubbles:true,clientX:50,clientY:50}))
 if(!/\d\d:\d\d/.test(q('#hint').textContent))throw Error('hover')
 const entries=[]
 addCards(entries,rows[0],0)
 if(entries.length!==3||entries[1].kind!==2)throw Error('history')
 recordReset()
 toggleDays()
 const center=el=>{const r=el.getBoundingClientRect();return r.left+r.width/2}
 if(Math.abs(center(q('.stamp'))-center(q('#dayPicker')))>1||Math.abs(center(q('.dialog'))-innerWidth/2)>1)throw Error('picker alignment')
 renderDays('2028-02')
 if(q('.day-grid').querySelectorAll('button').length!==29)throw Error('leap year')
 pickDay('2028-02-29')
 if(!q('#dayPicker').hidden||!q('#when').value.startsWith('2028-02-29T'))throw Error('date selection')
 modal()
 return 'PASS'
})()
