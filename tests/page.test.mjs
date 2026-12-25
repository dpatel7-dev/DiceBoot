// Is everything the page draws really there?   node --test tests/page.test.mjs
import test from 'node:test'; import assert from 'node:assert/strict'; import fs from 'node:fs';
import { ICONS } from '../web/icons.js'; import { TOOLS, PARTS, WRONG } from '../web/know.js';

const web = new URL('../web/', import.meta.url), read = (f) => fs.readFileSync(new URL(f, web), 'utf8');
test('every icon exists', () => {
  const used = new Set([...TOOLS, ...WRONG, ...Object.values(PARTS)].map((x) => x.icon));
  for (const f of fs.readdirSync(web)) if (f.endsWith('.js') && f !== 'icons.js') for (const m of read(f).matchAll(/icon(?:\(|: )'([a-z]+)'/g)) used.add(m[1]);
  for (const i of used) assert.ok(ICONS[i], `no icon called ${i}`);
});
test('every background exists, and every one has a name', () => {
  const doc = { createElement: () => ({}) }, win = {}; for (const f of ['gfx', 'scape', 'traced']) new Function('window', 'document', read(`worlds/${f}.js`))(win, doc);
  const named = [...read('backdrop.js').match(/WORLDS = \{(.*?)\}/s)[1].matchAll(/(\w+):/g)].map((m) => m[1]); assert.deepEqual(named.sort(), [...win.DiceGfx.Scape.NAMES].sort());
});
test('every file the page asks for is there', () => {
  for (const [, f] of [...read('index.html').matchAll(/(?:src|href)="([^"]+)"/g), ...read('diceboot.css').matchAll(/url\(([^)]+)\)/g)]) assert.ok(fs.existsSync(new URL(f, web)), f);
});
