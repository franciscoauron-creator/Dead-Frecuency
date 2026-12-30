# Arregla el Coro (coro_v2.fbx, 30-12-2026, fran): quita el par de brazos de la espalda y da huesos de tela a la ropa.
#   blender -b -P arreglar_coro.py -- <original.fbx> <salida.fbx> <carpeta de texturas> [carpeta de capturas]
# Partir siempre del ORIGINAL (_papelera_2026-12-02/coro_v2_con_brazos_detras.fbx): sobre uno ya arreglado no vale.
# La malla de Meshy es una sola piel y su espalda era una copia del frente: brazos, libro, estolas y rosarios.
#  1. Se «desenrolla» el cuerpo (radio y color por ángulo y altura) y se recorta esa zona por debajo de la capa.
#  2. Se tapa con dos paños nuevos (roquete y sotana) que continúan el radio y el color de la tela de alrededor. Llevan su propio
#     material (coro_espalda), porque en el atlas no quedaba sitio.
#  3. Pesos: la falda va con hem0..7 y el roquete, a medias, con surp0..7 (los mueve CoroSpringBones). Capa, mangas, libro, manos,
#     cuellos, cabezas y pies siguen rígidos con root: CoroEyesData y los encuadres del susto dependen de ello.
import bpy, bmesh, sys, os, numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
a = sys.argv[sys.argv.index('--') + 1:]; src, out, texdir = a[:3]; shots = a[3] if len(a) > 3 else None
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=src)
rig = next(o for o in bpy.data.objects if o.type == 'ARMATURE'); body = next(o for o in bpy.data.objects if o.type == 'MESH'); me = body.data
assert not any(m and m.name == 'coro_espalda' for m in me.materials), 'ya está arreglado: usa el original'
W = np.array(body.matrix_world); wpos = lambda m: np.array([v.co for v in m.vertices]) @ W[:3, :3].T + W[:3, 3]

# ---------------------------------------------------------------- 1. Desenrollar. Columna 720 = centro de la espalda (+Y); fila 0 = z 1,45
NT, NZ, ZT = 1440, 580, 1.45
me.calc_loop_triangles(); V = wpos(me); T = np.array([t.vertices for t in me.loop_triangles]); TL = np.array([t.loops for t in me.loop_triangles])
uv = np.zeros(len(me.loops) * 2); me.uv_layers[0].data.foreach_get('uv', uv); uv = uv.reshape(-1, 2)
im = bpy.data.images.load(os.path.join(texdir, 'base_color.png')); w_, h_ = im.size; px = np.array(im.pixels[:], np.float32).reshape(h_, w_, 4)
bvh = BVHTree.FromPolygons([Vector(v) for v in V], [tuple(t) for t in T])
ang = lambda c: 2 * np.pi * (np.asarray(c, float) + .5 - 720) / NT
zrow = lambda r: ZT * (1 - (np.asarray(r, float) + .5) / NZ)
R = np.zeros((NZ, NT)); C = np.zeros((NZ, NT, 3)); cache = os.environ.get('CORO_CACHE')   # para repetir deprisa mientras se ajusta
if cache and os.path.exists(cache): R, C = (np.load(cache)[k] for k in 'RC')
else:
  for i in range(NZ):
    for j in range(NT):
        d = (np.sin(ang(j)), np.cos(ang(j))); hit, _, k, _ = bvh.ray_cast(Vector((d[0] * .7, d[1] * .7, zrow(i))), Vector((-d[0], -d[1], 0)))
        if k is None: continue
        R[i, j] = np.hypot(hit.x, hit.y); A, B, D = V[T[k]]; e0, e1, e2 = B - A, D - A, np.array(hit) - A
        d00, d01, d11, d20, d21 = e0 @ e0, e0 @ e1, e1 @ e1, e2 @ e0, e2 @ e1; q = d00 * d11 - d01 * d01 + 1e-20
        b, c = (d11 * d20 - d01 * d21) / q, (d00 * d21 - d01 * d20) / q; t = (1 - b - c) * uv[TL[k, 0]] + b * uv[TL[k, 1]] + c * uv[TL[k, 2]]
        C[i, j] = px[int(np.clip(t[1] % 1 * h_, 0, h_ - 1)), int(np.clip(t[0] % 1 * w_, 0, w_ - 1)), :3]

if cache and not os.path.exists(cache): np.savez(cache, R=R, C=C)
lr = np.array([[60, 354, 1086], [108, 358, 1082], [165, 440, 1000], [205, 508, 932], [250, 556, 884], [320, 598, 842], [400, 612, 828], [600, 612, 828]], float)
Lc = lambda r: np.interp(r, lr[:, 0], lr[:, 1]); Rc = lambda r: np.interp(r, lr[:, 0], lr[:, 2])
hk = np.array([[320, 74], [355, 102], [395, 77], [455, 77], [498, 102], [535, 77], [670, 77], [715, 101], [725, 101], [770, 77], [905, 77], [942, 102], [985, 77], [1045, 77], [1085, 102], [1120, 74]], float)
capa = lambda c: np.interp(c, hk[:, 0], hk[:, 1])                      # borde de abajo de la capa
BAJO = 398                                                            # hasta aquí llegan los flecos de las estolas
onda = lambda c: 315 + 5 * np.cos((np.asarray(c, float) - 720) * 2 * np.pi / 55)   # borde del roquete, con sus ondas

rr, cc = np.mgrid[0:NZ, 0:NT]
dentro = (cc > Lc(rr) - 6) & (cc < Rc(rr) + 6)


def rellena(F, zona, fijo):
    """Continúa F dentro de 'zona' desde los puntos fijos (membrana); los demás bordes, libres."""
    F = F.copy(); act = zona | fijo; w = np.zeros_like(F); r0, r1, c0, c1 = 50, 415, 330, 1110
    s = np.s_[r0:r1, c0:c1]; f, z, ac = F[s], zona[s], act[s].astype(float); f[z] = f[fijo[s]].mean(0)
    ex = (lambda q: q[..., None]) if f.ndim == 3 else (lambda q: q)
    def vec(q): p = np.pad(q, [(1, 1), (1, 1)] + [(0, 0)] * (q.ndim - 2)); return p[:-2, 1:-1], p[2:, 1:-1], p[1:-1, :-2], p[1:-1, 2:]
    for k, pasos in ((8, 800), (4, 600), (2, 500), (1, 500)):            # de grueso a fino
        g, zz, aa = f[::k, ::k] * ex(ac[::k, ::k]), z[::k, ::k], ac[::k, ::k]; den = np.maximum(sum(vec(aa)), 1)
        for _ in range(pasos): g = np.where(ex(zz), sum(vec(g)) / ex(den), g)
        f = np.where(ex(z), np.repeat(np.repeat(g, k, 0), k, 1)[:f.shape[0], :f.shape[1]], f)
    F[s] = f; return F


hueco = (cc > 700) & (cc < 738)                                        # entre las dos estolas se ve tela buena: se respeta
hr = hueco & (rr > 268) & (rr < 302); hs = hueco & (rr > 330) & (rr <= BAJO + 6)
ro = dentro & (rr > 60) & (rr < 322) & ~hr; so = dentro & (rr >= 306) & (rr <= BAJO + 6) & ~hs
borde = lambda z: (np.roll(z, 1, 1) | np.roll(z, -1, 1)) & ~z
Rr = R.copy(); techo = (rr == 60) & (cc > 330) & (cc < 1110)
Rr[techo] = np.interp(cc[techo], [330, 440, 560, 720, 880, 1000, 1110], [.262, .256, .238, .230, .238, .256, .262])   # la tela bajo la capa
fr = (borde(ro) & (rr > 84) & (rr < 304)) | techo | hr
Rr = rellena(Rr, ro, fr)
fs = (borde(so) & (rr > 324)) | ((rr == BAJO + 7) & dentro) | hs
# Los pliegues de la sotana bajan casi rectos: se sigue hacia arriba el corte limpio de debajo de los flecos, al ritmo al que se
# estrecha la falda a los lados, y la membrana solo reparte la diferencia.
lados = np.r_[560:596, 845:881]; pie = np.median(R[BAJO + 8:BAJO + 14], 0); est = R[:, lados].mean(1) / pie[lados].mean()
sig = np.convolve(pie, np.ones(5) / 5, 'same')[None, :] * np.where(rr[:, :1] >= 322, est[:, None], est[322]); Rs = rellena(R - sig, so, fs) + sig
Cr = rellena(C, ro, (borde(ro) & (rr > 204) & (rr < 304)) | hr); Cs = rellena(C, so, fs)
Rr = np.where(ro & (rr > 280), np.maximum(Rr, Rs[np.maximum(rr, 324), cc] + .008 * np.clip((rr - 280) / 25, 0, 1)), Rr)   # el roquete, por fuera de la sotana
rc_ = np.median(R[40:58], 0); Rr = np.where(ro & (np.abs(cc - 720) < 300), np.minimum(Rr, rc_[cc] - .012 + .0016 * np.maximum(rr - capa(cc), 0)), Rr)   # y por dentro de la capa
# Manchas y trama de la tela de verdad (la de los costados), sobre el color continuado.
def trama(F, r0, r1, c0, c1, H, Wd):
    p = F[r0:r1, c0:c1]; p = p - p.mean((0, 1)); p = np.concatenate([p, p[:, ::-1]], 1); p = np.concatenate([p, p[::-1]], 0)
    return np.tile(p, (H // p.shape[0] + 1, Wd // p.shape[1] + 1, 1))[:H, :Wd]
Cr = np.clip(Cr + np.where(ro[..., None], trama(C, 214, 296, 400, 575, NZ, NT) * .45, 0), 0, 1)
Cs = np.clip(Cs + np.where(so[..., None], trama(C, 328, 398, 400, 540, NZ, NT) * .8, 0), 0, 1)

# ---------------------------------------------------------------- 2. Recortar y tapar
def rc(P): return ((np.degrees(np.arctan2(P[:, 0], P[:, 1])) / 360 * NT + 720 - .5), (1 - P[:, 2] / ZT) * NZ - .5)
bm = bmesh.new(); bm.from_mesh(me); bm.faces.ensure_lookup_table()
cen = np.array([f.calc_center_median() for f in bm.faces]) @ W[:3, :3].T + W[:3, 3]; c, r = rc(cen)
fuera = (cen[:, 1] > 0) & (r > capa(c) + np.where((np.abs(np.abs(c - 720) - 82) < 45), -4, 1.5)) & (r < BAJO) & (c > Lc(r)) & (c < Rc(r)) & (np.hypot(cen[:, 0], cen[:, 1]) > .12)
vw = np.array([v.co for v in bm.verts]) @ W[:3, :3].T + W[:3, 3]; vc, vr = rc(vw); bm.verts.index_update()   # triángulos de la manga que cuelgan bajo la capa
cuelga = (vw[:, 1] > -.01) & (vr > capa(vc) + 5) & (vr < 122) & (vc > Lc(vr) + 1) & (vc < Rc(vr) - 1) & (np.hypot(vw[:, 0], vw[:, 1]) > .12)
fuera |= np.array([any(cuelga[v.index] for v in f.verts) for f in bm.faces])
bmesh.ops.delete(bm, geom=[bm.faces[i] for i in np.nonzero(fuera)[0]], context='FACES')
# Trocitos que se quedan sueltos en el aire: fuera también.
seen = set(); sueltas = []
bm.verts.ensure_lookup_table(); key = {}
for v in bm.verts: key.setdefault(tuple(np.round(np.array(v.co) * 20000).astype(int)), []).append(v)
for v0 in bm.verts:
    if v0 in seen: continue
    comp = []; pila = [v0]; seen.add(v0)
    while pila:
        v = pila.pop(); comp.append(v)
        for u in [e.other_vert(v) for e in v.link_edges] + key[tuple(np.round(np.array(v.co) * 20000).astype(int))]:
            if u not in seen: seen.add(u); pila.append(u)
    if len(comp) < 3000: sueltas += comp
print('[CORO] caras quitadas', int(fuera.sum()), 'vértices sueltos quitados', len(sueltas)); bmesh.ops.delete(bm, geom=sueltas, context='VERTS')

mat = bpy.data.materials.new('coro_espalda'); me.materials.append(mat); mi = len(me.materials) - 1; ul = bm.loops.layers.uv.active
Mi = body.matrix_world.inverted(); S1 = 26
def malla(F, top, bot, nu, nv, v0, v1, hundir):
    g = []
    for i in range(nv + 1):
        fila = []
        for j in range(nu + 1):
            u, v = j / nu, i / nv; r = 200.
            for _ in range(6):
                c = (Lc(r) - S1) + u * (Rc(r) - Lc(r) + 2 * S1); r = top(c) + v * (bot(c) - top(c))
            ri, ci = int(np.clip(round(float(r)), 0, NZ - 1)), int(round(float(c)))
            q = F[ri, min(ci, NT - 1)]
            canto = max(Lc(r) + 3 - c, c - Rc(r) + 3, r - BAJO + 3 if F is Rs else 0)   # fuera del corte, remetido bajo la tela vieja
            q -= (.002 if F is Rs else .0035) * np.clip(canto / 5, 0, 1)
            q -= hundir(r, c); an = ang(c); p = Vector((np.sin(an) * q, np.cos(an) * q, zrow(r)))
            fila.append((bm.verts.new(Mi @ p), (u, 1 - (v0 + v * (v1 - v0)), r, c)))
        g.append(fila)
    for i in range(nv):
        for j in range(nu):
            q = [g[i][j], g[i + 1][j], g[i + 1][j + 1], g[i][j + 1]]
            f = bm.faces.new([x[0] for x in q]); f.material_index = mi; f.smooth = True
            for l, x in zip(f.loops, q): l[ul].uv = x[1][:2]
    return g
G1 = malla(Rr, lambda c: 62., onda, 110, 60, 0., .5, lambda r, c: 0.)
G2 = malla(Rs, lambda c: 306., lambda c: BAJO + 34., 90, 36, .5, 1., lambda r, c: .012 * float(np.clip((322 - r) / 8, 0, 1)))
bm.normal_update()
n = np.mean([np.array(f.normal) @ W[:3, :3].T for f in bm.faces if f.material_index == mi], 0)
if n[1] < 0: bmesh.ops.reverse_faces(bm, faces=[f for f in bm.faces if f.material_index == mi])
bm.to_mesh(me); bm.free(); me.update()

N = 1024; tex = np.ones((N, N, 4), np.float32)                          # textura de los dos paños
for y in range(N):
    v = (y + .5) / N; arriba = v < .5; k = v * 2 if arriba else v * 2 - 1; u = (np.arange(N) + .5) / N; r = np.full(N, 200.)
    for _ in range(6):
        c = (Lc(r) - S1) + u * (Rc(r) - Lc(r) + 2 * S1); t, b = (62., onda(c)) if arriba else (306., BAJO + 34.); r = t + k * (b - t) + np.zeros(N)
    F = Cr if arriba else Cs; r = np.clip(r, 0, NZ - 2); c = np.clip(c, 0, NT - 2); r0, c0 = r.astype(int), c.astype(int); fr_, fc = (r - r0)[:, None], (c - c0)[:, None]
    tex[N - 1 - y, :, :3] = (F[r0, c0] * (1 - fr_) + F[r0 + 1, c0] * fr_) * (1 - fc) + (F[r0, c0 + 1] * (1 - fr_) + F[r0 + 1, c0 + 1] * fr_) * fc
I = bpy.data.images.new('coro_espalda', N, N); I.pixels.foreach_set(tex.ravel()); I.filepath_raw = os.path.join(os.path.dirname(out), 'coro_espalda.png'); I.file_format = 'PNG'; I.save()

# ---------------------------------------------------------------- 3. Pesos
V = wpos(me); x, y, z = V.T; rad = np.hypot(x, y)
def sm(q, a, b): t = np.clip((q - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
c, r = rc(V); th = np.arctan2(x, y)
cf = (c + 720) % NT                                                    # el frente, en las columnas de la espalda
ri, ci = np.clip(r, 0, NZ - 1).astype(int), np.clip(cf, 0, NT - 1).astype(int)
cuerpo = Rr[np.clip(ri, 62, 314), ci]                                  # la tela de detrás del libro (la misma forma que en la espalda)
pieza = (y < 0) & (cf > Lc(r) - 4) & (cf < Rc(r) + 4) & (z > .86)
rig_ = np.where(pieza, sm(rad - cuerpo, .012, .03), 0.0)                # libro, manos, puños y mangas del frente
Rf = np.array([np.median(R[400:530, j]) for j in range(NT)]); pies = (z < .062) | ((z < .2) & (rad < .55 * Rf[np.clip(c, 0, NT - 1).astype(int)]))
s = .5 * sm(z, .97, .80) * (1 - sm(z, .73, .58)); h = sm(z, .73, .58)
s = np.where(pies, 0, s * (1 - rig_)); h = np.where(pies, 0, h)
def reparte(pref, peso):
    a = []
    for k in range(8):
        t = rig.matrix_world @ rig.data.bones[pref + str(k)].tail_local; a.append(np.arctan2(t.x, t.y))
    o = np.argsort(a); a = np.array(a)[o]; res = {}
    for i in range(8):
        i2 = (i + 1) % 8; ancho = (a[i2] - a[i]) % (2 * np.pi); f = ((th - a[i]) % (2 * np.pi)) / ancho; m = f < 1
        for k, q in ((o[i], 1 - f), (o[i2], f)):
            w = res.setdefault(pref + str(k), np.zeros(len(V))); w[m] += (peso * q)[m]
    return res
w = {**reparte('surp', s), **reparte('hem', h)}; w['root'] = 1 - s - h
body.vertex_groups.clear()
for b in rig.data.bones: body.vertex_groups.new(name=b.name)
for n_, q in w.items():
    g = body.vertex_groups[n_]
    for i in np.nonzero(q > 2e-3)[0]: g.add([int(i)], float(q[i]), 'REPLACE')
bpy.context.view_layer.objects.active = body; body.select_set(True)
bpy.ops.object.vertex_group_limit_total(group_select_mode='ALL', limit=4); bpy.ops.object.vertex_group_normalize_all(group_select_mode='ALL', lock_active=False)
mas4 = max(len(v.groups) for v in me.vertices); print('[CORO] vértices', len(V), 'huesos por vértice, máx.', mas4, 'con tela', int(((s + h) > .01).sum()))

bpy.ops.object.select_all(action='DESELECT'); body.select_set(True); rig.select_set(True); bpy.context.view_layer.objects.active = rig
bpy.ops.export_scene.fbx(filepath=out, use_selection=True, object_types={'ARMATURE', 'MESH'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL',
                         axis_forward='-Z', axis_up='Y', add_leaf_bones=False, use_armature_deform_only=False, bake_anim=False, mesh_smooth_type='FACE',
                         primary_bone_axis='Y', secondary_bone_axis='X', path_mode='COPY', embed_textures=True)
print('[CORO] exportado', out)

if shots:
    os.makedirs(shots, exist_ok=True); sc = bpy.context.scene
    for m, i in ((me.materials[0], im), (mat, I)):
        m.use_nodes = True; nt = m.node_tree; nt.nodes.clear(); o = nt.nodes.new('ShaderNodeOutputMaterial'); p = nt.nodes.new('ShaderNodeBsdfPrincipled'); t = nt.nodes.new('ShaderNodeTexImage'); t.image = i; nt.links.new(t.outputs[0], p.inputs['Base Color']); nt.links.new(p.outputs[0], o.inputs[0]); nt.nodes.active = t; p.inputs['Roughness'].default_value = .8
    cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.type = 'ORTHO'; cam.data.ortho_scale = 1.6
    sc.render.engine = 'BLENDER_WORKBENCH'; sh = sc.display.shading; sh.light = 'STUDIO'; sh.show_cavity = True; sc.render.resolution_x = sc.render.resolution_y = 900; sc.view_settings.view_transform = 'Standard'
    Z0 = [.78]
    def foto(n, a_, e=0, col='TEXTURE'):
        a_, e = np.radians(a_), np.radians(e); d = Vector((np.sin(a_) * np.cos(e), -np.cos(a_) * np.cos(e), np.sin(e))); cam.location = Vector((0, 0, Z0[0])) + d * 10; cam.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler(); sh.color_type = col; sc.render.filepath = os.path.join(shots, n + '.png'); bpy.ops.render.render(write_still=True)
    cam.data.ortho_scale = .8; foto('0a_cerca', 180); foto('0b_cerca', 125); cam.data.ortho_scale = .7; Z0[0] = 1.15; foto('0c_capa', 180); foto('0d_capa', 110); foto('0e_capa', 70); Z0[0] = .78; cam.data.ortho_scale = 1.6
    foto('1espalda', 180); foto('2espalda_gris', 180, 0, 'SINGLE'); foto('3esp34', 135, 5); foto('4lado', 270, 0)
    bpy.context.view_layer.objects.active = rig; bpy.ops.object.mode_set(mode='POSE')
    from mathutils import Quaternion
    def dobla(eje, gh, gs):                                            # toda la tela hacia un lado, al tope de sus muelles
        for pb in rig.pose.bones:
            g = gh if pb.name.startswith('hem') else gs if pb.name.startswith('surp') else None
            if g is None or pb.name.endswith('_end'): continue
            M3 = (rig.matrix_world @ pb.bone.matrix_local).to_3x3().normalized(); pb.rotation_mode = 'QUATERNION'; pb.rotation_quaternion = Quaternion(M3.inverted() @ Vector(eje), np.radians(g))
        bpy.context.view_layer.update()
    dobla((0, 1, 0), 12, 10); foto('5ladeada_esp', 180); foto('6ladeada_fr', 0)
    dobla((1, 0, 0), 12, 10); foto('7atras_lado', 90); foto('8atras_34', 145, 5)
