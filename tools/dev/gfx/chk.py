import re,subprocess,os,sys
root=os.path.dirname(os.path.abspath(__file__)); src=open(root+'/Assets/Gfx/World/Resources/DBFWorld.shader').read(); passes=re.findall(r'Name "(\w+)".*?HLSLPROGRAM(.*?)ENDHLSL',src,re.S); jobs=[]
only=sys.argv[1:] 
for name,body in passes:
    body=re.sub(r'#pragma.*','',body.replace('#include "../DBFWorld.hlsl"','#include "Assets/Gfx/World/DBFWorld.hlsl"')); ent='vert' if 'V vert(' in body else 'DbfVert'
    for kw in ['','DBF_BLOCK','DBF_PANEL','DBF_GLASS']:
        if name in('DepthOnly','DepthNormals') or name!='ForwardLit' and kw in('','DBF_GLASS'): continue
        for st,e,t in (('vert',ent,'vs_6_0'),('frag','frag','ps_6_0')):
            f=f'{root}/t_{name}_{kw or "MODEL"}.{st}'; open(f,'w').write('#define SHADER_API_VULKAN 1\n#define SHADER_TARGET 45\n#define UNITY_COMPILER_DXC 1\n#define _MAIN_LIGHT_SHADOWS 1\n#define _ADDITIONAL_LIGHTS 1\n#define _SCREEN_SPACE_OCCLUSION 1\n'+(f'#define {kw} 1\n' if kw else '')+f'#define SHADER_STAGE_{"VERTEX" if st=="vert" else "FRAGMENT"} 1\n'+body)
            pp=subprocess.run(['cpp','-w','-undef','-I'+root,f],capture_output=True,text=True).stdout; pp=re.sub(r'^# (\d+) "([^"]*)".*$',r'#line \1 "\2"',pp,flags=re.M); open(f+'.hlsl','w').write(pp); jobs+=[f+'.hlsl',t,e]
r=subprocess.run([os.path.expanduser('~/Unity/Hub/Editor/7000.0.0b2/Editor/Data/DotNetSdk/dotnet'),root+'/../dxc/out/dxc.dll',os.path.expanduser('~/Unity/Hub/Editor/7000.0.0b2/Editor/Data/Tools/libdxcompiler.so')]+jobs,capture_output=True,text=True); print(r.stdout[-6000:],r.stderr[-1500:])
