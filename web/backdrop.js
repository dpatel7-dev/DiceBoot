// What's behind the menu: one of DiceOS's twelve worlds, drawn in big pixels and gently moving. Which one, and the
// shape of its land, is different every time. Detailed is DiceOS's Traced mode: painted by hand, with things going on.

import { keep } from './host.js';

export const WORLDS = { hills: 'Windy hills', mountains: 'Mountain lake', beach: 'The beach', city: 'The city', forest: 'Misty forest', autumn: 'Autumn', desert: 'The desert', garden: 'The garden', ice: 'The far north', deep: 'Under the sea', meadow: 'The meadow', pond: 'Lily pond' };
const FPS = 20;

export class Backdrop {
  constructor(canvas, o) {
    Object.assign(this, { canvas, g: canvas.getContext('2d'), night: false, detail: true, calm: false, last: 0 }, o); this.pick(o.world);
    addEventListener('resize', () => { clearTimeout(this.wait); this.wait = setTimeout(() => this.paint(), 180); });
    document.addEventListener('visibilitychange', () => { if (!document.hidden) this.go(); });
  }
  get name() { return WORLDS[this.world]; }
  /** The next world. Every one gets a turn before any comes round again. */
  pick(want) {
    let bag = (keep.get('worlds') || []).filter((w) => WORLDS[w]); if (!bag.length) bag = Object.keys(WORLDS).filter((w) => w !== this.world);
    this.world = WORLDS[want] ? want : bag[Math.floor(Math.random() * bag.length)]; keep.set('worlds', bag.filter((w) => w !== this.world)); this.seed = Math.random().toString(36).slice(2);
  }
  shuffle() { this.pick(); this.paint(true); }
  set(o) { const was = `${this.night}${this.detail}${this.calm}`; Object.assign(this, o); if (was !== `${this.night}${this.detail}${this.calm}`) this.paint(true); }

  /** Paint the world once; tick() then adds what moves. */
  paint(fade) {
    const cell = Math.max(2, Math.round(innerWidth / 440)), W = Math.ceil(innerWidth / cell), H = Math.ceil(innerHeight / cell), c = this.canvas; if (W < 2 || H < 2) return;
    if (fade && this.scape && !this.calm) this.leave();
    c.width = W; c.height = H; c.style.width = `${W * cell}px`; c.style.height = `${H * cell}px`;
    try { this.scape = new window.DiceGfx.Scape({ world: this.world, night: this.night, W, H, seed: this.seed, traced: this.detail }); this.scape.draw(this.g, performance.now() / 1000, this.calm); } catch (e) { this.scape = null; console.warn('No background:', e); }
    this.go();
  }
  /** The old picture fades off the new one. */
  leave() {
    const c = this.canvas, o = document.createElement('canvas'); o.width = c.width; o.height = c.height; o.style.cssText = c.style.cssText; o.className = 'leaving'; o.getContext('2d').drawImage(c, 0, 0);
    for (const x of c.parentNode.querySelectorAll('.leaving')) x.remove(); c.after(o); setTimeout(() => o.remove(), 700);
  }
  go() { if (!this.on && this.scape && !this.calm) { this.on = true; requestAnimationFrame((t) => this.tick(t)); } }
  tick(now) {
    if (document.hidden || this.calm || !this.scape) { this.on = false; return; }
    if (now - this.last >= 1000 / FPS - 2) { this.last = now; this.scape.draw(this.g, now / 1000, false); }
    requestAnimationFrame((t) => this.tick(t));
  }
}
