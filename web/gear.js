// My gear: every mouse, keyboard, speaker, microphone and controller that's plugged in. Each has a page of its own to
// manage it, test it, get its maker's software and fix it. (What Windows and the devices are asked: src/Gear.cs.)

import { h, icon, btn, pick, toggle } from './ui.js';
import { ask, on } from './host.js';
import { fixer, start } from './fix.js';

const G = { things: null, makers: [], inputs: {}, one: null, busy: false, slide: {}, jobs: {}, lists: {}, rate: null, test: null };
const ICON = { mouse: 'mouse', keyboard: 'keyboard', speaker: 'sound', mic: 'mic', controller: 'gamepad', camera: 'camera', other: 'usb' }, KIND = { mouse: 'Mouse', keyboard: 'Keyboard', speaker: 'Speaker or headphones', mic: 'Microphone', controller: 'Controller', camera: 'Camera', other: 'Device' };
const ORDER = Object.keys(ICON);
export const gearName = (id) => ((G.things || []).find((t) => t.id === id) || { name: 'Gone' }).name;

export async function readGear(A) {
  if (G.busy) return; G.busy = true; A.draw();
  try { const r = await ask('gear'); G.things = r.things.sort((a, b) => ORDER.indexOf(a.kind) - ORDER.indexOf(b.kind)); G.makers = r.makers; G.inputs = r.inputs; } catch (e) { A.toast(e.message, true); G.things = G.things || []; }
  G.busy = false; A.draw();
}
export async function openGear(A, id) { stopTests(); G.one = null; G.slide = {}; A.set({ gear: id, sure: null }); try { const o = await ask('gear.one', { id }); if (A.ui.gear === id) G.one = o; } catch (e) { A.toast(e.message, true); if (A.ui.gear === id) { A.set({ gear: null }); readGear(A); } } A.draw(); }
/** Leaving a page ends whatever test was going on it. */
export function stopTests() { if (G.rate && G.rate.on) ask('rate', { on: false }).catch(() => {}); G.rate = null; G.test = null; }

async function set(A, what, a, b = 0) {
  const id = A.ui.gear; try { const o = await ask('gear.set', { id, what, a: Math.round(+a), b: Math.round(+b) }); if (A.ui.gear === id) G.one = o; if (what === 'default') { A.readOops(); readGear(A); } } catch (e) { A.toast(e.message, true); } delete G.slide[what]; A.draw();
}
async function input(A, key, value) { try { G.inputs = await ask('inputs.set', { key, value: +value }); A.readOops(); } catch (e) { A.toast(e.message, true); } delete G.slide[key]; A.draw(); }
/** A slider that says its number while you move it, and changes the thing when you let go. */
const slide = (A, key, label, now, [min, max, step], say, done, note) => { const v = G.slide[key] ?? now; return h('label.slide', { 'data-key': key }, h('span', null, h('b', null, label), note && h('small', null, note)), h('output', null, say(v)), h('input', { type: 'range', min, max, step, value: v, 'aria-label': label, oninput: (e) => { G.slide[key] = +e.target.value; A.draw(); }, onchange: (e) => done(+e.target.value) })); };

export function gearTab(A) {
  if (A.ui.gear) return page(A); const l = G.things;
  return [h('div.title', null, h('h2', null, 'My gear'), h('p', null, 'What\'s plugged in or paired. Pick one to manage it, test it or fix it.')),
    !l ? h('p.empty', null, 'Looking at what\'s plugged in...') : l.length ? h('ul.menu.gear', null, l.map((t) => h('li', { 'data-key': t.id }, h('button', { type: 'button', onclick: () => openGear(A, t.id) }, icon(ICON[t.kind], 24), h('span', null, h('b', null, t.name), h('small', null, [KIND[t.kind], t.conn].filter(Boolean).join(', '))), note(t))))) : h('p.empty', null, 'Nothing DiceBoot can manage is plugged in.'),
    h('div.row', null, btn(G.busy ? 'Looking...' : 'Look again', () => readGear(A), { icon: 'search', disabled: G.busy }), btn('Add a Bluetooth device', () => A.open('ms-settings:bluetooth'), { icon: 'out' }))];
}
const note = (t) => (t.asleep ? h('small', null, 'asleep') : t.battery >= 0 ? h('small', { class: t.battery <= 15 && !t.charging ? 'coral' : '' }, `${t.battery}%${t.charging ? ', charging' : ''}`) : t.default ? h('small', null, 'in use') : null);

function page(A) {
  const t = G.one; if (!t) return h('p.empty', null, 'Asking it...'); const hand = t.kind === 'mouse' ? mouse : t.kind === 'keyboard' ? keyboard : t.kind === 'speaker' || t.kind === 'mic' ? sound : null;
  return [h('div.title', null, h('h2', null, t.name), h('p', null, [KIND[t.kind], t.maker && `by ${t.maker}`, t.conn && `, ${t.conn}`].filter(Boolean).join(' ').replace(' ,', ','))),
    t.asleep ? h('div.found.warn', null, h('header', null, h('h3', null, 'It\'s asleep'), h('p', null, 'Move it or press a button, then look again.')), h('div.acts', null, btn('Look again', () => openGear(A, t.id), { icon: 'search' }))) : t.battery >= 0 && h('p.reading', { class: t.battery <= 15 && !t.charging ? 'coral' : '' }, `Battery ${t.battery}%${t.charging ? ', charging' : t.battery <= 15 ? '. Time to change or charge it' : ''}`),
    t.oh && h('p.hint', null, t.oh), hand && hand(A, t), software(A, t), fixing(A, t)];
}

// ── a mouse ──
function mouse(A, t) {
  const i = G.inputs, own = t.dpis || (t.rates && t.rates.length);
  return [own && h('section', null, h('h3', null, 'This mouse'),
    t.dpis && slide(A, 'dpi', 'Speed (DPI)', t.dpi, [t.dpis.min, Math.min(t.dpis.max, 6400), t.dpis.step], (v) => String(v), (v) => set(A, 'dpi', v), 'How far the pointer goes when you move your hand. 800 to 1600 suits most people.'),
    t.rates && t.rates.length > 1 && h('p.big', null, 'It reports ', pick(String(t.rate), t.rates.map((r) => [String(r), `${r} times a second`]), (v) => set(A, 'rate', v), { tone: 'teal', label: 'Report rate' }), '.'),
    t.ghub && h('p.hint', null, 'G HUB is open, and may change these back. Change them there, or close it.'),
    t.mine ? [h('p.hint', null, 'DiceBoot is in charge of these until the mouse is switched off, and sets them again when it opens. Meanwhile the mouse\'s own DPI button may do nothing.'), btn('Use the mouse\'s own settings', () => set(A, 'onboard', 1), { icon: 'undo' })] : t.onboard && h('p.hint', null, 'These come from the mouse\'s own memory. DiceBoot never writes over that memory.')),
  h('section', null, h('h3', null, 'Every mouse on this PC'),
    slide(A, 'pointer', 'Pointer speed', i.pointer, [1, 20, 1], (v) => `${v} of 20`, (v) => input(A, 'pointer', v), 'Windows\' own. 10 is the middle, and passes on exactly what the mouse says.'), slide(A, 'scroll', 'Scrolling', i.scroll, [1, 20, 1], (v) => (v === 1 ? '1 line' : `${v} lines`), (v) => input(A, 'scroll', v)),
    toggle('Pointer acceleration', i.accel === 1, (v) => input(A, 'accel', v ? 1 : 0), { note: 'Faster hands go further. Most people playing games want it off.' })),
  h('section', null, h('h3', null, 'Test it'), rate(A, t), clicks(A))];
}
function rate(A, t) {
  const r = G.rate, go = async () => { G.test = null; G.rate = { on: true }; A.draw(); try { await ask('rate', { on: true }); } catch (e) { G.rate = null; A.toast(e.message, true); A.draw(); } };
  if (!r) return h('div.row.tight', null, btn('Test how often it reports', go, { icon: 'gauge' }), btn('Test the buttons', () => { G.test = { kind: 'clicks', n: {}, bad: {}, last: {} }; A.draw(); }, { icon: 'mouse' }));
  const other = r.device && r.device !== t.hid, set_ = t.rate || 0, good = !set_ || r.peak >= set_ * 0.8;
  return h('div.bench', { role: 'status' }, h('dl.stats', null, h('div', null, h('dt', null, 'Now'), h('dd', null, r.now ? String(r.now) : '0')), h('div', null, h('dt', null, 'Average'), h('dd', null, r.average ? String(r.average) : '0')), h('div', null, h('dt', null, 'Best'), h('dd', null, r.peak ? String(r.peak) : '0'))),
    h('p', null, r.on ? 'Keep moving the mouse in quick circles. Reports each second:' : r.peak ? other ? 'Those came from a different mouse. Move this one and try again.' : good ? `That's a ${r.nearest} a second mouse, working as it should.` : `It's set to ${set_}, but only managed ${r.peak}. Plug the receiver in close to the mouse, not behind the PC or into a hub.` : 'It didn\'t move.'),
    h('div.row.tight', null, r.on ? btn('Stop', () => ask('rate', { on: false }), { icon: 'stop' }) : btn('Test again', go, { icon: 'gauge' }), !r.on && btn('Done', () => { G.rate = null; A.draw(); })));
}
const BUTTONS = ['Left', 'Wheel', 'Right', 'Back', 'Forward'], FAST = 80;
/** A worn button lets go and presses itself again in a few hundredths of a second, faster than anyone can. */
function clicks(A) {
  const c = G.test; if (!c || c.kind !== 'clicks') return null; const bad = Object.values(c.bad).reduce((a, b) => a + b, 0), n = Object.values(c.n).reduce((a, b) => a + b, 0);
  const down = (e) => { e.preventDefault(); const b = e.button; c.n[b] = (c.n[b] || 0) + 1; if (c.last[b] && e.timeStamp - c.last[b] < FAST) c.bad[b] = (c.bad[b] || 0) + 1; A.draw(); }, up = (e) => { e.preventDefault(); c.last[e.button] = e.timeStamp; };
  return h('div.bench', null, h('div.pad', { onmousedown: down, onmouseup: up, oncontextmenu: (e) => e.preventDefault(), onauxclick: (e) => e.preventDefault() }, h('p', null, n ? BUTTONS.map((x, b) => (c.n[b] ? `${x} ${c.n[b]}` : '')).filter(Boolean).join('   ') : 'Click in here with every button, one click at a time')),
    n >= 10 && h('p', { role: 'status' }, bad ? `${bad === 1 ? 'One click' : `${bad} clicks`} came out double (${Object.keys(c.bad).map((b) => BUTTONS[b].toLowerCase()).join(', ')}). That button's switch is wearing out. If it's under warranty, ask the maker for a new mouse.` : 'No accidental double clicks so far.'), h('div.row.tight', null, btn('Done', () => { G.test = null; A.draw(); })));
}

// ── a keyboard ──
function keyboard(A, t) {
  const i = G.inputs, l = t.lights;
  return [l && h('section', null, h('h3', null, 'Lights'), slide(A, 'bright', 'Brightness', l.bright, [0, 255, 5], (v) => `${Math.round(v / 255 * 100)}%`, (v) => set(A, 'bright', v)),
    l.colour && l.hue !== undefined && slide(A, 'colour', 'Colour', l.hue, [0, 255, 1], (v) => h('i.dot', { style: { background: `hsl(${v / 255 * 360} ${l.sat / 255 * 100}% 55%)` } }), (v) => set(A, 'colour', v, l.sat || 255)), l.speed !== undefined && slide(A, 'speed', 'How fast it moves', l.speed, [0, 255, 5], (v) => `${Math.round(v / 255 * 100)}%`, (v) => set(A, 'speed', v)),
    h('div.row.tight', null, btn(l.effect ? 'Next pattern' : 'Turn the lights on', () => set(A, 'effect', l.effect ? l.effect + 1 : 1), { icon: 'brush' }), l.effect > 1 && btn('Back to the first', () => set(A, 'effect', 1)), l.effect > 0 && btn('Lights off', () => set(A, 'effect', 0), { icon: 'power' }))),
  h('section', null, h('h3', null, 'Every keyboard on this PC'), slide(A, 'repeat', 'A held key repeats', i.repeat, [0, 31, 1], (v) => (v < 8 ? 'slowly' : v < 20 ? 'at medium speed' : 'fast'), (v) => input(A, 'repeat', v)), slide(A, 'delay', 'But first it waits', i.delay, [0, 3, 1], (v) => ['a moment', 'half a second', 'most of a second', 'a second'][v], (v) => input(A, 'delay', v)),
    toggle('Sticky Keys shortcut', i.sticky === 1, (v) => input(A, 'sticky', v ? 1 : 0), { note: 'The box that pops up when you press Shift five times.' })),
  h('section', null, h('h3', null, 'Test it'), keys(A))];
}
function keys(A) {
  const c = G.test; if (!c || c.kind !== 'keys') return h('div.row.tight', null, btn('Test the keys', (e, b) => { b.blur(); G.test = { kind: 'keys', seen: new Set(), down: new Set(), bad: {}, last: {}, now: '' }; A.draw(); }, { icon: 'keyboard' })); const bad = Object.keys(c.bad);
  return h('div.bench', { role: 'status' }, h('p.now', null, c.now || 'Press every key, one at a time'), h('p', null, `${c.seen.size} different ${c.seen.size === 1 ? 'key works' : 'keys work'}. ${bad.length ? `Pressing twice by ${bad.length === 1 ? 'itself' : 'themselves'}: ${bad.join(', ')}. Pull the cap off and blow the dust out; on a keyboard with swappable switches, swap that one.` : 'None press twice by themselves.'}`),
    h('p.hint', null, 'This only listens while the test is open, and remembers nothing. Fn, and keys Windows keeps for itself, don\'t show up.'), h('div.row.tight', null, btn('Done', () => { G.test = null; A.draw(); })));
}
const named = (e) => (e.key === ' ' ? 'Space' : e.key.length === 1 ? e.key.toUpperCase() : e.code.replace(/([a-z])([A-Z0-9])/g, '$1 $2'));
/** While the key test is open, keys go to it and nowhere else. */
export function hearKeys(A) {
  const hear = (e) => { const c = G.test; if (!c || c.kind !== 'keys') return; if (/^(Enter|Space)$/.test(e.code) && document.activeElement && document.activeElement.nodeName === 'BUTTON') document.activeElement.blur(); e.preventDefault(); e.stopImmediatePropagation(); const k = e.code || e.key; if (e.type === 'keyup') { c.down.delete(k); c.last[k] = e.timeStamp; return; } if (e.repeat) return; c.seen.add(k); c.now = named(e); if (c.last[k] && e.timeStamp - c.last[k] < 45) c.bad[named(e)] = 1; c.down.add(k); A.draw(); };
  addEventListener('keydown', hear, true); addEventListener('keyup', hear, true);
  on('rate', (m) => { if (!G.rate) return; if (m.done && m.peak === undefined) G.rate.on = false; else Object.assign(G.rate, m, { on: !m.done }); A.draw(); }); on('gear', (m) => { const j = G.jobs[m.app]; if (j && j.on) { j.text = m.text; A.draw(); } });
}

// ── speakers and microphones ──
let audio = null;
function beep(side) { audio = audio || new AudioContext(); audio.resume(); const o = audio.createOscillator(), g = audio.createGain(), p = audio.createStereoPanner(), t = audio.currentTime; o.frequency.value = side < 0 ? 440 : side > 0 ? 660 : 550; p.pan.value = side; g.gain.setValueAtTime(0, t); g.gain.linearRampToValueAtTime(0.25, t + 0.03); g.gain.setValueAtTime(0.25, t + 0.6); g.gain.linearRampToValueAtTime(0, t + 0.7); o.connect(g).connect(p).connect(audio.destination); o.start(t); o.stop(t + 0.75); }
function sound(A, t) {
  const mic = t.kind === 'mic';
  return [h('section', null, h('h3', null, mic ? 'This microphone' : 'This speaker'), t.default ? h('p', null, mic ? 'Windows listens to this one.' : 'The sound comes out of this one.') : btn(mic ? 'Listen to this one' : 'Send the sound here', () => set(A, 'default', 1), { kind: 'main', icon: mic ? 'mic' : 'sound' }),
    slide(A, 'volume', 'Volume', t.volume, [0, 100, 1], (v) => `${v}%`, (v) => set(A, 'volume', v)), toggle('Muted', t.muted, (v) => set(A, 'mute', v ? 1 : 0))),
  !mic && h('section', null, h('h3', null, 'Test it'), t.default ? [h('p', null, 'Do the left and right come from the correct sides?'), h('div.row.tight', null, btn('Left', () => beep(-1), { icon: 'sound' }), btn('Both', () => beep(0), { icon: 'sound' }), btn('Right', () => beep(1), { icon: 'sound' }))] : h('p', null, 'Send the sound here first, then you can test it.')),
  mic && h('section', null, h('h3', null, 'Test it'), h('div.row.tight', null, btn('Test it in Windows', () => A.open('ms-settings:sound'), { icon: 'out' })))];
}

// ── the maker's software ──
/** Files on a maker's page, and what's being fetched: one of each for every app. */
const L = (id) => (G.lists[id] ||= { find: '' });
async function lookFor(A, t, id) {
  const l = L(id); l.busy = true; delete l.oh; delete G.jobs[id]; A.draw();
  try { const r = await ask('gear.files', { app: id, id: t.id }); l.files = r.files; l.sure = r.sure; } catch (e) { l.oh = e.message; } l.busy = false; A.draw(); if (!l.oh && l.sure >= 0) get(A, t, id, l.sure);
}
async function get(A, t, id, n) {
  G.jobs[id] = { on: true, text: 'Starting' }; A.draw(); let r; try { r = await ask('gear.install', { app: id, n }); } catch (e) { r = { ok: false, said: e.message }; }
  if (r.files) { L(id).files = r.files; L(id).sure = -1; L(id).find = ''; delete G.jobs[id]; A.draw(); return; } // (that was a page with more than one on it)
  G.jobs[id] = r; A.readOops(); if (A.ui.gear === t.id) try { G.one = await ask('gear.one', { id: t.id }); } catch { /* unplugged meanwhile */ } A.draw();
}
/** Its installer won't repair a half-finished install: take everything off, then put it on new. */
async function fresh(A, t, id) { A.ui.sure = null; G.jobs[id] = { on: true, text: 'Starting' }; A.draw(); let r; try { r = await ask('gear.fresh', { app: id }); } catch (e) { r = { ok: false, said: e.message }; } G.jobs[id] = r; A.readOops(); if (A.ui.gear === t.id) try { G.one = await ask('gear.one', { id: t.id }); } catch { /* unplugged meanwhile */ } A.draw(); }
const act = (A, what, id) => async () => { try { const r = await ask(what, { app: id }); if (r.said) A.toast(r.said, r.ok === false); return r; } catch (e) { A.toast(e.message, true); } return null; };
/** How a download is going, or how it went. */
function job(A, id) {
  const j = G.jobs[id]; if (!j) return null; const p = /, ([\d.]+) of ([\d.]+) MB/.exec(j.text || ''), much = p ? Math.min(100, (p[1] / p[2]) * 100) : 0;
  if (j.on) return h('div.doing', { role: 'status' }, h('p', null, j.text), h('div.bar', { class: p ? '' : 'going' }, h('i', { style: { width: p ? `${much}%` : '35%' } })), h('div.row.tight', null, btn('Stop', () => { ask('gear.stop', { app: id }).catch(() => {}); }, { icon: 'stop' })));
  if (j.ready) return h('div.bench.ready', { role: 'status' }, h('p.now', null, 'Downloaded'), h('p', null, h('b', null, j.file), ` from ${j.from}.`), h('p', null, j.by ? `Signed by ${j.by}, and not changed since.` : 'Nobody signed this file, so Windows can\'t say who made it. That\'s common for small keyboard makers. It came from the link on the maker\'s own page. If you\'re not sure, leave it.'), j.clean && h('p', null, 'Windows\' virus checker found nothing wrong with it.'),
    h('div.row.tight', null, btn('Open the installer', async () => { const r = await act(A, 'gear.run', id)(); if (r) { G.jobs[id] = r; A.draw(); } }, { kind: 'main', icon: 'out' }), btn('Leave it', () => { delete G.jobs[id]; A.draw(); })));
  return h('p.jobline', { class: j.ok ? 'ok' : 'no', role: 'status' }, j.said);
}
/** Which one is yours? Only asked when the device doesn't say its own model. */
function which(A, t, id) {
  const l = L(id); if (l.busy) return h('div.doing', { role: 'status' }, h('p', null, 'Reading the maker\'s page'), h('div.bar.going', null, h('i', { style: { width: '35%' } }))); if (l.oh) return h('p.jobline.no', { role: 'status' }, l.oh); if (!l.files || (l.sure >= 0 && G.jobs[id])) return null; const j = G.jobs[id]; if (j && (j.on || j.ready)) return null;
  const bare = (s) => s.toLowerCase().replace(/[^a-z0-9]/g, ''), q = bare(l.find), fit = l.files.filter((f) => bare(f.name).includes(q)), show = fit.slice(0, 8);
  return h('div.which', null, h('p', null, h('b', null, 'Which one is yours?'), ' The model is usually printed on the bottom.'), l.files.length > 8 && h('input.findmodel', { type: 'search', placeholder: 'Type the model, like K75', 'aria-label': 'Find your model', value: l.find, autocomplete: 'off', spellcheck: 'false', oninput: (e) => { l.find = e.target.value; A.draw(); } }),
    h('div.models', null, show.map((f) => h('button.model', { type: 'button', 'data-key': `m${f.n}`, onclick: () => get(A, t, id, f.n) }, icon(f.kind === 'file' ? 'get' : 'out', 18), h('span', null, f.name)))), !fit.length ? h('p.hint', null, 'No file with that in its name. Try just the number.') : fit.length > 8 && h('p.hint', null, `And ${fit.length - 8} more. Type a bit of the name to find yours.`));
}
function software(A, t) {
  const a = t.app, j = a && G.jobs[a.id], on = j && (j.on || j.ready), l = a && L(a.id), whose = pick(t.chosen || '', [['', t.maker && !t.chosen ? t.maker : 'I don\'t know'], ...G.makers.filter((m) => t.chosen || m.name !== t.maker).map((m) => [m.id, m.name])], async (maker) => { try { G.one = await ask('gear.maker', { id: t.id, maker }); } catch (e) { A.toast(e.message, true); } A.draw(); }, { label: 'Whose is it' });
  const about = !a ? '' : a.web ? `${a.name} changes what the keys do. It's a website, so there's nothing to install.` : a.have ? `${a.name} is on this PC.` : a.broken ? `Only part of ${a.name} is on this PC: an earlier install didn't finish. Its own installer can't repair that, but DiceBoot can clear it out and install it new.` : a.list ? `${a.name} does more, like lights and macros. DiceBoot gets it from ${t.maker}'s own website.` : `${a.name} does more: lights, buttons, updates for the ${KIND[t.kind].toLowerCase()} itself. DiceBoot gets it straight from ${t.maker}.`;
  return h('section', null, h('h3', null, 'Its own software'), a ? [h('p', null, about), job(A, a.id), a.list && which(A, t, a.id),
    !on && a.clean && A.ui.sure === `fresh:${a.id}` ? h('div.sure', null, h('p', null, `This takes ${a.name} off completely and installs it new. It forgets its profiles and macros. Your ${KIND[t.kind].toLowerCase()} keeps working.`), h('div.row', null, btn('Yes, do it', () => fresh(A, t, a.id), { kind: 'main' }), btn('No, leave it', () => A.set({ sure: null })))) :
    !on && !(l && l.busy) && h('div.row.tight', null, (a.have || a.web) && btn(`Open ${a.name}`, act(A, 'gear.open', a.id), { kind: 'main', icon: 'out' }), a.clean && (a.have || a.broken || (j && !j.ok)) && btn(a.have ? 'It doesn\'t work: install it new' : 'Clean it out and install it', () => A.set({ sure: `fresh:${a.id}` }), a.have ? { icon: 'wrench' } : { kind: 'main', icon: 'wrench' }), a.can && !a.list && !a.broken && btn(a.have ? 'Update it' : `Install ${a.name}`, () => get(A, t, a.id, 0), a.have ? { icon: 'update' } : { kind: 'main', icon: 'get' }), a.list && !(l.files && l.sure < 0) && btn(a.have ? 'Get it again' : 'Get its software', () => lookFor(A, t, a.id), a.have ? { icon: 'get' } : { kind: 'main', icon: 'get' }), !a.web && ((j && !j.ok) || l.oh || l.files || !a.can) && btn(`${t.maker}'s website`, act(A, 'gear.web', a.id), { icon: 'out' })),
    t.more && [job(A, t.more), which(A, t, t.more), !L(t.more).files && !L(t.more).busy && h('div.row.tight', null, btn(`Get its files from ${t.maker}`, () => lookFor(A, t, t.more), { icon: 'get' }))]] : h('p', null, t.maker ? `DiceBoot doesn't know of any software for it. ${t.kind === 'other' ? '' : 'Everything on this page works without it.'}` : 'It doesn\'t say who made it. If you know, tell DiceBoot, and it finds the software.'),
  t.kind !== 'camera' && h('p.big.whose', null, 'Made by ', whose, '.'));
}

// ── when it's acting up ──
function fixing(A, t) {
  const go = { mouse: [['mouse', 'It\'s acting up']], keyboard: [['mouse', 'It\'s acting up']], speaker: [['sound', 'No sound']], mic: [['mic', 'Nobody hears me']], controller: [['usb', 'It isn\'t working']], camera: [['usb', 'It isn\'t working']], other: [['usb', 'It isn\'t working']] }[t.kind].concat(t.conn === 'Bluetooth' ? [['bluetooth', 'It won\'t connect']] : []);
  const fixes = t.conn === 'Bluetooth' ? ['bluetooth.restart'] : t.kind === 'speaker' || t.kind === 'mic' ? ['audio.restart'] : ['usb.awake', 'gear.restart'];
  return h('section', null, h('h3', null, 'Something wrong with it?'), h('div.row.tight', null, go.map(([id, label]) => btn(label, () => { stopTests(); start(A, id); }, { icon: 'wrench' }))), h('div.acts.stack', null, fixes.map((f) => { const i = A.hello.fixes.find((x) => x.id === f); return i && h('div', { 'data-key': f }, h('p', null, i.does), fixer(A, `gear:${f}`, f, { plain: true })); })));
}
