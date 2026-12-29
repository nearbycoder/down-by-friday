// Bakes the site's brick sheet, grain and plaster with plain arithmetic. node tex.mjs, then magick makes webp.
import fs from 'fs'; import { execFileSync as x } from 'child_process';
const out='site/img/', tmp='scratch/site/';
const h=(x,y,s)=>{let n=Math.imul(x*374761393+y*668265263+s*2147483647|0,1274126177);n^=n>>>13;n=Math.imul(n,1103515245);n^=n>>>16;return (n>>>0)/4294967295};
const sm=t=>t*t*(3-2*t), md=(a,b)=>((a%b)+b)%b;
const vn=(x,y,px,py,s)=>{const X=Math.floor(x),Y=Math.floor(y),u=sm(x-X),v=sm(y-Y),g=(i,j)=>h(md(i,px),md(j,py),s);return (g(X,Y)*(1-u)+g(X+1,Y)*u)*(1-v)+(g(X,Y+1)*(1-u)+g(X+1,Y+1)*u)*v};
const fbm=(x,y,px,py,s,o=5)=>{let a=.5,r=0,n=0;for(let i=0;i<o;i++){r+=a*vn(x,y,px,py,s+i*17);n+=a;x*=2;y*=2;px*=2;py*=2;a*=.55}return r/n};
const ppm=(f,w,hh,fn)=>{const b=Buffer.alloc(w*hh*3);let i=0;for(let y=0;y<hh;y++)for(let X=0;X<w;X++){const c=fn(X,y);b[i++]=Math.max(0,Math.min(255,c[0]));b[i++]=Math.max(0,Math.min(255,c[1]));b[i++]=Math.max(0,Math.min(255,c[2]))}fs.writeFileSync(tmp+f+'.ppm',Buffer.concat([Buffer.from(`P6 ${w} ${hh} 255\n`),b]))};
// bricks: 8 across, 6 courses, 132 x 44 each (drawn at half size)
const BW=132,BH=44,NX=8,NY=6,W=BW*NX,H=BH*NY;
const pal=[[150,74,54],[160,84,62],[141,68,52],[128,62,52],[168,98,72],[116,56,48],[154,82,66],[146,76,52]];
const info=(X,Y)=>{const r=Math.floor(Y/BH),off=(r%2)*BW/2,xx=md(X-off,W),c=Math.floor(xx/BW);return{r,c,u:xx-c*BW,v:Y-r*BH,id:c+r*NX}};
const height=(X,Y)=>{X=md(X,W);Y=md(Y,H);const b=info(X,Y),n=fbm(X/16,Y/16,W/16,H/16,3),e=(n-.5)*7,m=5,dx=Math.min(b.u,BW-b.u)+e*.6,dy=Math.min(b.v,BH-b.v)+e*.5,d=Math.min(dx,dy);
 let k=sm(Math.max(0,Math.min(1,(d-m+1.5)/4)));const g=fbm(X/6,Y/6,W/6,H/6,9,4),chip=h(b.id,3,7)>.55&&Math.hypot(b.u-(h(b.id,1,1)*BW),b.v-(h(b.id,2,1)>.5?6:BH-6))<6+9*h(b.id,4,4)+e?0.82:1;
 return k*chip*(6+g*3.2)+g*1.2};
ppm('brick',W,H,(X,Y)=>{const b=info(X,Y),h0=height(X,Y),nx=(height(X-1,Y)-height(X+1,Y))*.5,ny=(height(X,Y-1)-height(X,Y+1))*.5;const L=1/Math.hypot(nx,ny,1.6);let l=(-nx*.62+-ny*.72+1.6*.62)*L*-1; l=((nx*-.55)+(ny*-.7)+1.6*.75)*L;
 const lit=.62+.5*Math.max(0,l);const isB=h0>3.2;const n=fbm(X/22,Y/22,W/22,H/22,40),s=fbm(X/5,Y/5,W/5,H/5,60,3);let c;
 if(isB){const p=pal[Math.floor(h(b.id,5,5)*pal.length)],t=.8+.42*n;c=[p[0]*t,p[1]*t,p[2]*t];const soot=Math.max(0,n-.55)*1.5;c=c.map((v,i)=>v*(1-soot*.55)+[214,170,120][i]*Math.max(0,s-.66)*.9)}else{const t=.7+.4*s;c=[212*t,196*t,164*t]}
 const ao=Math.min(1,.62+h0*.055);return c.map(v=>v*lit*ao*1.12)});
// paper grain, neutral grey, tiles at 256
ppm('grain',256,256,(X,Y)=>{const n=fbm(X/8,Y/8,32,32,5,4),f=h(X,Y,8);const v=128+(n-.5)*70+(f-.5)*34;return[v,v,v]});
// damp and old plaster, 512
ppm('plaster',512,512,(X,Y)=>{const n=fbm(X/64,Y/64,8,8,15,6),m=fbm(X/18+n*3,Y/18,512/18|0,512/18|0,25,4);const v=128+(n-.5)*120+(m-.5)*40;return[v,v,v]});
for(const [f,q] of [['brick',80],['grain',60],['plaster',55]]) x('magick',[tmp+f+'.ppm','-quality',String(q),out+f+'.webp']);
