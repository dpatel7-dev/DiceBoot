// Small building blocks, from roombi: h() makes an element, morph() updates the page without
// disturbing what you're typing, icon() draws a pixel icon.

import { ICONS } from './icons.js';

export function h(tag, props, ...kids) {
  const [name, ...cls] = tag.split('.'), el = document.createElement(name || 'div');
  if (cls.length) el.className = cls.join(' ');
  let value;
  for (const [k, v] of Object.entries(props || {})) {
    if (v === undefined || v === null || v === false) continue;
    if (k.startsWith('on')) (el._on = el._on || {})[k.slice(2)] = v;
    else if (k === 'class') el.className += ` ${v}`;
    else if (k === 'value') value = v;
    else if (k === 'checked') { el.checked = true; el.setAttribute('checked', ''); }
    else if (k === 'style' && typeof v === 'object') for (const [a, b] of Object.entries(v)) el.style.setProperty(a, b);
    else el.setAttribute(k, v === true ? '' : v);
  }
  add(el, kids);
  if (value !== undefined) { el.value = value; el._value = String(value); }
  return el;
}
function add(el, kids) { for (const k of kids) { if (k === null || k === undefined || k === false || k === '') continue; if (Array.isArray(k)) add(el, k); else el.append(k.nodeType ? k : document.createTextNode(k)); } }

// clicks and typing are heard once, at the top, and passed to whoever they're for
for (const type of ['click', 'input', 'change', 'keydown', 'submit', 'dragstart', 'dragover', 'drop', 'dragend', 'toggle', 'pointerover', 'focusin', 'mousedown', 'mouseup', 'contextmenu', 'auxclick']) document.addEventListener(type, (e) => { for (let n = e.target; n && n !== document; n = n.parentNode) if (n._on && n._on[type]) { if (type === 'click' && n.disabled) return; n._on[type](e, n); if (e.cancelBubble) return; } }, type === 'toggle');

/** Make `old` look like `next`, changing as little as possible. */
export function morph(old, next) {
  if (old.nodeType !== next.nodeType || old.nodeName !== next.nodeName || (old.dataset && old.dataset.key !== next.dataset.key)) { old.replaceWith(next); return; }
  if (old.nodeType === 3) { if (old.data !== next.data) old.data = next.data; return; }
  old._on = next._on;
  if (old.dataset.keep !== undefined && next.dataset.keep !== undefined) return;
  for (const a of [...old.attributes]) if (!next.hasAttribute(a.name) && !(a.name === 'open' && old.nodeName === 'DETAILS')) old.removeAttribute(a.name);
  for (const a of next.attributes) if (old.getAttribute(a.name) !== a.value) old.setAttribute(a.name, a.value);
  const busy = document.activeElement === old;
  if (!(busy && old.nodeName === 'SELECT')) kids(old, next);
  if (old.nodeName === 'INPUT' && (old.type === 'checkbox' || old.type === 'radio')) old.checked = next.checked;
  else if (next._value !== undefined && (!busy || old._value !== next._value) && !(busy && old.nodeName !== 'SELECT')) { if (old.value !== next._value) old.value = next._value; }
  old._value = next._value;
}
function kids(old, next) {
  const a = [...old.childNodes], b = [...next.childNodes];
  const keyed = new Map(); for (const n of a) if (n.dataset && n.dataset.key) keyed.set(n.dataset.key, n);
  let at = 0;
  for (const n of b) {
    let o = old.childNodes[at]; const key = n.dataset && n.dataset.key;
    if (key && keyed.has(key) && keyed.get(key) !== o) { const m = keyed.get(key); old.insertBefore(m, o || null); o = m; } else if (key && !keyed.has(key)) { old.insertBefore(n, o || null); at++; continue; }
    if (o) morph(o, n); else old.append(n);
    at++;
  }
  while (old.childNodes.length > b.length) old.lastChild.remove();
}

/** A pixel icon. They're drawn on a grid of 12, so they're kept to sizes that stay sharp. */
export function icon(name, want = 24) {
  const size = want <= 18 ? 18 : want <= 26 ? 24 : 36, s = document.createElementNS('http://www.w3.org/2000/svg', 'svg'); s.setAttribute('viewBox', '0 0 24 24'); s.setAttribute('width', size); s.setAttribute('height', size); s.setAttribute('aria-hidden', 'true'); s.setAttribute('class', `i i-${name}`);
  const p = document.createElementNS('http://www.w3.org/2000/svg', 'path'); p.setAttribute('d', ICONS[name] || ''); s.append(p); return s;
}

export const btn = (label, onclick, o = {}) => h(`button.btn${o.kind ? `.${o.kind}` : ''}`, { type: 'button', onclick, disabled: o.disabled, title: o.title, 'aria-label': o.aria }, o.icon && icon(o.icon, o.size || 20), label);
/** A word in a sentence that you can change. */
export const pick = (value, options, onchange, o = {}) => h('span.pick', { class: o.tone || '' }, h('select', { value, 'aria-label': o.label, onchange: (e) => onchange(e.target.value) }, options.map(([v, t]) => h('option', { value: v, selected: v === value }, t))));
export const toggle = (label, on, onchange, o = {}) => h('label.toggle', null, h('span', null, label, o.note && h('small', null, o.note)), h('input', { type: 'checkbox', role: 'switch', checked: on, disabled: o.disabled, onchange: (e) => onchange(e.target.checked, e) }), h('i'));
export const field = (label, props, note) => h('label.field', null, h('span', null, label), h('input', { autocomplete: 'off', spellcheck: 'false', ...props }), note && h('small', null, note));

export const DAYS = ['Sunday', 'Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday'];
export const clock = (hm) => { const [a, b] = hm.split(':').map(Number); return new Date(2000, 0, 1, a, b).toLocaleTimeString([], { hour: 'numeric', minute: '2-digit' }); };
export const when = (t) => { const d = new Date(t), n = new Date(), day = (x) => new Date(x.getFullYear(), x.getMonth(), x.getDate()).getTime(), k = Math.round((day(d) - day(n)) / 86400000); const time = d.toLocaleTimeString([], { hour: 'numeric', minute: '2-digit' }); return k === 0 ? `today at ${time}` : k === -1 ? `yesterday at ${time}` : k === 1 ? `tomorrow at ${time}` : k > 1 && k < 7 ? `${DAYS[d.getDay()]} at ${time}` : `${d.toLocaleDateString([], { month: 'short', day: 'numeric' })} at ${time}`; };
export const ago = (t) => { const m = Math.round((Date.now() - t) / 60000); return m < 2 ? 'just now' : m < 60 ? `${m} minutes ago` : m < 1440 ? `${Math.round(m / 60)} hours ago`.replace(/^1 hours/, '1 hour') : `${Math.round(m / 1440)} days ago`.replace(/^1 days/, '1 day'); };
export const mins = (m) => (m >= 90 ? `${Math.floor(m / 60)} h${m % 60 ? ` ${Math.round(m % 60)} min` : ''}` : `${Math.round(m)} min`);
