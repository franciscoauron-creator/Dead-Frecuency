# Kila con los brazos sueltos, SOLO para la noche 8 (fran, 1-1-2027: «se agarra del tejado con las manos»; «el modelo tiene que ser el
# mismo»; en la tarjeta: «Sí, despega sus brazos»).
#   blender -b -P kila_noche8.py -- <mascota.fbx> <carpeta de salida> [carpeta de fotos]
# Son sus brazos, sus manos, sus garras y su textura. En mascota.fbx (que no se toca) forman una sola malla con la barriga y la radio; aquí se
# corta por donde se tocan, por dentro y hasta la axila, y se cierra lo que queda detrás. El hombro sigue unido. En reposo es igual que la de
# siempre: ningún punto se mueve y cada uno conserva su normal y su sitio en la textura.
import bpy, sys, math, os, numpy as np
from mathutils import Vector, Matrix
arg = sys.argv[sys.argv.index('--') + 1:]; src, out = arg[:2]; fotos = arg[2] if len(arg) > 2 else None
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=src)
rig = next(o for o in bpy.data.objects if o.type == 'ARMATURE'); body = next(o for o in bpy.data.objects if o.type == 'MESH'); sc = bpy.context.scene; me = body.data
def sm(x, a, b): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
me.calc_loop_triangles(); W = np.array(body.matrix_world); Wn = np.linalg.inv(W[:3, :3]).T
P0 = np.array([v.co for v in me.vertices]) @ W[:3, :3].T + W[:3, 3]; T = np.array([t.vertices for t in me.loop_triangles]); TL = np.array([t.loops for t in me.loop_triangles])
uvn = me.uv_layers[0].name; UV = np.array([u.uv for u in me.uv_layers[0].data])[TL]; NO = np.array([n.vector for n in me.corner_normals])[TL] @ Wn.T; NO /= np.linalg.norm(NO, axis=2, keepdims=True)
_, prim, inv = np.unique((P0 * 20000).round().astype(int), axis=0, return_index=True, return_inverse=True); inv = inv.ravel(); P = P0[prim]; T = inv[T]
buena = (T[:, 0] != T[:, 1]) & (T[:, 1] != T[:, 2]) & (T[:, 0] != T[:, 2]); T, UV, NO = T[buena], UV[buena], NO[buena]
gr = {g.index: g.name for g in body.vertex_groups}; PE = {n: np.zeros(len(P)) for n in gr.values()}
for v in me.vertices:
    for g in v.groups: PE[gr[g.group]][inv[v.index]] = g.weight
def aristas(T): e = np.sort(np.concatenate([T[:, [0, 1]], T[:, [1, 2]], T[:, [2, 0]]]), axis=1); return np.unique(e, axis=0)
def suaviza(w, E, it, k=.5, fijo=None):
    g = np.maximum(np.bincount(E.ravel(), minlength=len(w)), 1); w0 = w.copy()
    for _ in range(it):
        w = (1 - k) * w + k * (np.bincount(E[:, 0], w[E[:, 1]], len(w)) + np.bincount(E[:, 1], w[E[:, 0]], len(w))) / g
        if fijo is not None: w[fijo] = w0[fijo]
    return w
def grupos(E, m):
    p = np.arange(len(m))
    def f(a):
        while p[a] != a: p[a] = p[p[a]]; a = p[a]
        return a
    for a, b in E[m[E[:, 0]] & m[E[:, 1]]]:
        a, b = f(a), f(b)
        if a != b: p[a] = b
    return np.array([f(i) for i in range(len(m))])

# ------------------------------------------------------------------ Qué es brazo: lo que sobresale del tronco (casi redondo) y de la caja de la radio
ZT = [.40, .45, .50, .55, .60, .65, .70, .75, .80, .85, .90, .95, 1.0, 1.05]; RE = [.334, .346, .347, .347, .341, .327, .306, .293, .280, .277, .271, .250, .225, .18]; RF = [.34, .385, .385, .37, .335, .30, .29, .285, .28, .268, .258, .24, .22, .18]
def R(z, t): k = sm(t, 40, 115); return np.interp(z, ZT, RF) * (1 - k) + np.interp(z, ZT, RE) * k
x, y, z = P.T; ax = np.abs(x); th = np.degrees(np.arctan2(ax, -y)); r = np.hypot(x, y)
im = next(i for i in bpy.data.images if i.name.startswith('Image_0')); px = np.array(im.pixels[:]).reshape(im.size[1], im.size[0], 4)[..., :3]
col = np.zeros((len(P), 3)); cu = UV.reshape(-1, 2) % 1; col[T.ravel()] = px[(cu[:, 1] * (im.size[1] - 1)).astype(int), (cu[:, 0] * (im.size[0] - 1)).astype(int)]
lum = col.mean(1)
f = np.minimum.reduce([r - R(z, th) - .004, ax - .229 + np.maximum(0, y + .2) * 3 + np.maximum(0, z - .78) * 3, (th - 31) * .006, (122 - th) * .006, z - .475, (.945 - z) * .5])
E = aristas(T); MANI = (x > .215) & (x < .345) & (z > .47) & (z < .575) & (y < -.25)
if '--mira' in sys.argv:
    print('[K] manivela: puntos', MANI.sum()); 
    for a in np.arange(.22, .35, .02): m = MANI & (abs(x - a) < .01); print('[K] x %.2f' % a, 'n', m.sum(), 'z', z[m].min().round(3) if m.any() else '', z[m].max().round(3) if m.any() else '', 'y', y[m].min().round(3) if m.any() else '', 'lum', lum[m].mean().round(2) if m.any() else '')
f = suaviza(f, E, 3); m = f > 0; g = grupos(E, m); n, c = np.unique(g[m], return_counts=True); ok = np.isin(g, n[c > 800]) & m; f[m & ~ok] = -.002
g = grupos(E, ~(f > 0)); n, c = np.unique(g[f <= 0], return_counts=True); chica = (f <= 0) & ~np.isin(g, n[c > 1500]) & (z < .94) & (z > .48) & (ax > .2); f[chica] = .002      # islas de tronco dentro del brazo
f = suaviza(f, E, 4); print('[K] puntos de brazo:', (f > 0).sum(), 'de', len(P), '| componentes', [int(k) for k in np.sort(np.unique(grupos(E, f > 0)[f > 0], return_counts=True)[1])[::-1][:5]])

# ------------------------------------------------------------------ El corte, por la curva f = 0: se parten los triángulos que cruza, sin mover nada
f = np.where(np.abs(f) < 1e-5, 1e-5, f); nuevo = {}; Pn = list(P); pes = {n: list(a) for n, a in PE.items()}; T2 = []; UV2 = []; N2 = []; L2 = []
def medio(a, b):
    k = (min(a, b), max(a, b))
    if k not in nuevo: t = f[k[0]] / (f[k[0]] - f[k[1]]); nuevo[k] = (len(Pn), t); Pn.append(P[k[0]] * (1 - t) + P[k[1]] * t); [pes[n].append(PE[n][k[0]] * (1 - t) + PE[n][k[1]] * t) for n in pes]
    i, t = nuevo[k]; return i, (t if a < b else 1 - t)
for t, u, nn in zip(T, UV, NO):
    s = f[t] > 0
    if s.all() or not s.any(): T2.append(t); UV2.append(u); N2.append(nn); L2.append(bool(s[0])); continue
    i = [k for k in range(3) if (s[k] != s[(k + 1) % 3]) and (s[k] != s[(k + 2) % 3])][0]; j, k = (i + 1) % 3, (i + 2) % 3
    a, ta = medio(t[i], t[j]); b, tb = medio(t[i], t[k]); ua, ub = u[i] * (1 - ta) + u[j] * ta, u[i] * (1 - tb) + u[k] * tb; na, nb = nn[i] * (1 - ta) + nn[j] * ta, nn[i] * (1 - tb) + nn[k] * tb
    for tr, uu, nu, l in (((t[i], a, b), (u[i], ua, ub), (nn[i], na, nb), s[i]), ((a, t[j], t[k]), (ua, u[j], u[k]), (na, nn[j], nn[k]), s[j]), ((a, t[k], b), (ua, u[k], ub), (na, nn[k], nb), s[j])): T2.append(tr); UV2.append(uu); N2.append(nu); L2.append(bool(l))
T, UV, NO, BR = np.array(T2), np.array(UV2), np.array(N2), np.array(L2); P = np.array(Pn); PE = {n: np.array(a) for n, a in pes.items()}; borde0 = np.zeros(len(P), bool); borde0[len(f):] = True
from mathutils.bvhtree import BVHTree
BV = BVHTree.FromPolygons(P.tolist(), T.tolist()); AXILA = .895      # contra la superficie de siempre: nada de lo que se añade puede asomar por ella
def choca(o, d):
    h = BV.ray_cast(Vector(o), Vector(d)); return h[3] if h[0] is not None else 9.
def fuera(o, d, desde=.2):     # el primer choque a partir de 'desde'
    o, d = Vector(o), Vector(d).normalized(); h = BV.ray_cast(o + d * desde, d); return h[3] + desde if h[0] is not None else 9.
def en_brazo(o, d): h = BV.ray_cast(Vector(o), Vector(d)); return h[0] is not None and bool(BR[h[2]])
abre = borde0 & (P[:, 2] < AXILA); idx = np.nonzero(abre)[0]; copia = np.arange(len(P)); copia[idx] = len(P) + np.arange(len(idx)); P = np.concatenate([P, P[idx]]); PE = {n: np.concatenate([a, a[idx]]) for n, a in PE.items()}
T[BR] = copia[T[BR]]; E = aristas(T); esb = np.zeros(len(P), bool); esb[T[BR].ravel()] = True; x, y, z = P.T; print('[K] corte:', len(idx), 'puntos;', len(T), 'triángulos')
def contorno(mask, pts):     # aristas de borde, ya orientadas
    t = T[mask]; e = np.concatenate([t[:, [0, 1]], t[:, [1, 2]], t[:, [2, 0]]]); s = {(a, b) for a, b in e}; return [(a, b) for a, b in e if (b, a) not in s and a in pts and b in pts]
bb = contorno(BR, set(copia[idx])); bt = contorno(~BR, set(idx))

# ------------------------------------------------------------------ El eje de cada brazo, por círculos
def eje(s):
    A = P[esb & (x * s > 0)] * (s, 1, 1); c = np.array([(.20, .0, .90), (.33, .0, .80), (.375, -.04, .72), (.36, -.17, .65), (.32, -.27, .62), (.285, -.34, .62)], float)
    def reparte(c, n): d = np.r_[0, np.cumsum(np.linalg.norm(np.diff(c, axis=0), axis=1))]; q = np.linspace(0, d[-1], n); return np.stack([np.interp(q, d, c[:, k]) for k in range(3)], 1)
    c = reparte(c, 22); rr = np.full(22, .09)
    for it in range(25):
        t = np.gradient(c, axis=0); t /= np.linalg.norm(t, axis=1, keepdims=True); c1 = c.copy()
        for i in range(1, 22):
            d = A - c[i]; m = (abs(d @ t[i]) < .014) & (np.linalg.norm(d, axis=1) < .15)
            if m.sum() < 25: continue
            u = np.cross(t[i], (0, 0, 1)); u /= np.linalg.norm(u); v = np.cross(t[i], u); a, b = d[m] @ u, d[m] @ v; q, *_ = np.linalg.lstsq(np.stack([2 * a, 2 * b, np.ones(len(a))], 1), a * a + b * b, rcond=None); rad = math.sqrt(max(1e-6, q[2] + q[0] ** 2 + q[1] ** 2)); rr[i] += .4 * (np.clip(rad, .066, .108) - rr[i]); ce = q[:2] * min(1, rad and .108 / max(rad, .108)); c1[i] = c[i] + .4 * np.clip(ce[0], -.03, .03) * u + .4 * np.clip(ce[1], -.03, .03) * v
        c1[1:-1] = .5 * c1[1:-1] + .25 * (c1[:-2] + c1[2:]); rr[1:-1] = .6 * rr[1:-1] + .2 * (rr[:-2] + rr[2:]); c = reparte(c1, 22)
    return c, rr, A
EJ = {}
for s in (1, -1):
    c, rr, A = eje(s); EJ[s] = (c, rr); print('[K] eje', 'L' if s > 0 else 'R', ' '.join('(%.2f %.2f %.2f r%.3f)' % (*c[i], rr[i]) for i in range(0, 22, 3)), '| punta', A[np.argmin(A[:, 1])].round(3))
if '--mira' in sys.argv:
    d = bpy.data.meshes.new('m'); d.from_pydata(P.tolist(), [], T.tolist()); o = bpy.data.objects.new('m', d); sc.collection.objects.link(o); body.hide_render = True
    for n, c in (('a', (.45, .3, .15, 1)), ('b', (.9, .1, .1, 1))): q = bpy.data.materials.new(n); q.diffuse_color = c; d.materials.append(q)
    for p, b in zip(d.polygons, BR): p.material_index = int(b)
    for s in (1, -1):
        for c, q in zip(*EJ[s]): bpy.ops.mesh.primitive_uv_sphere_add(radius=.012, location=c * (s, 1, 1))
    R0 = sc.render; R0.engine = 'BLENDER_WORKBENCH'; sc.display.shading.color_type = 'MATERIAL'; sc.display.shading.light = 'STUDIO'; R0.resolution_x = R0.resolution_y = 800; cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.type = 'ORTHO'
    for n, a, e, c, es in (('f', 0, 0, (0, 0, .72), .95), ('i', 60, 0, (0, 0, .72), .95), ('d', -60, 0, (0, 0, .72), .95), ('t', 150, 0, (0, 0, .72), .95), ('b', 20, -50, (0, 0, .65), .95), ('m', 15, 10, (.28, -.35, .55), .3)):
        cam.data.ortho_scale = es; a, e = math.radians(a), math.radians(e); D = Vector((math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e))); cam.location = Vector(c) + D * 5; cam.rotation_euler = (-D).to_track_quat('-Z', 'Y').to_euler(); R0.filepath = f'{fotos}/m_{n}.png'; bpy.ops.render.render(write_still=True)
    sys.exit()

# ------------------------------------------------------------------ Lo de detrás: se cierra con su propio pelo (un trozo de su espalda, en espejo)
def piel():
    s = sc.render; s.engine = 'BLENDER_WORKBENCH'; sc.display.shading.light = 'FLAT'; sc.display.shading.color_type = 'TEXTURE'; sc.view_settings.view_transform = 'Standard'; s.resolution_x = s.resolution_y = 512
    cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.type = 'ORTHO'; cam.data.ortho_scale = .17; cam.location = (.12, 3, .72); cam.rotation_euler = (math.radians(90), 0, math.radians(180)); s.filepath = out + '/_trozo.png'; bpy.ops.render.render(write_still=True)
    a = np.array(bpy.data.images.load(s.filepath).pixels[:]).reshape(512, 512, 4)[..., :3]
    def bor(x, k):
        for e in (0, 1): x = sum(np.roll(x, d, e) for d in range(-k, k + 1)) / (2 * k + 1)
        return x
    q = np.concatenate([np.concatenate([a, a[:, ::-1]], 1), np.concatenate([a[::-1], a[::-1, ::-1]], 1)], 0); q = np.clip(q - .7 * (bor(q, 60) - q.mean((0, 1))), 0, 1); L = bor(q.mean(2), 1)
    n = np.dstack([(np.roll(L, 1, 1) - np.roll(L, -1, 1)) * 9, (np.roll(L, 1, 0) - np.roll(L, -1, 0)) * 9, np.ones_like(L)]); n /= np.linalg.norm(n, axis=2, keepdims=True); r = None
    for nom, x, cs in (('kila_piel', q, 'sRGB'), ('kila_piel_n', n * .5 + .5, 'Non-Color')):
        i = bpy.data.images.new(nom, 1024, 1024, alpha=False); i.colorspace_settings.name = cs; i.pixels = np.dstack([x, np.ones((1024, 1024))]).astype(np.float32).ravel(); i.filepath_raw = f'{out}/{nom}.png'; i.file_format = 'PNG'; i.save(); r = r or i
    bpy.data.objects.remove(cam); os.remove(out + '/_trozo.png'); return r
IP = piel()
def mat(n, c, img=None):
    m = bpy.data.materials.new(n); m.diffuse_color = (*c, 1); m.use_nodes = True
    if img: t = m.node_tree.nodes.new('ShaderNodeTexImage'); t.image = img; m.node_tree.links.new(t.outputs[0], m.node_tree.nodes['Principled BSDF'].inputs['Base Color']); m.node_tree.nodes.active = t
    return m
MATS = [me.materials[0], mat('kila_piel', (.4, .25, .1), IP), mat('kila_madera', (.085, .045, .03))]
V = [list(p) for p in P]; F = [tuple(t) for t in T]; FM = [0] * len(T); FU = [u.tolist() for u in UV]; FN = [n.tolist() for n in NO]; PESO = {n: list(a) for n, a in PE.items()}; EXTRA = {}     # EXTRA: punto -> ('brazo', lado, i del eje) o ('tronco',)
def punto(p, que): V.append(list(p)); EXTRA[len(V) - 1] = que; return len(V) - 1
def cara(ids, uv, mt, nn=None):
    F.append(tuple(ids)); FM.append(mt); FU.append([list(u) for u in uv]); a = np.array([V[i] for i in ids]); n = np.cross(a[1] - a[0], a[2] - a[0]); n = n / max(1e-9, np.linalg.norm(n)); FN.append([list(n)] * len(ids) if nn is None else [list(q) for q in nn])
# el interior de cada brazo: un tubo por su eje, un poco más delgado que él; es lo que se ve por dentro al soltarse
for s in (1, -1):
    c, rr = EJ[s]; A = P[esb & (P[:, 0] * s > 0)] * (s, 1, 1); t = np.gradient(c, axis=0); t /= np.linalg.norm(t, axis=1, keepdims=True); ra = []
    for i in range(22): d = A - c[i]; m = (abs(d @ t[i]) < .02) & (np.linalg.norm(d, axis=1) < .16); h = np.linalg.norm(d[m] - np.outer(d[m] @ t[i], t[i]), axis=1); ra.append(min(rr[i], np.percentile(h, 4) if m.sum() > 8 else rr[i]) * .955)
    ra = np.array(ra); ra[1:-1] = .5 * ra[1:-1] + .25 * (ra[:-2] + ra[2:]); ra[-1] = min(ra[-1], .05); EJ[s] = (c, rr, ra, t); M1 = np.array((s, 1, 1)); N = 26; fil = []
    an = list(zip(c, rr, t, range(22))); fin = c[-1]; lar = min(.06, choca(fin * M1, t[-1] * M1) - .006); an += [(fin + t[-1] * lar * q, rr[-1] * math.sqrt(max(0, 1 - q * q)), t[-1], 21) for q in (.35, .65, .87, .97)]; L = 0; ant = c[0]; u = None; RAD = []
    for ce, q, tt, i in an:
        L += np.linalg.norm(ce - ant); ant = ce; u = np.cross(tt, (0, 0, 1)) if u is None else u - tt * (u @ tt); u = u / np.linalg.norm(u); v = np.cross(tt, u); dirs = [math.cos(a) * u + math.sin(a) * v for a in np.arange(N) * 2 * math.pi / N]; RAD.append([max(.003, min(q if en_brazo(ce * M1, d * M1) else min(q, ra[i] * .93, choca(ce * M1, d * M1) - .018), choca(ce * M1, d * M1) - .004)) for d in dirs]); fil.append((L, ce, i, dirs))
    RAD = np.array(RAD); lim = RAD.copy()
    for _ in range(6): RAD = np.minimum(lim, .4 * RAD + .15 * (np.roll(RAD, 1, 1) + np.roll(RAD, -1, 1)) + .15 * (np.r_[RAD[:1], RAD[:-1]] + np.r_[RAD[1:], RAD[-1:]]))
    fil = [(l, [punto((ce + q * d) * M1, ('brazo', s, i)) for q, d in zip(rd, dirs)], [d * M1 for d in dirs]) for (l, ce, i, dirs), rd in zip(fil, RAD)]
    for (l0, a, na), (l1, b, nb) in zip(fil, fil[1:]):
        for j in range(N):
            k = (j + 1) % N; ids = [a[j], a[k], b[k], b[j]]; uv = [(j * 2 / N, l0 / .34), ((j + 1) * 2 / N, l0 / .34), ((j + 1) * 2 / N, l1 / .34), (j * 2 / N, l1 / .34)]; nn = [na[j], na[k], nb[k], nb[j]]
            if s < 0: ids, uv, nn = ids[::-1], uv[::-1], nn[::-1]
            cara(ids, uv, 1, nn)
# los labios del corte, hacia dentro: del brazo hasta su tubo y del tronco hasta su tapa
def labio(bordes, hacia, que, mt=1):
    hecho = {}
    for a, b in bordes:
        for i in (a, b):
            if i not in hecho: q = hacia(np.array(V[i])); hecho[i] = punto(q, que(np.array(V[i])))
        d = np.linalg.norm(np.array(V[a]) - V[b]) / .34; cara([b, a, hecho[a], hecho[b]], [(d, 0), (0, 0), (0, .06), (d, .06)], mt)
def cerca(p): s = 1 if p[0] > 0 else -1; q = p * (s, 1, 1); i = int(np.argmin(np.linalg.norm(EJ[s][0] - q, axis=1))); return s, i, q
def al_tubo(p): s, i, q = cerca(p); c, _, ra, t = EJ[s]; d = q - c[i]; d = d - t[i] * (d @ t[i]); l = np.linalg.norm(d); return (q + d / max(l, 1e-6) * min(0, ra[i] * .93 - l)) * (s, 1, 1)
def al_tronco(p): d = np.array((p[0], p[1], 0)); l = np.linalg.norm(d); return p - d / l * .028
labio(bb, al_tubo, lambda p: ('brazo',) + cerca(p)[:2]); labio(bt, al_tronco, lambda p: ('tronco',)); LABIO1 = len(V)
# el costado que tapaba cada brazo: la superficie de alrededor, continuada (se resuelve como una membrana sujeta por lo que sí se ve)
BT = BVHTree.FromPolygons(P.tolist(), T[~BR].tolist()); GA = np.arange(14, 150, 2.); GZ = np.arange(.40, 1.0, .012); GR = {}; fv = np.r_[f, np.zeros(len(P) - len(f))]
for s in (1, -1):
    G = np.zeros((len(GZ), len(GA))); sabe = np.zeros(G.shape, bool)
    for i, zz in enumerate(GZ):
        for j, a in enumerate(GA):
            ar = math.radians(a); d = np.array((s * math.sin(ar), -math.cos(ar), 0)); h = BT.ray_cast(Vector(d * 1.2 + np.array((0, 0, zz))), Vector(-d))
            if h[0] is None or h[3] > 1.05: continue
            q = np.array(h[0]); rd = math.hypot(q[0], q[1]); radio = abs(q[0]) < .24 and q[1] < -.19 and .44 < zz < .74; cerc = fv[T[~BR][h[2]]].max() > -.022; G[i, j] = rd; sabe[i, j] = not radio and not cerc and rd < .42
    G[~sabe] = np.median(G[sabe]); Q = G.copy()
    for _ in range(4000): e = np.pad(Q, 1, mode='edge'); n = (e[:-2, 1:-1] + e[2:, 1:-1] + e[1:-1, :-2] + e[1:-1, 2:]) / 4; Q = np.where(sabe, G, n)
    GR[s] = Q; print('[K] costado', s, 'sabidos', int(sabe.sum()), 'de', sabe.size, 'radio', Q.min().round(3), Q.max().round(3))
def costado(s, a, zz):
    u = np.clip((a - GA[0]) / 2., 0, len(GA) - 1.001); v = np.clip((zz - GZ[0]) / .012, 0, len(GZ) - 1.001); i, j = int(v), int(u); u -= j; v -= i; Q = GR[s]; return float((Q[i, j] * (1 - u) + Q[i, j + 1] * u) * (1 - v) + (Q[i + 1, j] * (1 - u) + Q[i + 1, j + 1] * u) * v)
TAPA = {}
for s in (1, -1):
    An = np.linspace(20, 136, 50); Z = np.linspace(.44, .95, 50); ids = []; uv = []; nn = []
    for zz in Z:
        for a in An: ar = math.radians(a); q0 = costado(s, a, zz); q = min(q0 - .004, fuera((0, 0, zz), (s * math.sin(ar), -math.cos(ar), 0), .15) - .005); ids.append(punto((s * q * math.sin(ar), -q * math.cos(ar), zz), ('tronco',))); TAPA[ids[-1]] = (q0 - .0015) / q; uv.append((ar * .3 / .34, zz / .34)); nn.append((s * math.sin(ar), -math.cos(ar), 0))
    for i in range(49):
        for j in range(49):
            k = [i * 50 + j, i * 50 + j + 1, (i + 1) * 50 + j + 1, (i + 1) * 50 + j]; k = k if s > 0 else k[::-1]; cara([ids[q] for q in k], [uv[q] for q in k], 1, [nn[q] for q in k])
# y el costado de la radio, por si las manos se lo habían comido
def plano(eje_, sg, ps): v = [BV.ray_cast(Vector(q), Vector([-sg * (k == eje_) for k in range(3)])) for q in ps]; return float(np.median([h[0][eje_] for h in v if h[0] is not None])) - sg * .004
xs, ys, zs = np.linspace(-.12, .12, 5), np.linspace(-.39, -.34, 4), np.linspace(.56, .70, 5); z1 = plano(2, 1, [(a, b, .80) for a in (-.15, -.1, .1, .15) for b in ys]); z0 = plano(2, -1, [(a, b, .40) for a in xs for b in ys]); y0 = plano(1, -1, [(a, -.6, c) for a in (-.19, -.02, .0, .19) for c in zs]); LA = lambda sg: float(np.percentile([h[0][0] * sg for h in (BV.ray_cast(Vector((sg * .5, b, c)), Vector((-sg, 0, 0))) for b in np.linspace(-.385, -.30, 12) for c in np.linspace(.48, .69, 16)) if h[0] is not None and not BR[h[2]] and .15 < h[0][0] * sg < .235] or [.2], 15)) - .004
x1 = LA(1); x0 = -LA(-1); y0 += .03; z1 -= .004; z0 += .01; y1 = -.2; print('[K] radio', [round(q, 3) for q in (x0, x1, y0, y1, z0, z1)])
B = [punto((a, b, c), ('radio',)) for a in (x0, x1) for b in (y0, y1) for c in (z0, z1)]
for q in ((0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)): cara([B[i] for i in q], [(0, 0)] * 4, 2)

# La forma «suelto»: con los brazos en su sitio no actúa; al soltarlos, aplana el reborde que queda en la barriga y pega los labios del brazo a su relleno.
K = np.array(V); rz = np.hypot(P[:, 0], P[:, 1]); tg = np.degrees(np.arctan2(np.abs(P[:, 0]), -P[:, 1])); rad = (P[:, 1] < -.19) & (np.abs(P[:, 0]) < .24) & (P[:, 2] > .44) & (P[:, 2] < .74); mani = (np.abs(P[:, 0]) > .2125) & (P[:, 1] < -.25) & (P[:, 2] < .6) & (P[:, 0] > 0)
for i in np.nonzero(~esb & ~rad & ~mani & (tg > 20) & (tg < 136) & (P[:, 2] > .44) & (P[:, 2] < .95) & (rz > .15))[0]:
    k = float(sm(fv[i], -.045, -.015)) if fv[i] < 0 else 1.; k *= 1 - float(sm(P[i, 2], .875, .915)); q = costado(1 if P[i, 0] > 0 else -1, tg[i], P[i, 2]); n = rz[i] * (1 - k) + (q + .0005) * k; K[i, :2] = P[i, :2] * (n / rz[i])
q = np.nonzero(~esb & rad & ~mani & (np.abs(P[:, 0]) > .195) & (P[:, 1] > -.37) & (fv > -.03))[0]; K[q, 0] = np.where(P[q, 0] > 0, x1, x0) * .97
for i, q in TAPA.items(): K[i, :2] *= q
for i in set(copia[idx].tolist()): K[i] = al_tubo(np.array(V[i]))
for i, qq in EXTRA.items():
    if qq == ('tronco',) and i < LABIO1: d = np.array((V[i][0], V[i][1], 0)); l = np.linalg.norm(d); g = math.degrees(math.atan2(abs(d[0]), -d[1])); K[i] = np.array(V[i]) - d / l * max(0, l - costado(1 if d[0] > 0 else -1, g, V[i][2]) + .012)
print('[K] suelto: puntos que mueve', int((np.linalg.norm(K - np.array(V), axis=1) > .001).sum()), 'máx', np.linalg.norm(K - np.array(V), axis=1).max().round(3))

# ------------------------------------------------------------------ Piezas rígidas, como un muñeco (fran, 1-1-2027: «el modelo se deforma mucho»)
# Nada se estira: cada punto es de UNA pieza (tronco, cabeza, y brazo y antebrazo de cada lado). Se parten las caras por el codo y por la garganta
# del cuello, y en cada junta va una bola del mismo pelo.
V = np.array(V); NA = np.array([(0, -.38, 1)]) / math.hypot(.38, 1); CU = np.array((0, -.05, 1.015)); HU = {}
for s in (1, -1):
    c = EJ[s][0]; d = np.r_[0, np.cumsum(np.linalg.norm(np.diff(c, axis=0), axis=1))]; en = lambda l, c=c, d=d: np.array([np.interp(l, d, c[:, k]) for k in range(3)])
    HU[s] = dict(d=d, en=en, tot=d[-1], codo=.30, S=en(.055), E=en(.30), H=en(d[-1] - .035)); print('[K] lado', s, 'hombro', HU[s]['S'].round(3), 'codo', HU[s]['E'].round(3), 'mano', HU[s]['H'].round(3), 'largos', np.linalg.norm(HU[s]['E'] - HU[s]['S']).round(3), np.linalg.norm(HU[s]['H'] - HU[s]['E']).round(3))
def param(p):
    s, i, q = cerca(p); c = EJ[s][0]; d = HU[s]['d']; best = (9, 0)
    for j in range(max(0, i - 2), min(21, i + 2)): ab = c[j + 1] - c[j]; k = np.clip((q - c[j]) @ ab / (ab @ ab), 0, 1); h = np.linalg.norm(c[j] + ab * k - q); best = min(best, (h, d[j] + k * (d[j + 1] - d[j])))
    return best[1]
def cuello(p):
    h = (p - CU) @ NA[0]; return min(h, .28 - abs(p[0])) if p[2] < 1.06 else h
VV = [list(p) for p in V]; KK = [list(p) for p in K]; tri = []      # (puntos, uv, normales, material, pieza)
def parte(ids, uv, nn, mt, val, mas, menos):
    s = [v > 0 for v in val]
    if all(s) or not any(s): tri.append((list(ids), uv, nn, mt, mas if s[0] else menos)); return
    i = [k for k in range(3) if s[k] != s[(k + 1) % 3] and s[k] != s[(k + 2) % 3]][0]; j, k = (i + 1) % 3, (i + 2) % 3
    def med(a, b):
        q = val[a] / (val[a] - val[b]); m = lambda X, x, y: (np.array(X[x]) * (1 - q) + np.array(X[y]) * q).tolist(); cl = tuple(sorted((ids[a], ids[b])))
        if cl not in MED: VV.append(m(VV, ids[a], ids[b])); KK.append(m(KK, ids[a], ids[b])); MED[cl] = len(VV) - 1
        return MED[cl], m(uv, a, b), m(nn, a, b)
    (a, ua, na), (b, ub, nb) = med(i, j), med(i, k); pi, po = (mas, menos) if s[i] else (menos, mas)
    tri.append(([ids[i], a, b], [uv[i], ua, ub], [nn[i], na, nb], mt, pi)); tri.append(([a, ids[j], ids[k]], [ua, uv[j], uv[k]], [na, nn[j], nn[k]], mt, po)); tri.append(([a, ids[k], b], [ua, uv[k], ub], [na, nn[k], nb], mt, po))
MED = {}; LP = {}; HC = {}
for fi, (ids, uv, nn, mt) in enumerate(zip(F, FU, FN, FM)):
    br = bool(BR[fi]) if fi < len(T) else EXTRA.get(ids[2], ('',))[0] == 'brazo'; orig = fi < len(T)
    for k in range(1, len(ids) - 1):
        q = (0, k, k + 1); i3 = [int(ids[a]) for a in q]; u3 = [list(map(float, uv[a])) for a in q]; n3 = [list(map(float, nn[a])) for a in q]
        if br:
            s = 1 if V[i3[2]][0] > 0 else -1
            for i in i3: LP.setdefault(i, param(V[i]) - HU[s]['codo'] + 1e-6)
            parte(i3, u3, n3, mt, [LP[i] for i in i3], ('codo', s), ('brazo', s))
        elif orig:
            for i in i3: HC.setdefault(i, cuello(V[i]) + 1e-6)
            parte(i3, u3, n3, mt, [HC[i] for i in i3], ('cabeza', 0), ('tronco', 0))
        else: tri.append((i3, u3, n3, mt, ('tronco', 0)))
# el aro y la antena van con la cabeza; lo que quede suelto y pequeño, con la pieza que lo rodea
def bola(c, rx, pz, eje_=(0, 0, 1), achata=1., tope=True, n=22):
    z_ = np.array(eje_, float) / np.linalg.norm(eje_); x_ = np.cross(z_, (.31, .9, .2)); x_ /= np.linalg.norm(x_); y_ = np.cross(z_, x_); base = len(VV); dd = []
    for i in range(n // 2 + 1):
        la = math.pi * i / (n // 2)
        for j in range(n + 1): lo = 2 * math.pi * j / n; d = math.sin(la) * (math.cos(lo) * x_ + math.sin(lo) * y_) + math.cos(la) * z_ * achata; q = rx if not tope else max(.004, min(rx, (choca(c, d) - .005))); VV.append((c + d * q).tolist()); KK.append((c + d * rx).tolist()); dd.append((d / np.linalg.norm(d)).tolist())
    for i in range(n // 2):
        for j in range(n):
            a, b, e, g = i * (n + 1) + j, i * (n + 1) + j + 1, (i + 1) * (n + 1) + j + 1, (i + 1) * (n + 1) + j; uu = lambda k: [(k % (n + 1)) * 1.6 / n, (k // (n + 1)) * .8 / (n // 2)]
            for q in ((a, g, e), (a, e, b)): tri.append(([base + k for k in q], [uu(k) for k in q], [dd[k] for k in q], 1, pz))
def anillo(c, eje_): z_ = eje_ / np.linalg.norm(eje_); x_ = np.cross(z_, (.31, .9, .2)); x_ /= np.linalg.norm(x_); y_ = np.cross(z_, x_); return np.array([choca(c, math.cos(a) * x_ + math.sin(a) * y_) for a in np.arange(0, 2 * math.pi, .2)])
for s in (1, -1):
    M1 = np.array((s, 1, 1)); h = HU[s]
    for n_, l, pz in (('hombro', .055, 'brazo'), ('codo', .30, 'brazo')): c = h['en'](l) * M1; an_ = (h['en'](l + .02) - h['en'](l - .02)) * M1; q = anillo(c, an_); rb = float(np.percentile(q[q < .16], 30)) * .97; h['r_' + n_] = rb; print('[K] bola', n_, s, round(rb, 3), 'choques', q.min().round(3), np.median(q).round(3)); bola(c, rb, (pz, s), an_)
q = anillo(CU, NA[0]); print('[K] garganta', q.min().round(3), np.median(q).round(3), q.max().round(3)); bola(CU, float(np.percentile(q, 30)) * .97, ('tronco', 0), NA[0], .55)
# cada pieza, con sus propios puntos
VV = np.array(VV); KK = np.array(KK); idn = {}; V2 = []; K2 = []; PZ = []; F2 = []
for ids, uv, nn, mt, pz in tri:
    r_ = []
    for i in ids:
        k = (i, pz)
        if k not in idn: idn[k] = len(V2); V2.append(VV[i]); K2.append(KK[i]); PZ.append(pz)
        r_.append(idn[k])
    F2.append(r_)
V = np.array(V2); K = np.array(K2); F = F2; FU = [q[1] for q in tri]; FN = [q[2] for q in tri]; FM = [q[3] for q in tri]; pzn = [('spine' if a == 'tronco' else 'head' if a == 'cabeza' else a + ('.L' if s > 0 else '.R')) for a, s in PZ]
w = {n: np.array([1. if q == n else 0. for q in pzn]) for n in set(pzn)}; print('[K] piezas', {n: int(a.sum()) for n, a in w.items()})

# ------------------------------------------------------------------ Huesos y salida
bpy.context.view_layer.objects.active = rig; bpy.ops.object.mode_set(mode='EDIT'); eb = rig.data.edit_bones; I = rig.matrix_world.inverted()
for b in [b for b in eb if b.name.split('.')[0].split('_')[0] in ('shoulder', 'arm', 'forearm', 'hand', 'chest', 'neck')]: 
    for q in list(b.children):
        if q.name == 'head': q.parent = eb['spine']
    eb.remove(b)
eb['head'].parent = eb['spine']; eb['head'].use_connect = False; eb['head'].head = I @ Vector(CU); eb['head'].tail = I @ Vector(CU + NA[0] * .3)
def hueso(n, a, b, padre): e = eb.new(n); e.head = I @ Vector(a); e.tail = I @ Vector(b); e.parent = eb[padre]; e.use_connect = False; e.roll = 0
for s, l in ((1, '.L'), (-1, '.R')): h = HU[s]; M1 = np.array((s, 1, 1)); hueso('brazo' + l, h['S'] * M1, h['E'] * M1, 'spine'); hueso('codo' + l, h['E'] * M1, h['H'] * M1, 'brazo' + l); hueso('mano' + l, h['H'] * M1, h['en'](h['tot']) * M1 + (h['H'] - h['E']) * M1 * .05, 'codo' + l)
bpy.ops.object.mode_set(mode='OBJECT')
d = bpy.data.meshes.new('Kila8'); d.from_pydata(V.tolist(), [], F); [d.materials.append(m) for m in MATS]; l = d.uv_layers.new(name=uvn); q = np.array([c for p in FU for c in p], np.float32); l.data.foreach_set('uv', q.ravel()); d.polygons.foreach_set('material_index', np.array(FM, np.int32)); d.polygons.foreach_set('use_smooth', np.ones(len(F), bool)); d.update()
d.normals_split_custom_set([c for p in FN for c in p]); k8 = bpy.data.objects.new('Kila8', d); sc.collection.objects.link(k8)
k8.shape_key_add(name='Basis'); sk = k8.shape_key_add(name='suelto', from_mix=False); sk.data.foreach_set('co', K.astype(np.float32).ravel()); sk.value = 0
for n, a in w.items(): g = k8.vertex_groups.new(name=n); g.add([int(i) for i in np.nonzero(a)[0]], 1., 'REPLACE')
k8.parent = rig; k8.matrix_parent_inverse = rig.matrix_world.inverted(); k = k8.modifiers.new('Armature', 'ARMATURE'); k.object = rig
print('[K] total', len(V), 'puntos,', len(F), 'triángulos (antes 46146),', len(rig.data.bones), 'huesos')
bpy.ops.object.select_all(action='DESELECT'); k8.select_set(True); rig.select_set(True); bpy.context.view_layer.objects.active = rig
bpy.ops.export_scene.fbx(filepath=out + '/kila8.fbx', use_selection=True, object_types={'ARMATURE', 'MESH'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', add_leaf_bones=False, use_armature_deform_only=False, bake_anim=False, mesh_smooth_type='OFF', primary_bone_axis='Y', secondary_bone_axis='X', path_mode='STRIP', embed_textures=False)
if not fotos: sys.exit()

# ------------------------------------------------------------------ Comparación en reposo y prueba de la postura
s = sc.render; s.engine = 'BLENDER_WORKBENCH'; sc.display.shading.light = 'STUDIO'; sc.display.shading.color_type = 'TEXTURE'; s.resolution_x = s.resolution_y = 900; cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.type = 'ORTHO'
def foto(n, a, e, c, esc):
    cam.data.ortho_scale = esc; a, e = math.radians(a), math.radians(e); D = Vector((math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e))); cam.location = Vector(c) + D * 5; cam.rotation_euler = (-D).to_track_quat('-Z', 'Y').to_euler(); s.filepath = f'{fotos}/{n}.png'; bpy.ops.render.render(write_still=True); return np.array(bpy.data.images.load(s.filepath, check_existing=False).pixels[:]).reshape(900, 900, 4)
for n, a, e in (('frente', 0, 0), ('lado_i', 65, 0), ('lado_d', -65, 0), ('espalda', 180, 0), ('arriba', 25, 45), ('abajo', -25, -40), ('mano', 35, 5)):
    k8.hide_render = True; body.hide_render = False; A = foto('r0_' + n, a, e, (0, 0, .82), 1.75); k8.hide_render = False; body.hide_render = True; B = foto('r1_' + n, a, e, (0, 0, .82), 1.75); D = np.abs(A - B)[..., :3].max(2); bpy.data.images.remove(bpy.data.images['dif']) if 'dif' in bpy.data.images else 0; im_ = bpy.data.images.new('dif', 900, 900); im_.pixels = np.dstack([np.clip(A[..., :3] * .5 + np.dstack([(D > .08) * 1., 0 * D, 0 * D]), 0, 1), np.ones((900, 900))]).astype(np.float32).ravel(); im_.filepath_raw = f'{fotos}/d_{n}.png'; im_.file_format = 'PNG'; im_.save(); print('[K] reposo', n, ': puntos distintos (>8 %)', int((D > .08).sum()), 'de', int((A[..., 3] > 0).sum()))

# ------------------------------------------------------------------ Ensayo de la postura: piezas movidas a mano, sin huesos, y lo que queda entre ellas
sk.value = 0; pz = np.array([n for n in pzn]); CARAS = np.array(F)
def rota(a, b): a = Vector(a).normalized(); b = Vector(b).normalized(); return np.array(a.rotation_difference(b).to_matrix())
def gir(eje_, g): return np.array(Matrix.Rotation(math.radians(g), 3, Vector(eje_)))
def brazo(s, H, polo):
    h = HU[s]; M1 = np.array((s, 1, 1)); S, E0, H0 = h['S'] * M1, h['E'] * M1, h['H'] * M1; H = np.array(H) * M1; l1, l2 = np.linalg.norm(E0 - S), np.linalg.norm(H0 - E0); v = H - S; D = np.linalg.norm(v); corto = max(0, D - (l1 + l2) * .995); D = min(D, (l1 + l2) * .995); v /= np.linalg.norm(v); pp = np.array(polo) * M1; pp = pp - v * (pp @ v); pp /= np.linalg.norm(pp); a = (l1 * l1 - l2 * l2 + D * D) / (2 * D); E = S + v * a + pp * math.sqrt(max(0, l1 * l1 - a * a)); H = S + v * D
    Ra = rota(E0 - S, E - S); Rb = rota(Ra @ (H0 - E0), H - E) @ Ra; ang = math.degrees(Vector(Ra @ (H0 - E0)).angle(Vector(H - E))); return S, Ra, E, E0, Rb, ang, corto
def arma(pos, polo, cab=0, cabeceo=0):
    X = K.copy(); R_ = gir(NA[0], cab) @ gir((1, 0, 0), cabeceo); m = pz == 'head'; X[m] = (X[m] - CU) @ R_.T + CU; an = []
    for s, l in ((1, '.L'), (-1, '.R')):
        S, Ra, E, E0, Rb, ang, corto = brazo(s, pos[s], polo[s]); m = pz == 'brazo' + l; X[m] = (X[m] - S) @ Ra.T + S; m = pz == 'codo' + l; X[m] = (X[m] - E0) @ Rb.T + E; an.append((round(ang), round(corto, 3)))
    return X, an
RH = .49      # radio del agujero del techo
def holgura(X, hc):
    cu = np.isin(pz, ['spine', 'head']); cc = CARAS[cu[CARAS[:, 0]]]; bv = BVHTree.FromPolygons(X.tolist(), cc.tolist()); dm = 9; cr = 0; te = 9
    for s, l in ((1, '.L'), (-1, '.R')):
        S = HU[s]['S'] * (s, 1, 1); br = np.isin(pz, ['brazo' + l, 'codo' + l]); lejos = br & (np.linalg.norm(X - S, axis=1) > .17); A = X[lejos][::3]; dm = min(dm, min(bv.find_nearest(Vector(q))[3] for q in A))
        ca = CARAS[lejos[CARAS].all(1)]; cr += len(BVHTree.FromPolygons(X.tolist(), ca.tolist()).overlap(bv)); Q = X[br]; f_ = np.hypot(Q[:, 0], Q[:, 1]) > RH; te = min(te, float((Q[f_, 2] - hc).min()) if f_.any() else 9)
    Q = X[cu]; q = abs(Q[:, 2] - hc) < .012; return round(dm, 3), cr, round(te, 3), round(float(np.hypot(Q[q, 0], Q[q, 1]).max()), 3) if q.any() else 0
def pinta(X, n, vistas, hc=None):
    for q in list(bpy.data.objects):
        if q.name.startswith('pose'): bpy.data.objects.remove(q)
    k8.hide_render = body.hide_render = True; me2 = d.copy(); o = bpy.data.objects.new('pose', me2); sc.collection.objects.link(o); o.shape_key_clear(); me2.vertices.foreach_set('co', X.astype(np.float32).ravel()); me2.update()
    if hc:
        n_ = 64; v_ = [(math.cos(a) * r_, math.sin(a) * r_, hc) for r_ in (RH, 1.1) for a in np.arange(n_) * 2 * math.pi / n_]; tm = bpy.data.meshes.new('t'); tm.from_pydata(v_, [], [(i, (i + 1) % n_, n_ + (i + 1) % n_, n_ + i) for i in range(n_)]); to = bpy.data.objects.new('poset', tm); sc.collection.objects.link(to)
    for v_, a, e, es in vistas: foto(n + '_' + v_, a, e, (0, 0, .95), es)
VI = (('frente', 0, 12, 1.5), ('abajo', 25, 50, 1.5), ('lado', 65, 20, 1.5))
# Lo mismo que hace KilaManos en el juego: baja de golpe con los brazos recogidos, los abre, planta una mano en el techo y luego la otra, y se iza.
def sua(a): a = min(1, max(0, a)); return a * a * (3 - 2 * a)
POLO = np.array((.45, .15, 1.)); D1, D2 = .50, .86
def momento(t, cab=0, yaw=0):
    hc = 1.9 if t < 0 else (.50 + 1.2 * (1 - min(1, t / .26)) ** 2); hc += .105 * sua((t - .38) / .2) + .03 * sua((t - .86) / .25); pos = {}; po = {}
    for s in (1, -1):
        t1 = D1 if s > 0 else D2; rep = HU[s]['H']; aire = np.array((.56, -.16, hc + .24)); pl = np.array((.60, -.06, hc + .082)); M1 = np.array((s, 1, 1)); G = gir((0, 0, 1), -yaw); pl = (G @ (pl * M1)) * M1
        a = sua((t - .24) / .22); b = sua((t - t1) / .13); x = rep * (1 - a) + aire * a; x = x * (1 - b) + pl * b; r0 = HU[s]['E'] - HU[s]['S']; pos[s] = x; po[s] = r0 / np.linalg.norm(r0) * (1 - a) + POLO / np.linalg.norm(POLO) * a
    return hc, pos, po
peor = [9, 0, 9, 0]; an_m = 0
for i in range(0, 46):
    t = i / 30; cab = 0 if t < 1.1 else 40 * math.sin((t - 1.1) * 12); yaw = cab * .25; hc, pos, po = momento(t, cab, yaw); X, an = arma(pos, po, cab); h = holgura(X, hc); print('[K] t %.2f hc %.2f' % (t, hc), 'codos', an, 'brazo-cuerpo', h[0], 'cruces', h[1], 'brazo-techo', h[2], 'cuerpo en el hueco', h[3])
for n, t, cab in (('1baja', .26, 0), ('2abre', .42, 0), ('3una', .68, 0), ('4dos', 1.1, 0), ('5der', 1.2, 40), ('6izq', 1.2, -40)): hc, pos, po = momento(t, cab, cab * .25); X, an = arma(pos, po, cab); pinta(X, 'g' + n, VI, hc)
