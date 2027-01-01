# La madre de Meshy (meshy_modelos/intro/madre_esqueleto.glb) movida con los movimientos de intro_figuras.Madre: mismo cuadro(), otra malla y otro esqueleto.
# Su esqueleto no trae dedos: sus manos se cortan bajo el puño y se ponen las de intro_figuras, que sí cierran. Los brazos salían cortos y se alargan (KB).
GLB_MADRE = r'D:\Juego de cloud\meshy_modelos\intro\madre_esqueleto.glb'; SC_M, KB = 1.03, 1.25
def limpia_mangas(o, im, brazo):      # la textura trae manchas blancas por dentro de las mangas: se tapan con el color de la lana
    me = o.data; w_, h_ = im.size; px = np.empty(w_ * h_ * 4, 'f'); im.pixels.foreach_get(px); px = px.reshape(h_, w_, 4); uv = me.uv_layers.active.data; toca = np.zeros((h_, w_), bool)
    for p in me.polygons:
        if not all(brazo[v] for v in p.vertices): continue
        q = np.array([uv[i].uv[:] for i in p.loop_indices]) * (w_, h_)
        for k in range(1, len(q) - 1):
            a, b, c = q[0], q[k], q[k + 1]; x0, y0 = np.floor(np.minimum(np.minimum(a, b), c)).astype(int) - 1; x1, y1 = np.ceil(np.maximum(np.maximum(a, b), c)).astype(int) + 1; X, Y = np.meshgrid(np.arange(x0, x1 + 1), np.arange(y0, y1 + 1)); d = (b[0] - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (b[1] - a[1])
            if abs(d) < 1e-9: continue
            u = ((X - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (Y - a[1])) / d; v = ((b[0] - a[0]) * (Y - a[1]) - (X - a[0]) * (b[1] - a[1])) / d; e_ = .25; m = (u > -e_) & (v > -e_) & (u + v < 1 + e_); toca[np.clip(Y[m], 0, h_ - 1), np.clip(X[m], 0, w_ - 1)] = True
    col = px[toca][:, :3]; med = np.median(col, 0); lum = px[..., :3].max(2); mal = toca & ((lum > med.max() * 1.9) | (px[..., 1] > med[1] + .10)); rn = np.random.default_rng(3); buenos = px[toca & ~mal][:, :3]
    print('INFO mangas', int(toca.sum()), 'manchados', int(mal.sum()), 'color', med.round(3)); px[mal, :3] = med + (buenos[rn.integers(0, len(buenos), int(mal.sum()))] - med) * .5; im.pixels.foreach_set(px.ravel()); im.update(); im.pack()
class MadreMeshy(Madre):
    def __init__(s):
        antes = set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=GLB_MADRE); nuevos = [o for o in bpy.data.objects if o not in antes]; bpy.context.view_layer.update()
        o = next(x for x in nuevos if x.type == 'MESH' and x.vertex_groups); a0 = next(x for x in nuevos if x.type == 'ARMATURE')
        P = {b.name: (a0.matrix_world @ b.head_local) * SC_M for b in a0.data.bones}; mw = o.matrix_world.copy(); me = o.data; n = len(me.vertices)
        co = np.zeros(n * 3, 'f'); me.vertices.foreach_get('co', co); co = (co.reshape(-1, 3) @ np.array(mw.to_3x3()).T + np.array(mw.translation)) * SC_M
        noms = [g.name for g in o.vertex_groups]; W = np.zeros((n, len(noms)))
        for v in me.vertices:
            for g in v.groups: W[v.index, g.group] = g.weight
        W /= np.maximum(W.sum(1, keepdims=True), 1e-6); w = lambda k: W[:, noms.index(k)]
        s.S0, s.E0, s.W0, s.U, s.U2, s.L = {}, {}, {}, {}, {}, {}; fuera = np.zeros(n, bool); mueve = np.zeros_like(co)
        for d, k in ((-1, 'Right'), (1, 'Left')):
            S, E, H = (np.array(P[k + x]) for x in ('Arm', 'ForeArm', 'Hand')); l1, l2 = np.linalg.norm(E - S), np.linalg.norm(H - E); u1, u2 = (E - S) / l1, (H - E) / l2; q = KB - 1
            mueve += w(k + 'Arm')[:, None] * q * np.maximum(0, (co - S) @ u1)[:, None] * u1 + w(k + 'ForeArm')[:, None] * (q * l1 * u1 + q * np.maximum(0, (co - E) @ u2)[:, None] * u2) + w(k + 'Hand')[:, None] * (q * l1 * u1 + q * l2 * u2)
            fuera |= ((co - H) @ u2 > .004) & (w(k + 'Hand') + w(k + 'ForeArm') > .5); E2 = S + u1 * l1 * KB; s.S0[d], s.E0[d], s.W0[d], s.U[d], s.U2[d], s.L[d] = V(*S), V(*E2), V(*(E2 + u2 * l2 * KB)), V(*u1), V(*u2), (l1 * KB, l2 * KB)
        co += mueve; o.parent = None; o.modifiers.clear(); o.matrix_world = Matrix.Identity(4); me.vertices.foreach_set('co', co.astype('f').ravel()); me.update()
        for x in me.materials[0].node_tree.nodes:
            if x.type == 'TEX_IMAGE' and x.image and x.image.size[0] > 2048: x.image.scale(2048, 2048)
        if 'madre' in os.path.basename(GLB_MADRE):      # a Mikel, que usa esta misma clase en correos, no le hace falta
            bs_ = next(x for x in me.materials[0].node_tree.nodes if x.type == 'BSDF_PRINCIPLED').inputs['Base Color']; br_ = (sum(w(k + p) for k in ('Right', 'Left') for p in ('Arm', 'ForeArm')) > .10) & ~fuera; nd_ = bs_.links[0].from_node
            while nd_.type != 'TEX_IMAGE': nd_ = next(l.from_node for i in nd_.inputs for l in i.links)
            limpia_mangas(o, nd_.image, br_); pb_ = bs_.node; [o_links.remove(l) for o_links in (me.materials[0].node_tree.links,) for l in list(pb_.inputs['Metallic'].links)]; pb_.inputs['Metallic'].default_value = 0; pb_.inputs['Specular IOR Level'].default_value = .16; tr_ = me.materials[0].node_tree; mr_ = tr_.nodes.new('ShaderNodeMath'); mr_.operation = 'MAXIMUM'; mr_.inputs[1].default_value = .62; tr_.links.new(pb_.inputs['Roughness'].links[0].from_socket, mr_.inputs[0]); tr_.links.new(mr_.outputs[0], pb_.inputs['Roughness'])
        bm = bmesh.new(); bm.from_mesh(me); bm.verts.ensure_lookup_table(); bmesh.ops.delete(bm, geom=[bm.verts[i] for i in np.where(fuera)[0]], context='VERTS'); bm.to_mesh(me); bm.free()
        try: bpy.context.view_layer.objects.active = o; bpy.ops.mesh.customdata_custom_splitnormals_clear()
        except RuntimeError: pass
        me.shade_smooth(); [bpy.data.objects.remove(x, do_unlink=True) for x in nuevos if x is not o]; o.name = 'madre_meshy'
        for x in me.materials[0].node_tree.nodes:       # 4096 llenaba la memoria de vídeo
            if x.type == 'TEX_IMAGE' and x.image and x.image.size[0] > 2048: x.image.scale(2048, 2048)
        s.P = P; s.J = {'hip': P['Hips'], 's2': P['Spine02'], 'sp': P['Spine01'], 'ch': P['Spine'], 'nk': P['neck'], 'hd': P['Head']}
        s.r = empty('MADRE', (0, 0, 0)); ad = bpy.data.armatures.new('madre_arm'); s.arm = link(bpy.data.objects.new('madre_arm', ad)); bpy.context.view_layer.objects.active = s.arm; bpy.ops.object.mode_set(mode='EDIT')
        for k in noms: e = ad.edit_bones.new(k); e.head = P[k]; e.tail = P[k] + V(0, 0, .06)
        bpy.ops.object.mode_set(mode='OBJECT'); s.rest = {b.name: b.matrix_local.copy() for b in ad.bones}; s.quat = {}
        m = o.modifiers.new('Esq', 'ARMATURE'); m.object = s.arm; m.use_deform_preserve_volume = True; o.parent = s.r; s.arm.parent = s.r; s.partes = [o]; s.manos = {}; s.largos = []; s.ang = {}
    def puno(s, o, izquierda=False):      # remate de punto que tapa la junta de la muñeca aunque se doble
        P, A = ejes_mano(o); e = ell('m_puno', (.032, .032, .032), tuple(P - A * LM_ * ESC), s.mat_puno, parent=o); g = e.vertex_groups.new(name='manga'); g.add(range(len(e.data.vertices)), 1, 'REPLACE'); m = e.modifiers.new('Muneca', 'ARMATURE'); m.object = bpy.data.objects[o['bisagra']]; return e
    def cuadro(s, f, t, pos, giro, incl=0, enc=0, cab=(0, 0, 0), hombro={}, manos={}, codo={}, tope={}, mesa={}):
        p = V(pos[0], pos[1], pos[2] if len(pos) > 2 else 0); a_ = getattr(s, 'ant', None); v = 0 if a_ is None else (p - a_).length * FPS; s.ant = p; s.vel = getattr(s, 'vel', 0) * .75 + .25 * v if a_ is not None else v
        s.fase = getattr(s, 'fase', 0) + v / FPS / .42 * pi; am = min(1, s.vel / .55); ph = s.fase; resp = mt.sin(t * 1.75); J_ = s.J; si, cs = mt.sin(ph), mt.cos(ph)
        M = Matrix.Translation(p) @ Matrix.Rotation(radians(giro), 4, 'Z'); s.r.rotation_mode = 'XYZ'; clave(s.r, 'location', f, p); clave(s.r, 'rotation_euler', f, (0, 0, radians(giro))); s.M = M
        lado = .016 * si * am + .006 * mt.sin(t * .8) * (1 - am); D = {}; base_ = Matrix.Translation(V(lado, 0, -.010 * am + .011 * mt.cos(2 * ph) * am))
        D['Hips'] = base_ @ _T(J_['hip'], _E(incl * .45 + 1.5 * am, 2.2 * si * am, 6 * cs * am)); D['Spine02'] = D['Hips'] @ _T(J_['s2'], _E(incl * .35 + enc * .2 + am, -.8 * si * am, -2 * cs * am))
        D['Spine01'] = D['Spine02'] @ _T(J_['sp'], _E(incl * .20 + enc * .35, -1.2 * si * am, -4 * cs * am)); D['ch'] = D['Spine'] = D['Spine01'] @ _T(J_['ch'], _E(enc * .45 - .7 * resp, -1.4 * si * am, -4 * cs * am))
        D['neck'] = D['ch'] @ _T(J_['nk'], _E(cab[0] * .4 - (incl + enc) * .25, cab[2] * .4, cab[1] * .4 + 2 * cs * am)); D['hd'] = D['Head'] = D['head_end'] = D['headfront'] = D['neck'] @ _T(J_['hd'], _E(cab[0] * .6 - (incl + enc) * .2 + .5 * resp, cab[2] * .6, cab[1] * .6 + 2 * cs * am)); s.D = D
        for d, k, K in ((-1, 'R', 'Right'), (1, 'L', 'Left')):
            # piernas: el muslo compensa la inclinación de la cadera y la rodilla dobla al adelantar el pie
            paso = d * cs * am; ade = d * -si * am; mus = D['Hips'] @ _T(s.P[K + 'UpLeg'], _E(-incl * .45 - 17 * paso - 9 * max(0, ade), 0, -5 * cs * am)); rod_ = mus @ _T(s.P[K + 'Leg'], _E(5 * am + 34 * max(0, ade), 0, 0)); D[K + 'UpLeg'] = mus; D[K + 'Leg'] = rod_; D[K + 'Foot'] = D[K + 'ToeBase'] = rod_ @ _T(s.P[K + 'Foot'], _E(12 * paso - 14 * max(0, ade), 0, 0))
            LB_, LA_ = s.L[d]; D[K + 'Shoulder'] = D['ch'] @ _T(s.P[K + 'Shoulder'], _E(0, -d * (hombro.get(k, 0) + .8 * resp), 0)); S = M @ (D[K + 'Shoulder'] @ s.S0[d]); Ry = M.to_3x3(); osc = -d * cs * am
            colg = S + Ry @ V(d * .060, -.040 + .085 * osc, -(LB_ + LA_) * .955 + .012 * abs(osc)); s.colg = (colg, Ry @ base_mano((d * .05, -.12 + .25 * osc, -1), (-d * 1, .25, 0))); W, R = manos[k](s) if k in manos else s.colg
            LA_ = LA_ + LM_ * ESC; W0, R0, dz = W, R, 0.      # el brazo apunta a la muñeca de verdad, no al arranque de la manga
            for vez in range(5):      # si la piel entra en la mesa después de girar la muñeca, la mano sube y el brazo se recalcula
                R = R0; PV = R @ ejes_mano(s.manos[k])[0]; W = W0 + V(0, 0, dz) + PV
                u = W - S; L_ = u.length; mx = LB_ + LA_ - .003
                if L_ > mx: s.largos.append((f, k, round(L_ - mx, 3))) if vez == 0 else None; u = u * (mx / L_); L_ = mx
                u.normalize(); c = max(-1, min(1, (LB_ ** 2 + L_ ** 2 - LA_ ** 2) / (2 * LB_ * L_))); cd_ = codo.get(k, (.45, .75, -.55)); po = Ry @ V(d * cd_[0], cd_[1], cd_[2]); po = (po - u * po.dot(u)).normalized(); El = S + u * (LB_ * c) + po * (LB_ * mt.sqrt(max(0, 1 - c * c))); W = S + u * L_
                ua = (W - El).normalized(); R = topa(s.manos[k], R, ua, tope.get(k, 55)); PV = R @ ejes_mano(s.manos[k])[0];
                if k not in mesa: break
                sube = (alza(s.manos[k], mesa[k], W - PV, R) - (W - PV)).z
                if sube < .0004: break
                dz += sube
            Mi = M.inverted(); S_, E_, W_ = Mi @ S, Mi @ El, Mi @ W; r0 = D[K + 'Shoulder'].to_3x3(); r1 = (r0 @ s.U[d]).rotation_difference(E_ - S_).to_matrix() @ r0; r2 = (r1 @ s.U2[d]).rotation_difference(W_ - E_).to_matrix() @ r1
            D[K + 'Arm'] = Matrix.Translation(S_) @ r1.to_4x4() @ Matrix.Translation(-s.S0[d]); D[K + 'ForeArm'] = D[K + 'Hand'] = Matrix.Translation(E_) @ r2.to_4x4() @ Matrix.Translation(-s.E0[d])
            if k in s.manos: pon_mano(s.manos[k], f, W - PV, R, (0, 0, 0)); dobla_manga(s.manos[k], f, R, ua); s.ang[(f, k)] = round(mt.degrees(ua.angle(R @ ejes_mano(s.manos[k])[1])))
        for n in s.rest: s._hueso(n, D[n], f)
        return D
