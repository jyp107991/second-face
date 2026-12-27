// the store's wide picture (1024 x 500, docs/STORE.md): the icon's two heads over a broken skyline, and the name.
// node feature.cjs <BigShouldersStencil-ExtraBold.ttf> <out.png>
const { chromium } = require('playwright'), fs = require('fs');
const [stencil, out] = process.argv.slice(2);
const head = fs.readFileSync(__dirname + '/make.py', 'utf8').match(/^P="([^"]+)"/m)[1];
let seed = 41; const r = () => (seed = (seed * 16807) % 2147483647) / 2147483647;   // (the same towers every time)
const skyline = (base, low, high, wide, fill) => {
  let d = `M -10 520 L -10 ${base}`, x = -10;
  while (x < 1040) {
    const w = wide * (0.5 + r()), h = low + (high - low) * r() * r(), a = r() * 0.35, b = r() * 0.35;
    // (a tower whose top has come away: two uneven shoulders and a bite between them)
    d += ` L ${x} ${base - h * (1 - a)} L ${x + w * 0.35} ${base - h} L ${x + w * 0.5} ${base - h * (0.86 - a)} L ${x + w * 0.72} ${base - h * (0.95 - b)} L ${x + w} ${base - h * (1 - b)} L ${x + w} ${base - 6 * r()}`;
    x += w + wide * r() * 0.9; d += ` L ${x} ${base - 6 * r()}`;
  }
  return `<path d="${d} L 1040 520 Z" fill="${fill}"/>`;
};
const font = (name, f) => `@font-face{font-family:${name};src:url(data:font/ttf;base64,${fs.readFileSync(f).toString('base64')})}`;
const html = `<style>${font('A', stencil)}*{margin:0}svg{display:block}</style>
<svg xmlns="http://www.w3.org/2000/svg" width="1024" height="500" viewBox="0 0 1024 500"><defs>
<linearGradient id="g" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#2b2723"/><stop offset="0.62" stop-color="#5a3a1f"/><stop offset="0.86" stop-color="#a8621f"/><stop offset="1" stop-color="#a8621f"/></linearGradient>
<linearGradient id="o" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#d99a3f"/><stop offset="1" stop-color="#a8621f"/></linearGradient>
<linearGradient id="p" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#f4ecdc"/><stop offset="1" stop-color="#d9cbb0"/></linearGradient>
<clipPath id="front"><path transform="translate(96 112) scale(2.5)" d="${head}"/></clipPath></defs>
<rect width="1024" height="500" fill="url(#g)"/>
${skyline(430, 20, 190, 34, '#4a3120')}${skyline(462, 14, 130, 52, '#2a1e16')}
<path transform="translate(185 95) scale(2.5)" d="${head}" fill="url(#o)"/>
<path transform="translate(96 112) scale(2.5)" d="${head}" fill="url(#p)"/>
<g clip-path="url(#front)"><path transform="translate(185 95) scale(2.5)" d="${head}" fill="#a8621f" opacity="0.16"/></g>
<path d="M -10 520 L -10 404 C 220 392 420 398 640 420 C 800 436 920 430 1040 418 L 1040 520 Z" fill="#171412"/>
<text x="508" y="210" font-family="A" font-size="102" letter-spacing="2" fill="#f4ecdc">THE SECOND</text><text x="508" y="306" font-family="A" font-size="102" letter-spacing="2" fill="#f4ecdc">FACE</text>
</svg>`;
(async () => {
  const b = await chromium.launch(), p = await b.newPage({ viewport: { width: 1024, height: 500 } });
  await p.setContent(html); await p.evaluate(() => document.fonts.ready); await p.screenshot({ path: out }); await b.close();
})();
