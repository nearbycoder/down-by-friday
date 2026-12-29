import fs from 'fs';import {spawnSync} from 'child_process';
const D='$HOME/Sites/down-by-friday/game/Assets/Gfx/Place/';const only=process.argv[2];
for(const f of fs.readdirSync(D+'Resources').filter(x=>x.endsWith('.shader')&&(!only||x.includes(only)))){
 const t=fs.readFileSync(D+'Resources/'+f,'utf8');const inc=[...t.matchAll(/HLSLINCLUDE([\s\S]*?)ENDHLSL/g)].map(m=>m[1]).join('\n');const ps=[...t.matchAll(/HLSLPROGRAM([\s\S]*?)ENDHLSL/g)].map(m=>m[1]);
 ps.forEach((p,i)=>{let src=(inc+'\n'+p).replace(/"\.\.\/Shaders/g,'"Assets/Gfx/Place/Shaders').replace(/^\s*#pragma.*$/gm,'');
  const v=(inc+p).match(/#pragma vertex (\w+)/)[1],fr=(inc+p).match(/#pragma fragment (\w+)/)[1];
  for(const [st,e] of [['vert',v],['frag',fr]]){const n=`sh_${f}_${i}.${st}.hlsl`;let sr=src.replace(/#include "Assets\/Gfx\/Place\/Shaders\/Air.hlsl"/g,()=>fs.readFileSync(D+'Shaders/Air.hlsl','utf8')).replace(/#include "Packages[^\n]*/g,'');sr=(f.includes('Air')?'#define BLITV\n':'')+fs.readFileSync('stub/stub.hlsl','utf8')+sr;const defs=['SHADER_API_D3D11=1','INTRINSIC_WAVEREADFIRSTLANE=1','UNITY_VERSION=70000000','SHADER_TARGET=35','_MAIN_LIGHT_SHADOWS_CASCADE=1','DBF_SHAFTS=1',st=='vert'?'SHADER_STAGE_VERTEX=1':'SHADER_STAGE_FRAGMENT=1',...(process.argv[3]?['INSTANCING_ON=1','UNITY_INSTANCING_ENABLED=1']:[])];
   fs.writeFileSync(n,defs.map(d=>'#define '+d.replace('=',' ')).join('\n')+'\n'+sr);
   const r=spawnSync('glslangValidator',['-D','-V','--auto-map-bindings','--auto-map-locations','-S',st,'-e',e,'-Iinc','-o','/dev/null',n],{encoding:'utf8'});const er=(r.stdout+r.stderr).split('\n').filter(l=>/ERROR/.test(l)).slice(0,6);console.log(r.status===0?'ok  ':'FAIL',f,i,st);er.forEach(l=>console.log('   ',l.slice(0,300)));}
 });}
