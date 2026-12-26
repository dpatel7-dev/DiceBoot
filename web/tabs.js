// The other tabs: Check-up, Apps, Oops and Settings.

import { h, icon, btn, pick, toggle, ago, when } from './ui.js';
import { ask } from './host.js';
import { PARTS, wrong, tool } from './know.js';
import { APPS } from './shelf.js';
import { foundCard, runFix, start, fixInfo, restartBox } from './fix.js';

// ── Check-up ──
/** How healthy the PC is, as a battery. */
const battery = (A) => h('div.battery', { class: A.score < 55 ? 'low' : A.score < 90 ? 'mid' : '', role: 'img', 'aria-label': `Health ${A.score} out of 100` }, Array.from({ length: 16 }, (_, i) => h('i', { class: i < Math.round(A.score / 100 * 16) ? 'on' : '' })));
const ORDER = { bad: 0, warn: 1, info: 2, good: 3 };
export function checkTab(A) {
  const u = A.ui; if (u.part) return partPage(A, u.part);
  const all = A.found().sort((a, b) => ORDER[a.level] - ORDER[b.level]), todo = all.filter((f) => f.level !== 'good'), good = all.filter((f) => f.level === 'good'), easy = todo.filter((f) => f.easy && f.fix && !(A.runs[`f:${f.id}`] || {}).ok), looking = A.busy.size > 0, names = Object.keys(PARTS);
  return [h('div.title.with', null, h('div', null, h('h2', null, 'Check-up'), h('p', null, looking ? `Looking at ${A.busy.size === 1 ? PARTS[[...A.busy][0]].name.toLowerCase() : `${A.busy.size} things`}...` : A.lookedAt ? `Boot looked at ${names.length} things ${ago(A.lookedAt)}.` : "Boot hasn't looked yet.")), !looking && all.length > 0 && battery(A)),
    easy.length > 1 && h('div.easy', null, h('p', null, h('b', null, `${easy.length} of these are quick`), 'You can undo each one in Oops.'), btn('Fix them', async () => { for (const f of easy) await runFix(A, `f:${f.id}`, f.fix, { arg: f.arg, part: f.part }); }, { kind: 'main', icon: 'wrench' })),
    todo.length ? h('div.founds', null, todo.map((f) => foundCard(A, f))) : !looking && good.length > 0 && h('div.won.small', null, h('img', { src: A.pic('boot'), alt: '', width: 102 }), h('h3', null, 'Nothing to fix'), h('p', null, 'Your PC is in good shape.')),
    good.length > 0 && h('section', null, h('h3', null, `${good.length === 1 ? 'One thing is' : `${good.length} things are`} fine`), h('ul.goods', null, good.map((f) => h('li', { 'data-key': f.id }, h('button', { type: 'button', onclick: () => A.look(f.part) }, icon(PARTS[f.part].icon, 22), h('b', null, f.title), h('small', null, f.why)))))),
    h('div.row', null, btn(looking ? 'Looking...' : 'Look again', () => A.check(), { icon: 'heart', disabled: looking }), btn('Copy the report', () => A.report(), { icon: 'copy', disabled: looking || !all.length }), btn('Restart the PC', () => A.set({ sure: 'power' }), { icon: 'power' })), u.sure === 'power' && restartBox(A)];
}

/** One part of the PC: how it is, and what usually goes wrong with it. */
function partPage(A, id) {
  const p = PARTS[id], c = A.parts[id], busy = A.busy.has(id), list = (c ? c.found : []).slice().sort((a, b) => ORDER[a.level] - ORDER[b.level]);
  return [h('div.title.part', null, h('span.badge', { class: A.level(id) || '' }, icon(p.icon, 30)), h('div', null, h('h2', null, p.name), h('p', null, p.what))),
    h('p.reading', null, busy ? 'Looking...' : c ? c.reading : ''), h('div.founds', null, list.map((f) => foundCard(A, f, { at: 'p' }))),
    h('section', null, h('h3', null, 'Something not right with it?'), h('ul.wrongs', null, p.wrong.map((w) => h('li', { 'data-key': w }, h('button', { type: 'button', onclick: () => start(A, w) }, icon(wrong(w).icon, 26), h('span', null, wrong(w).title)))))),
    p.tools.length > 0 && h('section', null, h('h3', null, 'Handy here'), h('div.row.tight', null, p.tools.map((t) => btn(tool(t).name, () => A.tool(t), { icon: tool(t).icon }))))];
}

// ── Apps: the shelf from Project CLI Access ──
export function appsTab(A) {
  const s = A.shelf, u = A.ui; if (!s) return [h('div.title', null, h('h2', null, 'Apps')), h('p.empty', null, 'Looking along the shelf...')];
  const has = (a) => (s[a.id] || {}).version, late = APPS.filter((a) => has(a) && A.newest && A.newest[a.id] && newer(A.newest[a.id], has(a))), mine = APPS.filter(has), rest = APPS.filter((a) => !has(a));
  const row = (a) => {
    const v = has(a), open = u.app === a.id, job = A.jobs[a.id], old = late.includes(a), w = s[a.id] || {}, sure = u.sure === `app:${a.id}`, news = u.news && u.news.id === a.id ? u.news : null;
    return h('li', { class: open ? 'open' : '', 'data-key': a.id }, h('div.approw', null, h('button.appname', { type: 'button', 'aria-expanded': String(open), onclick: () => A.set({ app: open ? null : a.id, sure: null, news: null }) }, h('span.pet', null, h('img', { src: A.pic(a.id), alt: '' })), h('span', null, h('b', null, a.name), h('small', null, a.about))),
      job && job.on ? h('span.busy', null, 'Working...') : v ? (old ? btn('Update', () => install(A, a.id), { kind: 'sunny' }) : btn('Open', () => A.openApp(a.id), {})) : btn('Get', () => install(A, a.id), {})),
      job && h('p.jobline', { class: job.on ? '' : job.ok ? 'ok' : 'no', role: 'status' }, job.text),
      open && h('div.appmore', null, h('p', null, `${a.mascot} looks after ${a.name}: ${a.more}. ${w.window ? 'It opens in a window of its own.' : 'It runs in a terminal window.'}${w.folder ? ' It asks which folder to work on.' : ''}`), v && h('p.hint', null, `You have version ${v}${A.newest && A.newest[a.id] ? old ? `, and ${A.newest[a.id]} is out` : ', the newest' : ''}.`),
        news && h('div.news', null, news.text ? plain(news.text) : h('p', null, 'Asking GitHub...')),
        sure ? h('div.sure', null, h('p', null, `Remove ${a.name} from this PC?`), h('div.row', null, btn('Remove it', () => remove(A, a.id), { kind: 'main' }), btn('Keep it', () => A.set({ sure: null })))) : h('div.row.tight', null, v && old && btn('Open', () => A.openApp(a.id), {}), btn("What's new", async () => { A.set({ news: { id: a.id } }); try { const r = await ask('shelf.news', { id: a.id }); A.set({ news: { id: a.id, text: r.text } }); } catch (e) { A.set({ news: null }); A.toast(e.message, true); } }, { icon: 'news' }), v && !old && btn('Repair', () => install(A, a.id), { icon: 'wrench' }), v && btn('Remove', () => A.set({ sure: `app:${a.id}` }), { kind: 'quiet', icon: 'trash' }))));
  };
  return [h('div.title', null, h('h2', null, 'Apps'), h('p', null, 'The shelf from Project CLI Access. Press Get, and it\'s ready to open.')),
    late.length > 1 && h('div.easy', null, h('p', null, h('b', null, `${late.length} updates are out`), 'Your things in each app stay.'), btn('Update all', async () => { for (const a of late) await install(A, a.id); }, { kind: 'main', icon: 'get' })),
    mine.length > 0 && h('section', null, h('h3', null, 'On this PC'), h('ul.shelf', null, mine.map(row))), h('section', null, h('h3', null, mine.length ? 'More to get' : 'Get one'), rest.length ? h('ul.shelf', null, rest.map(row)) : h('p.empty', null, 'You have them all.'))];
}
export const newer = (a, b) => { const x = String(a).split(/[.-]/).map(Number), y = String(b).split(/[.-]/).map(Number); for (let i = 0; i < 3; i++) if ((x[i] || 0) !== (y[i] || 0)) return (x[i] || 0) > (y[i] || 0); return false; };
async function install(A, id) {
  if ((A.jobs[id] || {}).on) return; A.jobs[id] = { on: true, text: 'Getting it from its website...' }; A.draw();
  try { const r = await ask('shelf.install', { id }); A.jobs[id] = { ok: true, text: r.said }; } catch (e) { A.jobs[id] = { ok: false, text: e.message }; }
  await A.readShelf(); A.readOops();
}
async function remove(A, id) { A.ui.sure = null; A.jobs[id] = { on: true, text: 'Removing it...' }; A.draw(); try { const r = await ask('shelf.remove', { id }); A.jobs[id] = { ok: true, text: r.said }; } catch (e) { A.jobs[id] = { ok: false, text: e.message }; } await A.readShelf(); A.readOops(); }
/** A changelog in simple lines: headings and bullets, nothing clickable. */
const plain = (t) => t.split('\n').map((l) => l.replace(/\*\*|`/g, '').replace(/\[([^\]]+)\]\([^)]*\)/g, '$1').trim()).filter(Boolean).slice(0, 24).map((l) => (/^#+ /.test(l) ? h('b', null, l.replace(/^#+ /, '')) : h('p', null, l.replace(/^[-*] /, '• '))));

// ── Oops ──
export function oopsTab(A) {
  const l = A.oops || []; return [h('div.title', null, h('h2', null, 'Oops'), h('p', null, 'Everything DiceBoot changed, newest first. Regret one? Take it back.')),
    l.length ? h('ul.log', null, l.map((o) => h('li', { 'data-key': o.id, class: o.undone ? 'gone' : '' }, h('div', null, h('b', null, o.title), h('p', null, o.note), h('small', null, when(o.at))), o.undone ? h('span.undone', null, 'Undone') : o.can ? btn('Undo', async () => { try { const r = await ask('undo', { id: o.id }); A.oops = r.oops; A.toast(r.said || 'Undone.'); A.draw(); A.check([], true); } catch (e) { A.toast(e.message, true); } }, { icon: 'undo' }) : null))) : h('div.empty', null, h('p', null, 'Nothing here yet. When DiceBoot changes something, it writes it down here.')),
    l.length > 0 && h('button.link', { type: 'button', onclick: async () => { A.oops = await ask('oops.clear'); A.draw(); } }, 'Clear this list')];
}

// ── Settings ──
export function settingsTab(A) {
  const s = A.hello.settings, n = A.newVersion, set = async (key, value) => { try { A.hello.settings = await ask('set', { key, value }); } catch (e) { A.toast(e.message, true); } A.draw(); };
  return [h('div.title', null, h('h2', null, 'Settings')),
    n && n.newer && h('div.easy', null, h('p', null, h('b', null, `DiceBoot ${n.newest} is out`), A.later ? 'It goes in by itself when you close DiceBoot.' : 'It closes, updates, and opens again.'), btn('Update now', () => A.update(), { kind: 'main', icon: 'get' })),
    h('p.big', null, 'Look ', pick(A.hello.look, [['auto', 'like Windows'], ['light', 'light'], ['dark', 'dark']], (v) => A.setLook(v), { tone: 'iris', label: 'Look' }), '.'),
    h('section', null, h('h3', null, 'How it behaves'),
      toggle('Shortcuts in every app', !s.noKeys, (v) => set('noKeys', !v), { note: 'Ctrl + Alt + P keeps a window on top. Ctrl + Alt + C picks a colour. While DiceBoot is open.' }),
      toggle('Detailed backgrounds', !s.plain, (v) => A.detail(v), { note: 'Painted by hand, with small things going on if you watch. Off is simpler, and easier on an old PC.' }),
      toggle('Hold still', !!s.calm, async (v) => { await set('calm', v); A.calm(); }, { note: 'The background and Boot stop moving.' }),
      toggle('Update DiceBoot by itself', !s.noAuto, async (v) => { await set('noAuto', !v); if (v) A.lookForNew(); else { A.later = false; A.draw(); } }, { note: 'It looks on GitHub when it opens, and puts a new version in after you close it.' }),
      toggle('Look for app updates', !s.noShelfCheck, async (v) => { await set('noShelfCheck', !v); if (v) A.readNewest(); }, { note: 'When you open Apps, it asks their website and GitHub which versions are newest.' })),
    h('section', null, h('h3', null, 'About'), h('dl', null, h('dt', null, 'DiceBoot'), h('dd', null, `version ${A.hello.version}`), h('dt', null, 'This PC'), h('dd', null, [A.hello.pc.name, A.hello.pc.model].filter(Boolean).join(', ')), h('dt', null, 'Windows'), h('dd', null, A.hello.pc.windows)),
      h('div.row', null, btn(A.askingNew ? 'Asking...' : 'Look for a new version', async () => { A.askingNew = true; A.draw(); try { await A.lookForNew(false); if (A.newVersion && !A.newVersion.newer) A.toast(A.newVersion.newest ? 'You have the newest version.' : "Couldn't ask. Check the internet and try again.", !A.newVersion.newest); } catch (e) { A.toast(e.message, true); } A.askingNew = false; A.draw(); }, { icon: 'update', disabled: A.askingNew }), btn('GitHub', () => A.open('github'), { icon: 'out' })),
      h('p.foot', null, 'DiceBoot looks at your PC on your PC. Nothing about you or it is sent anywhere.'))];
}
export { fixInfo };
