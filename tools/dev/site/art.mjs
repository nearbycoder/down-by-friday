// Draws the wallpapers, the three collapse pictures, the favicon and ball. node art.mjs
import fs from 'fs'; const O='site/img/', w=(f,s)=>fs.writeFileSync(O+f,s.replace(/\n\s*/g,''));
const C={cream:'#F3E9D2',yel:'#E8B021',red:'#A33B24',ink:'#1E2322',teal:'#2F5D62'};
let seed=7; const R=()=>(seed=(seed*16807)%2147483647)/2147483647, f=n=>+n.toFixed(1);
// wallpapers
const goose=(x,y,s,fl)=>`<g transform="translate(${x} ${y}) scale(${fl?-s:s} ${s})"><path d="M-22 6c2-12 16-16 28-12 6-6 6-16 6-24 0-8 5-12 10-11 5 1 7 5 6 8l8 4-9 2c-3 12-1 22-6 32-5 9-14 12-24 12-10 0-18-4-19-11z" fill="#fff8e6"/><path d="M-20 5c6-6 16-8 24-4-4 6-14 9-24 4z" fill="#dcd6bf"/><path d="M27-34l9 5-9 2z" fill="#D98A3A"/><path d="M2 16v9M9 16v9" stroke="#D98A3A" stroke-width="2.4"/></g>`;
const star=(x,y,r,c)=>`<path d="M${x} ${y-r}l${f(r*.28)} ${f(r*.72)} ${f(r*.72)} ${f(r*.28)}-${f(r*.72)} ${f(r*.28)}-${f(r*.28)} ${f(r*.72)}-${f(r*.28)}-${f(r*.72)}-${f(r*.72)}-${f(r*.28)} ${f(r*.72)}-${f(r*.28)}z" fill="${c}"/>`;
w('wp-nursery.svg',`<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 220 220"><rect width="220" height="220" fill="#8FB1A7"/><path d="M0 0h110v110H0zM110 110h110v110H110z" fill="#97B8AD"/>${goose(55,60,1,0)}${goose(165,170,1,1)}${star(165,55,11,'#F0D48A')}${star(55,165,11,'#F0D48A')}${star(110,110,5,'#E9E2C8')}${star(0,0,5,'#E9E2C8')}${star(220,0,5,'#E9E2C8')}${star(0,220,5,'#E9E2C8')}${star(220,220,5,'#E9E2C8')}</svg>`);
const dam=`<path d="M0-78c12 16 34 26 34 50 0 14-10 22-20 22 8-6 8-20-2-24 4 16-6 22-12 30-6-8-16-14-12-30-10 4-10 18-2 24-10 0-20-8-20-22 0-24 22-34 34-50z"/><path d="M0-2c10 10 26 10 30 26-10-2-18 0-22 10 0 12-4 22-8 32-4-10-8-20-8-32-4-10-12-12-22-10 4-16 20-16 30-26z"/><circle cy="-34" r="5" fill="#2F5D62"/><path d="M-48 4c6 2 10 8 10 16-8-2-12-8-10-16zM48 4c-6 2-10 8-10 16 8-2 12-8 10-16z"/>`;
w('wp-damask.svg',`<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 160 200"><rect width="160" height="200" fill="#2F5D62"/><g fill="#3C6D70"><g transform="translate(80 100)">${dam}</g>${[[0,0],[160,0],[0,200],[160,200]].map(p=>`<g transform="translate(${p})">${dam}</g>`).join('')}</g></svg>`);
const fl=(x,y,s,c,r)=>`<g transform="translate(${x} ${y}) rotate(${r}) scale(${s})">${[0,72,144,216,288].map(a=>`<path transform="rotate(${a})" d="M0-4c-10-6-12-20 0-26 12 6 10 20 0 26z" fill="${c}"/>`).join('')}<circle r="6" fill="#8E3A20"/><circle r="3" fill="#F2C96B"/></g>`, lf=(x,y,r,s=1)=>`<path transform="translate(${x} ${y}) rotate(${r}) scale(${s})" d="M0 0c12-10 26-8 36 0-10 8-24 10-36 0z" fill="#8C9A62"/>`;
w('wp-floral.svg',`<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 240 240"><rect width="240" height="240" fill="#EBD9B4"/><g fill="none" stroke="#A9AE78" stroke-width="3"><path d="M60 240c0-60 60-60 60-120S180 60 180 0M180 240c0-40-50-60-50-90M60 0c0 40 50 60 50 90"/></g>${lf(66,196,-30)}${lf(116,150,200)}${lf(122,92,-25)}${lf(176,48,205)}${lf(72,44,30)}${lf(172,200,215)}${lf(148,176,-60,.8)}${lf(92,64,120,.8)}${fl(60,120,1,'#D7744A',10)}${fl(180,120,1,'#D7744A',46)}${fl(120,28,.8,'#E09A55',0)}${fl(120,212,.8,'#E09A55',30)}${fl(12,30,.55,'#C95F42',20)}${fl(228,206,.55,'#C95F42',0)}</svg>`);
const ring=(x,y,k)=>`<g transform="translate(${x} ${y}) scale(${k})"><rect x="-52" y="-52" width="104" height="104" rx="40" fill="#C9772B"/><rect x="-41" y="-41" width="82" height="82" rx="32" fill="#7A3A1C"/><rect x="-29" y="-29" width="58" height="58" rx="24" fill="#E2A23B"/><rect x="-16" y="-16" width="32" height="32" rx="14" fill="#8F4520"/></g>`;
w('wp-ogee.svg',`<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 224 224"><rect width="224" height="224" fill="#9A5423"/>${ring(56,56,1)}${ring(168,56,1)}${ring(56,168,1)}${ring(168,168,1)}<g fill="#5E2B16">${[0,112,224].flatMap(a=>[0,112,224].map(b=>`<circle cx="${a}" cy="${b}" r="7"/>`)).join('')}</g></svg>`);
w('wp-stripe.svg',`<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 120 120"><rect width="120" height="120" fill="#C9A567"/><path d="M0 0h34v120H0zM60 0h34v120H60z" fill="#BE9858"/><path d="M46.500 0v120M106.500 0v120" stroke="#8E4A2C" stroke-width="2"/><path d="M41 0v120M52 0v120M101 0v120M112 0v120" stroke="#E4CF9C" stroke-width="1.500"/><g fill="#8E4A2C"><circle cx="17" cy="30" r="3.500"/><circle cx="17" cy="90" r="3.500"/><circle cx="77" cy="60" r="3.500"/><circle cx="77" cy="0" r="3.500"/><circle cx="77" cy="120" r="3.500"/></g></svg>`);
// the ball
const ball=(c)=>`<defs><radialGradient id="b" cx=".34" cy=".3" r=".8"><stop offset="0" stop-color="#8b9390"/><stop offset=".25" stop-color="#4b5452"/><stop offset=".7" stop-color="#1e2322"/><stop offset="1" stop-color="#0d1010"/></radialGradient></defs>`;
w('favicon.svg',`<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 64 64">${ball()}<rect width="64" height="64" rx="12" fill="${C.yel}"/><path d="M0 0h12l22 24-6 5L0 8z" fill="${C.red}" opacity="0"/><g fill="none" stroke="#1E2322" stroke-width="4"><ellipse cx="32" cy="3" rx="4" ry="6"/><path d="M32 7v10"/></g><rect x="26" y="14" width="12" height="8" rx="2" fill="#1E2322"/><circle cx="32" cy="39" r="20" fill="url(#b)"/><path d="M17 31a18 18 0 0 1 12-10" stroke="#F3E9D2" stroke-width="2.500" fill="none" stroke-linecap="round" opacity=".7"/></svg>`);
// three pictures of a collapse. A house in section: bricks, joists, a piano, a bath.
const P={paper:'#F6EEDB',line:'#1E2322',brick:'#B5674A',b2:'#A65A40',b3:'#C27A58',tim:'#C99B5E',load:'#2F5D62',hot:'#C8321A'};
function house(stage){ seed=11; const g=[],q=(x,y,ww,hh,fill,rot=0,sw=1.4,ex='')=>g.push(`<rect x="${f(-ww/2)}" y="${f(-hh/2)}" width="${f(ww)}" height="${f(hh)}" transform="translate(${f(x)} ${f(y)})${rot?` rotate(${f(rot)})`:''}" fill="${fill}" stroke="${P.line}" stroke-width="${sw}" ${ex}/>`);
 const G=430,top=[],bk=()=>[P.brick,P.b2,P.b3][Math.floor(R()*3)];
 const wall=(x,y0,n,skip=()=>0,hot=0)=>{for(let i=0;i<n;i++){const y=y0-9-i*18;const c=bk();if(skip(i))continue;const off=(i%2)*0;if(i%2){q(x-10,y,19,17,c);q(x+10,y,19,17,bk())}else q(x,y,39,17,c)}};
 const paper=(x,y,ww,hh,c,d)=>g.push(`<rect x="${x}" y="${y}" width="${ww}" height="${hh}" fill="${c}"/>${d}`);
 const W0=150,W1=330,W2=510;
 const stripes=(x,y,ww,hh,c)=>{let s='';for(let i=x+10;i<x+ww;i+=20)s+=`M${i} ${y}v${hh}`;return `<path d="${s}" stroke="${c}" stroke-width="5"/>`};
 const dots=(x,y,ww,hh,c)=>{let s='';for(let j=y+14,k=0;j<y+hh;j+=22,k++)for(let i=x+(k%2?22:10);i<x+ww;i+=24)s+=`<circle cx="${i}" cy="${j}" r="4" fill="${c}"/>`;return s};
 const piano=(x,y,r=0)=>g.push(`<g transform="translate(${x} ${y}) rotate(${r})" stroke="${P.line}" stroke-width="1.500"><rect x="-34" y="-46" width="68" height="46" fill="#6B3A22"/><rect x="-37" y="-24" width="74" height="8" fill="#F6EEDB"/><path d="M-28-24v5M-20-24v5M-12-24v5M-4-24v5M4-24v5M12-24v5M20-24v5M28-24v5" stroke-width="3"/><rect x="-26" y="-41" width="52" height="11" fill="#84502F"/></g>`);
 const bath=(x,y,r=0)=>g.push(`<g transform="translate(${x} ${y}) rotate(${r})" stroke="${P.line}" stroke-width="1.600"><path d="M-34-30h68c0 16-6 25-14 25h-40c-8 0-14-9-14-25z" fill="#fff"/><path d="M-22-5l-4 5M22-5l4 5M-28-30v-10h8" fill="none"/></g>`);
 const lamp=(x,y)=>g.push(`<path d="M${x} ${y}v18" stroke="${P.line}"/><path d="M${x-12} ${y+30}l6-12h12l6 12z" fill="${C.yel}" stroke="${P.line}"/>`);
 const roof=(dx,dy,r)=>g.push(`<g transform="translate(${330+dx} ${106+dy}) rotate(${r})"><path d="M-212 0L0-84 212 0z" fill="#5C6B6E" stroke="${P.line}" stroke-width="2"/><path d="M-178-6L0-76 178-6M-60-6L0-76 60-6" fill="none" stroke="${P.tim}" stroke-width="6"/><path d="M-212 0H212" stroke="${P.tim}" stroke-width="9"/></g><path d="" />`);
 const arrow=(x,y0,y1,k,c)=>g.push(`<path d="M${x} ${y0}V${y1-10}" stroke="${c}" stroke-width="${k}" fill="none"/><path d="M${x-6-k} ${y1-12}h${12+2*k}L${x} ${y1+3}z" fill="${c}"/>`);
 const sky=`<rect width="660" height="495" fill="${P.paper}"/><path d="M0 ${G}H660" stroke="${P.line}" stroke-width="3"/><path d="${Array.from({length:44},(_,i)=>`M${i*15+8} ${G}l-10 14`).join('')}" stroke="${P.line}" stroke-width="1"/>`;
 if(stage<3){
  const gone=stage===2;
  paper(170,115,140,144,'#8FB1A7',dots(170,115,140,144,'#A9C5BA')); paper(350,115,140,144,'#E6C9A0',stripes(350,115,140,144,'#D9B480'));
  paper(170,277,140,153,'#C98B62',stripes(170,277,140,153,'#BE7D54')); if(!gone)paper(350,277,140,153,'#A9B79A',dots(350,277,140,153,'#BCC7AC')); else g.push(`<path d="M350 277h140l-14 22 8 26-20 30 6 24-26 20 4 31H350z" fill="#A9B79A"/>`);
  wall(W0,430,9);wall(W1,430,9);wall(W2,430,9,i=>gone&&i<6+0);
  q(330,268,400,18,P.tim); for(let i=0;i<12;i++)g.push(`<path d="M${150+i*33} 260v16" stroke="#8D6534" stroke-width="2"/>`);
  wall(W0,259,8);wall(W1,259,8);wall(W2,259,8);
  roof(0,8,0); q(236,58,34,76,P.brick); q(236,18,42,8,'#8d8d84');
  lamp(236,115);lamp(420,115);lamp(236,277);
  bath(236,259);piano(418,259);
  g.push(`<g stroke="${P.line}" stroke-width="1.500"><rect x="196" y="392" width="76" height="38" rx="8" fill="${C.teal}"/><rect x="190" y="402" width="16" height="28" rx="5" fill="#3b7075"/><rect x="262" y="402" width="16" height="28" rx="5" fill="#3b7075"/></g>`);
  if(!gone){arrow(W0,130,424,5,P.load);arrow(W1,130,424,7,P.load);arrow(W2,130,424,5,P.load)}
  else{arrow(W0,130,424,5,P.load);arrow(W1,130,424,14,P.hot);
   g.push(`<path d="M${W2} 130V250C${W2} 292 440 290 372 300" fill="none" stroke="${P.hot}" stroke-width="7"/><path d="M378 286l-26 18 30 14z" fill="${P.hot}"/>`);
   g.push(`<g stroke="${P.hot}" stroke-width="3" fill="none"><path d="M352 262l10 6-8 6 10 6M344 250l-8-8M366 250l6-9M330 252v-12"/></g>`);
   for(let i=0;i<15;i++)q(520+R()*110,G-9-R()*R()*46,38,17,bk(),R()*180);
   g.push(`<g><path d="M612 40L590 296" stroke="${P.line}" stroke-width="5" stroke-dasharray="9 4"/><circle cx="588" cy="322" r="31" fill="#2a302f" stroke="${P.line}" stroke-width="2"/><path d="M566 312a24 24 0 0 1 16-14" stroke="#F3E9D2" stroke-width="3" fill="none"/></g>`)}
 } else {
  g.push(`<g fill="#CDB68C">${[[120,392,46],[190,372,54],[270,356,66],[360,340,74],[452,352,70],[540,376,56],[606,398,38],[320,300,46],[430,296,44],[230,318,34]].map(([x,y,r])=>`<circle cx="${x}" cy="${y}" r="${r}" opacity=".55"/>`).join('')}</g>`);
  const pile=x=>Math.max(0,112*Math.exp(-(((x-360)/150)**2)));
  for(let i=0;i<170;i++){const x=110+R()*480,p=pile(x);if(p<8&&R()>.35)continue;const y=G-8-R()*p;const r=(R()-.5)*(p>40?150:60);const t=R();if(t<.12)q(x,y,86,11,P.tim,r*.5);else if(t<.2)q(x,y,44,30,['#8FB1A7','#E6C9A0','#C98B62'][Math.floor(R()*3)],r);else q(x,y,R()>.4?38:19,17,bk(),r)}
  wall(W0,430,4,i=>i>2);
  roof(52,214,13); piano(230,312,-24); bath(470,330,150);
  g.push(`<g font-family="Halloran Stencil,Impact,sans-serif"><path d="M330 92l-10 26M392 84l4 26M452 104l16 22" stroke="${P.line}" stroke-width="2.500"/></g>`);
  for(let i=0;i<9;i++)q(150+R()*360,150+R()*90,R()>.5?38:19,17,bk(),R()*180);
 }
 return `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 660 495">${sky}${g.join('')}</svg>`}
for(const i of [1,2,3])w(`fall-${i}.svg`,house(i));
