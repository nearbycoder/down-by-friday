const port=process.argv[2];const T=Date.now(),L=(...a)=>console.log(((Date.now()-T)/1000).toFixed(1),...a);
const l=await(await fetch(`http://127.0.0.1:${port}/json`)).json();L('tabs',l.map(t=>t.type+' '+t.url).join(' | '));
const t=await(await fetch(`http://127.0.0.1:${port}/json/new?${encodeURIComponent('file://'+process.cwd()+'/site/index.html')}`,{method:'PUT'})).json();const ws=new WebSocket(t.webSocketDebuggerUrl);await new Promise(r=>ws.onopen=r);L('open');let id=0,w=new Map();ws.onmessage=m=>{const d=JSON.parse(m.data);w.get(d.id)?.(d.result??d.error)};const s=(m,p={})=>new Promise(r=>{w.set(++id,r);ws.send(JSON.stringify({id,method:m,params:p}))});
const ev=async e=>(await s('Runtime.evaluate',{expression:e,awaitPromise:true,returnByValue:true})).result?.value;
L('eval',await ev('1+1'));L('height',await ev('document.documentElement.scrollHeight'));L('raf',await ev('new Promise(r=>requestAnimationFrame(()=>requestAnimationFrame(()=>r(1))))'));
const r=await s('Page.captureScreenshot',{format:'jpeg'});L('shot',r.data?.length);ws.close();await fetch(`http://127.0.0.1:${port}/json/close/${t.id}`);process.exit();
