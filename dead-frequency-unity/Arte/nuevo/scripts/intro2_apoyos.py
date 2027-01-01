# Comprobador de apoyos (fran, 01-01-2027: la olla y la cafetera flotaban). No graba: monta un escenario y mira, en los fotogramas que se le digan,
# qué piezas a la vista quedan en el aire (AIRE: hueco hasta lo que tienen debajo, sin tocar nada) y qué piezas pequeñas se cruzan con otras (CRUCE).
# AP_GUION=<guion> AP_FR=<f,f,…> blender -b --python intro2_apoyos.py -- <argumentos del guion con los fotogramas en blanco>
import os, sys
_g = os.environ['AP_GUION']; exec(compile(open(os.path.join(r'D:\Juego de cloud\dead-frequency-unity\Arte\nuevo\scripts', _g), encoding='utf-8').read(), _g, 'exec'), globals())
import numpy as np, mathutils
from bpy_extras.object_utils import world_to_camera_view as _wc
_NO = ('gota', 'luz_', 'cielo', 'muro', 'lluvia', 'nieb', 'x_nb', 'noche', 'halo', 'velo', 'cristal', 'vaho', 'humo', 'll_', 'cable', 'salpica', 'monte', 'hierba', 'h1', 'h2', 'pil')
def _fam(o):
    while o.parent: o = o.parent
    return o.name
for _f in [int(x) for x in os.environ['AP_FR'].split(',')]:
    scene.frame_set(_f); mk_ = [m for m in sorted(scene.timeline_markers, key=lambda m: m.frame) if m.frame <= _f][-1]; cam_ = mk_.camera; dg = bpy.context.evaluated_depsgraph_get(); T = {}; gr = []
    for o in bpy.data.objects:
        if o.type != 'MESH' or o.hide_render or o.name.startswith(('h_', 'h1', 'h2')) or o.name not in scene.objects: continue
        ev = o.evaluated_get(dg); me = ev.to_mesh(); n_ = len(me.vertices)
        if n_ and len(me.polygons):
            if len(me.polygons) > 250000: gr.append(o.name); ev.to_mesh_clear(); continue
            co = np.empty(n_ * 3, 'f'); me.vertices.foreach_get('co', co); M_ = np.array(ev.matrix_world); co = co.reshape(-1, 3) @ M_[:3, :3].T + M_[:3, 3]; T[o.name] = [co, [tuple(p.vertices) for p in me.polygons], None, co.min(0), co.max(0), _fam(o)]
        ev.to_mesh_clear()
    def arb(n):
        t = T[n]
        if t[2] is None: t[2] = mathutils.bvhtree.BVHTree.FromPolygons(t[0].tolist(), t[1])
        return t[2]
    aire, cruce = [], set()
    for n, t in T.items():
        if n.startswith(_NO): continue
        v = _wc(scene, cam_, Vector(((t[3] + t[4]) / 2).tolist()))
        if v.z < 0 or not (-.05 < v.x < 1.05 and -.05 < v.y < 1.05) or v.z > 40: continue
        caja = [(m, u) for m, u in T.items() if m != n and (u[3] <= t[4] + .002).all() and (u[4] >= t[3] - .002).all()]
        toca = [(m, len(arb(n).overlap(arb(m)))) for m, u in caja]; toca = [q for q in toca if q[1]]
        if (t[4] - t[3]).max() < .6:
            for m, k in toca:
                if T[m][5] != t[5] and k > 6 and not m.startswith(_NO): cruce.add((min(n, m), max(n, m), k))
        if toca: continue
        base = t[0][t[0][:, 2] < t[3][2] + .004]; base = base[np.random.default_rng(0).permutation(len(base))[:40]]; best, q = 9, ''
        for p in base:
            for m, u in T.items():
                if m == n or u[3][2] > p[2] + .002 or (u[3][:2] > p[:2]).any() or (u[4][:2] < p[:2]).any(): continue
                h = arb(m).ray_cast(Vector((float(p[0]), float(p[1]), float(p[2]) + .004)), Vector((0, 0, -1)))
                if h[0] is not None and h[3] - .004 < best: best, q = h[3] - .004, m
        cerca = min([9] + [arb(m).find_nearest(Vector(c.tolist()), .05)[3] or 9 for m, u in T.items() if m != n and (u[3] <= t[4] + .01).all() and (u[4] >= t[3] - .01).all() for c in t[0][:: max(1, len(t[0]) // 150)]])
        if best > .0025 and cerca > .0025: aire.append((round(best * 1000, 1), n, q, round(min(cerca, 9) * 1000, 1), ((t[3] + t[4]) / 2).round(2).tolist()))
    print('APF', _f, mk_.name, len(T), 'piezas; sin mirar por grandes:', gr)
    for a_ in sorted(aire, reverse=True): print('AIRE', _f, *a_)
    for c_ in sorted(cruce, key=lambda c: -c[2]): print('CRUCE', _f, *c_)
