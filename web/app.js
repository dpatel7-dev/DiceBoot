// The whole window: a moving world behind, and in front the menu, with Boot standing on it and the power tools beside it.
// Whatever you pick opens in the menu's place, and the trail along its top leads back.
// draw() describes the page, and morph() makes the real one match.

import { h, morph, icon, btn, when } from './ui.js';
import { ask, on, query, keep } from './host.js';
import { PARTS, WRONG, TOOLS, wrong, tool } from './know.js';
import { APPS } from './shelf.js';
import { sprite, BOOT, BOOT_INK } from './dice.js';
import { Backdrop } from './backdrop.js';
import { Boot } from './boot.js';
import { fixTab, askBox, start, leave } from './fix.js';
import { checkTab, appsTab, oopsTab, settingsTab, newer } from './tabs.js';
import { toolsTab, fill, listen } from './tools.js';
import { gearTab, readGear, openGear, gearName, stopTests, hearKeys } from './gear.js';

const root = document.getElementById('app'), $ = (id) => document.getElementById(id), still = matchMedia('(prefers-reduced-motion: reduce)');
const PAGES = { fix: ['Fix a problem', fixTab], check: ['Check-up', checkTab], gear: ['My gear', gearTab], apps: ['Apps', appsTab], tools: ['Power tools', toolsTab], oops: ['Oops', oopsTab], settings: ['Settings', settingsTab] };

const A = {
  hello: null, world: null, boot: new Boot(), parts: {}, busy: new Set(), runs: {}, jobs: {}, oops: [], shelf: null, newest: null, awake: null, colours: keep.get('colours') || [], lookedAt: 0,
  ui: { tab: 'home', part: null, tool: null, app: null, wrong: null, say: '', sure: null },
  draw, toast, goTab, openGear,
  set(x) { const was = this.ui.tab + this.ui.tool + this.ui.part; Object.assign(this.ui, x); if (was !== this.ui.tab + this.ui.tool + this.ui.part) this.top(); if (x.tool !== undefined && x.tool === null) clearInterval(this.watch); draw(); },
  /** Back to the top of the panel. */
  top() { requestAnimationFrame(() => { const s = document.querySelector('.scroll'); if (s) s.scrollTop = 0; }); },
  found() { return Object.keys(PARTS).flatMap((p) => (this.parts[p] ? this.parts[p].found : [])); },
  level(p) { const c = this.parts[p]; if (!c) return null; for (const l of ['bad', 'warn', 'info']) if (c.found.some((f) => f.level === l)) return l; return 'good'; },
  get score() { return Math.max(5, this.found().reduce((s, f) => s - (f.level === 'bad' ? 18 : f.level === 'warn' ? 6 : 0), 100)); },

  /** Look at these things (or all of them). */
  async check(parts = [], quiet = false) {
    const all = !parts.length; if (all && this.busy.size) return; if (!quiet && !this.ui.wrong) this.ui.part = null;
    for (const p of all ? Object.keys(PARTS) : parts) this.busy.add(p); draw();
    try { const r = await ask('check', { parts }); for (const c of r.parts) { this.parts[c.part] = c; this.busy.delete(c.part); } if (all) this.lookedAt = Date.now(); } catch (e) { toast(e.message, true); }
    for (const p of all ? Object.keys(PARTS) : parts) this.busy.delete(p); draw();
  },
  async open(what) { try { await ask('open', { what }); } catch (e) { toast(e.message, true); } },
  tool(id) { this.set({ tab: 'tools', tool: id, sure: null }); fill(this, id); clearInterval(this.watch); if (['hogs', 'awake', 'pin'].includes(id)) this.watch = setInterval(() => { if (this.ui.tab === 'tools' && this.ui.tool === id && !document.hidden && !this.ui.sure) fill(this, id); }, id === 'hogs' ? 5000 : 8000); },
  /** One part of the PC, or all of them again. */
  look(part) { this.set({ tab: 'check', part, sure: null, wrong: null }); },
  async report() { try { await ask('report', { text: report() }); toast('Copied. Paste it into a message or an email.'); } catch (e) { toast(e.message, true); } },
  async openApp(id) { try { const r = await ask('shelf.open', { id }); if (r.said) toast(r.said); } catch (e) { toast(e.message, true); } },
  async readShelf() { try { this.shelf = Object.fromEntries((await ask('shelf')).map((a) => [a.id, a])); } catch (e) { toast(e.message, true); } draw(); },
  async readNewest() { if (this.hello.settings.noShelfCheck) return; try { this.newest = await ask('shelf.newest'); } catch { /* offline: fine */ } draw(); },
  async readOops() { try { this.oops = await ask('oops'); } catch { /* next time */ } draw(); },
  shelfWords() { return [{ kind: 'gear', id: 'gear', title: 'My gear', icon: 'keyboard', words: 'gear peripherals devices keyboard mouse headset speakers dpi sensitivity polling report rate rgb lights battery software driver g hub ghub logitech montech razer corsair steelseries synapse icue macros', lean: 0.75 }, ...APPS.map((a) => ({ kind: 'app', id: a.id, title: a.name, icon: 'grid', words: `${a.about} ${a.more}`, lean: 0.8 }))]; },
  /** Is there a newer DiceBoot? If so (and unless that's switched off), it goes in by itself after this one closes. */
  async lookForNew(quiet = true) { try { this.newVersion = await ask('newer'); this.later = this.newVersion.newer && !this.hello.settings.noAuto ? await ask('update.onclose') : false; } catch (e) { if (!quiet) toast(e.message, true); } draw(); },
  async update() { toast("Updating. DiceBoot opens again when it's done."); try { await ask('update'); } catch (e) { toast(e.message, true); } },
  async setLook(v) { try { const r = await ask('look', { look: v }); this.hello.look = r.look; dark(r.dark); } catch (e) { toast(e.message, true); } draw(); },
  calm() { const c = !!this.hello.settings.calm || still.matches; document.documentElement.classList.toggle('still', c); this.boot.calm = c; this.world.set({ calm: c }); },
  /** Detailed backgrounds, or plain ones. */
  async detail(on) { this.world.set({ detail: on }); try { this.hello.settings = await ask('set', { key: 'plain', value: !on }); } catch (e) { toast(e.message, true); } draw(); },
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
function draw() { if (waiting) return; waiting = requestAnimationFrame(() => { waiting = 0; morph(root, h('div', { id: 'app' }, page())); stand(); }); }

function page() {
  if (!A.hello) return h('p.starting', null, 'Opening DiceBoot...');
  const home = A.ui.tab === 'home', bad = A.found().some((f) => f.level === 'bad'); A.boot.sad = bad; A.boot.busy = A.busy.size > 0;
  return [h('div.desk', { class: home ? 'home' : 'page' }, h('main.card', { 'data-key': 'main' }, h('div.perch', { 'data-key': 'perch' }, h('button.boot', { type: 'button', title: 'Boot', 'aria-label': 'Boot, your guide', 'data-keep': '', onclick: () => A.boot.jump() }), home && saying()), !home && trail(), h('div.scroll', { tabindex: '-1' }, home ? menu() : PAGES[A.ui.tab][1](A))), home && rail()), bar()];
}
/** What needs you: how many things, and how many apps have something newer. */
const todo = () => A.found().filter((f) => f.level === 'bad' || f.level === 'warn').length;
const late = () => (A.shelf && A.newest ? APPS.filter((a) => { const v = (A.shelf[a.id] || {}).version; return v && A.newest[a.id] && newer(A.newest[a.id], v); }).length : 0);

/** Boot, in a few words. */
function saying() {
  const n = Object.keys(PARTS).length, looking = A.busy.size, all = A.found(), first = all.find((f) => f.level === 'bad') || all.find((f) => f.level === 'warn'), more = todo() - 1, full = looking > 3 || !Object.keys(A.parts).length;
  const text = full ? `Having a look. ${Math.max(0, n - looking)} of ${n} done...` : !first ? "I checked everything. Nothing's wrong!" : `${first.title}${more > 0 ? `, and ${more} more` : ''}.`;
  return h('button.says', { type: 'button', 'data-key': 'says', disabled: full, onclick: () => goTab('check') }, text);
}
function menu() {
  const left = todo(), news = late(), row = (id, ic, note, tone) => h('li', { 'data-key': id }, h('button', { type: 'button', onclick: () => goTab(id) }, icon(ic, 24), h('b', null, PAGES[id][0]), note && h('small', { class: tone }, note)));
  return askBox(A, h('ul.menu', null, row('fix', 'wrench'), row('check', 'heart', A.busy.size > 3 ? 'checking' : left ? `${left} to look at` : '', 'coral'), row('gear', 'keyboard', 'manage and test'), row('apps', 'grid', news ? `${news} ${news === 1 ? 'update' : 'updates'}` : '', 'sun'), row('oops', 'undo', 'undo a change'), row('settings', 'gear')));
}
/** The other thing: the power tools. */
const rail = () => h('aside.card.rail', { 'data-key': 'rail', 'aria-label': 'Power tools' }, h('h2', null, 'Power tools'), h('ul.menu.small', null, [...TOOLS.map((t) => [t.id, t.icon, t.name, t.about]), ['fixes', 'wrench', 'Every repair', `All ${A.hello.fixes.length} repairs in one list`]].map(([id, ic, name, about]) => h('li', { 'data-key': id }, h('button', { type: 'button', title: about, onclick: () => A.tool(id) }, icon(ic, 24), h('b', null, name))))));

/** The way back: Menu / Power tools / Space finder. */
function trail() {
  const u = A.ui, deep = u.tab === 'fix' && u.wrong ? wrong(u.wrong).title : u.tab === 'check' && u.part ? PARTS[u.part].name : u.tab === 'gear' && u.gear ? gearName(u.gear) : u.tab === 'tools' && u.tool ? (u.tool === 'fixes' ? 'Every repair' : tool(u.tool).name) : null;
  return h('nav.trail', { 'aria-label': 'Where you are' }, h('button', { type: 'button', onclick: () => goTab('home') }, icon('back', 24), 'Menu'), h('i', null, '/'), deep ? [h('button', { type: 'button', onclick: up }, PAGES[u.tab][0]), h('i', null, '/'), h('b', { 'aria-current': 'page' }, deep)] : h('b', { 'aria-current': 'page' }, PAGES[u.tab][0]));
}
/** One level up. */
function up() { const u = A.ui; if (u.sure) A.set({ sure: null }); else if (u.tab === 'fix' && u.wrong) leave(A); else if (u.tab === 'check' && u.part) A.look(null); else if (u.tab === 'gear' && u.gear) { stopTests(); A.set({ gear: null }); readGear(A); } else if (u.tab === 'tools' && u.tool) A.set({ tool: null, one: null }); else if (u.tab !== 'home') goTab('home'); }
function goTab(id) {
  stopTests(); A.set({ tab: id, sure: null, part: null, gear: null, tool: null, one: null, wrong: null, say: '', app: null }); clearInterval(A.watch);
  if (id === 'apps') { A.readShelf(); if (!A.newest) A.readNewest(); } if (id === 'oops') A.readOops(); if (id === 'gear') readGear(A);
}

/** Along the bottom: where you are, and how much is going on there. */
function bar() {
  const detail = !A.hello.settings.plain;
  return h('footer.outer', null, A.newVersion && A.newVersion.newer && h('button', { type: 'button', 'data-key': 'update', title: A.later ? 'It goes in by itself when you close DiceBoot. Press to do it now.' : 'Press to update now', onclick: () => A.update() }, icon('get', 24), `Update to ${A.newVersion.newest}`), A.awake && A.awake.on && h('button', { type: 'button', 'data-key': 'awake', onclick: () => A.tool('awake') }, icon('awake', 24), 'Staying awake'),
    h('button', { type: 'button', 'data-key': 'world', title: 'Go somewhere else', onclick: () => { A.world.shuffle(); draw(); } }, icon('shuffle', 24), A.world.name), h('button', { type: 'button', 'data-key': 'detail', role: 'switch', 'aria-checked': String(detail), 'aria-label': 'Detailed background', title: detail ? 'Switch to a simple background' : 'Switch to a detailed background', onclick: () => A.detail(!detail) }, icon('brush', 24), detail ? 'Detailed' : 'Simple'));
}
/** Boot is drawn by hand, so the page puts the canvas back whenever it makes a new place to stand. */
function stand() { const b = document.querySelector('.boot'); if (b && !b.contains(A.boot.canvas)) b.append(A.boot.canvas); }
/** Go to the box you can type in. */
function seek() { if (A.ui.tab !== 'home') goTab('home'); requestAnimationFrame(() => requestAnimationFrame(() => { const i = $('say'); if (i) { i.focus(); i.select(); } })); }

/** Everything, in plain text, to send to someone who can help. */
function report() {
  const p = A.hello.pc, all = A.found(), part = (l) => all.filter((f) => f.level === l).map((f) => `- ${f.title}. ${f.why}`), did = (A.oops || []).slice(0, 12).map((o) => `- ${when(o.at)}: ${o.title}${o.undone ? ' (undone)' : ''}`), u = A.ui, tried = u.wrong && u.ladder ? u.ladder.slice(0, u.step).map((s) => `- ${s.found ? s.found.title : s.title || (A.hello.fixes.find((f) => f.id === s.fix) || {}).label}`) : [];
  const out = [`DiceBoot report, ${new Date().toLocaleString()}`, `${p.model}, ${p.windows}`, '']; if (u.wrong) out.push(`What's wrong: ${wrong(u.wrong).title}`, ''); if (tried.length) out.push('Tried just now:', ...tried, '');
  for (const [l, t] of [['bad', 'Needs fixing:'], ['warn', 'Worth a look:'], ['info', 'Good to know:'], ['good', 'Fine:']]) { const x = part(l); if (x.length) out.push(t, ...x, ''); } if (did.length) out.push('What DiceBoot changed:', ...did, ''); return out.join('\n').trim();
}

function dark(d) { document.documentElement.dataset.look = d ? 'dark' : 'light'; try { localStorage.setItem('diceboot.dark', String(!!d)); } catch { /* fine */ } A.world.set({ night: !!d }); }

/** Up and down go through a menu; left and right go between the two. */
function arrow(e) {
  const lists = [...document.querySelectorAll('.menu')], here = lists.findIndex((l) => l.contains(document.activeElement)), typing = /INPUT|SELECT|TEXTAREA/.test(document.activeElement.nodeName); if (!lists.length || (typing && (document.activeElement.id !== 'say' || e.key !== 'ArrowDown'))) return; const of = (l) => [...l.querySelectorAll('button')]; let to = null;
  if (here < 0) { if (e.key === 'ArrowDown') to = of(lists[0])[0]; } else { const l = of(lists[here]), i = l.indexOf(document.activeElement); if (e.key === 'ArrowDown') to = l[(i + 1) % l.length]; else if (e.key === 'ArrowUp') to = i ? l[i - 1] : document.getElementById('say') || l[l.length - 1]; else { const m = lists[here + (e.key === 'ArrowRight' ? 1 : -1)]; if (m) to = of(m)[Math.min(i, of(m).length - 1)]; } }
  if (to) { e.preventDefault(); to.focus(); }
}

// ── begin ──
document.addEventListener('keydown', (e) => { if ((e.ctrlKey && (e.key === 'k' || e.key === 'f')) || (e.key === '/' && !/INPUT|TEXTAREA|SELECT/.test(e.target.nodeName))) { e.preventDefault(); seek(); } else if (e.key === 'Escape' && e.target.nodeName !== 'SELECT') up(); else if (e.key.startsWith('Arrow') && !e.ctrlKey && !e.altKey) arrow(e); });

async function begin() {
  try { A.hello = await ask('hello'); } catch (e) { root.replaceChildren(h('p.starting', null, e.message)); return; }
  A.oops = A.hello.oops; if (query.get('look')) A.hello.dark = query.get('look') === 'dark';
  A.world = new Backdrop($('scene'), { night: !!A.hello.dark, detail: !A.hello.settings.plain, calm: !!A.hello.settings.calm || still.matches, world: query.get('world') }); A.world.paint();
  dark(A.hello.dark); A.calm(); listen(A); hearKeys(A); document.documentElement.classList.add('lit');
  on('part', (m) => { if (m.state === 'busy') A.busy.add(m.part); else { A.busy.delete(m.part); A.parts[m.part] = m.check; } draw(); });
  on('fix', (m) => { for (const r of Object.values(A.runs)) if (r.on && r.fix === m.fix) { r.text = m.text; r.percent = m.percent; } draw(); });
  on('shelf', (m) => { const j = A.jobs[m.id]; if (j && j.on) { j.text = m.text; draw(); } });
  on('pinned', (m) => { toast(m.said); if (A.ui.tool === 'pin') fill(A, 'pin'); }); on('colour', (m) => A.gotColour(m.colour)); on('look', (m) => { A.hello.look = m.look; dark(m.dark); draw(); });
  draw(); A.readShelf().then(() => A.readNewest());
  const r = keep.get('resume'); keep.set('resume', null); // back from the restart a fix asked for?
  if (!A.hello.settings.noAuto) { setTimeout(() => A.lookForNew(), 4000); setInterval(() => { if (!A.hello.settings.noAuto) A.lookForNew(); }, 6 * 3600000); }
  await A.check();
  if (query.get('part')) A.look(query.get('part')); else if (query.get('wrong')) start(A, query.get('wrong')); else if (query.get('tool')) A.tool(query.get('tool')); else if (query.get('gear')) { goTab('gear'); openGear(A, query.get('gear')); } else if (query.get('tab')) goTab(query.get('tab')); else if (r && WRONG.some((w) => w.id === r.id) && Date.now() - r.at < 3 * 86400000 && !A.ui.wrong) start(A, r.id, r);
  if (query.get('app')) A.set({ app: query.get('app') });
}
begin();
