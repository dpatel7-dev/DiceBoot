// Makes assets/diceboot.ico and docs/icon.png from the pixel pictures in dev/logo.mjs.   node dev/make-icon.mjs
// A thin grey line goes round the outside, so a black die still shows on a black taskbar.

import fs from 'node:fs'; import zlib from 'node:zlib'; import { LOGO, INK } from './logo.mjs';
const at = (f) => new URL(`../${f}`, import.meta.url), LINE = [0x7c, 0x80, 0x96, 255];

/** Letters to colours, with the line round them. */
function picture(rows) {
  const g = rows.map((r) => [...r].map((c) => (INK[c] ? [1, 3, 5].map((i) => parseInt(INK[c].slice(i, i + 2), 16)).concat(255) : null)));
  return g.map((r, y) => r.map((c, x) => c || ([[1, 0], [-1, 0], [0, 1], [0, -1]].some(([a, b]) => g[y + b] && g[y + b][x + a]) ? LINE : [0, 0, 0, 0])));
}
/** To another size: each new pixel is the average of what it covers. */
function resize(g, S) {
  const N = g.length, k = N / S, out = Buffer.alloc(S * S * 4);
  for (let y = 0; y < S; y++) for (let x = 0; x < S; x++) {
    const sum = [0, 0, 0, 0]; let all = 0;
    for (let j = Math.floor(y * k); j < Math.min(N, Math.ceil((y + 1) * k - 1e-9)); j++) for (let i = Math.floor(x * k); i < Math.min(N, Math.ceil((x + 1) * k - 1e-9)); i++) { const w = (Math.min(j + 1, (y + 1) * k) - Math.max(j, y * k)) * (Math.min(i + 1, (x + 1) * k) - Math.max(i, x * k)), c = g[j][i], a = c[3] / 255 * w; all += w; sum[3] += a; for (let n = 0; n < 3; n++) sum[n] += c[n] * a; }
    const o = (y * S + x) * 4; for (let n = 0; n < 3; n++) out[o + n] = sum[3] ? Math.round(sum[n] / sum[3]) : 0; out[o + 3] = Math.round(sum[3] / all * 255);
  }
  return out;
}
function png(px, S) {
  const chunk = (t, d) => { const b = Buffer.alloc(12 + d.length); b.writeUInt32BE(d.length, 0); b.write(t, 4, 'latin1'); d.copy(b, 8); b.writeUInt32BE(zlib.crc32(b.subarray(4, 8 + d.length)), 8 + d.length); return b; }, head = Buffer.alloc(13); head.writeUInt32BE(S, 0); head.writeUInt32BE(S, 4); head.set([8, 6, 0, 0, 0], 8);
  const raw = Buffer.alloc(S * (S * 4 + 1)); for (let y = 0; y < S; y++) px.copy(raw, y * (S * 4 + 1) + 1, y * S * 4, (y + 1) * S * 4); return Buffer.concat([Buffer.from('\x89PNG\r\n\x1a\n', 'latin1'), chunk('IHDR', head), chunk('IDAT', zlib.deflateSync(raw, { level: 9 })), chunk('IEND', Buffer.alloc(0))]);
}
/** A plain bitmap, bottom row first, then an empty mask: what every Windows program understands. */
function dib(px, S) { const h = Buffer.alloc(40), b = Buffer.alloc(S * S * 4); h.writeInt32LE(40, 0); h.writeInt32LE(S, 4); h.writeInt32LE(S * 2, 8); h.writeInt16LE(1, 12); h.writeInt16LE(32, 14); for (let y = 0; y < S; y++) for (let x = 0; x < S; x++) { const i = (y * S + x) * 4, o = ((S - 1 - y) * S + x) * 4; b[o] = px[i + 2]; b[o + 1] = px[i + 1]; b[o + 2] = px[i]; b[o + 3] = px[i + 3]; } return Buffer.concat([h, b, Buffer.alloc(Math.ceil(S / 32) * 4 * S)]); }

const from_ = { 20: 24, 40: 48, 256: 64 }, sizes = [16, 20, 24, 32, 40, 48, 64, 256], parts = sizes.map((s) => { const px = resize(picture(LOGO[from_[s] || s]), s); return s === 256 ? png(px, s) : dib(px, s); });
const head = Buffer.alloc(6 + 16 * sizes.length); head.writeUInt16LE(1, 2); head.writeUInt16LE(sizes.length, 4); let from = head.length;
sizes.forEach((s, i) => { const o = 6 + i * 16; head[o] = head[o + 1] = s % 256; head.writeUInt16LE(1, o + 4); head.writeUInt16LE(32, o + 6); head.writeUInt32LE(parts[i].length, o + 8); head.writeUInt32LE(from, o + 12); from += parts[i].length; });
fs.writeFileSync(at('assets/diceboot.ico'), Buffer.concat([head, ...parts])); fs.writeFileSync(at('docs/icon.png'), png(resize(picture(LOGO[64]), 512), 512)); console.log(`  assets/diceboot.ico: ${from} bytes, ${sizes.length} sizes`);
