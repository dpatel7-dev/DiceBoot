// Small building blocks, from roombi: h() makes an element, morph() updates the page without
// disturbing what you're typing, icon() draws a line icon.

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
for (const type of ['click', 'input', 'change', 'keydown', 'submit', 'dragstart', 'dragover', 'drop', 'dragend', 'toggle', 'pointerover', 'focusin']) document.addEventListener(type, (e) => { for (let n = e.target; n && n !== document; n = n.parentNode) if (n._on && n._on[type]) { if (type === 'click' && n.disabled) return; n._on[type](e, n); if (e.cancelBubble) return; } }, type === 'toggle');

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

const I = {
  play: 'M8 5.5v13l10.5-6.5z', stop: 'M7 7h10v10H7z', bell: 'M7 10a5 5 0 0 1 10 0c0 5 2 6 2 6H5s2-1 2-6M10 19.5a2 2 0 0 0 4 0', clock: 'M12 4a8 8 0 1 0 0 16 8 8 0 0 0 0-16M12 7.5V12l3 2',
  heart: 'M12 19.5S4.5 15 4.5 9.6A4 4 0 0 1 12 7.8a4 4 0 0 1 7.5 1.8C19.5 15 12 19.5 12 19.5z', gear: 'M5 7h8M17 7h2M5 12h2M11 12h8M5 17h6M15 17h4M15 5v4M9 10v4M13 15v4', charge: 'M13 3 6 13.5h5L10.5 21 18 10.5h-5z',
  plus: 'M12 5v14M5 12h14', x: 'M6 6l12 12M18 6 6 18', up: 'M6 14.5 12 9l6 5.5', down: 'M6 9.5 12 15l6-5.5', check: 'M5 12.5 10 17.5 19 7', back: 'M14.5 6 9 12l5.5 6', next: 'M9.5 6 15 12l-5.5 6', trash: 'M5 7h14M9 7V4.5h6V7M7 7l1 13h8l1-13', wifi: 'M4 10a12 12 0 0 1 16 0M7 13.5a7.5 7.5 0 0 1 10 0M10 17a3 3 0 0 1 4 0',
  wrench: 'M14.5 6.5a4 4 0 0 1 4.8-1l-2.6 2.6 1.7 1.7L21 7.2a4 4 0 0 1-5.4 4.6L8.4 19a2 2 0 0 1-2.9-2.9l7.2-7.1a4 4 0 0 1 1.8-2.5z', grid: 'M5 5h5.5v5.5H5zM13.5 5H19v5.5h-5.5zM5 13.5h5.5V19H5zM13.5 13.5H19V19h-5.5z', tools: 'M4 9h16v10H4zM9 9V6h6v3M4 13.5h16M12 12v3',
  undo: 'M8.5 5 4.5 9l4 4M4.5 9H14a5 5 0 0 1 0 10H8', search: 'M10.5 5a5.5 5.5 0 1 0 0 11 5.5 5.5 0 0 0 0-11M14.7 14.7 19.5 19.5', copy: 'M9 9h10v11H9zM15 9V4.5H5V15h4', power: 'M12 4v8M7.5 7a7 7 0 1 0 9 0', shield: 'M12 3.5 5 6v5.5c0 4.5 3 7.5 7 9 4-1.5 7-4.5 7-9V6z',
  sound: 'M5 9.5v5h3.5L13 18.5v-13L8.5 9.5zM16 9a4 4 0 0 1 0 6M18.5 6.5a8 8 0 0 1 0 11', print: 'M7 9V4h10v5M7 16H4.5V9h15v7H17M7 13.5h10V20H7z', screen: 'M4 5h16v11H4zM9 20h6M12 16v4', drive: 'M5 5h14v14H5zM5 14.5h14M15.5 17v0', memory: 'M4 7.5h16v7H4zM7 14.5V18M12 14.5V18M17 14.5V18M8 10v2M12 10v2M16 10v2',
  cpu: 'M7.5 7.5h9v9h-9zM10 4v3.5M14 4v3.5M10 16.5V20M14 16.5V20M4 10h3.5M4 14h3.5M16.5 10H20M16.5 14H20', mouse: 'M12 4a5 5 0 0 0-5 5v6a5 5 0 0 0 10 0V9a5 5 0 0 0-5-5M12 4v5', update: 'M18.5 9A7 7 0 0 0 5.6 9M5 5v4.2h4.2M5.5 15a7 7 0 0 0 12.9 0M19 19v-4.2h-4.2', crash: 'M12 4.5 3.5 19h17zM12 10v4M12 16.7v0', bluetooth: 'M7.5 8.5l9 7.5L12 20V4l4.5 4-9 7.5', battery: 'M4 8h14v8H4zM20.5 10.5v3M7 10.5v3M10 10.5v3', bug: 'M8 10a4 4 0 0 1 8 0v4a4 4 0 0 1-8 0zM12 6V4M8 11H4M8 14.5l-3.5 2M16 11h4M16 14.5l3.5 2M9.5 6.5 8 5M14.5 6.5 16 5',
  snail: 'M4 18h13a3 3 0 0 0 3-3V9M20 9l1.5-3M20 9l-2-2.5M16 14a5.5 5.5 0 1 0-11 0c0 2 1 4 1 4M13 14a2.5 2.5 0 1 0-2.5 2.5', hot: 'M12 3.5c1 3.5 5 5.500 5 10a5 5 0 0 1-10 0c0-2 1-3 1.500-4.500 1 .5 1.500 1.500 1.500 2.500 1.500-1.500 2.500-4.500 2-8z', taskbar: 'M4 5h16v14H4zM4 15h16M7 17v0M10 17v0', folder: 'M4 6h6l2 2.500h8V18H4z', pin: 'M9 4h6l-1 6 3 3H7l3-3zM12 13v7', windows: 'M4 5h16v14H4zM12 5v14M12 12h8', dropper: 'M14 6l4 4M16 4l4 4-3.500 3.500-4-4zM13.500 8.500 6 16l-1.500 3.500L8 18l7.500-7.500', awake: 'M12 8a4 4 0 1 0 0 8 4 4 0 0 0 0-8M12 3v2M12 19v2M3 12h2M19 12h2M5.600 5.600 7 7M17 17l1.400 1.400M18.400 5.600 17 7M7 17l-1.400 1.400', pencil: 'M5 19l1-4L15.500 5.500l3 3L9 18z', picture: 'M4 5h16v14H4zM4 16l5-5 4 4 2.500-2.500L20 17M15.500 9v0', eye: 'M3 12s3.500-6 9-6 9 6 9 6-3.500 6-9 6-9-6-9-6M12 9.500a2.500 2.500 0 1 0 0 5 2.500 2.500 0 0 0 0-5', get: 'M12 4v11M7 10.500l5 5 5-5M5 20h14', gauge: 'M4.500 16a7.500 7.500 0 1 1 15 0M12 16l3.500-5', start: 'M5 19c1-6 4-11 11-14 .5 4 0 9-6 13zM5 19l3-3M9 9.500l5.500 5.500', news: 'M5 5h14v14H5zM8 9h8M8 12h8M8 15h5', person: 'M12 5a3.500 3.500 0 1 0 0 7 3.500 3.500 0 0 0 0-7M5 20a7 7 0 0 1 14 0', out: 'M10 5H5v14h14v-5M13 5h6v6M19 5l-8 8',
};export function icon(name, size = 22) {
  const s = document.createElementNS('http://www.w3.org/2000/svg', 'svg'); s.setAttribute('viewBox', '0 0 24 24'); s.setAttribute('width', size); s.setAttribute('height', size); s.setAttribute('aria-hidden', 'true'); s.setAttribute('class', `i i-${name}`);
  const p = document.createElementNS('http://www.w3.org/2000/svg', 'path'); p.setAttribute('d', I[name] || ''); s.append(p); return s;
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
