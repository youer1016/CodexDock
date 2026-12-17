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
 return 'PASS'
})()
