// Packs what tools/sprites.sh rendered: node sprites.mjs <folder> <out base> <max width> <ppu>
import fs from 'fs'; import { execFileSync } from 'child_process'
const [dir, out, maxW, ppuArg] = [process.argv[2], process.argv[3], +process.argv[4], +process.argv[5]]
const planes = (id, k, n) => { const f = `${dir}/${id}.${k}.f32`; if (!fs.existsSync(f)) return null; const b = fs.readFileSync(f), a = new Float32Array(b.buffer.slice(b.byteOffset, b.byteOffset + b.byteLength)), o = [0, 1, 2].map(() => new Float32Array(n)); for (let i = 0; i < n; i++) for (let c = 0; c < 3; c++) o[c][i] = a[i * 3 + c]; return o }
const sat = x => x < 0 ? 0 : x > 1 ? 1 : x || 0, srgb = x => { x = sat(x); return x <= .0031308 ? x * 12.92 : 1.055 * x ** (1 / 2.4) - .055 }, dot = (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2]
const KINDS = ['color', 'lit', 'normal', 'orm', 'glow', 'thickness'], sprites = []; let ppu = ppuArg
for (const line of fs.readFileSync(`${dir}/list.tsv`, 'utf8').trim().split('\n')) {
  const [id, px, yaw, pitch, lens, info] = line.split('\t'), S = +px, n = S * S, [mx, my, mz, half] = info.split(' ').map(Number), a = yaw * Math.PI / 180, b = pitch * Math.PI / 180
  const right = [Math.cos(a), 0, -Math.sin(a)], up = [-Math.sin(a) * Math.sin(b), Math.cos(b), -Math.cos(a) * Math.sin(b)], to = [Math.sin(a) * Math.cos(b), Math.sin(b), Math.cos(a) * Math.cos(b)], l = lens * Math.PI / 360, dist = half / Math.sin(l), scale = S / 2 / (half / Math.cos(l)); ppu ||= scale
  // Bloodshot's albedo pass is 1 where nothing was hit, so coverage is what a black model leaves of it, and off() takes that background out of edge pixels.
  const alb = planes(id, 'beauty.albedo', n), nor = planes(id, 'beauty.normal', n), rou = planes(id, 'beauty.roughness', n), dep = planes(id, 'beauty.depth', n), mat = planes(id, 'matte.albedo', n), glo = planes(id, 'glow.albedo', n), met = planes(id, 'metal.albedo', n), ao = planes(id, 'ao.diffuse', n), bak = planes(id, 'back.depth', n), cover = mat[0].map(v => sat((1 - v) / .998)), lit = fs.readFileSync(`${dir}/${id}.lit.rgb`)
  let x0 = S, y0 = S, x1 = -1, y1 = -1; for (let i = 0; i < n; i++) if (cover[i] > .02) { const x = i % S, y = i / S | 0; if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y }
  if (x1 < 0) { console.error(`sprites: ${id} is empty`); continue }
  if (!x0 || !y0 || x1 === S - 1 || y1 === S - 1) console.error(`sprites: ${id} touches the edge of its picture: raise the model's half in Model.frame, or add zoom=0.9`)
  const w = x1 - x0 + 1, h = y1 - y0 + 1, layer = Object.fromEntries(KINDS.map(k => [k, new Uint8Array(w * h * 4)])), solid = new Uint8Array(w * h); let glowing = false
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) {
    const i = (y + y0) * S + x + x0, j = (y * w + x) * 4, A = cover[i], q = A > .003 ? 1 / A : 0, off = v => (v - (1 - A)) * q
    const put = (k, r, g, b, al) => { const L = layer[k]; L[j] = sat(r) * 255 + .5; L[j + 1] = sat(g) * 255 + .5; L[j + 2] = sat(b) * 255 + .5; L[j + 3] = al * 255 + .5 }
    solid[y * w + x] = A > .3 ? 1 : 0; put('color', srgb(off(alb[0][i])), srgb(off(alb[1][i])), srgb(off(alb[2][i])), A)
    const un = v => { const c = v / 255, li = c <= .04045 ? c / 12.92 : ((c + .055) / 1.055) ** 2.4; return srgb(li * q) }; put('lit', un(lit[i * 3]), un(lit[i * 3 + 1]), un(lit[i * 3 + 2]), A)
    const v = [nor[0][i], nor[1][i], nor[2][i]]; let N = [dot(v, right), dot(v, up), dot(v, to)]; const m = Math.hypot(...N); N = m > 1e-4 ? N.map(c => c / m) : [0, 0, 1]; put('normal', N[0] * .5 + .5, N[1] * .5 + .5, Math.max(0, N[2]) * .5 + .5, 1)
    put('orm', (ao ? (ao[0][i] + ao[1][i] + ao[2][i]) / 3 / .8 : A) * q, rou[0][i] * q, met ? off(met[0][i]) - .002 : 0, 1)
    const g = [0, 1, 2].map(c => glo ? Math.max(0, off(glo[c][i]) - .003) : 0); if (g[0] + g[1] + g[2] > .02) glowing = true; put('glow', srgb(g[0]), srgb(g[1]), srgb(g[2]), 1)
    // Thickness: the depth from the front and the depth from behind (mirrored) leave what lies between.
    const bi = (y + y0) * S + (S - 1 - (x + x0)), thick = A > .3 && dep && bak ? Math.max(0, 2 * dist - dep[0][i] - bak[0][bi]) / half : 2, thin = Math.exp(-thick * 4) * A; put('thickness', thin, thin, thin, 1)
  }
  // Colours run on past the edge, so filtering and mip levels never pull in black.
  const has = Uint8Array.from(solid), near = [[1, 0], [-1, 0], [0, 1], [0, -1], [1, 1], [-1, -1], [1, -1], [-1, 1]]
  for (let pass = 0; pass < 6; pass++) {
    const add = []; for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const k = y * w + x; if (has[k]) continue; for (const [dx, dy] of near) { const X = x + dx, Y = y + dy; if (X < 0 || Y < 0 || X >= w || Y >= h || !has[Y * w + X]) continue; add.push([k, Y * w + X]); break } }
    for (const [k, f] of add) { has[k] = 1; for (const t of KINDS) for (let c = 0; c < 3; c++) layer[t][k * 4 + c] = layer[t][f * 4 + c] }
  }
  const o = [-mx, -my, -mz]; sprites.push({ id, w, h, layer, glowing, px: S / 2 + dot(o, right) * scale - x0, py: h - (S / 2 - dot(o, up) * scale - y0) })
}
if (!sprites.length) { console.error('sprites: nothing to pack'); process.exit(1) }
// Shelves, tallest first.
const pad = 4, order = [...sprites].sort((a, b) => b.h - a.h), area = sprites.reduce((s, q) => s + (q.w + pad) * (q.h + pad), 0), widest = Math.max(...sprites.map(q => q.w)) + pad * 2; let W = 64; while (W < widest || (W < maxW && W * W < area * 1.15)) W *= 2
let x = pad, y = pad, row = 0; for (const q of order) { if (x + q.w + pad > W) { x = pad; y += row + pad; row = 0 } q.x = x; q.y = y; x += q.w + pad; row = Math.max(row, q.h) }
const H = Math.ceil((y + row + pad) / 4) * 4
for (const k of KINDS) {
  const clear = k === 'color' || k === 'lit', img = Buffer.alloc(W * H * 4); for (let i = 0; i < W * H; i++) { if (k === 'normal') { img[i * 4] = 128; img[i * 4 + 1] = 128; img[i * 4 + 2] = 255 } if (!clear) img[i * 4 + 3] = 255 }
  for (const q of sprites) for (let r = 0; r < q.h; r++) img.set(q.layer[k].subarray(r * q.w * 4, (r + 1) * q.w * 4), ((q.y + r) * W + q.x) * 4)
  execFileSync('magick', ['-size', `${W}x${H}`, '-depth', '8', 'rgba:-', ...(clear ? [] : ['-alpha', 'off']), `PNG${clear ? '32' : '24'}:${out}_${k}.png`], { input: img })
}
fs.writeFileSync(`${out}.katlas`, JSON.stringify({ ppu, width: W, height: H, glow: sprites.some(q => q.glowing), sprites: sprites.map(q => ({ name: q.id, x: q.x, y: H - q.y - q.h, w: q.w, h: q.h, pivotX: q.px / q.w, pivotY: q.py / q.h })) }, null, 1))
console.log(`${W}x${H}, ${sprites.length} sprites, ${ppu.toFixed(1)} pixels per metre`)
