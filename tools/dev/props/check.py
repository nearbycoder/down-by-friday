import re,sys,os
sys.path.insert(0,os.path.dirname(__file__)); from bsm import read
S=open('$HOME/Sites/down-by-friday/game/Assets/Sim/Contract.cs').read()
box={n:(float(w),float(h)) for n,w,h in re.findall(r'new Def\("(\w+)", ([\d.]+)f, ([\d.]+)f',S)[:28]}
box.update(window_sash=(1,1.3),window_city=(1.4,1.7),door_house=(.95,2.05),door_shop=(.95,2.05),radiator=(1,.6),picture_frame=(.6,.45),wall_lamp=(.25,.35),pendant_lamp=(.45,.6),sconce=(.22,.42),stair_flight=(2.4,2.7),fireplace=(1.3,1.1),kitchen_shelf=(1.2,.7),chimney_pot=(.35,.7),chimney_pot_b=(.35,.7),gutter=(1,.15),downpipe=(.14,1),antenna_tv=(.9,1.2),dormer=(1.5,1.4),balcony_rail=(1.2,1),string_bulbs=(3,.45),awning_shop=(2,.9),sign_shop=(2.4,.6))
R='$HOME/Sites/down-by-friday/models/out/'
for n,(w,h) in box.items():
    if not os.path.exists(R+n+'.bsm'): print(n,'MISSING'); continue
    ps=read(R+n+'.bsm'); P=[v for q in ps for v in q[2]]
    lo=[min(v[k] for v in P) for k in range(3)]; hi=[max(v[k] for v in P) for k in range(3)]; T=sum(len(q[3])//3 for q in ps)
    d=[lo[0]+w/2,hi[0]-w/2,lo[1]+h/2,hi[1]-h/2]; f=''
    if any(abs(x)>0.012 for x in d): f+='  BOX off L%+.3f R%+.3f B%+.3f T%+.3f'%tuple(d)
    if T>2600: f+='  HEAVY '+' '.join('%s:%d'%(q[1],len(q[3])//3) for q in sorted(ps,key=lambda q:-len(q[3]))[:4])
    if any(x!=x or abs(x)>20 for v in P for x in v[:6]): f+='  NAN'
    print('%-16s %5d tris %2d parts z %.2f..%.2f%s'%(n,T,len(ps),lo[2],hi[2],f))
