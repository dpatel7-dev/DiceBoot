// Light or dark, before anything is drawn, so the page never flashes the wrong one.
(() => {
  let d = null; try { d = localStorage.getItem('diceboot.dark'); } catch { /* private */ }
  document.documentElement.dataset.look = d === 'true' || (d === null && matchMedia('(prefers-color-scheme: dark)').matches) ? 'dark' : 'light';
})();
