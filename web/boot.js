// Boot, the die in boots, who stands on top of the menu: blinks, looks about, marches while the PC is being checked,
// hops when something is fixed, and looks worried when something is wrong.

import { BOOT, BOOT_INK } from './dice.js';

const W = BOOT[0].length, H = BOOT.length, UP = 3, SCALE = 5, FACE = { left: 1, right: 11 };
/** Boot's lines, with this face and these feet. */
function pose({ eyes = 0, shut = false, sad = false, foot = 0 }) {
  const g = BOOT.map((r) => [...r]);
  for (const y of [6, 7]) for (let x = FACE.left; x <= FACE.right; x++) if (g[y][x] === 'W') g[y][x] = 'D';
  for (const x of [3, 8]) for (const dx of [0, 1]) { if (!shut) g[6][x + dx + eyes] = 'W'; g[7][x + dx + eyes] = 'W'; }
  if (sad) for (let x = FACE.left; x <= FACE.right; x++) { const a = g[9][x]; g[9][x] = g[10][x]; g[10][x] = a; }
  if (foot) { const [a, b] = foot === 1 ? [0, 8] : [8, W]; for (let y = 13; y < H; y++) for (let x = a; x < b; x++) g[y - 1][x] = g[y][x] === '.' ? g[y - 1][x] : g[y][x]; for (let x = a; x < b; x++) g[H - 1][x] = '.'; }
  return g;
}

export class Boot {
  constructor() {
    this.canvas = document.createElement('canvas'); this.canvas.width = W; this.canvas.height = H + UP; this.canvas.style.cssText = `width:${W * SCALE}px;height:${(H + UP) * SCALE}px`; this.canvas.setAttribute('aria-hidden', 'true');
    this.sad = false; this.busy = false; this.calm = false; this.hop = 0; this.n = 0; this.eyes = 0; this.shut = 0; this.draw(); setInterval(() => this.tick(), 110);
  }
  jump() { this.hop = this.calm ? 0 : 12; }
  tick() {
    if (document.hidden) return; this.n++;
    if (this.calm) { this.eyes = 0; this.shut = 0; this.hop = 0; } else {
      if (this.shut) this.shut--; else if (Math.random() < 0.028) this.shut = 2;
      if (this.busy) this.eyes = [-1, 0, 1, 0][Math.floor(this.n / 5) % 4]; else if (Math.random() < 0.025) this.eyes = [-1, 0, 0, 1][Math.floor(Math.random() * 4)];
      if (this.hop) this.hop--;
    }
    this.draw();
  }
  draw() {
    const march = this.busy && !this.calm ? 1 + (Math.floor(this.n / 2) % 2) : 0, up = this.hop ? [0, 2, 3, 2][this.hop % 4] : 0, key = [this.eyes, this.shut > 0, this.sad, march, up].join(); if (key === this.key) return; this.key = key;
    const g = this.canvas.getContext('2d'); g.clearRect(0, 0, W, H + UP); pose({ eyes: this.eyes, shut: this.shut > 0, sad: this.sad && !this.hop, foot: march }).forEach((r, y) => r.forEach((c, x) => { if (BOOT_INK[c]) { g.fillStyle = BOOT_INK[c]; g.fillRect(x, y + UP - up, 1, 1); } }));
  }
}
