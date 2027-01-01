# Mano derecha de Mikel agarrando la llave (29-12-2026). Los huesos del modelo rompen la malla al cerrar los dedos: aquí se parte
# de la postura de reposo, que está limpia, y se doblan solo el índice y el pulgar con pesos suaves según la distancia por la piel.
# Ejes locales: +X hacia donde apunta la llave, +Y la palma, +Z el lado del pulgar. El origen es el centro de la anilla.
import numpy as np, heapq
def mano_llave(nombre, idx=(38, 58, 30), pul=(0, 0, 0), sep=.0042):
    p, arm, mesh = mano(nombre); bpy.context.view_layer.update()
    ev = mesh.evaluated_get(bpy.context.evaluated_depsgraph_get()).data; co = np.array([mesh.matrix_world @ v.co for v in ev.vertices])
    B = np.array([F0, N0, F0.cross(N0)]); q = (co - np.array(R0)) @ B.T
    key = {}; rep = np.array([key.setdefault(tuple(np.round(c, 5)), i) for i, c in enumerate(q)]); ad = {}
    for e in mesh.data.edges:
        a_, b_ = int(rep[e.vertices[0]]), int(rep[e.vertices[1]])
        if a_ != b_: d_ = float(np.linalg.norm(q[a_] - q[b_])); ad.setdefault(a_, []).append((b_, d_)); ad.setdefault(b_, []).append((a_, d_))
    def geo(s):
        D = {s: 0.}; h = [(0., s)]
        while h:
            d, u = heapq.heappop(h)
            if d > D[u]: continue
            for v, w in ad.get(u, ()):
                if d + w < D.get(v, 9) and d + w < .16: D[v] = d + w; heapq.heappush(h, (d + w, v))
        return np.array([D.get(int(r), 9.) for r in rep])
    punta = lambda c: int(rep[np.argmin(np.linalg.norm(q - np.array(c), axis=1))])
    di, dp = geo(punta((.1571, -.011, .0326))), geo(punta((.0898, -.0075, .0629)))
    aro = lambda d, r: q[np.abs(d - r) < .004].mean(0)
    paso = lambda d, r, w: (lambda x: x * x * (3 - 2 * x))(np.clip((r + w - d) / (2 * w), 0, 1))
    def rot(eje, g):
        return np.array(Matrix.Rotation(radians(g), 3, V(*eje)))
    r = q.copy()
    def dobla(r, d, dist, ancho, eje, g, piv):      # gira lo que hay por delante de la articulación; de la base hacia la punta
        w = paso(d, dist, ancho)[:, None]; R = rot(eje, g); a_ = np.arange(len(r))
        G = [rot(eje, g * k / 20) for k in range(21)]; k = np.clip((w[:, 0] * 20).round().astype(int), 0, 20); out = r.copy()
        for n in range(1, 21):
            s = k == n; out[s] = (r[s] - piv) @ G[n].T + piv
        return out
    for dist, ancho, g in ((.078, .016, idx[0]), (.047, .011, idx[1]), (.026, .008, idx[2])):
        piv = r[np.abs(di - dist) < .004].mean(0); r = dobla(r, di, dist, ancho, (0, 0, 1), g, piv)
    lado = r[np.abs(di - .036) < .006]; obj = lado.mean(0); obj[2] = lado[:, 2].max()       # canto del índice, donde apoya la anilla
    base_p = r[np.abs(dp - .072) < .005].mean(0); yema = r[dp < .020]; c = yema.mean(0); baja = c[2] - yema[:, 2].min()
    meta = obj + np.array([-.002, 0, sep + baja]); u, v = c - base_p, meta - base_p; eje = np.cross(u, v); ang = np.degrees(np.arccos(np.dot(u, v) / np.linalg.norm(u) / np.linalg.norm(v)))
    r = dobla(r, dp, .070, .022, eje / np.linalg.norm(eje), ang, base_p); print('pulgar gira', round(ang, 1), 'base', base_p.round(3), 'meta', meta.round(3), 'yema', r[dp < .020].mean(0).round(3), 'largo', np.linalg.norm(u).round(3), np.linalg.norm(v).round(3))
    y_ = r[dp < .016].mean(0); org = np.array([y_[0] + .0035, y_[1] * .6 + obj[1] * .4, obj[2] + sep / 2]); r = r - org      # la yema pisa la anilla
    mesh.modifiers.clear(); mesh.parent = None; mesh.matrix_world = Matrix.Identity(4); mesh.data = mesh.data.copy(); bpy.data.objects.remove(arm); bpy.data.objects.remove(p)
    if mesh.data.shape_keys: mesh.shape_key_clear()
    mesh.data.vertices.foreach_set('co', r.astype('f').ravel()); mesh.data.update()
    try: bpy.context.view_layer.objects.active = mesh; mesh.select_set(True); bpy.ops.mesh.customdata_custom_splitnormals_clear()
    except RuntimeError as e: print(e)
    mesh.data.shade_smooth(); return mesh
def llave_vieja(laton):         # anilla en el origen, paletón hacia +X, plana en Z
    k = empty('llave', (0, 0, 0)); a_ = torus('ll_a', .0125, .0021, (0, 0, 0), laton, parent=k, seg=36); a_.scale = (1.12, .92, .9); rod('ll_c', (.0135, 0, 0), (.019, 0, 0), .0042, laton, parent=k); rod('ll_t', (.012, 0, 0), (.072, 0, 0), .0027, laton, parent=k)
    for dx, w in ((.056, .010), (.0615, .013), (.067, .009)): box('ll_d', (.0042, w, .0024), (dx, w / 2, 0), laton, parent=k)
    return k
