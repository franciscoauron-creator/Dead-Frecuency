// Exporta TODOS los textos del juego a un documento RTF editable (Word / LibreOffice / WordPad).
// Uso: node audio/export_texts.cjs  ->  Textos_del_juego.rtf en la raíz del proyecto.
const esbuild = require('esbuild');
const path = require('path');
const fs = require('fs');
const tmp = path.join(__dirname, '.texts.cjs');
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

const esc = (s) =>
  String(s)
    .replace(/\\/g, '\\\\').replace(/{/g, '\\{').replace(/}/g, '\\}')
    .replace(/\n/g, '\\line ')
    .replace(/[^\x00-\x7f]/g, (c) => `\\u${c.charCodeAt(0) > 32767 ? c.charCodeAt(0) - 65536 : c.charCodeAt(0)}?`);
const out = [];
const h1 = (t) => out.push(`{\\pard\\sb360\\sa120\\b\\fs36 ${esc(t)}\\par}`);
const h2 = (t) => out.push(`{\\pard\\sb240\\sa80\\b\\fs28 ${esc(t)}\\par}`);
const note = (t) => out.push(`{\\pard\\sa80\\i\\fs20\\cf2 ${esc(t)}\\par}`);
const line = (id, t) => out.push(`{\\pard\\sa100\\fs22 {\\fs16\\cf2 [${esc(id)}]} ${esc(t)}\\par}`);

h1('DEAD FREQUENCY · Todos los textos del juego');
note('Edita el texto libremente. No borres los identificadores entre corchetes: sirven para volver a meter cada texto en su sitio. Las líneas de llamadas y cintas tienen voz grabada: si cambias una, habrá que regrabarla.');

h1('1. Noches');
for (const n of D.NIGHTS) {
  h2(`Noche ${n.nightNumber}: ${n.title}`);
  line(`night${n.nightNumber}.title`, n.title);
  (n.tips || []).forEach((t, i) => line(`night${n.nightNumber}.tip${i}`, t));
}

h1('2. Llamadas y cintas de radio');
for (const t of Object.values(D.TRANSMISSIONS)) {
  h2(`${t.caller}  (${t.id}${t.auto ? ', cinta automática' : `, ${t.freq} kHz`})`);
  t.lines.forEach((l, i) => line(`${t.id}_${i}`, l));
  (t.choices || []).forEach((c, ci) => {
    line(`${t.id}.respuesta${ci}`, `OPCIÓN DEL JUGADOR: ${c.label}`);
    (c.reply || []).forEach((l, i) => line(`${t.id}_c${ci}_${i}`, l));
  });
}

h1('3. Susurros de los animatrónicos (radio)');
for (const a of Object.values(D.ANIMATRONICS)) {
  h2(a.name);
  for (const [room, w] of Object.entries(a.whispers)) line(`w_${a.id}_${room}`, w);
}

h1('4. Pantallas entre noches (periódico, contestador, documentos, finales)');
const dump = (id, v) => {
  if (typeof v === 'string') line(id, v);
  else if (Array.isArray(v)) v.forEach((x, i) => dump(`${id}.${i}`, x));
  else if (v && typeof v === 'object') for (const [k, x] of Object.entries(v)) if (k !== 'kind' && k !== 'flag') dump(`${id}.${k}`, x);
};
for (const [iid, it] of Object.entries(D.INTERLUDES)) {
  h2(iid);
  (it.pages || it).forEach((p, pi) => dump(`${iid}.${pi}`, p));
}

h1('5. Notas del corcho de la oficina');
note('Nota fija de la mesa: «Bienvenido al turno de noche. La emisora lleva cerrada desde el 81, pero el equipo sigue encendido. No toques nada que no entiendas. Si la radio se enciende sola, NO contestes. — R.» [nota_mesa]');
for (const n of D.OFFICE_NOTES) line(`nota_${n.id} (aparece la noche ${n.night})`, n.text);

h1('6. Frases del menú principal');
for (const m of D.MENU_LINES) line(`${m.voice} (${m.who})`, m.text);

const rtf = `{\\rtf1\\ansi\\ansicpg1252\\deff0{\\fonttbl{\\f0 Calibri;}}{\\colortbl;\\red0\\green0\\blue0;\\red120\\green120\\blue120;}\\f0\n${out.join('\n')}\n}`;
const file = path.join(__dirname, '..', 'Textos_del_juego.rtf');
fs.writeFileSync(file, rtf, 'ascii');
console.log(file);
