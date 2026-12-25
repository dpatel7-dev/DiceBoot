// Pixel things: Boot (the Dice die, in boots), the animals on the shelf, and the little world on the monitor,
// where the weather is how your PC is doing.

/* boot:start (dev/make-icon.ps1 makes the app's icon from these lines) */
export const BOOT = [
  '...KKKKKKKKKKKK...',
  '..KTTTTTTTTTTKSK..',
  '.KTTTWTTTTWTTKSSK.',
  'KKKKKKKKKKKKKSSSK.',
  'KDDDDDDDDDDDKSWSK.',
  'KDDDDDDDDDDDKSSSK.',
  'KDDWWDDDWWDDKSSSK.',
  'KDDWWDDDWWDDKSSSK.',
  'KDDDDDDDDDDDKSSSK.',
  'KDDDDWDDWDDDKSSWK.',
  'KDDDDDWWDDDDKSSK..',
  'KDDDDDDDDDDDKSK...',
  'KKKKKKKKKKKKKK....',
  '.OOO.....OOO......',
  '.OOOO....OOOO.....',
  '.OOOOO...OOOOO....',
  '.BBBBB...BBBBB....',
];
export const BOOT_INK = { K: '#14161f', D: '#2a2e3d', T: '#454b61', S: '#1d202c', W: '#ffffff', O: '#f2a81d', B: '#8a5410' };
/* boot:end */

/** Draw a picture made of letters. Empty rows and columns round the edge are left off, so everything sits level. */
export function sprite(cv, grid, ink, scale = 4) {
  const used = grid.map((r, y) => [y, r]).filter(([, r]) => /[^.]/.test(r)); if (!used.length) return cv;
  const y0 = used[0][0], y1 = used[used.length - 1][0], x0 = Math.min(...used.map(([, r]) => r.search(/[^.]/))), x1 = Math.max(...used.map(([, r]) => r.length - 1 - [...r].reverse().join('').search(/[^.]/)));
  cv.width = (x1 - x0 + 1) * scale; cv.height = (y1 - y0 + 1) * scale; const g = cv.getContext('2d');
  for (let y = y0; y <= y1; y++) for (let x = x0; x <= x1; x++) { const c = ink[grid[y][x]]; if (c) { g.fillStyle = c; g.fillRect((x - x0) * scale, (y - y0) * scale, scale, scale); } }
  return cv;
}

// ── the world on the monitor: 128 x 72 big pixels ──
const SKY = {
  sun: ['#8fd0f5', '#a6dbf7', '#bfe6f8', '#d8f0f6', '#f3f6e6'], cloud: ['#a9b9d2', '#b7c5da', '#c6d1e2', '#d5dde8', '#e4e7ea'], storm: ['#3d4263', '#4b4f72', '#5e5d80', '#77698a', '#937790'], look: ['#7f8cf0', '#95a0f5', '#adb6f8', '#c6ccfa', '#e0e3fb'],
  night: ['#141a3a', '#1b2350', '#253064', '#334078', '#46528a'],
};
const LAND = { sun: ['#8fcfa0', '#5cb87c', '#2f9464'], cloud: ['#97b5a6', '#6c9c85', '#467c66'], storm: ['#4e5b6b', '#3f5058', '#2f4046'], look: ['#a9b2ee', '#8791de', '#6470c9'], night: ['#2c4a66', '#22405a', '#18314a'] };
let still = null;
const hill = (x, a, b, c, d) => a + Math.sin(x / b + c) * d + Math.sin(x / (b * 0.43) + c * 2) * d * 0.35;

/** weather: sun, cloud, storm or look (checking). t moves the rain, the clouds and the looking line. */
export function world(cv, weather, dark, t = 0) {
  const W = 128, H = 72; if (cv.width !== W) { cv.width = W; cv.height = H; } const g = cv.getContext('2d'), p = (c, x, y, w = 1, h = 1) => { g.fillStyle = c; g.fillRect(Math.round(x), Math.round(y), w, h); };
  const calm = weather === 'sun' && dark, sky = SKY[calm ? 'night' : weather], land = LAND[calm ? 'night' : weather];
  sky.forEach((c, i) => { p(c, 0, i * 11, W, 11 + (i === 4 ? 30 : 0)); if (i) for (let x = i % 2; x < W; x += 2) p(sky[i - 1], x, i * 11); }); // bands, with a checkerboard where they meet
  const disc = (c, cx, cy, r) => { for (let y = -r; y <= r; y++) { const w = Math.floor(Math.sqrt(r * r - y * y + r * 0.8)); p(c, cx - w, cy + y, w * 2 + 1, 1); } };
  if (calm) { for (let i = 0; i < 26; i++) if ((i + Math.floor(t * 1.5)) % 9) p('#dfe6ff', (i * 47) % W, (i * 29) % 38); disc('#f4f1dc', 98, 15, 7); disc(sky[1], 95, 13, 6); }
  else if (weather === 'sun') { disc('#fff3c4', 98, 17, 11); disc('#ffd867', 98, 17, 8); }
  const puff = (x, y, k, c, s) => { p(s, x, y + 4 * k, 20 * k, 2 * k); p(c, x + 1 * k, y + 2 * k, 18 * k, 3 * k); p(c, x + 4 * k, y, 7 * k, 3 * k); p(c, x + 10 * k, y - 1 * k, 5 * k, 4 * k); };
  const drift = (x, s) => ((x + t * s + 30) % (W + 50)) - 30;
  if (weather === 'sun' && !dark) { puff(drift(14, 1.2), 12, 1, '#ffffff', '#d3e8f4'); puff(drift(62, 0.8), 25, 1, '#ffffff', '#d9ecf3'); }
  if (weather === 'cloud') { puff(drift(4, 1.4), 9, 2, '#eef1f6', '#c3cbd8'); puff(drift(60, 1), 5, 2, '#e4e9f1', '#b9c3d3'); puff(drift(96, 1.8), 22, 1, '#f4f6f9', '#cbd3de'); }
  if (weather === 'storm') { puff(drift(-4, 2), 4, 2, '#2b2f4a', '#22253c'); puff(drift(38, 2), 8, 2, '#343855', '#282b45'); puff(drift(84, 2), 3, 2, '#2b2f4a', '#22253c'); }
  land.forEach((c, k) => { for (let x = 0; x < W; x++) { const y = Math.round(hill(x, [44, 51, 59][k], [17, 13, 21][k], k * 1.9, [5, 4, 3][k])); p(c, x, y, 1, H - y); if ((x * 7 + k * 5) % 11 === 0) p(land[Math.max(0, k - 1)], x, y + 2, 2, 1); } });
  // a little house: its light is on, whatever the weather
  const wall = weather === 'storm' ? '#c9b8b4' : calm ? '#8d93c4' : '#fbf4e6'; p(wall, 26, 47, 13, 9); for (let i = 0; i < 5; i++) p(weather === 'storm' ? '#8e4a4a' : '#d9614c', 24 + i, 46 - i, 17 - i * 2, 1); p('#ffd867', 29, 50, 3, 3); p('#7a4a2e', 34, 50, 3, 6);
  for (const [x, y] of [[50, 47], [57, 49], [106, 46], [114, 48], [9, 52]]) { p('#6b4a32', x, y + 6, 2, 4); p(land[2], x - 2, y + 2, 6, 5); p(land[1], x - 1, y - 1, 4, 4); }
  if (weather === 'storm') { for (let i = 0; i < 46; i++) { const x = (i * 37 + t * 14) % W, y = (i * 23 + t * 80) % 66; p('#a9b7dd', x, y, 1, 3); } if (t % 5 > 4.75) { g.globalAlpha = 0.5; p('#ffffff', 0, 0, W, H); g.globalAlpha = 1; } }
  if (weather === 'look') { const y = (t * 34) % (H + 14) - 7; g.globalAlpha = 0.35; p('#ffffff', 0, y - 6, W, 6); g.globalAlpha = 0.95; p('#ffffff', 0, y, W, 1); g.globalAlpha = 1; }
  // the taskbar
  p(dark ? '#1a1d2c' : '#f7f8fc', 0, H - 7, W, 7); for (const [i, c] of ['#4a59d6', '#f2a81d', '#22a37a', '#cf4a38', '#b03a76'].entries()) p(c, 50 + i * 6, H - 5, 3, 3);
  still = cv; return cv;
}
export const lastWorld = () => still;
