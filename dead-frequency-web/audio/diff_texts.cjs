// Compara un .txt exportado del documento editado con los textos actuales del juego.
// Uso: node audio/diff_texts.cjs <editado.txt>
const esbuild = require('esbuild');
const path = require('path');
const fs = require('fs');
const tmp = path.join(__dirname, '.texts2.cjs');
esbuild.buildSync({
  stdin: {
    contents:
      "export { TRANSMISSIONS } from '../src/game/data/transmissions'; export { ANIMATRONICS } from '../src/game/data/animatronics';" +
      "export { INTERLUDES } from '../src/game/data/narrative'; export { NIGHTS } from '../src/game/data/nights';" +
      "export { MENU_LINES } from '../src/game/data/menuLines'; export { OFFICE_NOTES } from '../src/game/data/officeNotes';",
    resolveDir: __dirname,
    loader: 'ts',
  },
  bundle: true, format: 'cjs', platform: 'node', outfile: tmp, logLevel: 'error',
  loader: { '.json': 'json' },
});
const D = require(tmp);
fs.unlinkSync(tmp);
const orig = [];
const add = (id, t) => orig.push([id, String(t)]);
for (const n of D.NIGHTS) { add(`night${n.nightNumber}.title`, n.title); (n.tips || []).forEach((t, i) => add(`night${n.nightNumber}.tip${i}`, t)); }
for (const t of Object.values(D.TRANSMISSIONS)) {
  t.lines.forEach((l, i) => add(`${t.id}_${i}`, l));
  (t.choices || []).forEach((c, ci) => { add(`${t.id}.respuesta${ci}`, `OPCIÓN DEL JUGADOR: ${c.label}`); (c.reply || []).forEach((l, i) => add(`${t.id}_c${ci}_${i}`, l)); });
}
for (const a of Object.values(D.ANIMATRONICS)) for (const [room, w] of Object.entries(a.whispers)) add(`w_${a.id}_${room}`, w);
const dump = (id, v) => {
  if (typeof v === 'string') add(id, v);
  else if (Array.isArray(v)) v.forEach((x, i) => dump(`${id}.${i}`, x));
  else if (v && typeof v === 'object') for (const [k, x] of Object.entries(v)) if (k !== 'kind' && k !== 'flag') dump(`${id}.${k}`, x);
};
for (const [iid, it] of Object.entries(D.INTERLUDES)) (it.pages || it).forEach((p, pi) => dump(`${iid}.${pi}`, p));
for (const n of D.OFFICE_NOTES) add(`nota_${n.id} (aparece la noche ${n.night})`, n.text);
for (const m of D.MENU_LINES) add(`${m.voice} (${m.who})`, m.text);

// Parseo del editado: una entrada empieza con [id]; las líneas sin id se pegan a la anterior.
const txt = fs.readFileSync(process.argv[2], 'utf8').replace(/^﻿/, '').split(/\r?\n/);
const ed = [];
for (const raw of txt) {
  const m = raw.match(/^\s*\[([^\]]+)\]\s?(.*)$/);
  if (m) ed.push([m[1], m[2]]);
  else if (ed.length && !/^(\d\. |Noche \d|CINTA|EL |KILO|RAÚL|¿R|intro|after|ending_|Nota fija)/.test(raw)) ed[ed.length - 1][1] += '\n' + raw;
}
const om = new Map(orig);
const seen = new Set();
const norm = (s) => s.replace(/\s+$/g, '').replace(/[ \t]+\n/g, '\n');
for (const [id, t] of ed) {
  if (!om.has(id)) { console.log(`+++ NUEVO [${id}] ${t}`); continue; }
  if (seen.has(id)) { console.log(`+++ DUPLICADO [${id}] ${t}`); continue; }
  seen.add(id);
  if (norm(om.get(id)) !== norm(t)) console.log(`*** [${id}]\n  ANTES: ${om.get(id)}\n  AHORA: ${t}`);
}
for (const [id, t] of orig) if (!seen.has(id)) console.log(`--- FALTA [${id}] ${t}`);
