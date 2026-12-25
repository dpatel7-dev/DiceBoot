// Everything on the desk, piece by piece. One unit is 10 cm. You're sitting in front, at +Z.
// Each thing belongs to a part from know.js, so the app can light it up, point at it and open it.

import * as THREE from './vendor/three.js';
import { toCreasedNormals } from './vendor/three.js';
import { APPS } from './shelf.js';

export const PI = Math.PI, V = (x, y, z) => new THREE.Vector3(x, y, z), clamp = (v, a, b) => Math.min(b, Math.max(a, v));
export const mat = (color, o = {}) => new THREE.MeshStandardMaterial({ color, roughness: 0.6, metalness: 0.04, ...o });
export const mesh = (g, m, x = 0, y = 0, z = 0) => { const k = new THREE.Mesh(g, m); k.position.set(x, y, z); k.castShadow = true; k.receiveShadow = true; return k; };
/** A box with soft edges, seen from above: a rounded outline, pushed up with a small bevel. (From roombi.) */
export const soft = (w, h, d, r = 0.08) => {
  const s = new THREE.Shape(), a = w / 2 - r, b = d / 2 - r, c = Math.max(0.001, r * 0.9);
  s.moveTo(-a, -b - c); s.lineTo(a, -b - c); s.quadraticCurveTo(a + c, -b - c, a + c, -b); s.lineTo(a + c, b); s.quadraticCurveTo(a + c, b + c, a, b + c); s.lineTo(-a, b + c); s.quadraticCurveTo(-a - c, b + c, -a - c, b); s.lineTo(-a - c, -b); s.quadraticCurveTo(-a - c, -b - c, -a, -b - c);
  const k = Math.min(r, h * 0.4), g = new THREE.ExtrudeGeometry(s, { depth: Math.max(0.001, h - k * 0.6), bevelEnabled: true, bevelThickness: k * 0.3, bevelSize: k * 0.1, bevelSegments: 2, curveSegments: 6 });
  g.rotateX(-PI / 2); g.translate(0, -(h - k * 0.6) / 2, 0); return toCreasedNormals(g, 0.9);
};
/** The same, standing up and facing you. */
export const slab = (w, h, d, r = 0.08) => { const g = soft(w, d, h, r); g.rotateX(PI / 2); return g; };
const tube = (r, h, n = 24) => new THREE.CylinderGeometry(r, r, h, n);
/** A picture to stick on something, facing you. */
export function sticker(w, h, px, draw, crisp = false) {
  const cv = document.createElement('canvas'); cv.width = px; cv.height = Math.round(px * h / w); draw(cv.getContext('2d'), cv.width, cv.height);
  const t = new THREE.CanvasTexture(cv); t.colorSpace = THREE.SRGBColorSpace; if (crisp) { t.magFilter = t.minFilter = THREE.NearestFilter; t.generateMipmaps = false; } else t.anisotropy = 8;
  const m = new THREE.Mesh(new THREE.PlaneGeometry(w, h), new THREE.MeshBasicMaterial({ map: t, transparent: true, depthWrite: false, polygonOffset: true, polygonOffsetFactor: -2, toneMapped: false })); m.userData.cv = cv; m.userData.t = t; return m;
}

/** The room round the desk: floor, wall, rug and the desk itself. None of these are clickable. */
export function buildRoom() {
  const g = new THREE.Group(), M = { wall: mat(0xa9d8cf, { roughness: 0.95 }), trim: mat(0xffffff, { roughness: 0.7 }), floor: mat(0xd9b48a, { roughness: 0.85 }), plank: mat(0xcfa679, { roughness: 0.85 }), wood: mat(0xf0d9b8, { roughness: 0.7 }), leg: mat(0x2a2f45, { roughness: 0.5 }) };
  g.add(mesh(slab(20.6, 17, 0.4, 0.3), M.wall, 0, 1.3, -3.9)); g.add(mesh(new THREE.BoxGeometry(20.2, 0.7, 0.14), M.trim, 0, -6.75, -3.63));
  g.add(mesh(soft(20.6, 0.4, 11.4, 0.3), M.floor, 0, -7.3, 1.6)); for (let i = 0; i < 6; i++) { const p = mesh(new THREE.BoxGeometry(20.2, 0.02, 0.05), M.plank, 0, -7.09, -2.4 + i * 1.7); p.castShadow = false; g.add(p); }
  ['#0f7d70', '#4a59d6', '#f2a81d', '#cf4a38', '#b03a76', '#4a59d6', '#0f7d70'].forEach((c, i) => g.add(mesh(new THREE.BoxGeometry(1.5, 0.08, 5.4), mat(new THREE.Color(c), { roughness: 1 }), -4.5 + i * 1.5, -7.04, 3)));
  g.add(mesh(soft(18.6, 0.5, 7.4, 0.22), M.wood, 0, -0.25, 0.35)); for (const [x, z] of [[-8.6, -2.6], [8.6, -2.6], [-8.6, 3.3], [8.6, 3.3]]) g.add(mesh(tube(0.17, 6.6), M.leg, x, -3.8, z));
  // a mug, because every desk has one
  const mug = mat(0x4a59d6, { roughness: 0.35 }), c = new THREE.Group(); c.add(mesh(new THREE.LatheGeometry([[0, 0], [0.34, 0], [0.38, 0.05], [0.38, 0.8], [0.33, 0.8], [0.32, 0.1], [0, 0.1]].map(([x, y]) => new THREE.Vector2(x, y)), 36), mug)); const tea = mesh(new THREE.CircleGeometry(0.33, 28), mat(0x5b3320, { roughness: 0.25 }), 0, 0.66, 0); tea.rotation.x = -PI / 2; const ear = mesh(new THREE.TorusGeometry(0.2, 0.055, 10, 24), mug, 0.46, 0.42, 0); c.add(tea, ear); c.position.set(-4.75, 0, 1.9); c.rotation.y = -0.5; g.add(c);
  return { root: g, M };
}

/** The things you can click. → { parts: { name: { g, mats, spin… } } } */
export function buildThings() {
  const root = new THREE.Group(), parts = {}, X = {};
  const P = (name) => { const p = parts[name] = { g: new THREE.Group(), mats: [] }; root.add(p.g); p.m = (c, o) => { const m = mat(c, o); p.mats.push(m); m.userData = { e: m.emissive.clone(), i: m.emissiveIntensity, c: m.color.clone() }; return m; }; p.add = (...ms) => { p.g.add(...ms); return ms[0]; }; return p; };
  const DARK = 0x2a2f45, PALE = 0xf4f3f8;

  { // the screen
    const p = P('screen'), f = p.m(DARK, { roughness: 0.45 }); p.g.position.set(-1.7, 0, -1.5);
    p.add(mesh(slab(6.3, 3.86, 0.3, 0.16), f, 0, 3.25, 0), mesh(new THREE.BoxGeometry(0.6, 1.6, 0.22), f, 0, 1, -0.22), mesh(soft(2.3, 0.14, 1.3, 0.3), f, 0, 0.07, -0.1));
    X.screen = sticker(5.9, 3.32, 128, () => {}, true); X.screen.position.set(0, 3.3, 0.17); X.screen.material.transparent = false; X.screen.material.depthWrite = true; const light = mesh(new THREE.CircleGeometry(0.045, 12), p.m(0x59d6a5, { emissive: 0x59d6a5, emissiveIntensity: 1 }), 0, 1.42, 0.17); p.add(X.screen, light);
  }
  { // speakers
    const p = P('sound'), b = p.m(PALE, { roughness: 0.5 }), k = p.m(DARK, { roughness: 0.8 }), r = p.m(0x55b8ad); X.cones = [];
    for (const x of [-5.5, 2.1]) { const g = new THREE.Group(); g.position.set(x, 0, -1.35); g.rotation.y = x < 0 ? 0.16 : -0.16; g.add(mesh(slab(1.12, 2.15, 1, 0.2), b, 0, 1.08, 0)); for (const [y, s] of [[0.72, 0.4], [1.62, 0.21]]) { const c = mesh(tube(s, 0.06, 36), k, 0, y, 0.52), ring = mesh(new THREE.TorusGeometry(s, 0.045, 10, 40), r, 0, y, 0.54), dome = mesh(new THREE.SphereGeometry(s * 0.4, 20, 12), r, 0, y, 0.5); c.rotation.x = PI / 2; g.add(c, ring, dome); if (s > 0.3) X.cones.push(dome); } p.add(g); }
  }
  { // keyboard and mouse
    const p = P('devices'), b = p.m(PALE), key = p.m(0xffffff, { roughness: 0.5 }), o = new THREE.Object3D(), spots = []; p.add(mesh(soft(4.9, 0.2, 1.75, 0.16), b, -1.7, 0.1, 1.55));
    const rows = [Array(14).fill(1), [1.5, ...Array(12).fill(1), 1.5 - 1], [1.8, ...Array(10).fill(1), 2.2], [1.3, 1.3, 1.3, 5.6, 1.3, 1, 1, 1.2]]; rows.forEach((r, j) => { let x = -2.3; const k = 4.6 / r.reduce((a, c) => a + c, 0); for (const w of r) { spots.push([x + w * k / 2, w * k - 0.06, j]); x += w * k; } });
    const keys = new THREE.InstancedMesh(soft(1, 0.12, 0.3, 0.05), key, spots.length); keys.castShadow = true; spots.forEach(([x, w, j], i) => { o.position.set(-1.7 + x, 0.25, 0.96 + j * 0.385); o.scale.set(w, 1, 1); o.updateMatrix(); keys.setMatrixAt(i, o.matrix); keys.setColorAt(i, new THREE.Color(i === 0 ? 0xf2a81d : j === 2 && w > 0.6 && x > 1 ? 0x2fb5a3 : (i * 7) % 13 === 0 ? 0xe4e7f6 : 0xffffff)); }); keys.computeBoundingSphere(); p.add(keys);
    const pad = mesh(soft(2, 0.05, 1.9, 0.2), p.m(0x4a59d6, { roughness: 0.95 }), 2.15, 0.03, 1.5), body = mesh(new THREE.SphereGeometry(0.5, 32, 20), p.m(DARK, { roughness: 0.4 }), 2.15, 0.12, 1.5), wheel = mesh(tube(0.11, 0.09, 18), p.m(0xf2a81d), 2.15, 0.4, 1.2); body.scale.set(0.72, 0.62, 1.12); wheel.rotation.z = PI / 2; p.add(pad, body, wheel);
  }
  { // printer
    const p = P('printer'), b = p.m(PALE, { roughness: 0.5 }), d = p.m(DARK), w = p.m(0xffffff, { side: THREE.DoubleSide }); p.g.position.set(-7.6, 0, -0.9); p.g.rotation.y = 0.12;
    const back = mesh(new THREE.BoxGeometry(2, 1.3, 0.03), w, 0, 2.15, -0.85), out = mesh(new THREE.BoxGeometry(1.9, 0.02, 1), w, 0, 0.5, 1.45); back.rotation.x = -0.32; out.rotation.x = 0.1; X.paper = out;
    p.add(mesh(soft(2.9, 1.3, 2.2, 0.24), b, 0, 0.72, 0), mesh(soft(2.5, 0.22, 1.7, 0.2), d, 0, 1.44, -0.1), mesh(new THREE.BoxGeometry(2.15, 0.26, 0.1), d, 0, 0.62, 1.07), back, out, mesh(soft(2.2, 0.08, 0.9, 0.1), b, 0, 0.36, 1.35)); X.lamp = mesh(new THREE.CircleGeometry(0.07, 16), p.m(0x59d6a5, { emissive: 0x59d6a5, emissiveIntensity: 1 }), 1.1, 1.1, 1.12); p.add(X.lamp);
  }
  { // the case: its glass side faces you
    const G = new THREE.Group(); root.add(G); G.position.set(6, 0, -0.9); G.rotation.y = -0.1; X.tower = G;
    const W = 4.5, H = 4.9, D = 2.2, shell = mat(DARK, { roughness: 0.45 }), inner = mat(0x3a4160, { roughness: 0.7 }), feet = mat(0x14161f); X.shell = [shell, inner];
    G.add(mesh(new THREE.BoxGeometry(W, H - 0.3, 0.1), inner, 0, H / 2 + 0.05, -D / 2), mesh(soft(W + 0.14, 0.2, D + 0.14, 0.14), shell, 0, H, 0), mesh(soft(W + 0.14, 0.2, D + 0.14, 0.14), shell, 0, 0.24, 0), mesh(new THREE.BoxGeometry(0.14, H - 0.3, D), shell, -W / 2, H / 2 + 0.1, 0), mesh(new THREE.BoxGeometry(0.14, H - 0.3, D), shell, W / 2, H / 2 + 0.1, 0));
    for (const x of [-1.7, 1.7]) for (const z of [-0.7, 0.7]) G.add(mesh(tube(0.16, 0.16), feet, x, 0.08, z));
    const board = mesh(new THREE.BoxGeometry(2.9, 3, 0.08), mat(0x1f8a68, { roughness: 0.7 }), -0.55, 3.1, -D / 2 + 0.12); G.add(board); for (const [x, y, w, h] of [[-1.7, 4.2, 0.35, 0.7], [-0.4, 2.0, 1.7, 0.08], [0.35, 3.9, 0.12, 0.8]]) G.add(mesh(new THREE.BoxGeometry(w, h, 0.18), mat(0x12241f), x, y, -D / 2 + 0.2));
    X.glass = mesh(new THREE.BoxGeometry(W - 0.16, H - 0.36, 0.05), new THREE.MeshStandardMaterial({ color: 0xbfd0ff, roughness: 0.05, metalness: 0.1, transparent: true, opacity: 0.13, depthWrite: false }), 0, H / 2 + 0.12, D / 2 - 0.02); X.glass.castShadow = false; X.glass.userData.see = true; G.add(X.glass);
    X.glow = new THREE.PointLight(0xc9d6ff, 5, 6, 1.4); X.glow.position.set(0.2, 3.4, 0.7); G.add(X.glow);
    const into = (p) => { G.add(p.g); return p; };
    { const p = into(P('cpu')), ring = p.m(0x6c7be8, { emissive: 0x6c7be8, emissiveIntensity: 0.25 }); p.g.position.set(-0.85, 3.5, -0.5); X.fan = new THREE.Group(); const blade = new THREE.BoxGeometry(0.2, 0.46, 0.05); for (let i = 0; i < 7; i++) { const b = mesh(blade, p.m(0xe9ecf8, { roughness: 0.4 }), 0, 0.33, 0), a = new THREE.Group(); b.rotation.y = 0.6; a.rotation.z = i / 7 * PI * 2; a.add(b); X.fan.add(a); } const hub = mesh(tube(0.17, 0.14), p.m(0xf2a81d), 0, 0, 0.02); hub.rotation.x = PI / 2; X.fan.add(hub); X.fan.position.z = 0.42; p.add(mesh(new THREE.BoxGeometry(1.35, 1.35, 0.55), p.m(0xc3c9df, { metalness: 0.5, roughness: 0.35 })), mesh(new THREE.TorusGeometry(0.64, 0.075, 12, 48), ring, 0, 0, 0.42), X.fan); }
    { const p = into(P('memory')); p.g.position.set(0.42, 3.5, -0.55); X.bars = []; [0x0f9a89, 0xb03a76, 0x0f9a89, 0xb03a76].forEach((c, i) => { const x = i * 0.24, top = mesh(new THREE.BoxGeometry(0.13, 1.7, 0.08), p.m(0xffffff, { emissive: new THREE.Color(c), emissiveIntensity: 0.6 }), x, 0, 0.36); X.bars.push(top); p.add(mesh(new THREE.BoxGeometry(0.15, 1.75, 0.62), p.m(c)), top).position.x = x; }); }
    { const p = into(P('storage')); p.g.position.set(1.62, 2.55, -0.35); p.add(mesh(slab(0.95, 1.35, 0.26, 0.08), p.m(0x4a59d6, { roughness: 0.4 })), mesh(slab(0.7, 0.55, 0.05, 0.04), p.m(0xffffff), 0, 0.26, 0.14)); X.drive = mesh(new THREE.BoxGeometry(0.6, 0.12, 0.04), p.m(0x59d6a5, { emissive: 0x59d6a5, emissiveIntensity: 0.9 }), 0, -0.36, 0.15); p.add(X.drive); }
    { const p = into(P('power')); p.g.position.set(-1.1, 0.98, -0.1); const c = mesh(tube(0.42, 0.06, 32), p.m(0x14161f), 0.45, 0, 0.76); c.rotation.x = PI / 2; p.add(mesh(soft(1.95, 1.1, 1.5, 0.08), p.m(0xf2a81d, { roughness: 0.45 })), c, mesh(new THREE.TorusGeometry(0.42, 0.04, 8, 32), p.m(0xffffff), 0.45, 0, 0.78)); const z = sticker(0.62, 0.62, 64, (g) => { g.fillStyle = '#2b2005'; g.beginPath(); for (const [x, y] of [[36, 4], [14, 36], [30, 36], [24, 60], [50, 26], [34, 26]]) g.lineTo(x, y); g.fill(); }); z.position.set(-0.48, 0, 0.76); p.add(z);
      for (const [c, x, y, a] of [[0xcf4a38, 0.2, 2.1, 0.9], [0xf2a81d, 0.05, 2.0, 1.1], [0x14161f, 0.35, 2.2, 0.7]]) p.add(mesh(new THREE.TubeGeometry(new THREE.CatmullRomCurve3([V(0.9, 0.2, -0.2), V(1.7, 0.4, a * 0.35), V(2.2 + x * 0.6, y * 0.6, -0.1), V(1.9 + x, y, -0.7)]), 24, 0.05, 6), p.m(c, { roughness: 0.8 }))); }
    { // the card that draws the picture belongs to the screen
      const s = parts.screen, card = new THREE.Group(); card.position.set(-0.3, 1.98, -0.25); G.add(card); card.add(mesh(new THREE.BoxGeometry(2.7, 0.42, 1), s.m(0xb03a76, { roughness: 0.45 })), mesh(new THREE.BoxGeometry(2.3, 0.1, 0.03), s.m(0xffffff, { emissive: 0xff9cc6, emissiveIntensity: 0.4 }), 0, 0, 0.51)); card.traverse((o) => { o.userData.part = 'screen'; }); X.card = card; }
    { // the router, on top
      const p = into(P('internet')), b = p.m(PALE, { roughness: 0.45 }), a = p.m(DARK); p.g.position.set(0.65, H + 0.1, -0.1); p.add(mesh(soft(2.3, 0.42, 1.25, 0.2), b, 0, 0.21, 0)); for (const x of [-0.85, 0.85]) { const t = mesh(tube(0.07, 1.35, 14), a, x * 1.12, 1, -0.42); t.rotation.z = -x * 0.3; p.add(t); }
      X.leds = [-0.6, -0.36, -0.12].map((x) => p.add(mesh(new THREE.CircleGeometry(0.055, 14), p.m(0x59d6a5, { emissive: 0x59d6a5, emissiveIntensity: 1 }), x, 0.22, 0.64)));
      X.waves = [0.34, 0.62, 0.9].map((r) => { const w = new THREE.Mesh(new THREE.TorusGeometry(r, 0.055, 8, 28, PI * 0.5), new THREE.MeshBasicMaterial({ color: 0x0f9a89, transparent: true, opacity: 0, toneMapped: false })); w.rotation.z = PI * 0.25; w.position.set(0, 0.62, -0.1); w.userData.see = true; p.g.add(w); return w; }); }
  }
  { // padlock
    const p = P('security'), gold = p.m(0xf2a81d, { roughness: 0.35, metalness: 0.25 }), steel = p.m(0xd6dbe4, { roughness: 0.25, metalness: 0.7 }); p.g.position.set(7.9, 0, 2.35); p.g.rotation.y = -0.3; X.shackle = new THREE.Group();
    X.shackle.add(mesh(new THREE.TorusGeometry(0.38, 0.105, 14, 32, PI), steel, 0, 0.42, 0), mesh(tube(0.105, 0.5, 16), steel, -0.38, 0.18, 0), mesh(tube(0.105, 0.5, 16), steel, 0.38, 0.18, 0)); X.shackle.position.y = 1.05; const hole = sticker(0.4, 0.56, 40, (g) => { g.fillStyle = '#2b2005'; g.beginPath(); g.arc(20, 18, 11, 0, 7); g.fill(); g.fillRect(15, 22, 10, 28); }); hole.position.set(0, 0.55, 0.26); p.add(mesh(slab(1.25, 1.1, 0.5, 0.22), gold, 0, 0.56, 0), X.shackle, hole);
  }
  { // the parcel of updates
    const p = P('updates'), c = p.m(0xc9935a, { roughness: 0.9 }), t = p.m(0xf0d6a8, { roughness: 0.6 }); p.g.position.set(-7.2, 0, 2.45); p.g.rotation.y = 0.3; p.add(mesh(soft(1.75, 1.2, 1.4, 0.05), c, 0, 0.6, 0), mesh(new THREE.BoxGeometry(0.34, 1.215, 1.415), t, 0, 0.605, 0));
    const s = sticker(0.6, 0.6, 64, (g) => { g.fillStyle = '#fff'; g.fillRect(0, 0, 64, 64); g.strokeStyle = '#4a59d6'; g.lineWidth = 7; g.lineCap = 'round'; g.beginPath(); g.arc(32, 32, 17, 0.5, 5.4); g.stroke(); g.fillStyle = '#4a59d6'; g.beginPath(); g.moveTo(38, 8); g.lineTo(54, 22); g.lineTo(36, 27); g.fill(); }); s.position.set(0.5, 0.72, 0.712); p.add(s);
  }
  { // the clock on the wall: it tells the real time
    const p = P('clock'); p.g.position.set(3.1, 7.55, -3.6); const rim = mesh(tube(1.16, 0.24, 48), p.m(DARK, { roughness: 0.4 })), face = mesh(tube(1.02, 0.26, 48), p.m(0xffffff)); rim.rotation.x = face.rotation.x = PI / 2; p.add(rim, face); const k = p.m(DARK); for (let i = 0; i < 12; i++) { const a = i / 12 * PI * 2, t = mesh(new THREE.BoxGeometry(i % 3 ? 0.05 : 0.09, i % 3 ? 0.12 : 0.22, 0.02), k, Math.sin(a) * 0.84, Math.cos(a) * 0.84, 0.14); t.rotation.z = -a; t.castShadow = false; p.add(t); }
    const hand = (w, l, c, z) => { const g = new THREE.Group(), b = mesh(new THREE.BoxGeometry(w, l, 0.03), p.m(c), 0, l / 2 - 0.08, z); g.add(b); p.add(g); return g; }; X.hands = [hand(0.12, 0.6, DARK, 0.16), hand(0.09, 0.86, DARK, 0.19), hand(0.035, 0.9, 0xcf4a38, 0.22)]; p.add(mesh(new THREE.SphereGeometry(0.08, 14, 10), p.m(0xcf4a38), 0, 0, 0.23));
  }
  { // the shelf of apps
    const p = P('apps'), w = p.m(0xf0d9b8), b = p.m(DARK); p.g.position.set(-4.5, 6.35, -3); p.add(mesh(soft(9.2, 0.22, 1.35, 0.1), w, 0.8, 0, 0), mesh(new THREE.BoxGeometry(0.16, 0.7, 0.16), b, -3, -0.35, -0.5), mesh(new THREE.BoxGeometry(0.16, 0.7, 0.16), b, 4.6, -0.35, -0.5)) /* the end is left free for Boot */; X.animals = new THREE.Group(); p.add(X.animals); X.voxel = p.m(0xffffff, { roughness: 0.75 });
  }
  for (const [name, p] of Object.entries(parts)) p.g.traverse((o) => { o.userData.part = o.userData.part || name; });
  return { root, parts, X };
}

/** The animals of the apps you have, in little blocks, on the shelf. */
export function fillShelf(X, ids) {
  for (const k of [...X.animals.children]) { X.animals.remove(k); k.geometry.dispose(); }
  const list = ids.map((id) => APPS.find((a) => a.id === id)).filter(Boolean).slice(0, 5), o = new THREE.Object3D(), k = 0.112; let x = -3.5;
  const wide = list.reduce((s, a) => s + a.mini[0].length * k, 0), gap = clamp((7 - wide) / Math.max(1, list.length - 1), 0.1, 1.2);
  for (const a of list) {
    const cells = []; a.mini.forEach((r, y) => [...r].forEach((c, i) => { if (a.ink[c]) cells.push([i, a.mini.length - 1 - y, a.ink[c]]); })); const low = Math.min(...cells.map((c) => c[1]));
    const m = new THREE.InstancedMesh(new THREE.BoxGeometry(k, k, k * 3.4), X.voxel, cells.length); m.castShadow = true; m.receiveShadow = true;
    cells.forEach(([i, y, c], n) => { o.position.set(x + (i + 0.5) * k, 0.11 + (y - low + 0.5) * k, 0.05); o.updateMatrix(); m.setMatrixAt(n, o.matrix); m.setColorAt(n, new THREE.Color(c)); }); m.computeBoundingSphere(); m.userData.part = 'apps'; X.animals.add(m); x += a.mini[0].length * k + gap;
  }
}

/** Boot: a black die in orange boots, who shows you round. */
export function buildBoot() {
  const g = new THREE.Group(), body = new THREE.Group(), S = 1.36, die = mat(0x232735, { roughness: 0.38 }), edge = mat(0xf2a81d, { roughness: 0.6 }), sole = mat(0x8a5410, { roughness: 0.8 });
  const cube = mesh(soft(S, S, S, 0.2), die, 0, 0, 0); body.add(cube);
  const face = sticker(S * 0.86, S * 0.86, 12, () => {}, true); face.position.z = S / 2 + 0.012; body.add(face);
  const pips = (list) => (c) => { c.fillStyle = '#fff'; for (const [x, y] of list) { c.beginPath(); c.arc(x * 64, y * 64, 8.5, 0, 7); c.fill(); } };
  const top = sticker(S * 0.8, S * 0.8, 64, pips([[0.2, 0.2], [0.5, 0.5], [0.8, 0.8]])), left = sticker(S * 0.8, S * 0.8, 64, pips([[0.2, 0.2], [0.8, 0.8], [0.8, 0.2], [0.2, 0.8], [0.5, 0.5]])), right = sticker(S * 0.8, S * 0.8, 64, pips([[0.25, 0.25], [0.75, 0.75]])); top.rotation.x = -PI / 2; top.position.y = S / 2 + 0.012; left.rotation.y = -PI / 2; left.position.x = -S / 2 - 0.012; right.rotation.y = PI / 2; right.position.x = S / 2 + 0.012; body.add(top, left, right);
  const feet = [-0.33, 0.33].map((x) => { const f = new THREE.Group(); f.add(mesh(soft(0.42, 0.34, 0.5, 0.1), edge, 0, 0.27, -0.03), mesh(soft(0.42, 0.22, 0.7, 0.12), edge, 0, 0.16, 0.06), mesh(soft(0.47, 0.08, 0.76, 0.12), sole, 0, 0.04, 0.06)); f.position.x = x; g.add(f); return f; });
  body.position.y = 0.42 + S / 2; g.add(body);
  let mood = '';
  /** happy, blink, worried, look or asleep */
  const feel = (m) => {
    if (m === mood) return; mood = m; const c = face.userData.cv.getContext('2d'), p = (x, y, w = 1, h = 1) => c.fillRect(x, y, w, h); c.clearRect(0, 0, 12, 12); c.fillStyle = '#fff';
    if (m === 'blink' || m === 'asleep') { p(1, 5, 3); p(8, 5, 3); } else if (m === 'look') { p(2, 3, 3, 3); p(8, 3, 3, 3); c.fillStyle = '#232735'; p(4, 4); p(10, 4); c.fillStyle = '#fff'; } else { p(1, 3, 3, 3); p(8, 3, 3, 3); }
    if (m === 'worried') { p(5, 8, 2); p(4, 9); p(7, 9); } else if (m === 'look') p(5, 9, 2); else if (m === 'asleep') p(5, 8); else { p(4, 8); p(7, 8); p(5, 9, 2); }
    face.userData.t.needsUpdate = true;
  };
  feel('happy'); return { root: g, body, feet, feel };
}

/** The ! that floats over something that needs you. */
export function buildSign(colour, ink) { const s = sticker(1, 1, 128, (g) => { g.fillStyle = colour; g.beginPath(); g.arc(64, 56, 50, 0, 7); g.fill(); g.beginPath(); g.moveTo(44, 98); g.lineTo(84, 98); g.lineTo(64, 126); g.fill(); g.fillStyle = ink; g.beginPath(); g.roundRect(55, 24, 18, 42, 9); g.fill(); g.beginPath(); g.arc(64, 82, 10.5, 0, 7); g.fill(); }); const p = new THREE.Sprite(new THREE.SpriteMaterial({ map: s.userData.t, depthTest: false, transparent: true, toneMapped: false })); p.center.set(0.5, 0); p.renderOrder = 9; return p; }
