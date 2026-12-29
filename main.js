// Down by Friday, the website. No libraries. Three parts: a small brick yard, the ball, and the ordinary page bits.
(() => {
'use strict';
const $ = (s, e = document) => e.querySelector(s), $$ = (s, e = document) => [...e.querySelectorAll(s)];
const calm = matchMedia('(prefers-reduced-motion: reduce)'), clamp = (v, a, b) => v < a ? a : v > b ? b : v, rnd = (a, b) => a + Math.random() * (b - a);

/* ---------- the ordinary bits ---------- */
// Hero film: only after the page is drawn, never if you asked for less movement.
const film = $('#herofilm'), hold = $('#heropause');
let filmWanted = !calm.matches && !navigator.connection?.saveData;
const showHold = () => { hold.textContent = film.paused ? 'Play the film' : 'Pause the film'; hold.setAttribute('aria-pressed', String(film.paused)); };
function startFilm() { if (!film.src) film.src = film.dataset.src; film.play().then(() => film.classList.add('on')).catch(() => {}); }
hold.hidden = false; showHold();
hold.onclick = () => { filmWanted = film.paused; film.paused ? startFilm() : film.pause(); };
film.onplay = film.onpause = showHold;
if (filmWanted) (window.requestIdleCallback ?? setTimeout)(startFilm);
new IntersectionObserver(([e]) => { if (e.isIntersecting) { if (filmWanted) startFilm(); } else if (!film.paused) film.pause(); }, { threshold: .05 }).observe($('#roof'));

const trailer = $('#trailer'), go = $('#playtrailer');
go.hidden = false; trailer.controls = false;
go.onclick = () => { trailer.controls = true; trailer.play(); trailer.focus(); };
trailer.onplay = () => { go.hidden = true; trailer.controls = true; };

// Which copy is yours
const ua = navigator.userAgent, pf = navigator.userAgentData?.platform || navigator.platform || '';
const os = /android/i.test(ua) ? 'android' : /iphone|ipad|ipod/i.test(ua) || (/mac/i.test(pf) && navigator.maxTouchPoints > 1) ? '' : /mac/i.test(pf) ? 'mac' : /win/i.test(pf) ? 'windows' : /linux/i.test(pf) ? 'linux' : '';
const li = os && $(`.dockets [data-os=${os}]`);
if (li) { li.classList.add('mine'); li.parentNode.prepend(li); const s = document.createElement('p'); s.className = 'stamp'; s.textContent = 'Yours'; $('article', li).append(s); $('#mine').textContent = 'Or take the ' + $('h3', li).textContent + ' copy home'; }
fetch('media/sizes.json').then(r => r.json()).then(j => {
  for (const e of $$('[data-version]')) e.textContent = j.version;
  for (const e of $$('[data-size]')) { const b = j.bytes?.[e.dataset.size]; e.textContent = b ? (b / 1e6 < 10 ? (b / 1e6).toFixed(1) : Math.round(b / 1e6)) + ' MB' : 'see release page'; }
  if (j.base) for (const a of $$('[data-file]')) if (j.files?.[a.dataset.file]) a.href = j.base + j.files[a.dataset.file];
}).catch(() => {});

/* ---------- the fuse box ---------- */
const FUSES = [
  ['Procedural noise', 'Soot, damp and wear. Without it every brick is the same brick.'],
  ['Normal mapping', 'Mortar joints and cracks that catch the light, on walls that are really flat.'],
  ['Roughness map', 'Wet slate shines, dry slate does not, and one roof can be both.'],
  ['Ambient occlusion', 'The dark in the corners. It is what makes a piano look heavy.'],
  ['Soft shadows', 'Late sun through a hole you made. Sharp close to, softer further off.'],
  ['Light through things', 'Curtains and lampshades glow because the lamp is behind them.'],
  ['Reflections', 'The whole street again, upside down in a puddle.'],
  ['Water caustics', 'Burst a water main and the light starts to crawl over the wall.'],
  ['Rim light', 'A thin edge of sun round the ball, so you never lose it against the dust.'],
  ['Volumetric fog', 'Dust you can see light in. You will be making a good deal of it.'],
  ['Bloom', 'Lamps spill a little past their own edges. Only the lamps.'],
  ['Film tone', 'The same curve that film stock had. The sky keeps its colour when the sun is in it.']];
const screen = $('#labscreen'), box = $('#labbox');
if (screen) {
  screen.innerHTML = '<img class="off" alt="" width="1280" height="720" loading="lazy"><img class="on" alt="" width="1280" height="720" loading="lazy"><input type="range" min="0" max="100" value="50" step="1"><div class="bar"></div><span class="tag l">Off</span><span class="tag r">On</span>';
  const [a, b] = $$('img', screen), r = $('input', screen);
  for (const [i, f] of FUSES.entries()) { const l = document.createElement('label'); l.className = 'fuse'; l.innerHTML = `<input type="radio" name="fuse" value="${i + 1}"><i></i><span>${f[0]}</span>`; box.append(l); }
  const says = document.createElement('p'); says.className = 'says'; says.setAttribute('aria-live', 'polite'); box.append(says);
  const set = () => { screen.style.setProperty('--p', r.value + '%'); r.setAttribute('aria-valuetext', `${100 - r.value} per cent of the picture has it on`); };
  const pick = n => { const f = FUSES[n - 1]; a.src = `media/lab-${n}-off.jpg`; b.src = `media/lab-${n}-on.jpg`; a.alt = `${f[0]} off`; b.alt = `${f[0]} on, the same view`; says.textContent = f[1]; r.setAttribute('aria-label', `Compare ${f[0].toLowerCase()} off and on`); };
  r.oninput = set; box.onchange = e => pick(+e.target.value); set();
  $('input[value="7"]', box).checked = true; pick(7);
}

/* ---------- bricks ---------- */
const BW = 66, BH = 22, ROWS = 4, TOP = 12, FOOT = 10, SLAB = 110, PILE = 90, G = 2300, dpr = Math.min(2, devicePixelRatio || 1);
const cv = (w, h) => { const c = document.createElement('canvas'); c.width = w; c.height = h; return c; };
const sprites = [];                       // 8 x 6 bricks cut out of the same picture the stylesheet uses
function cut(img) { for (let r = 0; r < 6; r++) for (let c = 0; c < 8; c++) { const s = cv(132, 44), g = s.getContext('2d'), x = c * 132 + (r % 2 ? 66 : 0); g.drawImage(img, -x, -r * 44); if (x + 132 > 1056) g.drawImage(img, 1056 - x, -r * 44); sprites[r * 8 + c] = s; } }

class Slab {
  constructor(el) { this.el = el; this.c = cv(1, 1); this.g = this.c.getContext('2d'); el.prepend(this.c); this.rubble = []; this.gone = new Set(); this.size(); }
  size() { const r = this.el.getBoundingClientRect(); this.w = r.width; this.y = r.top + scrollY; const W = Math.round(this.w * dpr), H = (SLAB + PILE) * dpr; if (this.c.width !== W || this.c.height !== H) { this.c.width = W; this.c.height = H; this.c.style.height = SLAB + PILE + 'px'; this.n = Math.ceil(this.w / BW) + 1; this.pile = new Float32Array(Math.ceil(this.w / 11) + 2); for (const b of this.rubble) this.heap(b); this.dirty = true; } }
  x(r, c) { return c * BW - (r % 2 ? BW / 2 : 0); }
  has(r, c) { return c >= 0 && c < this.n && !this.gone.has(r * 1000 + c); }
  heap(b) { const i = Math.round(b.x / 11); for (let k = -2; k <= 2; k++) if (this.pile[i + k] !== undefined) this.pile[i + k] = Math.max(this.pile[i + k], -b.y + 7); }
  holeAt(x) { const c = Math.floor(x / BW); return !this.has(0, c); }
  draw() {
    this.dirty = false; const g = this.g, id = (r, c) => (r % 6) * 8 + ((r % 2 ? c + 7 : c) % 8);
    g.setTransform(dpr, 0, 0, dpr, 0, 0); g.clearRect(0, 0, this.w, SLAB + PILE); g.translate(0, PILE);
    for (let r = 0; r < ROWS; r++) for (let c = 0; c < this.n; c++) if (this.has(r, c)) g.drawImage(sprites[id(r, c)], this.x(r, c), TOP + r * BH, BW, BH);
    // floorboards ride on the top course, plaster hangs from the bottom one
    for (let c = 0; c < this.n; c++) { if (this.has(0, c)) { const x = c * BW; g.fillStyle = c % 3 ? '#b98a52' : '#a87843'; g.fillRect(x, 0, BW, TOP); g.fillStyle = '#e6c48b'; g.fillRect(x, 0, BW, 2); g.fillStyle = '#6b4a26'; g.fillRect(x, TOP - 3, BW, 3); if (c % 2 === 0) g.fillRect(x, 0, 1.5, TOP); }
      if (this.has(3, c)) { const x = this.x(3, c); g.fillStyle = '#d9cba9'; g.fillRect(x, TOP + ROWS * BH, BW, FOOT); g.fillStyle = '#f3e9d2'; g.fillRect(x, TOP + ROWS * BH, BW, 3); } }
    // shade under the boards, and inside the edges of a hole
    g.fillStyle = '#0005'; for (let c = 0; c < this.n; c++) if (this.has(0, c)) g.fillRect(c * BW, TOP, BW, 5);
    g.fillStyle = '#0006'; for (let r = 1; r < ROWS; r++) for (let c = 0; c < this.n; c++) if (this.has(r, c)) { if (!this.has(r, c - 1) && c) g.fillRect(this.x(r, c), TOP + r * BH, 4, BH); if (!this.has(r, c + 1) && c < this.n - 1) g.fillRect(this.x(r, c) + BW - 4, TOP + r * BH, 4, BH); }
    for (const b of this.rubble) brick(g, b.x, b.y, b.a, b);
  }
  knock(r, c, vx, vy) {
    if (!this.has(r, c)) return; this.gone.add(r * 1000 + c); this.dirty = true; count++; bill();
    const x = this.x(r, c) + BW / 2, y = this.y + TOP + r * BH + BH / 2, id = (r % 6) * 8 + ((r % 2 ? c + 7 : c) % 8);
    if (Math.random() < .5) loosen(x, y, vx, vy, id, 1, this); else { loosen(x - 16, y, vx - 40, vy, id, 0, this); loosen(x + 16, y, vx + 40, vy * .8, id, 2, this); }
    puff(x, y, 1);
    // what rested on it, or hung from it, waits a moment and follows
    const up = r % 2 ? [c - 1, c] : [c, c + 1];
    if (r > 0) for (const k of up) if (this.has(r - 1, k) && !this.has(r, r % 2 ? k : k - 1) | 0 && !this.has(r, r % 2 ? k + 1 : k)) later.push({ t: rnd(.18, .5), s: this, r: r - 1, c: k });
    if (r < ROWS - 1) for (const k of up) if (this.has(r + 1, k) && !this.has(r, r % 2 ? k : k - 1) && !this.has(r, r % 2 ? k + 1 : k)) later.push({ t: rnd(.1, .4), s: this, r: r + 1, c: k });
  }
  mend() { this.gone.clear(); this.rubble.length = 0; this.pile.fill(0); this.dirty = true; }
}
const part = [[0, 132], [0, 66], [66, 66]];
function brick(g, x, y, a, b) { const [sx, sw] = part[b.half], w = sw / 2; g.save(); g.translate(x, y); g.rotate(a); g.drawImage(sprites[b.id], sx + 3, 3, sw - 6, 38, -w / 2, -9.5, w - 3, 19); g.restore(); }

let slabs = [], loose = [], dust = [], later = [], count = 0, air, ag;
function loosen(x, y, vx, vy, id, half, from) { if (loose.length > 170) loose.shift(); loose.push({ x, y, vx: vx + rnd(-60, 60), vy: vy + rnd(-90, 20), a: 0, w: rnd(-7, 7), id, half: half === 1 ? 0 : half === 0 ? 1 : 2, from, t: 0 }); }
const soft = cv(64, 64); { const g = soft.getContext('2d'), k = g.createRadialGradient(32, 32, 0, 32, 32, 32); k.addColorStop(0, '#dcc7a0'); k.addColorStop(.4, '#dcc7a088'); k.addColorStop(1, '#dcc7a000'); g.fillStyle = k; g.fillRect(0, 0, 64, 64); }
function puff(x, y, n) { for (let i = 0; i < n + 1; i++) if (dust.length < 110) dust.push({ x: x + rnd(-24, 24), y: y + rnd(-8, 8), vx: rnd(-40, 40), vy: rnd(-50, 10), r: rnd(14, 34), t: 0, l: rnd(.8, 1.9) }); }
const line = $('#bill'), put = $('#putback'), plain = line.textContent;
function bill() { line.textContent = !count ? plain : count === 1 ? 'You knocked out one brick on the way down. We noticed.' : `You knocked out ${count} bricks on the way down. That is the ground. It is staying.`; put.hidden = !count; }

/* ---------- the ball ---------- */
const B = { x: 0, y: -200, vx: 0, vy: 0, r: 40, ax: 0, av: 0, want: 0, L: 60, spin: 0 };
let W = 0, H = 0, lastS = 0, sv = 0, seen = 0, running = false, prev = 0;
const home = () => W > 1000 ? W * .9 : W - Math.max(46, W * .13);
function size() { W = document.documentElement.clientWidth; H = innerHeight; if (air.width !== Math.round(W * dpr) || air.height !== Math.round(H * dpr)) { air.width = Math.round(W * dpr); air.height = Math.round(H * dpr); } B.r = clamp(W * .03, 27, 50); for (const s of slabs) s.size(); if (!B.ax) { B.ax = B.want = home(); B.x = B.ax; } }
function step(dt, sy) {
  // the crane: it wants to be over your pointer and has a crane's idea of hurry
  const d = B.want - B.ax; B.av += clamp(d * 14 - B.av * 6, -2600, 2600) * dt; B.av = clamp(B.av, -950, 950); B.ax += B.av * dt;
  const L = clamp((sy - H * .12) / (H * .5), 0, 1) * H * .5 + 20; B.L += clamp(L - B.L, -900 * dt, 620 * dt);
  B.vy += G * dt; B.vx *= 1 - .22 * dt; B.vy *= 1 - .22 * dt; B.x += B.vx * dt; B.y += B.vy * dt;
  const dx = B.x - B.ax, dy = B.y + 30, l = Math.hypot(dx, dy) || 1;
  if (l > B.L) { const nx = dx / l, ny = dy / l, v = (B.vx - B.av) * nx + B.vy * ny; B.x = B.ax + nx * B.L; B.y = -30 + ny * B.L; if (v > 0) { B.vx -= v * nx * 1.02; B.vy -= v * ny * 1.02; } }
  // against the building
  const by = B.y + sy; for (const s of slabs) { if (by + B.r < s.y || by - B.r > s.y + SLAB) continue;
    for (let r = 0; r < ROWS; r++) { const y0 = s.y + TOP + r * BH - (r ? 0 : TOP), y1 = s.y + TOP + (r + 1) * BH + (r === 3 ? FOOT : 0); const c0 = Math.floor((B.x - B.r) / BW), c1 = Math.ceil((B.x + B.r) / BW) + 1;
      for (let c = c0; c <= c1; c++) if (s.has(r, c)) { const x0 = s.x(r, c), px = clamp(B.x, x0, x0 + BW), py = clamp(by, y0, y1), ex = B.x - px, ey = by - py, q = Math.hypot(ex, ey); if (q >= B.r) continue;
        const nx = q ? ex / q : 0, ny = q ? ey / q : 1, rv = B.vx * nx + (B.vy + sv) * ny; s.knock(r, c, B.vx * .55 - nx * 130, (B.vy + sv * .35) * .5 - ny * 110); if (rv < 0) { B.vx -= rv * nx * .16; B.vy -= B.vy * .06; } } } }
  for (const q of later) { q.t -= dt; if (q.t <= 0) q.s.knock(q.r, q.c, rnd(-20, 20), 20); } later = later.filter(q => q.t > 0);
  for (const b of loose) { b.t += dt; b.vy += G * .8 * dt; b.x += b.vx * dt; const y = b.y; b.y += b.vy * dt; b.a += b.w * dt; if (b.x < 8) { b.x = 8; b.vx = Math.abs(b.vx) * .4; } if (b.x > W - 8) { b.x = W - 8; b.vx = -Math.abs(b.vx) * .4; }
    if (b.vy > 0) for (const s of slabs) { if (s === b.from && b.t < 1.2 && y > s.y) continue; if (s.holeAt(b.x)) continue; const top = s.y - Math.min(PILE - 24, s.pile[Math.round(b.x / 11)] || 0) - 8; if (y <= top + 14 && b.y >= top) { b.y = top; if (b.vy > 420) { puff(b.x, b.y + 6, 0); b.vy *= -.22; b.vx *= .6; b.w *= -.5; } else { b.dead = 1; const flat = Math.round(b.a / Math.PI) * Math.PI + rnd(-.25, .25); const q = { x: b.x, y: b.y - s.y, a: flat, id: b.id, half: b.half }; if (s.rubble.length > 90) s.rubble.shift(); s.rubble.push(q); s.heap(q); s.dirty = true; } break; } }
    if (b.t > 7) b.dead = 1; }
  loose = loose.filter(b => !b.dead);
  for (const p of dust) { p.t += dt; p.x += p.vx * dt; p.y += p.vy * dt; p.vx *= 1 - 1.6 * dt; p.vy *= 1 - 1.6 * dt; } dust = dust.filter(p => p.t < p.l);
}
function ballOn(g, x, y, r, a) {
  const k = g.createRadialGradient(x - r * .36, y - r * .42, r * .05, x, y, r * 1.05); k.addColorStop(0, '#a7aca4'); k.addColorStop(.18, '#5c6562'); k.addColorStop(.62, '#262c2b'); k.addColorStop(1, '#0c0f0f');
  g.fillStyle = k; g.beginPath(); g.arc(x, y, r, 0, 7); g.fill();
  g.save(); g.beginPath(); g.arc(x, y, r, 0, 7); g.clip(); g.translate(x, y); g.rotate(a); g.strokeStyle = '#0006'; g.lineWidth = r * .06; g.beginPath(); g.ellipse(0, r * .08, r, r * .2, 0, 0, Math.PI); g.stroke(); g.fillStyle = '#c56a3a33'; for (let i = 0; i < 9; i++) { g.beginPath(); g.ellipse(Math.sin(i * 5.1) * r * .7, Math.cos(i * 3.7) * r * .7, r * .16, r * .07, i, 0, 7); g.fill(); } g.restore();
  g.strokeStyle = '#ffdf9ecc'; g.lineWidth = r * .055; g.beginPath(); g.arc(x, y, r * .95, -2.55, -1.15); g.stroke();
}
function chainOn(g, x0, y0, x1, y1, s, slack) {
  const d = Math.hypot(x1 - x0, y1 - y0), n = Math.max(1, Math.round(d / (s * 1.5))), mx = (x0 + x1) / 2 + slack * .3, my = (y0 + y1) / 2 + slack; let px = x0, py = y0;
  for (let i = 1; i <= n; i++) { const t = i / n, u = 1 - t, x = u * u * x0 + 2 * u * t * mx + t * t * x1, y = u * u * y0 + 2 * u * t * my + t * t * y1, a = Math.atan2(y - py, x - px); g.save(); g.translate((x + px) / 2, (y + py) / 2); g.rotate(a);
    if (i % 2) { g.lineWidth = s * .34; g.strokeStyle = '#15191a'; g.beginPath(); g.ellipse(0, 0, s * .92, s * .48, 0, 0, 7); g.stroke(); g.lineWidth = s * .12; g.strokeStyle = '#8b9390'; g.beginPath(); g.ellipse(0, -s * .06, s * .9, s * .46, 0, 3.4, 5.6); g.stroke(); } else { g.fillStyle = '#23292a'; g.fillRect(-s * .95, -s * .17, s * 1.9, s * .34); g.fillStyle = '#7c8481'; g.fillRect(-s * .9, -s * .17, s * 1.8, s * .1); } g.restore(); px = x; py = y; }
}
function paint(sy) {
  const g = ag; g.setTransform(dpr, 0, 0, dpr, 0, 0); g.clearRect(0, 0, W, H);
  for (const b of loose) if (b.y - sy > -40 && b.y - sy < H + 40) brick(g, b.x, b.y - sy, b.a, b);
  if (B.y > -B.r - 10) { const dx = B.x - B.ax, dy = B.y + 30, l = Math.hypot(dx, dy) || 1, ux = dx / l, uy = dy / l, r = B.r, hx = B.x - ux * (r + 7), hy = B.y - uy * (r + 7);
    g.fillStyle = '#0003'; g.beginPath(); g.ellipse(B.x + r * .5, B.y + r * .62, r * .95, r * .9, 0, 0, 7); g.fill();
    chainOn(g, B.ax, -30, hx, hy, clamp(r * .2, 6, 9), Math.max(0, B.L - l) * .5);
    g.save(); g.translate(B.x, B.y); g.rotate(Math.atan2(uy, ux) - Math.PI / 2); g.fillStyle = '#15191a'; g.fillRect(-r * .26, -r - 7, r * .52, r * .34); g.restore();
    ballOn(g, B.x, B.y, r, B.x * .012); }
  for (const p of dust) { const k = p.t / p.l, r = p.r * (1 + k * 1.8); g.globalAlpha = (1 - k) * .5; g.drawImage(soft, p.x - r, p.y - sy - r, r * 2, r * 2); } g.globalAlpha = 1;
  for (const s of slabs) if (s.dirty) s.draw();
}
let quiet = 0;
function frame(now) {
  if (!running) return; const dt = Math.min(.05, (now - prev) / 1000 || .016), sy = scrollY; prev = now; const v = (sy - lastS) / dt; lastS = sy;
  const dv = clamp(v, -4200, 4200) - sv; sv += dv * Math.min(1, dt * 18); B.vy -= clamp(dv, -2400, 2400) * dt * 2.2; B.vx += clamp(v, -3000, 3000) * dt * (B.x < B.ax ? -1 : 1) * .32;
  const n = Math.ceil(dt / .006); for (let i = 0; i < n; i++) step(dt / n, sy - (n - 1 - i) / n * v * dt);
  paint(sy); quiet = Math.abs(v) < 1 && Math.abs(B.vx) < 5 && Math.abs(B.av) < 4 && Math.abs(B.vy) < 60 && !loose.length && !dust.length && !later.length ? quiet + 1 : 0;
  if (quiet > 40) { running = false; return; } requestAnimationFrame(frame);
}
const wake = () => { quiet = 0; if (!running && !document.hidden && slabs.length && !calm.matches) { running = true; prev = performance.now(); lastS = scrollY; requestAnimationFrame(frame); } };

function openYard() {
  if (calm.matches || air) return; const img = new Image(); img.onload = () => {
    cut(img); air = cv(1, 1); air.id = 'air'; air.setAttribute('aria-hidden', 'true'); ag = air.getContext('2d'); document.body.append(air);
    slabs = $$('.slab').map(e => new Slab(e)); size(); for (const s of slabs) { s.draw(); s.el.classList.add('live'); }
    new ResizeObserver(() => { size(); for (const s of slabs) if (s.dirty) s.draw(); wake(); }).observe(document.body);
    addEventListener('scroll', wake, { passive: true }); addEventListener('resize', () => { size(); wake(); });
    addEventListener('pointermove', e => { if (e.pointerType === 'mouse') { B.want = clamp(e.clientX, B.r, W - B.r); wake(); } }, { passive: true });
    document.addEventListener('mouseleave', () => { B.want = home(); wake(); }); document.addEventListener('visibilitychange', () => { document.hidden ? running = false : wake(); }); wake();
  }; img.src = 'img/brick.webp';
}
put.onclick = () => { for (const s of slabs) { s.mend(); s.draw(); } loose.length = later.length = 0; count = 0; bill(); $('#cellar h2').tabIndex = -1; $('#cellar h2').focus({ preventScroll: true }); };
(window.requestIdleCallback ?? setTimeout)(openYard); calm.addEventListener?.('change', () => location.reload());

/* ---------- the working drawing ---------- */
const demo = $('#demo'); if (demo) {
  const g = demo.getContext('2d'), DW = 640, DH = 420, GY = 372, bw = 30, bh = 15, NC = 4, NR = 13, X0 = 446, INK = '#1E2322';
  const D = { tx: 250, v: 0, want: 250, x: 250, y: 260, vx: 0, vy: 0, keys: 0, held: false, user: 0, t: 0, down: 0, msg: '', trail: [] }, L = 205, R = 21, TY = 66; let wall, bits, on = false, last = 0;
  const build = () => { wall = []; bits = []; D.down = 0; D.pile = new Float32Array(DW / 8 + 1); for (let r = 0; r < NR; r++) for (let c = 0; c < NC + (r % 2); c++) { const half = r % 2 && (c === 0 || c === NC); wall.push({ r, x: X0 + (r % 2 ? (c === 0 ? 0 : c * bw - bw / 2) : c * bw), y: GY - (r + 1) * bh, w: half ? bw / 2 : bw, s: (r * 7 + c * 5) % 3, ok: true, t: 0 }); } };
  build(); const COL = ['#B5674A', '#A65A40', '#C27A58'];
  const drop = (b, vx, vy) => { b.ok = false; bits.push({ x: b.x + b.w / 2, y: b.y + bh / 2, w: b.w, s: b.s, vx: vx + rnd(-30, 30), vy: vy + rnd(-50, 10), a: 0, o: rnd(-5, 5) }); };
  const tick = dt => {
    D.t += dt; if (D.keys) { D.want = clamp(D.want + D.keys * 340 * dt, 130, 520); D.user = 5; } else if (D.user > 0 && !D.held) D.user -= dt;
    if (D.user <= 0 && !D.down) D.want = 262 + (D.x - D.tx > 0 ? 1 : -1) * (D.vx * (D.x - D.tx) < 0 ? -62 : 62) * (Math.abs(D.x - D.tx) < 4 ? 1 : .9);
    if (D.user <= 0 && D.down) D.want = 230;
    D.v += clamp((D.want - D.tx) * 22 - D.v * 8, -700, 700) * dt; D.v = clamp(D.v, -300, 300); D.tx = clamp(D.tx + D.v * dt, 110, 540);
    D.vy += 900 * dt; D.vx *= 1 - .05 * dt; D.x += D.vx * dt; D.y += D.vy * dt; const dx = D.x - D.tx, dy = D.y - TY, l = Math.hypot(dx, dy) || 1; if (l > L) { const nx = dx / l, ny = dy / l, v = (D.vx - D.v) * nx + D.vy * ny; D.x = D.tx + nx * L; D.y = TY + ny * L; if (v > 0) { D.vx -= v * nx; D.vy -= v * ny; } }
    if (D.y > GY - R) { D.y = GY - R; D.vy *= -.2; }
    for (const b of wall) if (b.ok) { const px = clamp(D.x, b.x, b.x + b.w), py = clamp(D.y, b.y, b.y + bh), ex = D.x - px, ey = D.y - py, q = Math.hypot(ex, ey); if (q < R) { const nx = q ? ex / q : -1, ny = q ? ey / q : 0, rv = D.vx * nx + D.vy * ny; if (rv < -70) { drop(b, D.vx * .7, D.vy * .4 - 40); D.vx -= rv * nx * .2; D.vy -= rv * ny * .2; } else { D.x = px + nx * R; D.y = py + ny * R; if (rv < 0) { D.vx -= rv * nx * 1.3; D.vy -= rv * ny * 1.3; } } } }
    // each course needs something under it; a course with one brick left cannot carry the ones above, but takes a moment to admit it
    for (let r = 1; r < NR; r++) { const under = wall.filter(b => b.ok && b.r === r - 1), wide = under.reduce((s, b) => s + b.w, 0); for (const b of wall) if (b.ok && b.r === r) { const held = under.some(u => u.x < b.x + b.w - 3 && u.x + u.w > b.x + 3); if (!held || wide < bw * 1.6) { b.t += dt; if (b.t > (held ? .75 : .22)) drop(b, wide < bw * 1.6 ? 40 : 0, 0); } else b.t = Math.max(0, b.t - dt); } }
    for (const b of bits) if (!b.z) { b.vy += 900 * dt; b.x += b.vx * dt; b.y += b.vy * dt; b.a += b.o * dt; if (b.x > DW - 10) { b.x = DW - 10; b.vx *= -.4; } if (b.x < 10) { b.x = 10; b.vx *= -.4; } const i = Math.round(b.x / 8), f = GY - (D.pile[i] || 0) - 6; if (b.y > f && b.vy > 0) { b.y = f; if (b.vy > 170) { b.vy *= -.25; b.vx *= .6; b.o *= .5; } else { b.z = 1; b.a = Math.round(b.a / Math.PI) * Math.PI + rnd(-.3, .3); for (let k = -1; k <= 1; k++) D.pile[i + k] = Math.min(62, Math.max(D.pile[i + k] || 0, GY - b.y + 5)); } } }
    const left = wall.reduce((n, b) => n + b.ok, 0); if (!D.down && left < wall.length * .25) D.down = .01; if (D.down) { D.down += dt; if (D.down > 5.2) build(); }
    if (D.t % .04 < dt) { D.trail.push([D.x, D.y]); if (D.trail.length > 34) D.trail.shift(); }
  };
  const draw = () => {
    const k = demo.width / DW; g.setTransform(k, 0, 0, k, 0, 0); g.fillStyle = '#f6eedb'; g.fillRect(0, 0, DW, DH); g.lineJoin = 'round';
    g.strokeStyle = '#2f5d621f'; g.lineWidth = 1; g.beginPath(); for (let x = 20; x < DW; x += 20) { g.moveTo(x, 0); g.lineTo(x, DH); } for (let y = 12; y < DH; y += 20) { g.moveTo(0, y); g.lineTo(DW, y); } g.stroke();
    g.strokeStyle = INK; g.lineWidth = 2.4; g.beginPath(); g.moveTo(0, GY); g.lineTo(DW, GY); g.stroke(); g.lineWidth = 1; g.beginPath(); for (let x = 8; x < DW + 12; x += 13) { g.moveTo(x, GY); g.lineTo(x - 9, GY + 12); } g.stroke();
    // the path the ball has just taken
    D.trail.forEach((p, i) => { g.fillStyle = `rgba(163,59,36,${i / 60})`; g.beginPath(); g.arc(p[0], p[1], 2.6, 0, 7); g.fill(); });
    // crane: tracks, cab, boom to the tip
    const cx = D.tx - 128; g.save(); g.translate(cx, GY); g.fillStyle = '#39413f'; g.strokeStyle = INK; g.lineWidth = 2; g.beginPath(); g.roundRect(-52, -24, 104, 23, 11); g.fill(); g.stroke(); g.fillStyle = '#8b9390'; const roll = D.tx * .09; for (let i = 0; i < 5; i++) { g.beginPath(); g.arc(-38 + i * 19, -12, 6, 0, 7); g.fill(); g.stroke(); g.beginPath(); g.moveTo(-38 + i * 19, -12); g.lineTo(-38 + i * 19 + Math.cos(roll) * 6, -12 + Math.sin(roll) * 6); g.stroke(); }
    g.fillStyle = '#E8B021'; g.beginPath(); g.moveTo(-50, -26); g.lineTo(30, -26); g.lineTo(30, -56); g.lineTo(18, -80); g.lineTo(-10, -80); g.lineTo(-12, -60); g.lineTo(-50, -60); g.closePath(); g.fill(); g.stroke(); g.fillStyle = '#bcd3cd'; g.beginPath(); g.moveTo(-5, -75); g.lineTo(15, -75); g.lineTo(24, -56); g.lineTo(-5, -56); g.closePath(); g.fill(); g.stroke(); g.fillStyle = '#A33B24'; g.fillRect(-46, -50, 26, 5); g.restore();
    const bx = cx + 20, by = GY - 40, a = Math.atan2(TY - by, D.tx - bx), len = Math.hypot(D.tx - bx, TY - by); g.save(); g.translate(bx, by); g.rotate(a); g.strokeStyle = INK; g.lineWidth = 2; g.beginPath(); g.moveTo(0, -9); g.lineTo(len, -3); g.moveTo(0, 9); g.lineTo(len, 3); for (let i = 0; i < 17; i++) { const t = i / 17, u = (i + 1) / 17, h0 = 9 - 6 * t, h1 = 9 - 6 * u; g.moveTo(t * len, i % 2 ? h0 : -h0); g.lineTo(u * len, i % 2 ? -h1 : h1); } g.stroke(); g.restore(); g.lineWidth = 1.4; g.beginPath(); g.moveTo(cx - 44, GY - 60); g.lineTo(D.tx, TY - 2); g.stroke();
    // the wall
    g.lineWidth = 1.3; g.strokeStyle = INK; for (const b of wall) if (b.ok) { g.fillStyle = COL[b.s]; const j = b.t > .05 ? rnd(-.8, .8) : 0; g.fillRect(b.x + j, b.y, b.w, bh); g.strokeRect(b.x + j, b.y, b.w, bh); if (b.t > .05) { g.save(); g.strokeStyle = '#C8321A'; g.lineWidth = 2; g.strokeRect(b.x + j + 1.5, b.y + 1.5, b.w - 3, bh - 3); g.restore(); } }
    for (const b of bits) { g.save(); g.translate(b.x, b.y); g.rotate(b.a); g.fillStyle = COL[b.s]; g.fillRect(-b.w / 2, -bh / 2, b.w, bh); g.strokeRect(-b.w / 2, -bh / 2, b.w, bh); g.restore(); }
    // chain and ball
    const u = Math.atan2(D.y - TY, D.x - D.tx); chainOn(g, D.tx, TY, D.x - Math.cos(u) * (R + 2), D.y - Math.sin(u) * (R + 2), 4, Math.max(0, L - Math.hypot(D.x - D.tx, D.y - TY)) * .5); ballOn(g, D.x, D.y, R, 0); g.fillStyle = INK; g.beginPath(); g.arc(D.tx, TY, 5, 0, 7); g.fill();
    // what your hand does, and what the ball does
    const arrow = (x, y, w, c, t) => { if (Math.abs(w) < 5) return; const s = Math.sign(w); g.strokeStyle = g.fillStyle = c; g.lineWidth = t; g.beginPath(); g.moveTo(x, y); g.lineTo(x + w, y); g.stroke(); g.beginPath(); g.moveTo(x + w + s * 12, y); g.lineTo(x + w - s * 2, y - 8); g.lineTo(x + w - s * 2, y + 8); g.fill(); };
    arrow(D.tx, 30, clamp(D.v * .3, -70, 70), '#2F5D62', 6); arrow(D.x, D.y + R + 16 > GY - 4 ? D.y - R - 34 : D.y + R + 16, clamp(D.vx * .17, -80, 80), '#A33B24', 6);
    if (D.down > .4) { g.save(); g.translate(330, 190); g.rotate(-.1); g.globalAlpha = Math.min(1, (D.down - .4) * 6); g.font = '800 74px Sign, Impact, sans-serif'; g.textAlign = 'center'; const w = g.measureText('DOWN').width; g.fillStyle = '#f6eedbdd'; g.fillRect(-w / 2 - 20, -62, w + 40, 80); g.strokeStyle = g.fillStyle = '#A33B24'; g.lineWidth = 5; g.strokeRect(-w / 2 - 20, -62, w + 40, 80); g.fillText('DOWN', 0, 4); g.restore(); }
  };
  const loop = now => { if (!on) return; if (calm.matches && D.user <= 0 && !D.keys && !D.down && !bits.some(b => !b.z)) { on = false; draw(); return; } const dt = Math.min(.05, (now - last) / 1000 || .016); last = now; const n = Math.ceil(dt / .004); for (let i = 0; i < n; i++) tick(dt / n); draw(); requestAnimationFrame(loop); };
  const at = e => { const r = demo.getBoundingClientRect(); D.want = clamp((e.clientX - r.left) / r.width * DW, 120, 530); D.user = 4; };
  demo.addEventListener('pointerdown', e => { D.held = true; if (e.pointerType !== 'touch') demo.setPointerCapture(e.pointerId); at(e); start(); }); demo.addEventListener('pointermove', e => { if (e.pointerType === 'mouse' || D.held) { at(e); start(); } }); for (const n of ['pointerup', 'pointercancel', 'pointerleave']) demo.addEventListener(n, () => D.held = false);
  const key = (e, d) => { const k = e.key.toLowerCase(), s = k === 'a' || k === 'arrowleft' ? -1 : k === 'd' || k === 'arrowright' ? 1 : 0; if (!s || e.ctrlKey || e.metaKey || e.altKey) return; e.preventDefault(); D.keys = d ? s : D.keys === s ? 0 : D.keys; start(); }; demo.addEventListener('keydown', e => key(e, 1)); demo.addEventListener('keyup', e => key(e, 0)); demo.addEventListener('blur', () => D.keys = 0);
  let vis = false; const start = () => { if (!on && vis) { on = true; last = performance.now(); requestAnimationFrame(loop); } };
  new IntersectionObserver(([e]) => { vis = e.isIntersecting; if (vis && !calm.matches) start(); else if (!vis) on = false; else draw(); }).observe(demo); draw(); document.fonts?.ready.then(() => { if (!on) draw(); });
}
})();
