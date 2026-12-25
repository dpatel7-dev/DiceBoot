// Fixing things: the button that does a fix, the card that explains a problem, and the guided way through one,
// a step at a time, easiest first, asking "did that fix it?" after each.

import { h, icon, btn } from './ui.js';
import { ask, keep } from './host.js';
import { PARTS, WRONG, TOOLS, wrong, tool, find } from './know.js';

export const fixInfo = (A, id) => (A.hello ? A.hello.fixes.find((f) => f.id === id) : null);
const LEVEL = { bad: ['crash', 'Fix this'], warn: ['bell', 'Worth a look'], info: ['news', 'Just so you know'], good: ['check', 'Good'] };

// ── doing a fix ──
/** Run a fix and remember how it went under `key`. */
export async function runFix(A, key, id, { arg, force, part } = {}) {
  if (A.runs[key] && A.runs[key].on) return; A.runs[key] = { on: true, fix: id, text: 'Starting', percent: -1 }; A.ui.sure = null; A.draw();
  try {
    const r = await ask('fix', { fix: id, arg, force }); A.runs[key] = { ...r, fix: id, arg }; if (r.oops) A.oops = r.oops; if (r.ok) { if (A.stage) A.stage.jump(); const f = fixInfo(A, id); if (part || f) setTimeout(() => A.check(part ? [part] : partsOf(id), true), 900); }
  } catch (e) { A.runs[key] = { ok: false, said: e.message, fix: id }; }
  A.draw();
}
const partsOf = (id) => WRONG.filter((w) => w.steps.some((s) => s.fix === id)).slice(0, 1).flatMap((w) => w.parts);

/** The button for a fix, and what it says while it works and after. */
export function fixer(A, key, id, o = {}) {
  const f = fixInfo(A, id), r = A.runs[key], sure = A.ui.sure === key, closing = id === 'app.close', kind = o.plain ? '' : 'main';
  if (r && r.on) return h('div.doing', { role: 'status' }, h('p', null, r.text || 'Working on it'), h('div.bar', { class: r.percent >= 0 ? '' : 'going' }, h('i', { style: { width: r.percent >= 0 ? `${Math.max(3, r.percent)}%` : '35%' } })), f && f.admin && r.percent < 0 && /ask/i.test(r.text || '') ? h('small', null, 'Look for the Windows box, and press Yes.') : null);
  if (r) return h('div.after', { class: r.ok ? 'ok' : 'no', role: 'status' }, h('p', null, icon(r.ok ? 'check' : 'x', 20), h('span', null, r.said)), r.restart && btn('Restart now', () => A.set({ sure: 'restart' }), { kind: 'main', icon: 'power' }), !r.ok && h('div.row', null, r.stuck ? btn('Close it anyway', () => runFix(A, key, id, { ...o, arg: r.arg, force: true }), { icon: 'x' }) : btn('Try again', () => { delete A.runs[key]; A.draw(); }, { icon: 'undo' })), r.stuck && h('small', null, "Anything you haven't saved in it will be lost."), A.ui.sure === 'restart' && restartBox(A));
  if (sure) return h('div.sure', null, h('p', null, closing ? `Save your work in ${o.arg} first, if you have any.` : f.ask), h('div.row', null, btn(closing ? `Close ${o.arg}` : 'Yes, do it', () => runFix(A, key, id, o), { kind: 'main' }), btn('No, leave it', () => A.set({ sure: null }))));
  return h('div.fixbtn', null, btn(o.label || (f && f.label) || 'Fix it', () => (closing || (f && f.ask) ? A.set({ sure: key }) : runFix(A, key, id, o)), { kind, icon: f && f.admin ? 'shield' : 'wrench' }), f && f.admin && h('small', null, 'Windows will ask if that\'s all right. Press Yes.'));
}

export const restartBox = (A, after) => h('div.sure', null, h('p', null, 'Save your work and close your apps first.'), h('div.row', null, btn('Restart now', async () => { if (after) after(); try { await ask('restart'); } catch (e) { A.toast(e.message, true); } }, { kind: 'main', icon: 'power' }), btn('Not yet', () => A.set({ sure: null }))));

const lines = (list) => h('ol.how', null, list.map((t) => h('li', null, t)));
const openBtn = (A, what, label) => btn(label || 'Open it', () => A.open(what), { icon: 'out' });
const toolBtn = (A, id, label) => btn(label || tool(id).name, () => A.tool(id), { icon: tool(id).icon });

// ── something the check-up found ──
export function foundCard(A, f, o = {}) {
  const key = `${o.at || 'f'}:${f.id}`, [ic, word] = LEVEL[f.level];
  return h('article.found', { class: f.level, 'data-key': key }, h('header', null, h('span.mark', { title: word }, icon(ic, 20)), h('div', null, h('h3', null, f.title), h('p', null, f.why))),
    f.steps && lines(f.steps), h('div.acts', null, f.fix === 'restart' ? (A.ui.sure === key ? restartBox(A) : btn(f.label || 'Restart now', () => A.set({ sure: key }), { kind: 'main', icon: 'power' })) : f.fix && fixer(A, key, f.fix, { label: f.label, arg: f.arg, part: f.part }), f.open && openBtn(A, f.open, f.openLabel), f.tool && toolBtn(A, f.tool, f.toolLabel)));
}

// ── "What's wrong?" ──
const COMMON = ['slow', 'internet', 'sound', 'printer', 'space', 'crash', 'taskbar', 'virus', 'mouse', 'bluetooth', 'screen', 'updates'];
export function fixTab(A) {
  const u = A.ui; if (u.wrong) return guide(A);
  const say = u.say || '', extra = A.hello ? [...A.hello.fixes.map((f) => ({ kind: 'fix', id: f.id, title: f.label, icon: 'wrench', about: f.does, lean: 0.85 })), ...A.shelfWords()] : [], hits = say.trim().length > 1 ? find(say, extra) : [], bad = A.found().filter((f) => f.level === 'bad').slice(0, 2);
  const go = (x) => ({ wrong: () => start(A, x.id), tool: () => A.tool(x.id), place: () => A.open(x.id), fix: () => A.set({ tab: 'tools', tool: 'fixes', one: x.id }), app: () => A.set({ tab: 'apps', app: x.id }) })[x.kind]();
  const KIND = { wrong: 'Fix it together', tool: 'Tool', place: 'Opens Windows settings', fix: 'Fix', app: 'App' };
  return [h('div.title', null, h('h2', null, "What's wrong?"), h('p', null, 'Say it your way, or pick what fits.')),
    h('label.ask', null, icon('search', 24), h('input', { id: 'say', type: 'text', 'aria-label': "What's wrong?", placeholder: "my wifi isn't working", autocomplete: 'off', spellcheck: 'false', value: say, oninput: (e) => A.set({ say: e.target.value }), onkeydown: (e) => { if (e.key === 'Enter' && hits[0]) go(hits[0]); else if (e.key === 'Escape') A.set({ say: '' }); } }), say && h('button.icon', { type: 'button', 'aria-label': 'Clear', onclick: () => { A.set({ say: '' }); document.getElementById('say').focus(); } }, icon('x', 18))),
    say.trim().length > 1 ? (hits.length ? h('ul.hits', null, hits.map((x, i) => h('li', { 'data-key': `${x.kind}${x.id}` }, h('button', { type: 'button', class: i ? '' : 'first', onclick: () => go(x) }, icon(x.icon, 24), h('b', null, x.title), h('small', null, KIND[x.kind]))))) : h('div.empty', null, h('p', null, "Boot doesn't know that one. Try one simple word, like sound or printer."), h('div.row', null, btn('Ask Microsoft', () => A.open('gethelp'), { icon: 'out' }), btn('Check everything', () => { A.set({ say: '', tab: 'check' }); A.check(); }, { icon: 'heart' }))))
      : [bad.length > 0 && h('section.now', null, h('h3', null, bad.length > 1 ? 'Boot already spotted these' : 'Boot already spotted this'), bad.map((f) => foundCard(A, f, { at: 'h' }))),
        h('ul.wrongs', null, (u.more ? WRONG.map((w) => w.id) : COMMON).map((id) => { const w = wrong(id); return h('li', { 'data-key': id }, h('button', { type: 'button', onclick: () => start(A, id) }, icon(w.icon, 26), h('span', null, w.title))); })),
        h('button.link.morelink', { type: 'button', onclick: () => A.set({ more: !u.more }) }, u.more ? 'Fewer' : `${WRONG.length - COMMON.length} more things that go wrong`)]];
}

// ── the guided way ──
export async function start(A, id, back) {
  const w = wrong(id); Object.assign(A.ui, { tab: 'fix', wrong: id, step: back ? back.step : 0, looking: true, ladder: null, tried: back ? back.tried || [] : [], mended: false, back: !!back, asking: !!back, sure: null, part: null }); for (const k of Object.keys(A.runs)) if (k.startsWith('g:') && !A.runs[k].on) delete A.runs[k];
  A.top(); A.draw(); if (A.stage) A.stage.focus(w.parts.length < 3 ? w.parts[0] : null);
  await A.check(w.parts, true); if (A.ui.wrong !== id) return;
  // what the check found comes first; then the usual suspects, without doing anything twice
  const seen = A.found().filter((f) => w.parts.includes(f.part) && (f.level === 'bad' || (f.level === 'warn' && f.part === w.parts[0]))), used = new Set(seen.map((f) => f.fix || f.tool)), first = back ? [] : seen.map((f) => ({ found: f })), rest = w.steps.filter((s) => !(used.has(s.fix) || (s.restart && used.has('restart')) || (s.tool && used.has(s.tool))));
  A.ui.ladder = [...first, ...(back ? w.steps : rest)]; A.ui.looking = false; A.ui.seen = seen.length; const t = A.ui.ladder[0]; if (A.stage && t && t.found) A.stage.focus(t.found.part); A.draw();
}
function next(A) { const u = A.ui; u.tried.push(u.step); u.step++; u.asking = false; u.sure = null; u.back = false; const s = u.ladder[u.step]; if (A.stage && s && s.found) A.stage.focus(s.found.part); A.top(); A.draw(); }
function mended(A) { const u = A.ui; u.mended = true; if (A.stage) { A.stage.focus(null); A.stage.jump(); } A.top(); A.draw(); A.check(wrong(u.wrong).parts, true); }
const leave = (A) => { A.set({ wrong: null, ladder: null, mended: false, sure: null }); if (A.stage) A.stage.focus(null); A.top(); };

const TONE = (s) => (s.found ? 'coral' : s.restart ? 'sun' : s.tool ? 'iris' : s.fix ? 'teal' : s.app ? 'berry' : 'slate');
function guide(A) {
  const u = A.ui, w = wrong(u.wrong), head = [h('button.link.backlink', { type: 'button', onclick: () => leave(A) }, icon('back', 18), 'Something else'), h('div.title', null, h('h2', null, w.title))];
  if (u.looking || !u.ladder) return [head, h('p.lead', null, 'First, a quick look at the likely culprits.'), h('ul.looks', null, w.parts.map((p) => { const c = A.parts[p], b = A.busy.has(p); return h('li', { class: b ? 'on' : 'done' }, icon(PARTS[p].icon, 24), h('b', null, PARTS[p].name), h('span', null, b ? 'Looking...' : c ? c.reading : '')); }))];
  if (u.mended) return [head, h('div.won', null, h('img', { src: A.pic('boot'), alt: '', width: 128 }), h('h3', null, 'Fixed!'), h('p', null, 'Good work. If it comes back, come and find Boot.'), h('div.row', null, btn('Done', () => leave(A), { kind: 'main', icon: 'check' }), btn('See everything', () => { leave(A); A.set({ tab: 'check' }); }, { icon: 'heart' })))];
  const L = u.ladder, s = L[u.step]; if (!s) return [head, stripes(L, u.step), h('div.won', null, h('h3', null, "That's everything Boot can try"), h('p', null, 'It may need a person now. Take this report with you: it says what your PC is and what was tried, so nobody has to ask twice.'), h('div.row', null, btn('Copy the report', () => A.report(), { kind: 'main', icon: 'copy' }), btn('Ask Microsoft', () => A.open('gethelp'), { icon: 'out' }))), h('div.row', null, btn('Start over', () => start(A, w.id), { icon: 'undo' }))];
  return [head, u.step === 0 && !u.back && h('p.lead', null, u.seen ? (u.seen > 1 ? 'Found something. Most likely first:' : 'Found something. This is probably it:') : 'Nothing is obviously broken, so go through these one at a time, easiest first.'), u.back && h('p.lead', null, 'Welcome back.'), stripes(L, u.step), step(A, w, s)];
}
const stripes = (L, at) => h('div.rug', { role: 'img', 'aria-label': `Step ${Math.min(at + 1, L.length)} of ${L.length}` }, L.map((s, i) => h('i', { class: `${TONE(s)}${i < at ? ' past' : i === at ? ' on' : ''}`, style: { 'flex-grow': s.w || 1 } }, i < at ? icon('check', 18) : icon(s.found ? 'search' : s.restart ? 'power' : s.fix ? 'wrench' : s.tool ? tool(s.tool).icon : s.app ? 'grid' : 'person', 18))));

function step(A, w, s) {
  const u = A.ui, key = `g:${w.id}:${u.step}`, f = s.fix && fixInfo(A, s.fix), r = A.runs[key], last = u.step === u.ladder.length - 1; let title, body, done = u.asking;
  if (s.found) { const x = s.found; title = x.title; body = [h('p', null, x.why), x.steps && lines(x.steps), h('div.acts', null, x.fix === 'restart' ? restartStep(A, w) : x.fix && fixer(A, key, x.fix, { label: x.label, arg: x.arg, part: x.part }), x.open && openBtn(A, x.open, x.openLabel), x.tool && toolBtn(A, x.tool, x.toolLabel))]; done = done || !!x.steps || !!x.open || !!x.tool; }
  else if (s.restart) { title = s.title; body = u.back ? null : [h('p', null, "It clears out everything that's stuck. Open DiceBoot again afterwards: it carries on from here."), h('div.acts', null, restartStep(A, w))]; }
  else if (s.fix) { title = f.label; body = [h('p', null, f.does), h('p.time', null, icon('clock', 18), f.time), h('div.acts', null, fixer(A, key, s.fix, { label: 'Do it' }))]; }
  else if (s.app) { title = s.title; body = [h('p', null, s.why), h('div.acts', null, btn('Show me', () => A.set({ tab: 'apps', app: s.app }), { kind: 'main', icon: 'grid' }))]; done = true; }
  else { title = s.title; body = [s.why && h('p', null, s.why), s.do && lines(s.do), (s.open || s.tool) && h('div.acts', null, s.open && openBtn(A, s.open, s.openLabel), s.tool && toolBtn(A, s.tool))]; done = true; }
  if (r && !r.on) done = true;
  return h('article.step', { 'data-key': key }, h('small', null, `Step ${u.step + 1} of ${u.ladder.length}`), h('h3', null, title), body,
    done ? h('div.did', null, h('p', null, 'Did that fix it?'), h('div.row', null, btn('Yes, fixed!', () => mended(A), { kind: r && r.ok ? 'main' : '', icon: 'check' }), btn(last ? 'Still broken' : 'Still broken, next', () => next(A), { icon: 'next' }))) : r && r.on ? null : h('button.link.skip', { type: 'button', onclick: () => next(A) }, 'Skip this one'));
}
const restartStep = (A, w) => (A.ui.sure === 'restart' ? restartBox(A, () => keep.set('resume', { id: w.id, step: Math.max(0, w.steps.findIndex((x) => x.restart)), at: Date.now() })) : btn('Restart', () => A.set({ sure: 'restart' }), { kind: 'main', icon: 'power' }));
