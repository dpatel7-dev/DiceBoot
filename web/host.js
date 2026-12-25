// Talking to the program outside the page (src/Bridge.cs). ask() asks for something by name; on() hears its news.
// Opened in a plain browser there is no program, so dev/pretend.js plays the part with made-up answers.

export const query = new URLSearchParams(location.search);
const inside = !!(window.chrome && window.chrome.webview) && !query.has('pretend');
const waiting = new Map(), heard = new Map(); let n = 0, pretend = null;

function hear(m) {
  if (m.event) { for (const f of heard.get(m.event) || []) f(m); return; }
  const w = waiting.get(m.id); if (!w) return; waiting.delete(m.id); if (m.ok) w.yes(m.is); else w.no(new Error(m.oh || "That didn't work."));
}
if (inside) window.chrome.webview.addEventListener('message', (e) => hear(e.data));

export const on = (event, f) => heard.set(event, [...(heard.get(event) || []), f]);
export async function ask(what, w = {}) {
  if (!inside) { pretend = pretend || (await import('./dev/pretend.js')).default; return pretend(what, w, hear); }
  return new Promise((yes, no) => { const id = ++n; waiting.set(id, { yes, no }); window.chrome.webview.postMessage(JSON.stringify({ id, ask: what, with: w })); });
}

/** Small things to remember between visits. */
export const keep = {
  get(k) { try { return JSON.parse(localStorage.getItem(`diceboot.${k}`)); } catch { return null; } },
  set(k, v) { try { if (v === null) localStorage.removeItem(`diceboot.${k}`); else localStorage.setItem(`diceboot.${k}`, JSON.stringify(v)); } catch { /* full or off: never mind */ } },
};
