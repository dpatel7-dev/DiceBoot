// The picture: your PC on a desk. Whatever needs you glows red (or yellow) with a ! over it, and Boot,
// the die in boots, hops over to it. Click a thing to see how it's doing.

import * as THREE from './vendor/three.js';
import { PI, V, clamp, buildRoom, buildThings, buildBoot, buildSign, fillShelf } from './desk.js';
import { world } from './dice.js';

const LOOK = {
  light: { sky: 0xdfe5f2, sun: 0xfff1da, sunI: 2.3, hemi: 0xffffff, ground: 0xb9a48c, hemiI: 0.85, fill: 0.5, env: 0.45, glow: 4, wall: 0xa9d8cf, floor: 0xd9b48a, wood: 0xf0d9b8 },
  dark: { sky: 0x171a28, sun: 0x9fb0ff, sunI: 0.85, hemi: 0x7f8bd0, ground: 0x4a3d52, hemiI: 1.35, fill: 0.3, env: 0.3, glow: 14, wall: 0x38417a, floor: 0x5a4a52, wood: 0xb99a7c },
};
// where Boot stands to point at each thing (x, y, z), and from how far round and how high up you look at it
const AT = {
  cpu: [[3.1, 0, 0.9], 0.05, 1.32], memory: [[3.1, 0, 0.9], 0.05, 1.32], storage: [[3.1, 0, 0.9], 0.05, 1.32], power: [[3.1, 0, 0.9], 0.08, 1.3], internet: [[4.8, 5, -0.8], 0.1, 1.28], sound: [[-3.6, 0, 0.1], 0.12, 1.25], printer: [[-5.55, 0, 0.6], 0.2, 1.15], screen: [[1.05, 0, 0.1], 0.06, 1.35],
  devices: [[-4.7, 0, 0.7], 0.1, 0.85], security: [[6.1, 0, 2.7], 0.15, 1.2], updates: [[-5.5, 0, 2.7], 0.2, 1.15], apps: [[-0.1, 6.46, -2.9], 0.1, 1.38], clock: [[-0.1, 5.2, -1.5], 0.08, 1.42],
};
const HOME = [4.7, 0, 2.5];
// where the ! goes, when it isn't the middle of the thing
const SIGN = { sound: [2.1, 2.2, -0.8], devices: [-1.7, 0.4, 1.5] };
const FACE = { cpu: 0.9, memory: 0.9, storage: 0.9, power: 0.9, internet: 0.5, sound: -0.5, printer: -0.7, screen: -0.5, devices: 0.6, security: -0.4, updates: -0.6, apps: -0.7, clock: 0.6 };

export class Stage {
  constructor(canvas, { calm = false, onPick = () => {}, onHover = () => {} } = {}) {
    Object.assign(this, { canvas, calm, onPick, onHover }); this.renderer = new THREE.WebGLRenderer({ canvas, antialias: true, powerPreference: 'low-power' });
    this.renderer.shadowMap.enabled = true; this.renderer.shadowMap.type = THREE.PCFShadowMap; this.renderer.toneMapping = THREE.ACESFilmicToneMapping;
    this.scene = new THREE.Scene(); this.camera = new THREE.PerspectiveCamera(30, 1, 0.5, 200); this.pad = [0, 0, 0];
    this.level = {}; this.busy = new Set(); this.weather = 'look'; this.part = null; this.off = [0, 0, 1]; this.cam = null; this.drawn = -1;
    this._lights(); this.room = buildRoom(); this.things = buildThings(); this.scene.add(this.room.root, this.things.root);
    this.beyond = new THREE.Mesh(new THREE.CircleGeometry(200, 48), new THREE.MeshBasicMaterial({ toneMapped: false })); this.beyond.rotation.x = -PI / 2; this.beyond.position.y = -7.6; this.scene.add(this.beyond);
    this.boot = buildBoot(); this.scene.add(this.boot.root); this.b = { at: V(...HOME), from: V(...HOME), to: V(...HOME), hop: 1, turn: -0.35, want: -0.35, tour: 0, rest: 0 }; this.boot.root.position.set(...HOME);
    this.signs = {}; for (const k of Object.keys(this.things.parts)) this.signs[k] = { bad: buildSign('#cf4a38', '#ffffff'), warn: buildSign('#f2a81d', '#2b2005') };
    this.scene.updateMatrixWorld(true); for (const [k, p] of Object.entries(this.things.parts)) { p.box = new THREE.Box3().setFromObject(p.g); for (const s of Object.values(this.signs[k])) { s.visible = false; this.scene.add(s); } }
    this.shelf(['gossip', 'pigeon', 'hum', 'scout', 'usual']); this._hands(); this.theme(false); this.resize();
    this.last = performance.now(); this.busyUntil = this.last + 4000; this.loop = (t) => { if (this.over_) return; requestAnimationFrame(this.loop); this._frame(t); };
    this.sizes = new ResizeObserver(() => this.resize()); this.sizes.observe(canvas.parentElement); requestAnimationFrame(this.loop);
  }

  _lights() {
    this.hemi = new THREE.HemisphereLight(0xffffff, 0xb9a48c, 1); this.sun = new THREE.DirectionalLight(0xffffff, 2); this.sun.position.set(-9, 17, 15); this.sun.castShadow = true; this.sun.shadow.mapSize.set(2048, 2048); this.sun.shadow.radius = 5; this.sun.shadow.bias = -0.0004; this.sun.shadow.normalBias = 0.04;
    const c = this.sun.shadow.camera; c.left = -14; c.right = 14; c.top = 13; c.bottom = -13; c.near = 1; c.far = 50; this.fill = new THREE.DirectionalLight(0xbfd0ff, 0.5); this.fill.position.set(12, 6, 12); this.lamp = new THREE.PointLight(0xffc27a, 0, 0, 1.5); this.lamp.position.set(-1.5, 9, 5); this.scene.add(this.hemi, this.sun, this.sun.target, this.fill, this.lamp);
    // something soft for the shiny parts to reflect
    const room = new THREE.Scene(); room.background = new THREE.Color(0x8c93ad); for (const [x, y, z, w, h, d, i] of [[0, 9, 0, 9, 0.2, 9, 5], [-9, 3, 3, 0.2, 7, 7, 2.5], [9, 3, -3, 0.2, 7, 7, 1.6], [0, 3, 9, 7, 7, 0.2, 1.8]]) { const m = new THREE.Mesh(new THREE.BoxGeometry(w, h, d), new THREE.MeshBasicMaterial({ color: new THREE.Color(i, i, i) })); m.position.set(x, y, z); room.add(m); }
    const p = new THREE.PMREMGenerator(this.renderer); this.scene.environment = p.fromScene(room, 0.06).texture; p.dispose();
  }

  // ── touching it ──
  _hands() {
    const c = this.canvas; let down = null, moved = 0, tick = 0; c.style.touchAction = 'none';
    c.addEventListener('pointerdown', (e) => { c.setPointerCapture(e.pointerId); down = [e.clientX, e.clientY]; moved = 0; });
    c.addEventListener('pointermove', (e) => {
      if (down) { const dx = e.clientX - down[0], dy = e.clientY - down[1]; moved += Math.abs(dx) + Math.abs(dy); down = [e.clientX, e.clientY]; this.off[0] = clamp(this.off[0] - dx * 0.005, -0.95, 0.95); this.off[1] = clamp(this.off[1] - dy * 0.004, -0.75, 0.3); if (moved > 6) this._over(null); this.wake(); return; }
      const now = performance.now(); if (now - tick < 40) return; tick = now; this._over(this._hit(e));
    });
    const up = (e) => { if (down && moved < 6 && e.type === 'pointerup') { const p = this._hit(e); if (p) this.onPick(p); } down = null; };
    c.addEventListener('pointerup', up); c.addEventListener('pointercancel', up); c.addEventListener('pointerleave', () => { if (!down) this._over(null); });
    c.addEventListener('wheel', (e) => { e.preventDefault(); this.off[2] = clamp(this.off[2] * Math.exp(clamp(e.deltaY, -120, 120) * 0.0014), 0.45, 1.5); this.wake(); }, { passive: false });
  }
  _hit(e) {
    const r = this.canvas.getBoundingClientRect(), ray = new THREE.Raycaster(); ray.setFromCamera({ x: (e.clientX - r.left) / r.width * 2 - 1, y: -(e.clientY - r.top) / r.height * 2 + 1 }, this.camera);
    const h = ray.intersectObjects([this.things.root, this.boot.root], true).find((x) => !x.object.userData.see); if (!h) return null; if (h.object.userData.part) return h.object.userData.part; let o = h.object; while (o && o !== this.boot.root) o = o.parent; if (o) return 'boot';
    return ['cpu', 'memory', 'storage', 'power'].map((k) => [this.things.parts[k].box.distanceToPoint(h.point), k]).sort((a, b) => a[0] - b[0])[0][1]; // the case itself: whatever is nearest inside it
  }
  _over(p) { this.canvas.style.cursor = p ? 'pointer' : ''; if (p !== this.over) { this.over = p; this.wake(); } this.onHover(p, p ? this.spot(p) : null); }
  /** Where a thing is on screen: the middle of its top, in pixels. */
  spot(p) { const v = V(0, 0, 0); if (p === 'boot') v.copy(this.boot.root.position).add(V(0, 2.1, 0)); else { const b = this.things.parts[p].box; b.getCenter(v); v.y = b.max.y + 0.1; } v.project(this.camera); const r = this.canvas.getBoundingClientRect(); return [r.left + (v.x + 1) / 2 * r.width, r.top + (1 - v.y) / 2 * r.height]; }

  // ── what the app tells it ──
  theme(dark) {
    const L = LOOK[dark ? 'dark' : 'light'], M = this.room.M; this.dark = dark; this.scene.background = new THREE.Color(L.sky); this.beyond.material.color.set(L.sky); this.sun.color.set(L.sun); this.sun.intensity = L.sunI; this.hemi.color.set(L.hemi); this.hemi.groundColor.set(L.ground); this.hemi.intensity = L.hemiI; this.fill.intensity = L.fill; this.scene.environmentIntensity = L.env; this.lamp.intensity = dark ? 60 : 0; this.things.X.glow.intensity = L.glow;
    M.wall.color.set(L.wall); M.floor.color.set(L.floor); M.wood.color.set(L.wood); M.plank.color.set(L.floor).multiplyScalar(0.9); this.drawn = -1; this.wake();
  }
  /** part: bad, warn, info, good, or nothing yet */
  state(levels, readings = {}) {
    this.level = levels; this.readings = readings; const all = Object.values(levels), bad = all.includes('bad'), warn = all.includes('warn'); this.weather = this.busy.size || !all.length ? 'look' : bad ? 'storm' : warn ? 'cloud' : 'sun'; this.drawn = -1;
    const m = /([\d.]+) (\w+) of ([\d.]+) (\w+)/.exec(readings.memory || ''), unit = { MB: 1 / 1024, GB: 1, TB: 1024 }; this.full = m ? clamp(m[1] * (unit[m[2]] || 1) / (m[3] * (unit[m[4]] || 1)), 0.05, 1) : 0.4; const c = /([\d.]+)%/.exec(readings.cpu || ''); this.load = c ? c[1] / 100 : 0.15; this._go(); this.wake();
  }
  checking(set) { const was = this.busy.size; this.busy = set; if (!!was !== !!set.size) this.state(this.level, this.readings); this.wake(); }
  focus(part) { if (part === this.part) return; this.part = part; this.off = [0, 0, 1]; this._go(); this.wake(1600); }
  shelf(ids) { const key = ids.join(); if (key === this.shelfKey) return; this.shelfKey = key; fillShelf(this.things.X, ids); const a = this.things.parts.apps; this.scene.updateMatrixWorld(true); a.box = new THREE.Box3().setFromObject(a.g); this.wake(); }
  /** How much of the picture is covered on the right, at the bottom and at the top (0 to 1). */
  cover(right, bottom, top) { this.pad = [right, bottom, top]; this.resize(); }
  jump() { if (this.b.hop >= 1) this._hop(this.b.to); this.wake(); }
  _worst() { for (const l of ['bad', 'warn']) for (const k of Object.keys(AT)) if (this.level[k] === l) return k; return null; }
  _go() { if (this.busy.size) return; const p = this.part || this._worst(); this._hopTo(p); }
  _hopTo(p) { const to = p ? AT[p][0] : HOME; this.b.want = p ? FACE[p] : -0.35; if (this.b.to.distanceTo(V(...to)) > 0.05) this._hop(V(...to)); }
  _hop(to) { const b = this.b; b.from.copy(this.boot.root.position); b.to.copy(to); b.hop = 0; b.time = this.calm ? 0.001 : clamp(0.38 + b.from.distanceTo(to) * 0.045, 0.4, 1); }

  /** Put it away for good. */
  stop() { this.over_ = true; this.sizes.disconnect(); this.renderer.dispose(); }

  // ── living ──
  wake(ms = 1200) { this.busyUntil = Math.max(this.busyUntil || 0, performance.now() + ms); }
  _frame(t) {
    if (document.hidden) { this.last = t; return; }
    const lively = t < this.busyUntil || this.busy.size || this.b.hop < 1, sleepy = !document.hasFocus(); if (!lively && t - this.last < (this.calm ? 1000 : sleepy ? 500 : 66)) return; // nothing much going on: leave the graphics card alone
    const dt = clamp((t - this.last) / 1000, 0, 0.066); this.last = t; this.step(dt, t / 1000); this.renderer.render(this.scene, this.camera);
  }
  step(dt, t) {
    const { parts, X } = this.things, still = this.calm, ease = (k) => (still ? 1 : 1 - Math.exp(-dt * k));
    // the little world on the screen, a few times a second
    const tick = still ? 0 : Math.floor(t * (this.weather === 'look' || this.weather === 'storm' ? 14 : 3)); if (tick !== this.drawn) { this.drawn = tick; world(X.screen.userData.cv, this.weather, this.dark, still ? 0 : t); X.screen.userData.t.needsUpdate = true; if (X.screen.userData.cv.width !== this.scrW) { this.scrW = X.screen.userData.cv.width; X.screen.userData.t.dispose(); } }
    X.fan.rotation.z -= dt * (still ? 0 : 3 + (this.load || 0.15) * 22); X.bars.forEach((b, i) => { const f = clamp((this.full || 0.4) * 4 - i, 0.06, 1); b.scale.y += (f - b.scale.y) * ease(4); b.position.y = -(1 - b.scale.y) * 0.85; });
    const now = new Date(), s = now.getSeconds(), m = now.getMinutes() + s / 60, h = now.getHours() % 12 + m / 60; X.hands[0].rotation.z = -h / 12 * PI * 2; X.hands[1].rotation.z = -m / 60 * PI * 2; X.hands[2].rotation.z = -s / 60 * PI * 2;
    const open = this.level.security === 'bad' || this.level.security === 'warn' ? 1 : 0; this.unlocked = (this.unlocked || 0) + (open - (this.unlocked || 0)) * ease(6); X.shackle.position.y = 1.05 + this.unlocked * 0.24; X.shackle.rotation.y = this.unlocked * 0.7;
    const net = this.level.internet, on = net === 'good' || net === 'info' || net === 'warn'; X.waves.forEach((w, i) => { w.material.opacity = !on ? 0 : still ? 0.8 : clamp(Math.sin(t * 2.4 - i * 0.8) * 0.6 + 0.45, 0.06, 0.95); }); X.leds.forEach((l, i) => { if (net !== 'bad') l.material.emissiveIntensity = still || i !== 1 ? 1 : Math.sin(t * 9) > -0.3 ? 1 : 0.15; });
    // red for broken, yellow for worth a look, blue while it's being looked at
    for (const [k, p] of Object.entries(parts)) {
      const l = this.busy.has(k) ? 'busy' : this.level[k], c = l === 'bad' ? 0xff2f1f : l === 'warn' ? 0xf2a81d : l === 'busy' ? 0x5a6bff : this.over === k || this.part === k ? 0xffffff : null, i = c === null ? 0 : l === 'bad' ? (still ? 0.5 : 0.42 + 0.26 * Math.sin(t * 4.5)) : l === 'warn' ? 0.2 + (still ? 0 : 0.07 * Math.sin(t * 3)) : l === 'busy' ? 0.3 + 0.2 * Math.sin(t * 9) : 0.045, hover = this.over === k ? 0.08 : 0;
      if (c === null) { if (p.lit) { p.lit = null; for (const x of p.mats) { x.emissive.copy(x.userData.e); x.emissiveIntensity = x.userData.i; x.color.copy(x.userData.c); } } } else { if (p.lit !== l) { p.lit = l || 'over'; const to = new THREE.Color(l === 'bad' ? 0xe5402e : 0xf2b03a), how = l === 'bad' ? 0.82 : l === 'warn' ? 0.5 : 0; for (const x of p.mats) { x.color.copy(x.userData.c).lerp(to, how); x.emissive.set(c); } } for (const x of p.mats) x.emissiveIntensity = i + hover; }
      for (const kind of ['bad', 'warn']) { const g = this.signs[k][kind], show = !this.busy.has(k) && this.level[k] === kind; g.visible = show; if (show) { const b = p.box, s = SIGN[k], size = kind === 'bad' ? 1.15 : 0.9; g.position.set(s ? s[0] : (b.min.x + b.max.x) / 2, (s ? s[1] : b.max.y) + 0.12 + (still ? 0 : Math.abs(Math.sin(t * 2.6)) * (kind === 'bad' ? 0.28 : 0.1)), s ? s[2] : b.max.z); g.scale.setScalar(size); } }
    }
    this._boot(dt, t); this._look(dt);
  }
  _boot(dt, t) {
    const b = this.b, B = this.boot, keys = [...this.busy], still = this.calm;
    if (keys.length && b.hop >= 1 && !still) { b.rest -= dt; if (b.rest <= 0) { b.rest = 0.16; const k = keys[b.tour++ % keys.length]; if (AT[k][0] !== this.stop) { this.stop = AT[k][0]; this._hopTo(k); } } } else if (!keys.length && this.stop) { this.stop = null; this._go(); }
    if (b.hop < 1) { b.hop = Math.min(1, b.hop + dt / b.time); const f = b.hop, e = f * f * (3 - 2 * f), high = 1.1 + b.from.distanceTo(b.to) * 0.16 + Math.max(0, b.to.y - b.from.y) * 0.35; B.root.position.lerpVectors(b.from, b.to, e); B.root.position.y += Math.sin(f * PI) * high; B.body.rotation.x = Math.sin(f * PI) * 0.22; B.feet.forEach((x, i) => { x.rotation.x = Math.sin(f * PI) * (i ? 0.6 : -0.35); }); b.land = 1; }
    else { B.body.rotation.x = 0; B.feet.forEach((x) => { x.rotation.x = 0; }); }
    b.land = Math.max(0, (b.land || 0) - dt * (b.hop >= 1 ? 4 : 0)); const squash = b.hop >= 1 ? Math.sin(b.land * PI) * 0.13 : 0, breath = still ? 0 : Math.sin(t * 1.9) * 0.012; B.body.scale.set(1 + squash * 0.6, 1 - squash + breath, 1 + squash * 0.6); B.body.position.y = 0.42 + 0.68 * (1 - squash + breath);
    b.turn += (b.want - b.turn) * (still ? 1 : 1 - Math.exp(-dt * 7)); B.root.rotation.y = b.turn; const bad = Object.values(this.level).includes('bad');
    B.feel(keys.length ? 'look' : !still && t % 4.3 < 0.14 ? 'blink' : bad ? 'worried' : 'happy');
  }
  /** How far away to stand to see all of a box from this direction. (From roombi.) */
  _fit(b, at, th, ph, tx, ty) { const s = Math.sin(ph), dir = V(Math.sin(th) * s, Math.cos(ph), Math.cos(th) * s), right = V(Math.cos(th), 0, -Math.sin(th)), up = dir.clone().cross(right), p = V(0, 0, 0); let r = 1; for (let i = 0; i < 8; i++) { p.set(i & 1 ? b.max.x : b.min.x, i & 2 ? b.max.y : b.min.y, i & 4 ? b.max.z : b.min.z).sub(at); const f = p.dot(dir); r = Math.max(r, Math.abs(p.dot(right)) / tx + f, Math.abs(p.dot(up)) / ty + f); } return r; }
  _look(dt) {
    const [pr, pb, pt] = this.pad, ty = Math.tan(this.camera.fov * PI / 360), tx = ty * this.camera.aspect, k = this.calm || !this.cam ? 1 : 1 - Math.exp(-dt * 4.2), part = this.part && this.things.parts[this.part], spot = part ? AT[this.part] : null, box = new THREE.Box3();
    if (part) { box.copy(part.box).expandByVector(V(1.3, 0.9, 0.4)); const s = V(0, 0, 0); box.getSize(s); if (s.x < 5.4) box.expandByVector(V((5.4 - s.x) / 2, 0, 0)); if (s.y < 4) box.expandByVector(V(0, (4 - s.y) / 2, 0)); if (box.min.y < -0.6) box.min.y = -0.6; } else { box.min.set(-9.3, -0.7, -3.4); box.max.set(9.3, 8.9, 3.9); }
    const th = clamp((spot ? spot[1] : 0.1) + this.off[0], -1, 1), ph = clamp((spot ? spot[2] : 1.24) + this.off[1], 0.55, 1.5), at = box.getCenter(V(0, 0, 0)), r = this._fit(box, at, th, ph, tx * (1 - pr) * 0.95, ty * (1 - pb - pt) * 0.96) * this.off[2];
    if (!this.cam) this.cam = { th, ph, r: r * 1.12, at: at.clone() }; const c = this.cam, d = Math.abs(c.r - r) + c.at.distanceTo(at) + Math.abs(c.th - th) * 9; if (d > 0.04) this.wake(300); c.th += (th - c.th) * k; c.ph += (ph - c.ph) * k; c.r += (r - c.r) * k; c.at.lerp(at, k);
    const s = Math.sin(c.ph); this.camera.position.set(c.at.x + Math.sin(c.th) * s * c.r, c.at.y + Math.cos(c.ph) * c.r, c.at.z + Math.cos(c.th) * s * c.r); this.camera.lookAt(c.at);
  }
  resize() {
    const el = this.canvas.parentElement, w = Math.max(50, el.clientWidth), h = Math.max(50, el.clientHeight), [pr, pb, pt] = this.pad; this.renderer.setPixelRatio(Math.min(devicePixelRatio || 1, 2)); this.renderer.setSize(w, h, false); this.camera.aspect = w / h;
    this.camera.setViewOffset(w, h, w * pr / 2, h * (pb - pt) / 2, w, h); this.camera.updateProjectionMatrix(); this.wake();
  }
}
