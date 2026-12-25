// Does Boot understand people? And does everything DiceBoot knows point at something real?
// GitHub runs these with node. On your own PC they also run in a browser: dev/tests.html.

import { WRONG, TOOLS, PARTS, PLACES, find, near } from '../web/know.js';

export const SAID = [
  ['my wifi isnt working', 'internet'], ["the internet won't connect", 'internet'], ['no internet', 'internet'], ['computer is so slow', 'slow'], ['everything takes forever', 'slow'], ['no sound', 'sound'], ["can't hear anything", 'sound'], ['my pritner wont work', 'printer'], ["it won't print", 'printer'],
  ['headphones not connecting', 'bluetooth'], ['i think i got hacked', 'virus'], ['virus', 'virus'], ['taskbar gone', 'taskbar'], ['start menu not opening', 'taskbar'], ['delete wont let me', 'stuckfile'], ['minecraft keeps crashing', 'crash'], ['blue screen', 'bluescreen'], ['youtube is buffering', 'slownet'], ['laptop dies fast', 'battery'],
  ['keyboard typing wrong letters', 'mouse'], ['too many popups', 'popups'], ['the usb isnt showing up', 'usb'], ['my computer is hot', 'hot'], ['the fan is really loud', 'hot'], ['pc turns off randomly', 'off'], ['people cant hear me on zoom', 'mic'], ['windows update stuck', 'updates'], ['the drive is full', 'space'], ['i lost my file', 'lost'], ['clock is wrong', 'time'], ['screen keeps flickering', 'screen'],
  ['dark mode', 'ms-settings:colors'], ['how do i make text bigger', 'ms-settings:easeofaccess-display'], ['change my password', 'ms-settings:signinoptions'], ['uninstall app', 'ms-settings:appsfeatures'], ['screen is upside down', 'ms-settings:display'], ['screenshot', 'snip'], ['wallpaper', 'ms-settings:personalization-background'], ['rename photos', 'rename'], ['always on top', 'pin'], ['colour picker', 'colour'], ['big files', 'space'],
];

export function check(ok, known) {
  for (const [text, want] of SAID) { const got = find(text); ok(got[0] && got[0].id === want, `"${text}" → ${want}${got[0] && got[0].id !== want ? ` (but got ${got.slice(0, 3).map((x) => x.id).join(', ')})` : ''}`); }
  ok(find('').length === 0 && find('   ').length === 0, 'nothing typed, nothing found'); ok(find('qwertyuiop').length === 0, "a word that isn't one finds nothing");
  ok(near('printer', 'pritner') && near('sound', 'soud') && !near('mouse', 'house1x'), 'one slip of the finger is forgiven');
  const ids = new Set(WRONG.map((w) => w.id)), tools = new Set(TOOLS.map((t) => t.id)); ok(ids.size === WRONG.length, 'no problem is listed twice');
  for (const [k, p] of Object.entries(PARTS)) ok(p.wrong.every((w) => ids.has(w)) && p.tools.every((t) => tools.has(t)), `${k} points at problems and tools that exist`);
  for (const w of WRONG) { ok(w.parts.length && w.parts.every((x) => PARTS[x]), `${w.id} looks at real parts`); for (const s of w.steps) { ok((s.fix ? !known || known.has(s.fix) : true) && (s.tool ? tools.has(s.tool) : true) && (s.fix || s.title), `${w.id}: every step is something real`); if (s.open) ok(/^ms-settings:[a-z-]{0,60}$/.test(s.open) || !known || known.has(`open:${s.open}`), `${w.id}: ${s.open} is a page DiceBoot can open`); } }
  for (const [title, to] of PLACES) ok(/^ms-settings:[a-z-]{0,60}$/.test(to) || !known || known.has(`open:${to}`), `"${title}" is a page DiceBoot can open`);
}

if (typeof process !== 'undefined' && process.versions && process.versions.node) {
  const { test } = await import('node:test'), assert = (await import('node:assert')).default, { readFileSync } = await import('node:fs');
  const read = (f) => readFileSync(new URL(`../src/${f}`, import.meta.url), 'utf8'), known = new Set([...read('Fixes.cs').matchAll(/new Fix \{ Id = "([^"]+)"/g)].map((m) => m[1])); for (const m of read('Bridge.cs').matchAll(/\{ "([a-z:-]+)", "[^"]+" \}/g)) known.add(`open:${m[1]}`);
  test('Boot understands people', () => { const bad = []; let n = 0; check((ok, what) => { n++; if (!ok) bad.push(what); }, known); assert.ok(n > 100); assert.deepEqual(bad, []); });
}
