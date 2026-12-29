import {chrome} from './chrome.mjs'; import fs from 'fs'; const C=await chrome({width:1920,height:1080}); const o='scratch/site/ph/'; fs.mkdirSync(o+'f',{recursive:true});
await C.send('Page.navigate',{url:'file://'+process.cwd()+'/scratch/site/ph.html'}); await new Promise(r=>setTimeout(r,500));
const s=async(n,a)=>{await C.js(`draw(${a})`);await C.shot(o+n)};
for(let t=0;t<6;t++)await s(`town-${t}.png`,`${t},.12`); await s('hero.png','1,.12'); await s('off.png','1,.12,1');
for(let i=0;i<48;i++)await s(`f/${String(i).padStart(3,'0')}.jpg`,`1,${(-.35+.5*Math.sin(i/48*6.283)).toFixed(3)}`); await C.close();
