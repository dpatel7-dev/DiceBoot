// Pixel things: Boot (the Dice die, in boots), and how to draw a picture made of letters, like the animals on the shelf.

/* boot:start (dev/make-icon.ps1 makes the app's icon from these lines) */
export const BOOT = [
  '...KKKKKKKKKKKK...',
  '..KTTTTTTTTTTKSK..',
  '.KTTTWTTTTWTTKSSK.',
  'KKKKKKKKKKKKKSSSK.',
  'KDDDDDDDDDDDKSWSK.',
  'KDDDDDDDDDDDKSSSK.',
  'KDDWWDDDWWDDKSSSK.',
  'KDDWWDDDWWDDKSSSK.',
  'KDDDDDDDDDDDKSSSK.',
  'KDDDDWDDWDDDKSSWK.',
  'KDDDDDWWDDDDKSSK..',
  'KDDDDDDDDDDDKSK...',
  'KKKKKKKKKKKKKK....',
  '.OOO.....OOO......',
  '.OOOO....OOOO.....',
  '.OOOOO...OOOOO....',
  '.BBBBB...BBBBB....',
];
export const BOOT_INK = { K: '#14161f', D: '#2a2e3d', T: '#454b61', S: '#1d202c', W: '#ffffff', O: '#f2a81d', B: '#8a5410' };
/* boot:end */

/** Draw a picture made of letters. Empty rows and columns round the edge are left off, so everything sits level. */
export function sprite(cv, grid, ink, scale = 4) {
  const used = grid.map((r, y) => [y, r]).filter(([, r]) => /[^.]/.test(r)); if (!used.length) return cv;
  const y0 = used[0][0], y1 = used[used.length - 1][0], x0 = Math.min(...used.map(([, r]) => r.search(/[^.]/))), x1 = Math.max(...used.map(([, r]) => r.length - 1 - [...r].reverse().join('').search(/[^.]/)));
  cv.width = (x1 - x0 + 1) * scale; cv.height = (y1 - y0 + 1) * scale; const g = cv.getContext('2d');
  for (let y = y0; y <= y1; y++) for (let x = x0; x <= x1; x++) { const c = ink[grid[y][x]]; if (c) { g.fillStyle = c; g.fillRect((x - x0) * scale, (y - y0) * scale, scale, scale); } }
  return cv;
}
