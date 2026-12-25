// The whole window: the desk behind, how your PC is doing at the bottom left, and the panel on the right.
// draw() describes the page, and morph() makes the real one match.

import { h, morph, icon, btn, when } from './ui.js';
import { ask, on, query, keep } from './host.js';
import { PARTS, WRONG, wrong } from './know.js';
import { APPS } from './shelf.js';
import { sprite, BOOT, BOOT_INK } from './dice.js';
import { Stage } from './stage.js';
import { fixTab, start, restartBox } from './fix.js';
import { checkTab, appsTab, oopsTab, settingsTab } from './tabs.js';
import { toolsTab, fill, listen } from './tools.js';

const root = document.getElementById('app'), $ = (id) => document.getElementById(id), still = matchMedia('(prefers-reduced-motion: reduce)');
const TABS = [['fix', 'Fix', 'wrench', fixTab], ['check', 'Check-up', 'heart', checkTab], ['apps', 'Apps', 'grid', appsTab], ['tools', 'Tools', 'tools', toolsTab], ['oops', 'Oops', 'undo', oopsTab], ['settings', 'Settings', 'gear', settingsTab]];

const A = {
  hello: null, stage: null, parts: {}, busy: new Set(), runs: {}, jobs: {}, oops: [], shelf: null, newest: null, awake: null, colours: keep.get('colours') || [], lookedAt: 0,
  ui: { tab: 'fix', part: null, tool: null, app: null, wrong: null, say: '', sure: null },
  draw, toast,
  set(x) { const was = this.ui.tab + this.ui.tool + this.ui.part; Object.assign(this.ui, x); if (was !== this.ui.tab + this.ui.tool + this.ui.part) this.top(); if (x.tool !== undefined && x.tool === null) clearInterval(this.watch); draw(); },
  /** Back to the top of the panel. */
  top() { requestAnimationFrame(() => { const s = document.querySelector('.scroll'); if (s) s.scrollTop = 0; }); },
  found() { return Object.keys(PARTS).flatMap((p) => (this.parts[p] ? this.parts[p].found : [])); },
  level(p) { const c = this.parts[p]; if (!c) return null; for (const l of ['bad', 'warn', 'info']) if (c.found.some((f) => f.level === l)) return l; return 'good'; },
  get score() { return Math.max(5, this.found().reduce((s, f) => s - (f.level === 'bad' ? 18 : f.level === 'warn' ? 6 : 0), 100)); },

  /** Look at these things (or all of them). */
  async check(parts = [], quiet = false) {
    const all = !parts.length; if (all && this.busy.size) return; if (!quiet && !this.ui.wrong) this.ui.part = null;
    for (const p of all ? Object.keys(PARTS) : parts) this.busy.add(p); tellStage(); draw();
    try { const r = await ask('check', { parts }); for (const c of r.parts) { this.parts[c.part] = c; this.busy.delete(c.part); } if (all) this.lookedAt = Date.now(); } catch (e) { toast(e.message, true); }
    for (const p of all ? Object.keys(PARTS) : parts) this.busy.delete(p); tellStage(); draw();
  },
  async open(what) { try { await ask('open', { what }); } catch (e) { toast(e.message, true); } },
  tool(id) { this.set({ tab: 'tools', tool: id, sure: null }); fill(this, id); clearInterval(this.watch); if (['hogs', 'awake', 'pin'].includes(id)) this.watch = setInterval(() => { if (this.ui.tab === 'tools' && this.ui.tool === id && !document.hidden && !this.ui.sure) fill(this, id); }, id === 'hogs' ? 5000 : 8000); },
  /** Point at one thing on the desk, or step back. */
  look(part) { this.set({ tab: 'check', part, sure: null, wrong: null }); if (this.stage) this.stage.focus(part); hideHint(); },
  async report() { try { await ask('report', { text: report() }); toast('Copied. Paste it into a message or an email.'); } catch (e) { toast(e.message, true); } },
  async openApp(id) { try { const r = await ask('shelf.open', { id }); if (r.said) toast(r.said); } catch (e) { toast(e.message, true); } },
  async readShelf() { try { this.shelf = Object.fromEntries((await ask('shelf')).map((a) => [a.id, a])); const mine = APPS.filter((a) => this.shelf[a.id] && this.shelf[a.id].version).map((a) => a.id); if (this.stage) this.stage.shelf([...mine, 'gossip', 'pigeon', 'hum', 'scout', 'usual'].filter((x, i, l) => l.indexOf(x) === i).slice(0, 5)); } catch (e) { toast(e.message, true); } draw(); },
  async readNewest() { if (this.hello.settings.noShelfCheck) return; try { this.newest = await ask('shelf.newest'); } catch { /* offline: fine */ } draw(); },
  async readOops() { try { this.oops = await ask('oops'); } catch { /* next time */ } draw(); },
  shelfWords() { return APPS.map((a) => ({ kind: 'app', id: a.id, title: a.name, icon: 'grid', words: `${a.about} ${a.more}`, lean: 0.8 })); },
  async setLook(v) { try { const r = await ask('look', { look: v }); this.hello.look = r.look; dark(r.dark); } catch (e) { toast(e.message, true); } draw(); },
  calm() { const c = !!this.hello.settings.calm || still.matches; document.documentElement.classList.toggle('still', c); if (this.stage) { this.stage.calm = c; this.stage.wake(); } },
  gotColour(c) { this.colours = [c, ...this.colours.filter((x) => x !== c)].slice(0, 8); keep.set('colours', this.colours); toast(`${c} is copied.`); draw(); },
  pic,
};
if (query.has('pretend') || query.has('dev')) window.A = A;

function toast(text, bad) {
  const t = h('div.toast', { class: bad ? 'bad' : '' }, text), box = $('toasts'); while (box.children.length > 2) box.firstChild.remove();
  box.append(t); setTimeout(() => t.classList.add('bye'), bad ? 7500 : 4200); setTimeout(() => t.remove(), bad ? 8000 : 4600);
}

/** Pixel pictures, as addresses for <img>. */
const pics = {}; function pic(id) { if (!pics[id]) { const a = APPS.find((x) => x.id === id); pics[id] = sprite(document.createElement('canvas'), a ? a.grid : BOOT, a ? a.ink : BOOT_INK, 4).toDataURL(); } return pics[id]; }

let waiting = 0;
function draw() { if (waiting) return; waiting = requestAnimationFrame(() => { waiting = 0; document.documentElement.classList.toggle('flat', !A.stage); morph(root, h('div', { id: 'app' }, page())); after(); }); }

function page() {
  if (!A.hello) return h('p.starting', null, 'Opening DiceBoot...');
  const u = A.ui, todo = A.found().filter((f) => f.level === 'bad' || f.level === 'warn').length, late = A.shelf && A.newest ? APPS.filter((a) => { const v = (A.shelf[a.id] || {}).version; return v && A.newest[a.id] && A.newest[a.id] !== v; }).length : 0;
  return [h('header.top.sheet', null, h('button.brand', { type: 'button', title: 'Back to the whole desk', onclick: () => { A.set({ tab: 'fix', part: null, wrong: null, tool: null, say: '' }); if (A.stage) A.stage.focus(null); } }, h('img.boot', { src: pic('boot'), alt: '' }), h('b', null, 'DiceBoot')), h('div.who', null, h('b', null, A.hello.pc.name), h('span', null, [A.hello.pc.model, A.hello.pc.windows].filter(Boolean).join(', ')))),
    A.awake && A.awake.on && h('button.sheet.staying', { type: 'button', onclick: () => A.tool('awake') }, icon('awake', 18), 'Staying awake'),
    !A.stage && flatDesk(), status(todo),
    h('main.panel.sheet', null, h('div.scroll', { tabindex: '-1' }, TABS.find((t) => t[0] === u.tab)[3](A))),
    h('nav.tabs.sheet', { 'aria-label': 'Parts of DiceBoot' }, TABS.map(([id, name, ic]) => h('button', { type: 'button', 'aria-current': u.tab === id ? 'page' : null, onclick: () => goTab(id) }, icon(ic, 23), name, id === 'check' && todo > 0 && h('em', null, String(todo)), id === 'apps' && late > 0 && h('em', null, String(late)))))];
}
/** For PCs that can't draw in 3D: the same things, as tiles. */
const flatDesk = () => h('ul.flatdesk', { 'aria-label': 'Your PC' }, Object.entries(PARTS).map(([id, p]) => h('li', { 'data-key': id }, h('button', { type: 'button', class: A.busy.has(id) ? 'busy' : A.level(id) || '', 'aria-pressed': String(A.ui.part === id), onclick: () => A.look(id) }, icon(p.icon, 26), h('b', null, p.name), h('small', null, A.busy.has(id) ? 'Looking...' : A.parts[id] ? A.parts[id].reading : '')))));
function goTab(id) {
  const u = A.ui, again = u.tab === id; A.set({ tab: id, sure: null, ...(id === 'check' || again ? { part: null } : {}), ...(again ? { tool: null, one: null, wrong: null, say: '', app: null } : {}) }); if (id !== 'fix' || !u.wrong) if (A.stage) A.stage.focus(id === 'apps' ? 'apps' : null);
  if (id === 'apps') { A.readShelf(); if (!A.newest) A.readNewest(); } if (id === 'oops') A.readOops(); if (id === 'tools' && u.tool) A.tool(u.tool); else clearInterval(A.watch);
}

/** How it's doing, in big words. */
function status(todo) {
  const looking = A.busy.size, done = Object.keys(A.parts).length, all = A.found(), bad = all.filter((f) => f.level === 'bad'), warn = all.filter((f) => f.level === 'warn'), n = Object.keys(PARTS).length, score = A.score, lit = Math.round(score / 100 * 12), first = bad[0] || warn[0];
  const full = looking > 3 || !done, big = full ? 'Having a look' : bad.length ? 'Needs a hand' : warn.length ? 'Nearly there' : 'All good', line = full ? `${Math.max(0, n - looking)} of ${n} things checked.` : first ? `${first.title}${todo > 1 ? `, and ${todo - 1} more` : ''}.` : `${n} things checked, and nothing's wrong.`;
  return h('section.status.sheet', { 'aria-label': 'How your PC is doing' }, h('div.words', { class: bad.length && !full ? 'coral' : '' }, h('h1', null, big), h('p', null, line)),
    h('div.battery', { class: score < 55 ? 'low' : score < 90 ? 'mid' : '', role: 'img', 'aria-label': `Health ${score} out of 100` }, Array.from({ length: 12 }, (_, i) => h('i', { class: (full ? i < Math.round((n - looking) / n * 12) : i < lit) ? 'on' : '' }))),
    A.ui.sure === 'power' ? restartBox(A) : h('div.keys', null, h('button.go', { type: 'button', disabled: looking > 0, onclick: () => { A.check(); if (A.ui.tab !== 'fix' || !A.ui.wrong) A.set({ tab: 'check', part: null }); if (A.stage) A.stage.focus(null); } }, icon('heart', 26), looking ? 'Checking' : 'Check my PC'),
      h('button.key.iris', { type: 'button', title: 'Ctrl + K', onclick: seek }, icon('search', 24), 'Find'), h('button.key.berry', { type: 'button', title: 'Copy a report to send to someone who helps you', disabled: !done, onclick: () => A.report() }, icon('copy', 24), 'Report'), h('button.key.coral', { type: 'button', onclick: () => A.set({ sure: 'power' }) }, icon('power', 24), 'Restart')));
}
/** Go to the box you can type in. */
function seek() { A.set({ tab: 'fix', wrong: null, part: null }); requestAnimationFrame(() => requestAnimationFrame(() => { const i = $('say'); if (i) { i.focus(); i.select(); } })); }

/** Everything, in plain text, to send to someone who can help. */
function report() {
  const p = A.hello.pc, all = A.found(), part = (l) => all.filter((f) => f.level === l).map((f) => `- ${f.title}. ${f.why}`), did = (A.oops || []).slice(0, 12).map((o) => `- ${when(o.at)}: ${o.title}${o.undone ? ' (undone)' : ''}`), u = A.ui, tried = u.wrong && u.ladder ? u.ladder.slice(0, u.step).map((s) => `- ${s.found ? s.found.title : s.title || (A.hello.fixes.find((f) => f.id === s.fix) || {}).label}`) : [];
  const out = [`DiceBoot report, ${new Date().toLocaleString()}`, `${p.model}, ${p.windows}`, '']; if (u.wrong) out.push(`What's wrong: ${wrong(u.wrong).title}`, ''); if (tried.length) out.push('Tried just now:', ...tried, '');
  for (const [l, t] of [['bad', 'Needs fixing:'], ['warn', 'Worth a look:'], ['info', 'Good to know:'], ['good', 'Fine:']]) { const x = part(l); if (x.length) out.push(t, ...x, ''); } if (did.length) out.push('What DiceBoot changed:', ...did, ''); return out.join('\n').trim();
}

// ── the desk ──
function tellStage() { if (!A.stage) return; A.stage.checking(new Set(A.busy)); const l = {}, r = {}; for (const p of Object.keys(PARTS)) { const v = A.level(p); if (v) l[p] = v; if (A.parts[p]) r[p] = A.parts[p].reading; } A.stage.state(l, r); }
function hover(p, at) {
  const l = $('label'); if (!p) { l.hidden = true; return; } const boot = p === 'boot', c = !boot && A.parts[p]; l.replaceChildren(h('b', null, boot ? 'Boot' : PARTS[p].name), h('span', null, boot ? "That's your guide" : A.busy.has(p) ? 'Looking...' : c ? c.reading : '')); l.hidden = false; l.className = 'label'; l.style.left = `${at[0]}px`; l.style.top = `${Math.max(60, at[1])}px`;
}
let hintOn = false; function hideHint() { if (!hintOn) return; hintOn = false; $('label').hidden = true; if (!A.hello.settings.seen) ask('set', { key: 'seen', value: true }).then((s) => { A.hello.settings = s; }).catch(() => {}); }
/** The first time: Boot says how it works. */
function hint() { if (A.hello.settings.seen || !A.stage) return; hintOn = true; const l = $('label'); l.replaceChildren(h('b', null, "Hi, I'm Boot"), h('span', null, "Click anything on the desk that's acting up.")); l.className = 'label says'; l.hidden = false;
  const follow = () => { if (!hintOn) return; if (A.stage) { const at = A.stage.spot('boot'), side = l.offsetWidth / 2 + 12; l.style.left = `${Math.max(side, at[0])}px`; l.style.top = `${at[1]}px`; } requestAnimationFrame(follow); }; follow(); }

const cover = { key: '' };
function after() {
  if (!A.stage) return; const W = innerWidth, H = innerHeight, p = document.querySelector('.panel'), s = document.querySelector('.status'), t = document.querySelector('.top'); if (!p || !s) return; const a = p.getBoundingClientRect(), b = s.getBoundingClientRect(), c = t.getBoundingClientRect(), tall = W < 900, sc = document.querySelector('.scene').getBoundingClientRect();
  const x = tall ? [0, Math.max(0, (sc.bottom - b.top) / sc.height), c.bottom / sc.height] : [(W - a.left) / W, (H - b.top) / H * 0.94, (c.bottom + 4) / H], key = x.map((v) => v.toFixed(3)).join(); if (key !== cover.key) { cover.key = key; A.stage.cover(...x); }
}
function dark(d) { document.documentElement.dataset.look = d ? 'dark' : 'light'; try { localStorage.setItem('diceboot.dark', String(!!d)); } catch { /* fine */ } if (A.stage) A.stage.theme(d); }

/** Build the desk. If the graphics card is reset (after sleep, or a driver update), build it again on a clean sheet. */
let built = 0, tries = 0;
function again(ms) { const old = $('scene'); old.replaceWith(old.cloneNode()); draw(); setTimeout(() => { build(); if (!A.stage) return; A.stage.theme(document.documentElement.dataset.look === 'dark'); cover.key = ''; tellStage(); A.stage.focus(A.ui.part); if (A.shelf) A.readShelf(); draw(); }, ms); }
function build() {
  try {
    A.stage = new Stage($('scene'), { calm: !!A.hello.settings.calm || still.matches, onPick: (p) => { hideHint(); if (p === 'boot') { A.stage.jump(); return; } A.look(p); }, onHover: (p, at) => { if (!hintOn) hover(p, at); } }); built = Date.now();
    $('scene').addEventListener('webglcontextlost', () => { A.stage.stop(); A.stage = null; again(Date.now() - built < 20000 ? 15000 : 600); }, { once: true });
  } catch (e) { A.stage = null; if (tries++ < 3) again(20000); else console.warn('No 3D here:', e); }
}

// ── begin ──
document.addEventListener('keydown', (e) => { if ((e.ctrlKey && (e.key === 'k' || e.key === 'f')) || (e.key === '/' && !/INPUT|TEXTAREA|SELECT/.test(e.target.nodeName))) { e.preventDefault(); seek(); } else if (e.key === 'Escape' && !/INPUT|SELECT/.test(e.target.nodeName)) { if (A.ui.sure) A.set({ sure: null }); else if (A.ui.part) A.look(null); } });
addEventListener('resize', () => { cover.key = ''; draw(); });

async function begin() {
  try { A.hello = await ask('hello'); } catch (e) { root.replaceChildren(h('p.starting', null, e.message)); return; }
  A.oops = A.hello.oops; if (query.get('look')) A.hello.dark = query.get('look') === 'dark';
  build();
  dark(A.hello.dark); A.calm(); listen(A); document.documentElement.classList.add('lit');
  on('part', (m) => { if (m.state === 'busy') A.busy.add(m.part); else { A.busy.delete(m.part); A.parts[m.part] = m.check; } tellStage(); draw(); });
  on('fix', (m) => { for (const r of Object.values(A.runs)) if (r.on && r.fix === m.fix) { r.text = m.text; r.percent = m.percent; } draw(); });
  on('shelf', (m) => { const j = A.jobs[m.id]; if (j && j.on) { j.text = m.text; draw(); } });
  on('pinned', (m) => { toast(m.said); if (A.ui.tool === 'pin') fill(A, 'pin'); }); on('colour', (m) => A.gotColour(m.colour)); on('look', (m) => { A.hello.look = m.look; dark(m.dark); draw(); });
  draw(); setTimeout(hint, 1500); A.readShelf();
  const r = keep.get('resume'); keep.set('resume', null); // back from the restart a fix asked for?
  await A.check();
  if (query.get('part')) A.look(query.get('part')); else if (query.get('wrong')) start(A, query.get('wrong')); else if (query.get('tool')) A.tool(query.get('tool')); else if (query.get('tab')) goTab(query.get('tab')); else if (r && WRONG.some((w) => w.id === r.id) && Date.now() - r.at < 3 * 86400000 && !A.ui.wrong) start(A, r.id, r);
  if (query.get('app')) A.set({ app: query.get('app') });
}
begin();
