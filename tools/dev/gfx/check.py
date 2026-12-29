import re,subprocess,sys,os
root=os.path.dirname(os.path.abspath(__file__)); src=open(root+'/Assets/Gfx/World/Resources/DBFWorld.shader').read()
inc=root+'/Assets/Gfx/World/DBFWorld.hlsl'
def dedupe(t):
    out=[];i=0;seen=set();n=len(t);start=0;depth=0;paren=0
    rx=re.compile(r'^\s*(?:\[[^\]]*\]\s*)*((?:static|inline|precise)\s+)*[\w<>, ]+?\s+(\w+)\s*\((.*)\)\s*(?::\s*\w+\s*)?$',re.S)
    while i<n:
        c=t[i]
        if c=='{':
            if depth==0: head=t[start:i]
            depth+=1
        elif c=='}':
            depth-=1
            if depth==0:
                j=i+1
                m=rx.match(head)
                if m and 'struct' not in head and 'cbuffer' not in head:
                    args=[re.sub(r'\b(in|const|nointerpolation)\b','',a).split() for a in m.group(3).split(',') if a.strip()]
                    key=(m.group(2),tuple(' '.join(a[:-1]) if len(a)>1 else ' '.join(a) for a in args))
                    if key not in seen: seen.add(key); out.append(t[start:j])
                else:
                    out.append(t[start:j])
                start=j
        elif c==';' and depth==0: out.append(t[start:i+1]); start=i+1
        i+=1
    out.append(t[start:]); return '\n'.join(out)
passes=re.findall(r'Name "(\w+)".*?HLSLPROGRAM(.*?)ENDHLSL',src,re.S); bad=0
for name,body in passes:
    body=body.replace('#include "../DBFWorld.hlsl"','#include "Assets/Gfx/World/DBFWorld.hlsl"'); body=re.sub(r'#pragma.*','',body)
    ent='vert' if 'V vert(' in body else 'DbfVert'
    for kw in ['','DBF_BLOCK','DBF_PANEL','DBF_GLASS']:
        if name!='ForwardLit' and kw in('','DBF_GLASS'): continue
        defs='#define SHADER_API_VULKAN 1\n#define SHADER_TARGET 45\n#define INSTANCING_ON 1\n#define UNITY_INSTANCING_ENABLED_X 1\n#define _MAIN_LIGHT_SHADOWS 1\n#define _ADDITIONAL_LIGHTS 1\n#define _SCREEN_SPACE_OCCLUSION 1\n'+(f'#define {kw} 1\n' if kw else '')
        for st,e in (('vert',ent),('frag','frag')):
            f=f'{root}/t_{name}_{kw or "MODEL"}.{st}'; open(f,'w').write(defs+f'#define SHADER_STAGE_{"VERTEX" if st=="vert" else "FRAGMENT"} 1\n'+body)
            pp=subprocess.run(['cpp','-P','-w','-undef','-I'+root,f],capture_output=True,text=True).stdout
            pp=re.sub(r'(float|half|int|uint|bool|min16float)[234]?(x[234])? WaveReadLaneFirst\([^)]*\)\s*\{[^}]*\}','',pp)
            pp=re.sub(r'\bhalf([234]?(x[234])?)\b',r'float\1',pp); pp=dedupe(pp)
            seen=set(); open(f+'.hlsl','w').write(pp)
            r=subprocess.run(['glslangValidator','-D','-V','--target-env','vulkan1.1','-S',st,'-e',e,f+'.hlsl','-o',f+'.spv'],capture_output=True,text=True)
            if r.returncode: bad+=1; print(name,kw,st,'\n'.join([l for l in r.stdout.splitlines() if 'ERROR' in l][:5]))
print('bad',bad)
