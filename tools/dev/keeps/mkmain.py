import re,os
W='''piano 1.5 1.3
safe 0.8 0.9
gnome 0.35 0.6
rocking_horse 1.1 1.0
grandfather_clock 0.55 2.1
gramophone 0.6 0.9
sewing_machine 0.9 1.0
trophy 0.35 0.55
birdcage 0.6 1.5
jukebox 0.9 1.5
carousel_horse 1.5 1.8
ships_wheel 1.0 1.0
neon_sign 2.4 0.8
chandelier 1.6 1.2
time_clock 0.45 0.7
teapot 0.35 0.3
diving_helmet 0.5 0.6
telescope 1.2 1.5
portrait 0.9 1.1
bell_brass 0.6 0.65
bench 1.6 0.85
cat_window 1.2 1.4
phone_box 0.95 2.4
statue 1.0 2.6
bus_shelter 2.8 2.4
pigeon_loft 1.6 1.8
flower_bed 2.0 0.5
weathervane 0.8 1.3
memorial_clock 1.1 4.2
house_base 7.0 0.5
house_wall_l 0.6 2.7
house_wall_r 0.6 2.7
house_back 6.4 2.7
house_floor 6.6 0.3
house_upper_l 0.6 2.4
house_upper_r 0.6 2.4
house_roof 7.6 2.6
house_chimney 0.9 1.8
house_door 1.0 2.1
house_window 1.2 1.4
house_lamp 0.35 0.6
house_gate 1.2 1.0
house_back_upper 6.4 2.4'''.split('\n')
D='$HOME/Sites/down-by-friday/models/keeps/'
src=''.join(open(D+f).read() for f in os.listdir(D) if f.endswith('.blood') and f!='main.blood')
o='''/// The keepsakes, the things to leave standing, and the last house:  models/build.sh keeps [names]
namespace bloodshot.dbf

priv fn make(name: str) -> Option<Model> {
'''
n=[]
for l in W:
    a,w,h=l.split()
    if f'pub fn {a}()' not in src: continue
    n.append(a); o+=f'    if name == "{a}" {{ return .Some(fit({a}(), {w}, {h})) }}\n'
if 'pub fn tree_in' in src:
    o+='''    if name == "tree" { return .Some(tree_in(0u32)) }
    if name == "tree_leaves" { return .Some(tree_in(1u32)) }
    if name == "tree_wood" { return .Some(tree_in(2u32)) }
    if name == "cat_sit" { return .Some(cat_alone(.CatSit, "cat_sit", 2600u64)) }
    if name == "cat_walk" { return .Some(cat_alone(.CatWalk, "cat_walk", 2600u64)) }
'''; n+=['tree','tree_leaves','tree_wood','cat_sit','cat_walk']
o+='    .None\n}\npriv const ALL: [str; %d] = [%s]\npub fn main() -> u8 { provide { bloodshot.FilmHost } { workshop(ALL, make) } }\n'%(len(n),', '.join('"%s"'%x for x in n))
open(D+'main.blood','w').write(o); print(len(n))
