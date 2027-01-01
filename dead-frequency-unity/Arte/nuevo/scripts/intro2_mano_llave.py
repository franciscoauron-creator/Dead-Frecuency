# Mano derecha de Mikel agarrando la llave. Usa la misma mano que el resto de la intro (intro2_figuras.py, dedos nuevos del 01-01-2027).
# Ejes locales: +X hacia donde apunta la llave, +Y la palma, +Z el lado del pulgar. El origen es el centro de la anilla.
def mano_llave(nombre, idx=(38, 58, 30), sep=.0042):
    r, org = postura(idx, sep); p, a_, m = mano(nombre + '_t'); mat = m.data.materials[0]; [bpy.data.objects.remove(o, do_unlink=True) for o in (m, a_, p)]
    o = hacer_mano(nombre, {'llave': (r - org, org * 0)}, mat=mat); o.shape_key_clear(); return o
def llave_vieja(laton):         # anilla en el origen, paletón hacia +X, plana en Z
    k = empty('llave', (0, 0, 0)); a_ = torus('ll_a', .0125, .0021, (0, 0, 0), laton, parent=k, seg=36); a_.scale = (1.12, .92, .9); rod('ll_c', (.0135, 0, 0), (.019, 0, 0), .0042, laton, parent=k); rod('ll_t', (.012, 0, 0), (.072, 0, 0), .0027, laton, parent=k)
    for dx, w in ((.056, .010), (.0615, .013), (.067, .009)): box('ll_d', (.0042, w, .0024), (dx, w / 2, 0), laton, parent=k)
    return k
