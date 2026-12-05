const esbuild = require('esbuild');
const path = require('path');
const fs = require('fs');
const tmp = path.join(__dirname, '.data.cjs');
esbuild.buildSync({
  stdin: { contents: "export { TRANSMISSIONS } from '../src/game/data/transmissions'; export { ANIMATRONICS } from '../src/game/data/animatronics'; export { INTERLUDES } from '../src/game/data/narrative'; export { MENU_ONLY_LINES } from '../src/game/data/menuLines'; export { CODE_LINES } from '../src/game/data/onAirCode';", resolveDir: __dirname, loader: 'ts' },
  bundle: true, format: 'cjs', platform: 'node', outfile: tmp, logLevel: 'error',
});
const { TRANSMISSIONS, ANIMATRONICS, INTERLUDES, MENU_ONLY_LINES, CODE_LINES } = require(tmp);
fs.unlinkSync(tmp);
const out = [];
const push = (id, caller, text) => out.push({ id, caller, text });
for (const t of Object.values(TRANSMISSIONS)) {
  t.lines.forEach((l, i) => push(`${t.id}_${i}`, t.id, l));
  (t.choices || []).forEach((c, ci) => (c.reply || []).forEach((l, i) => push(`${t.id}_c${ci}_${i}`, t.id, l)));
}
for (const a of Object.values(ANIMATRONICS)) for (const [room, w] of Object.entries(a.whispers)) push(`w_${a.id}_${room}`, `whisper_${a.id}`, w);
for (const [iid, it] of Object.entries(INTERLUDES)) (it.pages || it).forEach?.((p, pi) => { if (p.kind === 'transmission') p.lines.forEach((l, i) => push(`i_${iid}_${pi}_${i}`, `interlude:${p.from}`, l)); });
for (const c of CODE_LINES) push(c.id, 'loquendo', c.text);
for (const m of MENU_ONLY_LINES) push(`menu_${m.id}`, `menu_${m.who}`, m.text);
fs.writeFileSync(path.join(__dirname, 'lines.json'), JSON.stringify(out, null, 1));
console.log(out.length, 'lineas');
const callers = {}; out.forEach(o => callers[o.caller] = (callers[o.caller] || 0) + 1); console.log(callers);
