# Comprobador de la película: con QUE = rev:<planos>[:<cada cuántos fotogramas>] no graba; mide en cada plano
#  1) cuánto se mete cada cosa que se mueve dentro de las demás, 2) ángulos y giros por fotograma, 3) saltos de objetos, 4) pies que patinan.
from mathutils.bvhtree import BVHTree
import numpy as np, time as _tm
_p = QUE.split(':'); QUIEN = _p[1] if len(_p) > 1 and _p[1] else ''.join(INI); PASO_ = int(_p[2]) if len(_p) > 2 and _p[2].isdigit() else 3; TOL = .003
NO = ('vaho', 'humo', 'nieb', 'lluvia', 'gota', 'halo', 'velo', 'luz_pueblo', 'cable', 'cam', 'l_', 'lamp', 'bombilla', 'pantalla', 'ropa', 'liq', 'cristal', 'monte', 'hierba', 'cab', 'mano_molde', 'mano_tmp', 'i_', 'f_luz')
PIEZA = lambda o: o.name.split('.')[0]
def fam(o):      # a qué cosa pertenece: el objeto de arriba del todo
    while o.parent: o = o.parent
    return o.name
def pts(o, dg):
    ev = o.evaluated_get(dg); me = ev.to_mesh(); n = len(me.vertices); co = np.empty(n * 3, 'f'); me.vertices.foreach_get('co', co); M = np.array(ev.matrix_world); co = co.reshape(-1, 3) @ M[:3, :3].T + M[:3, 3]; tri = [tuple(p.vertices) for p in me.polygons] if len(me.polygons) < 400000 else []; ev.to_mesh_clear(); return co, tri
solo_mano = {}
def filtro(o, n):      # de las manos, solo la piel: la manga va unida al brazo
    if o.name not in solo_mano:
        g = o.vertex_groups.get('mano'); m = None
        if g: m = np.zeros(n, bool); [m.__setitem__(v.index, True) for v in o.data.vertices for q in v.groups if q.group == g.index and q.weight > .95] if len(o.data.vertices) == n else None
        solo_mano[o.name] = m if m is not None and m.any() else None
    return solo_mano[o.name]
from bpy_extras.object_utils import world_to_camera_view
def _cam(): return [m.camera for m in sorted(scene.timeline_markers, key=lambda m: m.frame) if m.frame <= scene.frame_current][-1]
CONTACTO = {('carta', 'mk_der'): 'pinza la carta', ('carta', 'buzon_c'): 'ya cae dentro del buzón', ('f_h', 'mano_v'): 'sujeta la ficha', ('f_e', 'mano_v'): 'sujeta la ficha', ('f_p', 'mano_v'): 'sujeta la ficha', ('ll_c', 'mano_buzon'): 'coge la llavecita', ('mm_izq', 'aur_madre_m'): 'agarra el auricular', ('mm_izq', 'aur_colgado_m'): 'lo descuelga', ('mm_der', 'aur_mikel_m'): 'agarra el auricular', ('mm_der', 'periodico'): 'pinza la hoja', ('mm_der', 'p_vacio_f'): 'sujeta el borde'}; OCULTO = {'G': 8.25}      # agarres mirados a ojo; tras la puerta cerrada no se ve nada
CORTES = {'K': (3.2, 6.4)}      # cambios de noche dentro de un plano
def encuadre(p):      # lo que la cámara no ve no cuenta
    c = _cam(); q = world_to_camera_view(scene, c, V(*p)); return q.z > 0 and -.04 < q.x < 1.04 and -.04 < q.y < 1.04
def dentro(P):
    c = _cam(); M = np.array(c.matrix_world.inverted()); q = P @ M[:3, :3].T + M[:3, 3]; e = [V(*x) for x in c.data.view_frame(scene=scene)]; z = -e[0].z; mx, my = max(abs(v.x) for v in e) / z * 1.08, max(abs(v.y) for v in e) / z * 1.08; d = -q[:, 2]; return (d > 0) & (np.abs(q[:, 0]) < mx * d) & (np.abs(q[:, 1]) < my * d)
def revisa(k):
    t0 = _tm.time(); F = list(range(fr(k, 0), fr(k, FIN[k] - INI[k]), PASO_)); F = [f for f in F if f < fr(k, OCULTO.get(k, 999))]; malo = {}; pos = {}; fijo = {}
    def vis(o): return o.type == 'MESH' and o.visible_get() and not o.hide_render and not PIEZA(o).startswith(NO) and len(o.data.polygons)
    scene.frame_set(F[0]); a0 = {o.name: o.matrix_world.copy() for o in bpy.data.objects}; mov = set()
    for f in F[::max(1, len(F) // 12)] + [F[-1]]:
        scene.frame_set(f)
        for o in bpy.data.objects:
            if o.type != 'MESH' or PIEZA(o).startswith(NO): continue
            if any(m.type == 'ARMATURE' for m in o.modifiers) or max(abs(x - y) for r, q in zip(o.matrix_world, a0[o.name]) for x, y in zip(r, q)) > 1e-4: mov.add(o.name)
    for o in bpy.data.objects:      # suelo bajo los pies: a qué altura queda de verdad
        if o.name.startswith('carr') and k == 'R' and o.type == 'MESH': print('SUELO', [(y, [round(h[1].z, 3) if h[0] else None for h in (o.ray_cast(o.matrix_world.inverted() @ V(x, y, 3), V(0, 0, -1)) for x in (-.5, -.35, -.2))]) for y in (1.5, 4, 8)])
    for f in F:
        scene.frame_set(f); dg = bpy.context.evaluated_depsgraph_get(); V_ = [o for o in bpy.data.objects if vis(o)]; mv = [o for o in V_ if o.name in mov]; D = {o.name: pts(o, dg) for o in mv}; caja = {n: (d[0].min(0) - .01, d[0].max(0) + .01) for n, d in D.items()}; arb = {}
        for o in mv: pos.setdefault(o.name, []).append((f, D[o.name][0].mean(0)))
        for b in V_:
            if b.name in mov: cb = caja[b.name]
            else:
                if b.name not in fijo:
                    c = np.array([b.matrix_world @ V(*q) for q in b.bound_box]); fijo[b.name] = [(c.min(0) - .01, c.max(0) + .01), None]
                cb = fijo[b.name][0]
            for a_ in mv:
                if a_ is b or {PIEZA(a_), PIEZA(b)} in ({'mano_v', 'puno_v'}, {'mano_v', 'manga_v'}) or 'carr' == PIEZA(b) or fam(a_) == fam(b) and not (filtro(a_, len(D[a_.name][0])) is not None) : continue
                ca = caja[a_.name]
                if (ca[0] > cb[1]).any() or (cb[0] > ca[1]).any(): continue
                P = D[a_.name][0]; m = filtro(a_, len(P)); P = P[m] if m is not None else P; P = P[((P > cb[0]) & (P < cb[1])).all(1)]
                if not len(P): continue
                if len(P) > 4000: P = P[::len(P) // 4000 + 1]
                if b.name in mov:
                    if b.name not in arb: arb[b.name] = BVHTree.FromPolygons(D[b.name][0].tolist(), D[b.name][1])
                    T_ = arb[b.name]
                else:
                    if fijo[b.name][1] is None: c, tr = pts(b, dg); fijo[b.name][1] = BVHTree.FromPolygons(c.tolist(), tr)
                    T_ = fijo[b.name][1]
                peor = 0; don = None; nd = 0; P = P[dentro(P)]
                for x_, y_ in ((a_, b), (b, a_)):      # la manga y la mano se unen en la muñeca: eso no es un cruce
                    if x_.name.startswith(('mm_', 'mk_')) and y_.name.startswith(('madre_meshy', 'mikel_c', 'm_puno')): P = P[np.linalg.norm(P - np.array(x_.matrix_world @ ejes_mano(x_)[0]), axis=1) > .115]
                for p in P:
                    q, nn, i, d = T_.find_nearest(p, .06)
                    if q is None or d < TOL: continue
                    if (V(*p) - q).dot(nn) < -.6 * d:
                        # de verdad dentro: un rayo hacia fuera también sale por una cara vista desde dentro
                        h = T_.ray_cast(p, nn, .5)
                        if h[0] is not None and h[1].dot(nn) > 0: nd += 1; (peor, don) = (d, p) if d > peor else (peor, don)
                if nd > 2: e = malo.setdefault((a_.name, b.name), [0, 0, None, 0, f, f]); e[3] += 1; e[5] = f; (e.__setitem__(slice(0, 3), [peor, f, [round(float(x), 3) for x in don]]) if peor > e[0] else None)
    print('REV', k, 'fotogramas', len(F), 'se mueven', len(mov), 'tiempo', round(_tm.time() - t0))
    for (a_, b), (d, f, p, n, f0, f1) in sorted(malo.items(), key=lambda q: -q[1][0]): print('REV', k, ('CONTACTO (%s)' % (CONTACTO.get((a_.split('.')[0], b.split('.')[0])) or CONTACTO.get((b.split('.')[0], a_.split('.')[0]))) if (a_.split('.')[0], b.split('.')[0]) in CONTACTO or (b.split('.')[0], a_.split('.')[0]) in CONTACTO else 'DENTRO') + ' %.1f mm' % (d * 1000), a_, 'en', b, '| peor f%d (%.2f s)' % (f, (f - fr(k, 0)) / FPS), 'en', p, '| %d muestras, f%d-f%d' % (n, f0, f1))
    # saltos en todos los fotogramas: aceleración de cada pieza suelta
    LI = [o for o in bpy.data.objects if o.name in mov and vis(o)]; T3_ = {o.name: [] for o in LI}
    for f in range(fr(k, 0), fr(k, FIN[k] - INI[k])):
        scene.frame_set(f); [T3_[o.name].append(np.array(o.matrix_world.translation)) for o in LI if f < fr(k, OCULTO.get(k, 999))]
    for n, l in T3_.items():
        a_ = np.linalg.norm(np.diff(np.array(l), 2, axis=0), axis=1) * 1000; C_ = [fr(k, c_) - fr(k, 0) for c_ in CORTES.get(k, ())]
        for c_ in C_: a_[max(0, c_ - 3):c_ + 2] = 0
        if len(a_) and a_.max() > 20 and not (k == 'G' and n.startswith('g_')): print('REV', k, 'TIRÓN', n, 'f%d' % (fr(k, 0) + 1 + int(a_.argmax())), round(float(a_.max()), 1), 'mm/fotograma²')
    # articulaciones y giros por fotograma
    for ar in [o for o in bpy.data.objects if o.type == 'ARMATURE' and any(c.type == 'MESH' and c.name in mov and any(m.type == 'ARMATURE' and m.object == o for m in c.modifiers) for c in bpy.data.objects)]:
        ant = {}; mx = {}; ang = {}; pies = []
        for f in range(fr(k, 0), min(fr(k, FIN[k] - INI[k]), fr(k, OCULTO.get(k, 999)))):
            if any(f == fr(k, c_) for c_ in CORTES.get(k, ())): ant = {}
            scene.frame_set(f); pb = ar.pose.bones; R = {b.name: (ar.matrix_world @ b.matrix).to_quaternion() for b in pb}; RR = {b.name: b.bone.matrix_local.to_quaternion() for b in pb}
            for n, q in R.items():
                if n in ant: g = mt.degrees(ant[n].rotation_difference(q).angle); g = min(g, 360 - g); mx[n] = max(mx.get(n, (0, 0)), (g, f))
            ant = R
            for pa, hi, lim in (('Spine', 'Head', 80), ('LeftArm', 'LeftForeArm', 150), ('RightArm', 'RightForeArm', 150), ('LeftUpLeg', 'LeftLeg', 140), ('RightUpLeg', 'RightLeg', 140), ('manga', 'mano', 80)):
                if pa in R and hi in R:
                    q = (RR[pa].inverted() @ RR[hi]).inverted() @ (R[pa].inverted() @ R[hi]); g = mt.degrees(q.angle); g = min(g, 360 - g); ang[(pa, hi)] = max(ang.get((pa, hi), (0, 0, lim)), (g, f, lim))
            if 'LeftToeBase' in R: pies.append([list(ar.matrix_world @ pb[n].head) for n in ('LeftToeBase', 'RightToeBase')])
        for (pa, hi), (g, f, lim) in ang.items(): print('REV', k, 'ÁNGULO', ar.name, pa, hi, round(g), 'f%d' % f, 'MAL' if g > lim else 'bien')
        gi = sorted(((g, f, n) for n, (g, f) in mx.items()), reverse=True)[:3]; print('REV', k, 'GIRO/fotograma', ar.name, [(round(g, 1), 'f%d' % f, n) for g, f, n in gi], 'MAL' if any(g > (45 if 'Toe' in n or 'Foot' in n else 20 if n == 'manga' else 16) for n, (g, f) in mx.items()) else 'bien')
        if pies:
            pi_ = np.array(pies); peor = 0
            for j in (0, 1):
                z = pi_[:, j, 2]; ap = z < z.min() + .012; v = np.linalg.norm(np.diff(pi_[:, j, :2], axis=0), axis=1) * FPS; v = v[ap[1:] & ap[:-1]]; peor = max(peor, float(np.median(v)) if len(v) else 0)
            print('REV', k, 'PIES', ar.name, 'patinan a', round(peor, 3), 'm/s en apoyo')
def sigue(l):      # sigue:<objeto>:<ini>-<fin>  por dónde pasa el centro de una pieza, fotograma a fotograma
    n, r = l.split(':'); a_, b_ = map(int, r.split('-'))
    for f in range(a_, b_ + 1): scene.frame_set(f); print('SIGUE', f, [round(x, 3) for x in bpy.data.objects[n].matrix_world.translation])
def mira(l):      # mira:<fotograma>@x,y,z@x,y,z;...  vista libre de un momento, para entender un fallo
    scene.timeline_markers.clear(); cd = bpy.data.cameras.new('libre'); c = link(bpy.data.objects.new('libre', cd)); cd.lens = 35; cd.clip_start = .01; scene.render.resolution_percentage = 50; scene.render.use_motion_blur = False; scene.view_settings.exposure = 1.2; sol = light('l_libre', 'AREA', (0, 0, 0), 25, size=1.)
    for q in l.split(';'):
        f, p, t = q.split('@'); p, t = [V(*map(float, x.split(','))) for x in (p, t)]; scene.frame_set(int(f)); c.location = p; c.rotation_euler = (t - p).to_track_quat('-Z', 'Y').to_euler(); sol.location = p + V(0, 0, .3); aim(sol, t); scene.camera = c; scene.render.filepath = os.path.join(OUT, 'c_%s_%d.png' % (f, l.split(';').index(q))); bpy.ops.render.render(write_still=True)
if QUE == 'mira:luces':
    for o in bpy.data.objects:
        if o.type == 'LIGHT': print('REV LUZ', o.name, o.data.type, round(o.data.energy, 1), [round(x, 2) for x in o.data.color], [round(x, 1) for x in o.matrix_world.translation - V(ex, vy, 0)])
    for m in bpy.data.materials:
        if m.use_nodes:
            for n in m.node_tree.nodes:
                if n.type == 'BSDF_PRINCIPLED' and n.inputs['Emission Strength'].default_value > 0 and n.inputs['Emission Color'].default_value[1] > n.inputs['Emission Color'].default_value[0]: print('REV EMITE', m.name, [round(x, 2) for x in n.inputs['Emission Color'].default_value], n.inputs['Emission Strength'].default_value, [o.name for o in bpy.data.objects if o.type == 'MESH' and m.name in [q.name for q in o.data.materials if q]][:4])
elif QUE.startswith('mira:sigue:'): sigue(QUE[11:])
elif QUE.startswith('mira'): mira(QUE.split(':', 1)[1])
else: [revisa(k_) for k_ in QUIEN]
