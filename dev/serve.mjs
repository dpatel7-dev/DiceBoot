// The same as serve.ps1, for a computer without Windows: DiceBoot's page in a browser, with a made-up PC behind it.
//   node dev/serve.mjs   then open http://localhost:8377/?pretend

import http from 'node:http'; import fs from 'node:fs'; import path from 'node:path'; import { fileURLToPath } from 'node:url';
const root = path.dirname(path.dirname(fileURLToPath(import.meta.url))), port = +(process.argv[2] || 8377), TYPES = { '.html': 'text/html', '.js': 'text/javascript', '.mjs': 'text/javascript', '.css': 'text/css', '.woff2': 'font/woff2', '.png': 'image/png', '.txt': 'text/plain' };

/** The real list of fixes, read out of the source (serve.ps1 asks the built program). */
export function fixes() {
  const src = fs.readFileSync(path.join(root, 'src/Fixes.cs'), 'utf8');
  return [...src.matchAll(/new Fix \{ (Id = .*)/g)].map(([, l]) => { const s = (k) => { const m = l.match(new RegExp(`\\b${k} = "((?:[^"\\\\]|\\\\.)*)"`)); return m ? JSON.parse(`"${m[1]}"`) : null; }, b = (k) => new RegExp(`\\b${k} = true`).test(l); return { id: s('Id'), label: s('Label'), does: s('Does'), time: s('Time'), group: s('Group'), admin: b('Admin'), undo: b('Undo'), ask: s('Ask') }; });
}
http.createServer((q, a) => {
  let p = decodeURIComponent(new URL(q.url, 'http://x').pathname); if (p === '/') p = '/index.html';
  if (p === '/dev/fixes.js') { a.writeHead(200, { 'Content-Type': 'text/javascript' }); a.end(`export default ${JSON.stringify(fixes())};`); return; }
  const base = /^\/(dev|tests|web)\//.test(p) ? root : path.join(root, 'web'), f = path.join(base, p);
  if (!f.startsWith(base + path.sep) || !fs.existsSync(f) || !fs.statSync(f).isFile()) { a.writeHead(404); a.end(); return; }
  a.writeHead(200, { 'Content-Type': `${TYPES[path.extname(f)] || 'application/octet-stream'}; charset=utf-8`, 'Cache-Control': 'no-store' }); a.end(fs.readFileSync(f));
}).listen(port, '127.0.0.1', () => console.log(`DiceBoot's page: http://localhost:${port}/?pretend  (Ctrl+C stops it)`));
