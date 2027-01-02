# El Oyente para el vídeo del final malo (02-01-2027). Necesita intro2_comun, intro2_figuras (curva, _T, _E) y numpy. Mira a -Y, como la madre.
# Cuerpo por cálculo, sin restricciones: dos piernas y el brazo largo con pisadas fijas en el suelo, columna que se dobla para pasar bajo el marco, cabeza que escucha y cables que cuelgan.
OY_BLEND = r'D:\Juego de cloud\dead-frequency-unity\Arte\nuevo\oyente_v3\oyente_v3.blend'; OY_TEX = r'D:\Juego de cloud\dead-frequency-unity\Arte\nuevo\oyente_v3\oyente_v3_tex.png'
class Oyente:
    COL = ('lumbar_01', 'lumbar_02', 'spine_01', 'spine_02', 'spine_03', 'spine_04'); LARGO = ['arm_long_0%d' % i for i in range(1, 7)]
    def __init__(s, escala=1.2):
        with bpy.data.libraries.load(OY_BLEND) as (de_, a_): a_.objects = ['oyente_rig', 'oyente_v3', 'oyente_v3_piezas']
        s.arm, s.cu, s.pz = [link(o) for o in a_.objects]; s.partes = [s.cu, s.pz];
        for v in s.pz.data.vertices[11954:12010]: v.co = v.co + (s.pz.matrix_world.to_3x3().inverted() @ V(0, 0, -.046))      # la chapa de la barbilla, más baja: tapaba media escala del dial
        s.r = empty('OYENTE', (0, 0, 0)); s.e = escala; s.arm.parent = s.r; s.arm.matrix_world = Matrix.Identity(4); s.r.scale = (escala,) * 3
        bpy.context.view_layer.objects.active = s.arm; bpy.ops.object.mode_set(mode='EDIT')
        eb = s.arm.data.edit_bones; s.padre = {b.name: b.parent.name if b.parent else None for b in eb}; s.h = {b.name: b.head.copy() for b in eb}; s.t = {b.name: b.tail.copy() for b in eb}
        for b in eb: b.use_connect = False
        for b in eb: b.parent = None
        bpy.ops.object.mode_set(mode='OBJECT'); s.rest = {b.name: b.matrix_local.copy() for b in s.arm.data.bones}; s.quat = {}
        for o in s.partes:
            o.data.shade_smooth()
            for m in o.modifiers:
                if m.type == 'ARMATURE': m.object = s.arm; m.use_deform_preserve_volume = True
        for n in s.cu.data.materials[0].node_tree.nodes:
            if n.type == 'TEX_IMAGE' and 'Image_0' in n.image.filepath: n.image = bpy.data.images.load(OY_TEX, check_existing=True)
            if n.type == 'TEX_IMAGE' and n.image.size[0] > 2048: n.image.scale(2048, 2048)
            if n.type == 'BSDF_PRINCIPLED': n.inputs['Roughness'].default_value = .42; n.inputs['Specular IOR Level'].default_value = .5
        s.orden = ['root', 'pelvis'] + [n for n in s.rest if n not in ('root', 'pelvis')]
        s.Lb = [(s.h[b] - s.h[a]).length for a, b in zip(s.LARGO, s.LARGO[1:])] + [(s.t['arm_long_06'] - s.h['arm_long_06']).length]
        s.dial(); s.corta()
    def dial(s):      # escala de sintonía encendida en rojo, con su aguja, sobre la que trae rota
        C = V(-.040, 0, 1.657); bpy.context.view_layer.update(); hit = [s.pz.ray_cast(V(C.x + dx, -2, C.z), V(0, 1, 0)) for dx in (-.03, 0, .03, .05)]; y = min(h[1].y for h in hit if h[0]); C.y = y - .004; s.C = C
        s.cara = empty('OY_dial', (0, 0, 0)); s.cara.parent = s.arm; s.cara.matrix_parent_inverse = Matrix.Identity(4); s.cara.rotation_mode = 'QUATERNION'; s.cero = Matrix.Translation(C) @ Matrix.Rotation(radians(-6), 4, 'Y')
        ro = bpy.data.materials.new('oy_dial'); ro.use_nodes = True; N, L = ro.node_tree.nodes, ro.node_tree.links; b = N['Principled BSDF']; b.inputs['Base Color'].default_value = (.05, .004, .003, 1); b.inputs['Roughness'].default_value = .25; b.inputs['Emission Color'].default_value = (1, .035, .012, 1); s.em = b.inputs['Emission Strength']
        ne = material('oy_tinta', (.004, .002, .002), .6, grime=0, ao=False); ag = bpy.data.materials.new('oy_aguja'); ag.use_nodes = True; q = ag.node_tree.nodes['Principled BSDF']; q.inputs['Base Color'].default_value = (.9, .8, .6, 1); q.inputs['Emission Color'].default_value = (1, .55, .30, 1); s.em2 = q.inputs['Emission Strength']
        P = [box('oy_d', (.150, .006, .050), (0, 0, 0), ro, bevel=.003, parent=s.cara)]
        for i in range(25): P.append(box('oy_d', (.0011, .0016, .013 if i % 4 == 0 else .007), (-.066 + i * .0055, -.0036, .014), ne, parent=s.cara))
        for i, tx in enumerate(('530', '700', '900', '1030', '1300', '1610')): P.append(text('oy_d', tx, (-.060 + i * .0238, -.0036, -.004), .010, ne, extrude=.0003, parent=s.cara))
        s.ag = box('oy_ag', (.0020, .0024, .044), (0, -.0062, 0), ag, parent=s.cara); P.append(s.ag); s.partes += P
        s.luz = light('oy_luz', 'AREA', (0, 0, 0), 0, (1, .05, .02), size=.13); s.luz.parent = s.cara; s.luz.matrix_parent_inverse = Matrix.Identity(4); s.luz.location = (0, -.012, 0); s.luz.rotation_euler = (radians(90), 0, 0); s.luz.data.size_y = .05 if hasattr(s.luz.data, 'size_y') else 0
        s.val = light('oy_val', 'POINT', (0, 0, 0), 0, (1, .22, .05), size=.03); s.val.parent = s.cara; s.val.matrix_parent_inverse = Matrix.Identity(4); s.val.location = (-.09, .03, .30)
    def corta(s): s.quat = {}; s.qd = None; s.pies = None; s.ult = None; s.avisos = []; s.pisadas = []
    def _hueso(s, n, D, f):
        L_ = s.rest[n].inverted() @ D @ s.rest[n]; pb = s.arm.pose.bones[n]; q = L_.to_quaternion(); a_ = s.quat.get(n)
        if a_ and a_.dot(q) < 0: q.negate()
        s.quat[n] = q; pb.rotation_mode = 'QUATERNION'; pb.location = L_.to_translation(); pb.rotation_quaternion = q; pb.keyframe_insert('location', frame=f); pb.keyframe_insert('rotation_quaternion', frame=f)
    def arco(s, S, T, lado):      # el brazo largo: arco liso de largo fijo entre el hombro y la punta, doblado hacia arriba
        pes = (.5, 1., 1.15, .9, .55); d = T - S; c = min(d.length, sum(s.Lb) * .995)
        def cad(k):
            a, p, P = 0, V(0, 0, 0), [V(0, 0, 0)]
            for i, l in enumerate(s.Lb): a -= k * pes[i - 1] if i else 0; p = p + V(cos(a), mt.sin(a), 0) * l; P.append(p)
            return P
        lo, hi = 0., 1.25
        for _ in range(26):
            m = (lo + hi) / 2
            if cad(m)[-1].length > c: lo = m
            else: hi = m
        P = cad(lo); g = mt.atan2(P[-1].y, P[-1].x); u = d.normalized(); w = V(0, 0, 1) + lado; w = (w - u * w.dot(u)).normalized()
        return [S + u * (q.x * cos(-g) - q.y * mt.sin(-g)) + w * (q.x * mt.sin(-g) + q.y * cos(-g)) for q in P]
    def ideal(s, k, M, ade): p = {'L': V(.22, .02, 0), 'R': V(-.26, .10, 0), 'A': V(*s.mano_rep, 0)}[k] + V(0, -ade, 0); w = M @ p; return V(w.x, w.y, 0)
    # rep: dónde apoya la mano larga respecto al cuerpo: delante, para caber por la puerta
    def cuadro(s, f, t, pos, giro, agacha=0, cab=(0, 0, 0), luz=0, aguja=0, mano=None, ladea=0, valv=None, rep=(-.50, -.95)):
        # pos (x, y) en metros del mundo; agacha 0..1; cab (baja, gira, ladea) en grados; luz 0..1; aguja -1..1; mano: punto del mundo para la punta del brazo largo (o None: anda con él)
        s.mano_rep = tuple(rep); p = V(pos[0], pos[1], 0); M = Matrix.Translation(p) @ Matrix.Rotation(radians(giro), 4, 'Z') @ Matrix.Scale(s.e, 4); Mi = M.inverted(); s.M = M; s.r.rotation_mode = 'XYZ'; clave(s.r, 'location', f, p); clave(s.r, 'rotation_euler', f, (0, 0, radians(giro)))
        v = V(0, 0, 0) if s.ult is None else (p - s.ult) * FPS; s.ult = p; s.vel = v if s.pies is None else s.vel * .8 + v * .2; vl = (Mi.to_3x3() @ s.vel * s.e); ade = -vl.y * .30
        if s.pies is None: s.pies = {k: {'p': s.ideal(k, M, 0), 't0': None} for k in 'LRA'}
        T = .46; mueve = [k for k, q in s.pies.items() if q['t0'] is not None]
        for k, q in s.pies.items():      # un apoyo cada vez; el que más lejos se ha quedado
            if q['t0'] is not None:
                x = (t - q['t0']) / T; q['b'] = s.ideal(k, M, ade + .1 * (ade > .01)) if x < .55 else q['b']
                if x >= 1: q['p'] = q['b']; q['t0'] = None; s.pisadas.append((f, k))
        if not [1 for q in s.pies.values() if q['t0'] is not None]:
            dist = sorted(((s.ideal(k, M, ade) - q['p']).length, k) for k, q in s.pies.items() if not (k == 'A' and mano is not None))
            if dist and dist[-1][0] > .17: q = s.pies[dist[-1][1]]; q['t0'] = t; q['a'] = q['p'].copy(); q['b'] = s.ideal(dist[-1][1], M, ade)
        def pie(k):
            q = s.pies[k]
            if q['t0'] is None: return q['p'].copy()
            x = (t - q['t0']) / T; return q['a'].lerp(q['b'], sm(x)) + V(0, 0, (.16 if k == 'A' else .11) * mt.sin(pi * min(1, max(0, x))) ** 1.3)
        carga = {k: (0 if s.pies[k]['t0'] is None else mt.sin(pi * min(1, (t - s.pies[k]['t0']) / T))) for k in 'LRA'}; s.ld = getattr(s, 'ld', 0) * .85 + .15 * (carga['L'] - carga['R']); H = s.h; resp = mt.sin(t * 1.3); D = {'root': Matrix.Identity(4)}
        D['pelvis'] = Matrix.Translation(V(-.035 * s.ld, .10 * agacha, -.02 - .20 * agacha + .006 * resp - .012 * max(carga.values()))) @ _T(H['pelvis'], _E(14 * agacha + 4, 3 * s.ld, ladea * .2)); ant = 'pelvis'
        for n, k in zip(s.COL, (.08, .10, .18, .22, .22, .20)): D[n] = D[ant] @ _T(H[n], _E(k * (58 * agacha + 10 + 1.5 * resp), k * (-5 * s.ld), k * ladea)); ant = n
        D['neck'] = D['spine_04'] @ _T(H['neck'], _E(cab[0] * .4 - 26 * agacha, cab[2] * .4, cab[1] * .45)); D['head'] = D['neck'] @ _T(H['head'], _E(cab[0] * .6 - 30 * agacha, cab[2] * .6, cab[1] * .55))
        for k, d in (('L', 1), ('R', -1)):      # piernas de dos huesos
            a, b, c = 'leg_%s_thigh' % k, 'leg_%s_shin' % k, 'leg_%s_knuckle' % k; S = D['pelvis'] @ H[a]; tob = Mi @ pie(k); W = V(tob.x, tob.y, tob.z + H[c].z); l1, l2 = (H[b] - H[a]).length, (H[c] - H[b]).length; u = W - S; L_ = u.length
            if L_ > (l1 + l2) * .998: s.avisos.append((f, k, round(L_ - l1 - l2, 3))); L_ = (l1 + l2) * .998
            u.normalize(); q = (l1 ** 2 + L_ ** 2 - l2 ** 2) / (2 * l1 * L_); q = max(-1, min(1, q)); po = V(d * .25, -1, .1); po = (po - u * po.dot(u)).normalized(); E_ = S + u * l1 * q + po * l1 * mt.sqrt(1 - q * q); W = S + u * L_
            r0 = D['pelvis'].to_3x3(); r1 = (r0 @ (H[b] - H[a])).rotation_difference(E_ - S).to_matrix() @ r0; r2 = (r1 @ (H[c] - H[b])).rotation_difference(W - E_).to_matrix() @ r1
            D[a] = Matrix.Translation(S) @ r1.to_4x4() @ Matrix.Translation(-H[a]); D[b] = Matrix.Translation(E_) @ r2.to_4x4() @ Matrix.Translation(-H[b]); alza_ = 1 if s.pies[k]['t0'] is not None else 0; rk = Matrix.Rotation(radians(16 * carga[k]), 3, 'X'); D[c] = Matrix.Translation(W) @ rk.to_4x4() @ Matrix.Translation(-H[c])
        S = D['spine_04'] @ H['arm_long_01']; G = Mi @ (V(*mano) if mano is not None else pie('A') + V(0, 0, .05 * s.e)); P = s.arco(S, G, V(min(0, rep[0] + .12) * .9, 0, 0)); r = D['spine_04'].to_3x3(); tips = [H[n] for n in s.LARGO] + [s.t['arm_long_06']]
        for i, n in enumerate(s.LARGO): r = (r @ (tips[i + 1] - tips[i])).rotation_difference(P[i + 1] - P[i]).to_matrix() @ r; D[n] = Matrix.Translation(P[i]) @ r.to_4x4() @ Matrix.Translation(-tips[i])
        s.codo = [M @ q for q in P]
        for n, k in (('arm_short_L_01', 6), ('arm_short_L_02', 12), ('arm_short_L_03', 10), ('arm_mini_01', 7), ('arm_mini_02', 14), ('arm_mini_03', 18), ('tail_01', 5), ('tail_02', 7), ('tail_03', 9)):
            pa = s.padre[n]; fa = sum(map(ord, n)); D[n] = D[pa] @ _T(H[n], _E(k * .5 * mt.sin(t * 1.1 + fa) - (18 * agacha if n.endswith('_01') and 'arm' in n else 0), 0, k * .4 * mt.sin(t * .83 + fa * 1.7)))
        cv = Mi.to_3x3() @ s.vel
        for n in [x for x in s.orden if x.startswith('cable')]:      # cuelgan a plomo y se quedan un poco atrás al andar
            pa = s.padre[n]; A = D[pa] @ H[n]; r0 = D[pa].to_3x3(); u0 = (r0 @ (s.t[n] - H[n])).normalized(); i = int(n[-1]); fa = ord(n[6]); ab = V(.05 * mt.sin(t * 1.9 + fa + i) - cv.x * .25, .05 * mt.sin(t * 1.5 + fa * 2 + i) - cv.y * .25, -1).normalized(); u = u0.lerp(ab, .55 if i == 1 else .9).normalized(); D[n] = Matrix.Translation(A) @ (u0.rotation_difference(u).to_matrix() @ r0).to_4x4() @ Matrix.Translation(-H[n])
        H_ = D['head'] @ s.cero; clave(s.cara, 'location', f, H_.to_translation()); q_ = H_.to_quaternion(); q_ = -q_ if s.qd and s.qd.dot(q_) < 0 else q_; s.qd = q_.copy(); clave(s.cara, 'rotation_quaternion', f, q_)
        for n in s.orden: s._hueso(n, D.get(n, D['root']), f)
        s.D = D; s.em.default_value = 9 * luz; s.em.keyframe_insert('default_value', frame=f); s.em2.default_value = 14 * luz; s.em2.keyframe_insert('default_value', frame=f); s.luz.data.energy = 2.6 * luz; s.luz.data.keyframe_insert('energy', frame=f); s.val.data.energy = .9 * (luz * .6 if valv is None else valv); s.val.data.keyframe_insert('energy', frame=f)
        clave(s.ag, 'location', f, (.064 * aguja, -.0062, 0)); return M @ D['head'] @ s.C
