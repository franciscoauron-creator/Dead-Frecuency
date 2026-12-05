# Cortes horizontales del modelo de Meshy (escalado a 2,10 m, pies en z=0) para situar las articulaciones del rig.
import bpy, os, math
import numpy as np
from mathutils import Vector
D = r'D:\Juego de cloud\dead-frequency-unity\Arte\nuevo\oyente_meshy'
SRC = os.path.join(D, 'original', 'Meshy_AI_horror_creature_mesh_20261203_texture.fbx')
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=SRC)
ob = [o for o in bpy.context.scene.objects if o.type == 'MESH'][0]
M = ob.matrix_world
P = np.array([tuple(M @ v.co) for v in ob.data.vertices])
zmin, zmax = P[:, 2].min(), P[:, 2].max()
s = 2.10 / (zmax - zmin)
P = (P - np.array([0, 0, zmin])) * s
print('ESCALA', round(s, 4))
cell = 0.035
for z in np.arange(0.04, 2.10, 0.06):
    sl = P[np.abs(P[:, 2] - z) < 0.03]
    if len(sl) == 0: continue
    keys = {}
    for p in sl:
        keys.setdefault((int(math.floor(p[0] / cell)), int(math.floor(p[1] / cell))), []).append(p)
    # componentes conexas (vecindad 8, saltando 1 celda)
    seen = set(); comps = []
    for k in keys:
        if k in seen: continue
        st = [k]; seen.add(k); cur = []
        while st:
            c = st.pop(); cur.extend(keys[c])
            for dx in (-2, -1, 0, 1, 2):
                for dy in (-2, -1, 0, 1, 2):
                    n = (c[0] + dx, c[1] + dy)
                    if n in keys and n not in seen: seen.add(n); st.append(n)
        cur = np.array(cur)
        if len(cur) >= 6: comps.append(cur)
    comps.sort(key=lambda c: c[:, 0].mean())
    desc = ' | '.join('(%+.2f,%+.2f) w%.2f n%d' % (c[:, 0].mean(), c[:, 1].mean(), max(np.ptp(c[:, 0]), np.ptp(c[:, 1])), len(c)) for c in comps)
    print('Z %.2f: %s' % (z, desc))
print('FIN')
