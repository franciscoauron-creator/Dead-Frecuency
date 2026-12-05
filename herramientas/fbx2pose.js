// Convierte animaciones FBX (esqueleto de Unreal Engine 5: pelvis, spine_01..05, upperarm_l/r...) en poses para el
// motor de animación del juego (Transform de las articulaciones R15). Uso:
//   node fbx2pose.js salida.lua nombre1=archivo1.fbx [nombre2=archivo2.fbx ...]
// Retarget por direcciones: cada segmento R15 (brazo, antebrazo, muslo, pierna) apunta hacia donde apunta el
// segmento equivalente del esqueleto original; torso, cabeza y cuerpo entero copian su orientación relativa al reposo.
// El movimiento horizontal de raíz se descarta (lo hace la física del juego); se mide para fijar la velocidad del dash.
const fs = require('fs');
const zlib = require('zlib');

// ---------------------------------------------------------------- lector de FBX binario
function parseFBX(buf) {
  if (buf.toString('latin1', 0, 20) !== 'Kaydara FBX Binary  ') throw new Error('no es FBX binario');
  const version = buf.readUInt32LE(23);
  const wide = version >= 7500;
  let pos = 27;
  function readProp() {
    const t = String.fromCharCode(buf[pos++]);
    switch (t) {
      case 'Y': { const v = buf.readInt16LE(pos); pos += 2; return v; }
      case 'C': { const v = buf[pos] !== 0; pos += 1; return v; }
      case 'I': { const v = buf.readInt32LE(pos); pos += 4; return v; }
      case 'F': { const v = buf.readFloatLE(pos); pos += 4; return v; }
      case 'D': { const v = buf.readDoubleLE(pos); pos += 8; return v; }
      case 'L': { const v = buf.readBigInt64LE(pos); pos += 8; return Number(v); }
      case 'S': case 'R': {
        const len = buf.readUInt32LE(pos); pos += 4;
        const v = t === 'S' ? buf.toString('latin1', pos, pos + len) : buf.subarray(pos, pos + len);
        pos += len; return v;
      }
      case 'f': case 'd': case 'l': case 'i': case 'b': {
        const n = buf.readUInt32LE(pos), enc = buf.readUInt32LE(pos + 4), clen = buf.readUInt32LE(pos + 8); pos += 12;
        let data = buf.subarray(pos, pos + clen); pos += clen;
        if (enc === 1) data = zlib.inflateSync(data);
        const out = [];
        const size = { f: 4, d: 8, l: 8, i: 4, b: 1 }[t];
        for (let k = 0; k < n; k++) {
          const o = k * size;
          out.push(t === 'f' ? data.readFloatLE(o) : t === 'd' ? data.readDoubleLE(o) : t === 'l' ? Number(data.readBigInt64LE(o))
            : t === 'i' ? data.readInt32LE(o) : data[o]);
        }
        return out;
      }
      default: throw new Error('tipo de propiedad desconocido ' + t + ' en ' + pos);
    }
  }
  function readNode() {
    const end = wide ? Number(buf.readBigUInt64LE(pos)) : buf.readUInt32LE(pos);
    const nProps = wide ? Number(buf.readBigUInt64LE(pos + 8)) : buf.readUInt32LE(pos + 4);
    pos += wide ? 24 : 12;
    const nameLen = buf[pos++];
    if (end === 0) return null;
    const name = buf.toString('latin1', pos, pos + nameLen); pos += nameLen;
    const props = [];
    for (let k = 0; k < nProps; k++) props.push(readProp());
    const children = [];
    while (pos < end) {
      const c = readNode();
      if (!c) break;
      children.push(c);
    }
    pos = end;
    return { name, props, children };
  }
  const top = [];
  while (pos < buf.length - 200) {
    const n = readNode();
    if (!n) break;
    top.push(n);
  }
  return top;
}
const child = (n, name) => n.children.find((c) => c.name === name);
function props70(n) {
  const p = {}, P = child(n, 'Properties70');
  if (P) for (const c of P.children) p[c.props[0]] = c.props.slice(4);
  return p;
}

// ---------------------------------------------------------------- matemáticas (vectores y matrices 3x3 en columnas)
const V = {
  add: (a, b) => [a[0] + b[0], a[1] + b[1], a[2] + b[2]], sub: (a, b) => [a[0] - b[0], a[1] - b[1], a[2] - b[2]],
  mul: (a, s) => [a[0] * s, a[1] * s, a[2] * s], dot: (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2],
  cross: (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]],
  len: (a) => Math.hypot(a[0], a[1], a[2]), unit: (a) => { const l = Math.hypot(a[0], a[1], a[2]) || 1; return [a[0] / l, a[1] / l, a[2] / l]; },
};
// matriz 4x4 fila-mayor como array de 16; transforma vectores columna
const M4 = {
  id: () => [1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1],
  mul(a, b) { const r = new Array(16).fill(0); for (let i = 0; i < 4; i++) for (let j = 0; j < 4; j++) for (let k = 0; k < 4; k++) r[i * 4 + j] += a[i * 4 + k] * b[k * 4 + j]; return r; },
  trans: (t) => [1, 0, 0, t[0], 0, 1, 0, t[1], 0, 0, 1, t[2], 0, 0, 0, 1],
  rx(d) { const r = d * Math.PI / 180, c = Math.cos(r), s = Math.sin(r); return [1, 0, 0, 0, 0, c, -s, 0, 0, s, c, 0, 0, 0, 0, 1]; },
  ry(d) { const r = d * Math.PI / 180, c = Math.cos(r), s = Math.sin(r); return [c, 0, s, 0, 0, 1, 0, 0, -s, 0, c, 0, 0, 0, 0, 1]; },
  rz(d) { const r = d * Math.PI / 180, c = Math.cos(r), s = Math.sin(r); return [c, -s, 0, 0, s, c, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1]; },
  eulerXYZ(e) { return M4.mul(M4.rz(e[2]), M4.mul(M4.ry(e[1]), M4.rx(e[0]))); }, // FBX eEulerXYZ: primero X, luego Y, luego Z
  pos: (m) => [m[3], m[7], m[11]],
  inv3T(m) { return [m[0], m[4], m[8], 0, m[1], m[5], m[9], 0, m[2], m[6], m[10], 0, 0, 0, 0, 1]; }, // inversa de rotación pura
};
// base ortonormal (columnas X=derecha, Y=arriba, Z=atrás; convenio de Roblox) a partir de "arriba" y "derecha"
function frame(up, right) {
  const u = V.unit(up);
  let b = V.unit(V.cross(right, u)); // derecha × arriba = atrás
  const r = V.unit(V.cross(u, b));
  return [r, u, b];
}
const fT = (f) => [[f[0][0], f[1][0], f[2][0]], [f[0][1], f[1][1], f[2][1]], [f[0][2], f[1][2], f[2][2]]]; // transpuesta (inversa)
function fMul(a, b) { // a y b como [col0,col1,col2]; devuelve a*b
  const ap = (v) => V.add(V.add(V.mul(a[0], v[0]), V.mul(a[1], v[1])), V.mul(a[2], v[2]));
  return [ap(b[0]), ap(b[1]), ap(b[2])];
}
function fInv(a) { const t = fT(a); return [[t[0][0], t[1][0], t[2][0]], [t[0][1], t[1][1], t[2][1]], [t[0][2], t[1][2], t[2][2]]]; }
const fApplyT = (a, v) => [V.dot(a[0], v), V.dot(a[1], v), V.dot(a[2], v)]; // a^-1 * v
// rotación mínima que lleva el vector unitario a hasta b, como base [col0,col1,col2]
function fromTo(a, b) {
  a = V.unit(a); b = V.unit(b);
  const c = V.dot(a, b);
  if (c > 0.99999) return [[1, 0, 0], [0, 1, 0], [0, 0, 1]];
  let ax = V.cross(a, b);
  if (V.len(ax) < 1e-6) ax = Math.abs(a[0]) < 0.9 ? V.cross(a, [1, 0, 0]) : V.cross(a, [0, 1, 0]);
  ax = V.unit(ax);
  const ang = Math.acos(Math.max(-1, Math.min(1, c)));
  const rot = (v) => { // Rodrigues
    const cs = Math.cos(ang), sn = Math.sin(ang);
    return V.add(V.add(V.mul(v, cs), V.mul(V.cross(ax, v), sn)), V.mul(ax, V.dot(ax, v) * (1 - cs)));
  };
  return [rot([1, 0, 0]), rot([0, 1, 0]), rot([0, 0, 1])];
}
function quat(f) { // base [col0,col1,col2] -> cuaternión [x,y,z,w]
  const m00 = f[0][0], m11 = f[1][1], m22 = f[2][2], m01 = f[1][0], m10 = f[0][1], m02 = f[2][0], m20 = f[0][2], m12 = f[2][1], m21 = f[1][2];
  const tr = m00 + m11 + m22;
  let x, y, z, w;
  if (tr > 0) { const s = Math.sqrt(tr + 1) * 2; w = s / 4; x = (m21 - m12) / s; y = (m02 - m20) / s; z = (m10 - m01) / s; }
  else if (m00 > m11 && m00 > m22) { const s = Math.sqrt(1 + m00 - m11 - m22) * 2; w = (m21 - m12) / s; x = s / 4; y = (m01 + m10) / s; z = (m02 + m20) / s; }
  else if (m11 > m22) { const s = Math.sqrt(1 + m11 - m00 - m22) * 2; w = (m02 - m20) / s; x = (m01 + m10) / s; y = s / 4; z = (m12 + m21) / s; }
  else { const s = Math.sqrt(1 + m22 - m00 - m11) * 2; w = (m10 - m01) / s; x = (m02 + m20) / s; y = (m12 + m21) / s; z = s / 4; }
  return [x, y, z, w];
}

// ---------------------------------------------------------------- esqueleto y curvas
const TICKS = 46186158000;
function loadAnim(file) {
  const top = parseFBX(fs.readFileSync(file));
  const objects = top.find((n) => n.name === 'Objects'), conns = top.find((n) => n.name === 'Connections');
  const byId = new Map();
  for (const o of objects.children) byId.set(o.props[0], o);
  const models = new Map(); // id -> hueso
  for (const o of objects.children) {
    if (o.name !== 'Model') continue;
    const p = props70(o), name = o.props[1].split('\u0000')[0];
    models.set(o.props[0], { id: o.props[0], name, parent: null, T: p['Lcl Translation'] || [0, 0, 0],
      R: p['Lcl Rotation'] || [0, 0, 0], pre: p.PreRotation || [0, 0, 0], post: p.PostRotation || [0, 0, 0], curves: {} });
  }
  const curveNodes = new Map(); // id -> {model, prop, curves:{}}
  for (const o of objects.children) if (o.name === 'AnimationCurveNode') curveNodes.set(o.props[0], { curves: {}, def: props70(o) });
  for (const c of conns.children) {
    const [kind, src, dst, prop] = c.props;
    if (kind === 'OO' && models.has(src) && models.has(dst)) models.get(src).parent = dst;
    if (kind === 'OP' && curveNodes.has(src) && models.has(dst)) { const cn = curveNodes.get(src); cn.model = dst; cn.prop = prop; }
    if (kind === 'OP' && byId.has(src) && byId.get(src).name === 'AnimationCurve' && curveNodes.has(dst)) {
      const cv = byId.get(src);
      curveNodes.get(dst).curves[prop] = { t: child(cv, 'KeyTime').props[0].map((x) => x / TICKS), v: child(cv, 'KeyValueFloat').props[0] };
    }
  }
  let tEnd = 0;
  for (const cn of curveNodes.values()) {
    if (!cn.model) continue;
    const key = cn.prop === 'Lcl Translation' ? 'T' : cn.prop === 'Lcl Rotation' ? 'R' : null;
    if (!key) continue;
    models.get(cn.model).curves[key] = cn.curves;
    for (const cv of Object.values(cn.curves)) tEnd = Math.max(tEnd, cv.t[cv.t.length - 1]);
  }
  const byName = new Map([...models.values()].map((m) => [m.name, m]));
  return { models, byName, tEnd };
}
function sampleCurve(cv, t, fallback) {
  if (!cv) return fallback;
  const { t: ts, v } = cv;
  if (t <= ts[0]) return v[0];
  if (t >= ts[ts.length - 1]) return v[v.length - 1];
  let i = 1;
  while (ts[i] < t) i++;
  const a = (t - ts[i - 1]) / (ts[i] - ts[i - 1]);
  return v[i - 1] + (v[i] - v[i - 1]) * a;
}
// posiciones y bases globales de todos los huesos en el instante t (null = pose de reposo)
function solve(anim, t) {
  const glob = new Map();
  const get = (m) => {
    if (glob.has(m.id)) return glob.get(m.id);
    const T = t === null ? m.T : ['d|X', 'd|Y', 'd|Z'].map((k, i) => sampleCurve(m.curves.T && m.curves.T[k], t, m.T[i]));
    const R = t === null ? m.R : ['d|X', 'd|Y', 'd|Z'].map((k, i) => sampleCurve(m.curves.R && m.curves.R[k], t, m.R[i]));
    const local = M4.mul(M4.trans(T), M4.mul(M4.eulerXYZ(m.pre), M4.mul(M4.eulerXYZ(R), M4.inv3T(M4.eulerXYZ(m.post)))));
    const g = m.parent && anim.models.has(m.parent) ? M4.mul(get(anim.models.get(m.parent)), local) : local;
    glob.set(m.id, g);
    return g;
  };
  const P = {};
  for (const m of anim.models.values()) P[m.name] = M4.pos(get(m));
  return P;
}

// ---------------------------------------------------------------- retarget a R15
function bodyFrames(P, mirror) {
  const p = (n) => { const v = P[n]; if (!v) throw new Error('falta el hueso ' + n); return mirror ? [-v[0], v[1], v[2]] : v; };
  const LT = frame(V.sub(p('spine_02'), p('pelvis')), V.sub(p('thigh_r'), p('thigh_l')));
  const UT = frame(V.sub(p('neck_01'), p('spine_04')), V.sub(p('upperarm_r'), p('upperarm_l')));
  const HD = frame(V.sub(p('head'), p('neck_01')), V.sub(p('upperarm_r'), p('upperarm_l')));
  return { p, LT, UT, HD };
}
function convert(anim, fps) {
  const rest = solve(anim, null);
  // ¿espejo? las puntas de los pies (ball_*) deben quedar hacia delante (-Z del cuerpo) en reposo
  let mirror = false;
  {
    const b = bodyFrames(rest, false);
    const toe = V.sub(b.p('ball_r'), b.p('foot_r'));
    if (V.dot(toe, b.LT[2]) > 0) mirror = true;
  }
  const R0 = bodyFrames(rest, mirror);
  const worldUp = R0.LT[1];
  const scale = 2.0 / Math.max(1e-3, V.dot(V.sub(R0.p('pelvis'), R0.p('foot_r')), worldUp)) * 1.0; // cadera R15 ≈ 2 studs sobre los tobillos
  const restWaist = fMul(fInv(R0.LT), R0.UT), restNeck = fMul(fInv(R0.UT), R0.HD);
  const restPelvisH = V.dot(V.sub(R0.p('pelvis'), R0.p('root')), worldUp);
  const F0 = bodyFrames(solve(anim, 0), mirror);
  // base del personaje (HumanoidRootPart): vertical, mirando como la cadera al empezar
  const back0 = V.sub(F0.LT[2], V.mul(worldUp, V.dot(F0.LT[2], worldUp)));
  const C = frame(worldUp, V.cross(worldUp, V.unit(back0)));
  const restTilt = fMul(fInv(frame(worldUp, V.cross(worldUp, V.unit(V.sub(R0.LT[2], V.mul(worldUp, V.dot(R0.LT[2], worldUp))))))), R0.LT);
  const frames = [];
  const DOWN = [0, -1, 0];
  const root0 = F0.p('root');
  let rootEnd = root0;
  const n = Math.max(2, Math.round(anim.tEnd * fps) + 1);
  for (let i = 0; i < n; i++) {
    const t = Math.min(anim.tEnd, i / fps);
    const F = bodyFrames(solve(anim, t), mirror);
    rootEnd = F.p('root');
    const J = {};
    // cuerpo entero: orientación de la cadera respecto al personaje, sin la inclinación de reposo; altura de la cadera
    const rt = fMul(fMul(fInv(C), F.LT), fInv(restTilt));
    const h = (V.dot(V.sub(F.p('pelvis'), F.p('root')), worldUp) - restPelvisH) * scale;
    J.Root = { q: quat(rt), p: [0, h, 0] };
    J.Waist = { q: quat(fMul(fInv(restWaist), fMul(fInv(F.LT), F.UT))) };
    J.Neck = { q: quat(fMul(fInv(restNeck), fMul(fInv(F.UT), F.HD))) };
    const limb = (parentFrame, a, b, c, upperJ, lowerJ) => {
      const d1 = fApplyT(parentFrame, V.sub(F.p(b), F.p(a)));
      const r1 = fromTo(DOWN, d1);
      J[upperJ] = { q: quat(r1) };
      const segFrame = fMul(parentFrame, r1);
      const d2 = fApplyT(segFrame, V.sub(F.p(c), F.p(b)));
      J[lowerJ] = { q: quat(fromTo(DOWN, d2)) };
    };
    limb(F.UT, 'upperarm_r', 'lowerarm_r', 'hand_r', 'RightShoulder', 'RightElbow');
    limb(F.UT, 'upperarm_l', 'lowerarm_l', 'hand_l', 'LeftShoulder', 'LeftElbow');
    limb(F.LT, 'thigh_r', 'calf_r', 'foot_r', 'RightHip', 'RightKnee');
    limb(F.LT, 'thigh_l', 'calf_l', 'foot_l', 'LeftHip', 'LeftKnee');
    frames.push(J);
  }
  const travel = V.sub(rootEnd, root0);
  const fwd = V.dot(travel, V.mul(C[2], -1)) * scale, side = V.dot(travel, C[0]) * scale;
  return { frames, fps, duration: anim.tEnd, travelForward: fwd, travelRight: side, mirror };
}

// ---------------------------------------------------------------- salida Lua
const [out, ...pairs] = process.argv.slice(2);
const r6 = (x) => Math.round(x * 1e4) / 1e4;
let lua = '-- Generado por herramientas/fbx2pose.js a partir de los FBX de volteretas (esqueleto UE5 -> R15). No editar a mano.\n';
lua += '-- Cada animación: fps, duración, recorrido (studs) y fotogramas {Articulación = {qx,qy,qz,qw[,px,py,pz]}}.\nreturn {\n';
for (const pr of pairs) {
  const [name, file] = pr.split('=');
  const res = convert(loadAnim(file), 30);
  console.error(`${name}: ${res.frames.length} fotogramas, ${res.duration.toFixed(2)} s, avance ${res.travelForward.toFixed(1)} / lado ${res.travelRight.toFixed(1)} studs, espejo=${res.mirror}`);
  lua += `\t${name} = { fps = ${res.fps}, duration = ${r6(res.duration)}, forward = ${r6(res.travelForward)}, right = ${r6(res.travelRight)}, frames = {\n`;
  for (const J of res.frames) {
    lua += '\t\t{ ' + Object.entries(J).map(([j, v]) => `${j} = { ${[...v.q, ...(v.p || [])].map(r6).join(', ')} }`).join(', ') + ' },\n';
  }
  lua += '\t} },\n';
}
lua += '}\n';
fs.writeFileSync(out, lua);
