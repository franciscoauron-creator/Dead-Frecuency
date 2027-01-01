# Funciones que comparten las dos partes de la intro (cocina y fachada). Necesita PLANOS, INI, FIN, FPS, PAP y PROPS.
def fr(k, t): return int(round((INI[k] + t) * FPS)) + 1
def sm(x): x = max(0., min(1., x)); return x * x * (3 - 2 * x)
def V(*p): return Vector(p)

def imagen(nombre, archivo, cara=(.80, .74, .60), rug=.8, dorso=None):
    m = bpy.data.materials.new(nombre); m.use_nodes = True; N = m.node_tree.nodes; L = m.node_tree.links; b = N['Principled BSDF']
    uv = N.new('ShaderNodeTexCoord').outputs['UV']; t = N.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(os.path.join(PAP, archivo)); t.interpolation = 'Cubic'; L.new(uv, t.inputs[0]); tinta = t.outputs[0]
    if dorso:
        mp = N.new('ShaderNodeMapping'); mp.inputs['Scale'].default_value = (1, -1, 1); mp.inputs['Location'].default_value = (0, 1, 0); L.new(uv, mp.inputs[0])
        d = N.new('ShaderNodeTexImage'); d.image = bpy.data.images.load(os.path.join(PAP, dorso)); d.interpolation = 'Cubic'; L.new(mp.outputs[0], d.inputs[0])
        g = N.new('ShaderNodeNewGeometry'); tinta = mix(N, L, 'MIX', g.outputs['Backfacing'], tinta, d.outputs[0])
    nz = N.new('ShaderNodeTexNoise'); nz.inputs['Scale'].default_value = 6; nz.inputs['Detail'].default_value = 8; L.new(uv, nz.inputs[0])
    c = mix(N, L, 'MIX', nz.outputs[0], rgb(N, cara), rgb(N, tuple(x * .78 for x in cara)))
    L.new(mix(N, L, 'MIX', .05, mix(N, L, 'MULTIPLY', 1., c, tinta), rgb(N, (.03, .03, .03))), b.inputs['Base Color']); b.inputs['Roughness'].default_value = rug
    bn = N.new('ShaderNodeBump'); bn.inputs['Strength'].default_value = .12; bn.inputs['Distance'].default_value = .003; L.new(nz.outputs[0], bn.inputs['Height']); L.new(bn.outputs[0], b.inputs['Normal'])
    return m

def hoja(nombre, w, h, mat, nx=24, ny=18, onda=.002):   # papel tumbado, con uv y algo de ondulación
    bm = bmesh.new(); uvl = bm.loops.layers.uv.new('UV'); g = [[bm.verts.new(((i / nx - .5) * w, (j / ny - .5) * h, onda * (mt.sin(i * .7) + mt.cos(j * .9 + i * .2)))) for i in range(nx + 1)] for j in range(ny + 1)]
    for j in range(ny):
        for i in range(nx):
            f = bm.faces.new((g[j][i], g[j][i + 1], g[j + 1][i + 1], g[j + 1][i])); f.smooth = True
            for l, (u, v) in zip(f.loops, ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1))): l[uvl].uv = (u / nx, v / ny)
    o = from_bm(nombre, bm); o.data.materials.append(mat); return o

def torno(nombre, perfil, mat, loc, seg=48, parent=None):   # sólido de revolución
    bm = bmesh.new(); an = [[bm.verts.new((r * cos(2 * pi * i / seg), r * sin(2 * pi * i / seg), z)) for i in range(seg)] for r, z in perfil]
    for k in range(len(an) - 1):
        for i in range(seg): bm.faces.new((an[k][i], an[k][(i + 1) % seg], an[k + 1][(i + 1) % seg], an[k + 1][i])).smooth = True
    bm.faces.new(an[-1]).smooth = True; bm.faces.new(an[0][::-1]); bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    o = from_bm(nombre, bm); place(o, loc, parent=parent); o.data.materials.append(mat); return o

def tubo(nombre, pts, r, mat, parent=None, ciclo=False):
    cu = bpy.data.curves.new(nombre, 'CURVE'); cu.dimensions = '3D'; cu.bevel_depth = r; cu.bevel_resolution = 3; s = cu.splines.new('POLY'); s.points.add(len(pts) - 1)
    for p, q in zip(s.points, pts): p.co = (*q, 1)
    cu.materials.append(mat); o = link(bpy.data.objects.new(nombre, cu)); return place(o, (0, 0, 0), parent=parent)

def clave(o, prop, f, val, interp='BEZIER'):
    setattr(o, prop, val); o.keyframe_insert(prop, frame=f)

def visible(objs, tramos):      # solo se dibuja en esos planos
    for o in objs:
        for k, i, f in PLANOS: o.hide_render = k not in tramos; o.keyframe_insert('hide_render', frame=int(i * FPS) + 1)

def hijos(r): return [r] + [x for c in r.children for x in hijos(c)]

def _curvas(idb):
    ac = idb.animation_data.action
    if hasattr(ac, 'fcurves'): return list(ac.fcurves)
    return [fc for l in ac.layers for s in l.strips for b in s.channelbags for fc in b.fcurves]

def mano(nombre, manga=None):
    antes = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=PROPS + r'\mikel_brazos.fbx'); nu = [o for o in bpy.data.objects if o not in antes]
    arm = next(o for o in nu if o.type == 'ARMATURE'); mesh = next(o for o in nu if o.type == 'MESH'); T = r'D:\Juego de cloud\meshy_modelos\mikel_meshy_textures'
    for o in nu:
        if o not in (arm, mesh): bpy.data.objects.remove(o)
    m = bpy.data.materials.new('i_mano_' + nombre); m.use_nodes = True; N = m.node_tree.nodes; L = m.node_tree.links; b = N['Principled BSDF']
    c = N.new('ShaderNodeTexImage'); c.image = bpy.data.images.load(T + r'\base_color.png', check_existing=True); n = N.new('ShaderNodeTexImage'); n.image = bpy.data.images.load(T + r'\normal.png', check_existing=True); n.image.colorspace_settings.name = 'Non-Color'
    nm = N.new('ShaderNodeNormalMap'); L.new(n.outputs[0], nm.inputs['Color']); L.new(nm.outputs[0], b.inputs['Normal']); b.inputs['Roughness'].default_value = .62; col = c.outputs[0]
    if manga:   # tela azul oscura -> lana; la piel (rojiza y clara) se queda
        s = N.new('ShaderNodeSeparateColor'); L.new(col, s.inputs[0]); esp = math(N, L, 'GREATER_THAN', math(N, L, 'SUBTRACT', s.outputs[0], s.outputs[2]), .035); w = N.new('ShaderNodeTexWave'); w.inputs['Scale'].default_value = 60; w.inputs['Distortion'].default_value = 2; L.new(N.new('ShaderNodeTexCoord').outputs['Object'], w.inputs[0])
        col = mix(N, L, 'MIX', esp, mix(N, L, 'MIX', w.outputs[1], rgb(N, (.034, .009, .011)), rgb(N, (.054, .015, .018))), col)
    L.new(col, b.inputs['Base Color']); mesh.data.materials.clear(); mesh.data.materials.append(m); mesh.name = nombre
    p = empty(nombre + '_p', (0, 0, 0)); arm.parent = p; arm.rotation_mode = 'XYZ'; return p, arm, mesh
def dedos(arm, cierre, pulgar=None, frame=None):
    for b in arm.pose.bones:
        n = b.name[:-2]; g = None
        if n[:-1] in ('indice', 'corazon', 'anular', 'menique'): g = cierre if not isinstance(cierre, dict) else cierre.get(n[:-1], .3)
        elif n[:-1] == 'pulgar': g = pulgar if pulgar is not None else 0
        if g is None: continue
        b.rotation_mode = 'XYZ'; b.rotation_euler = (g * (.8, 1.0, .7)[int(n[-1]) - 1], 0, 0)
        if frame: b.keyframe_insert('rotation_euler', frame=frame)

R0 = V(-.2, -.42, -.15)                                             # muñeca en reposo
F0 = V(.05, -.05, -.07).normalized(); N0 = V(.02, .04, .03); N0 = (N0 - F0 * N0.dot(F0)).normalized()
def base(f, n): f = f.normalized(); n = (n - f * n.dot(f)).normalized(); s = f.cross(n); return Matrix((f, n, s)).transposed()
def poner(p, mun, hacia, palma, frame=None):                         # muñeca, hacia dónde van los dedos y hacia dónde mira la palma
    R = base(V(*hacia), V(*palma)) @ base(F0, N0).transposed(); p.rotation_mode = 'QUATERNION'; q = R.to_quaternion()
    if frame and p.animation_data and p.rotation_quaternion.dot(q) < 0: q.negate()
    p.rotation_quaternion = q; p.location = V(*mun) - R @ R0
    if frame: p.keyframe_insert('location', frame=frame); p.keyframe_insert('rotation_quaternion', frame=frame)
def pinza(p, arm, hacia, palma):                                     # de la muñeca al punto entre el índice y el pulgar, ya girada
    poner(p, (0, 0, 0), hacia, palma); bpy.context.view_layer.update(); w = lambda b: arm.matrix_world @ arm.pose.bones[b].tail
    return (w('indice3.R') + w('pulgar3.R')) / 2
def camara(k, pos, mira, lente, foco=None, f=2.8, vaiven=.0025):     # pos y mira: listas de (segundo, punto); foco: lista de (segundo, punto)
    cd = bpy.data.cameras.new('cam_' + k); c = link(bpy.data.objects.new('cam_' + k, cd)); cd.lens = lente; cd.clip_start = .01; cd.dof.use_dof = True; cd.dof.aperture_fstop = f; foco = foco or mira
    def en(l, t):
        if t <= l[0][0]: return V(*l[0][1])
        for (t0, p0), (t1, p1) in zip(l, l[1:]):
            if t <= t1: return V(*p0).lerp(V(*p1), sm((t - t0) / (t1 - t0)))
        return V(*l[-1][1])
    s = ord(k)
    for n in range(fr(k, 0), fr(k, FIN[k] - INI[k]) + 1):
        t = (n - fr(k, 0)) / FPS; p = en(pos, t) + V(mt.sin(t * 1.1 + s), mt.sin(t * .8 + 2 * s) * .6, mt.sin(t * 1.4 + 3 * s)) * vaiven; q = en(mira, t) + V(mt.sin(t * .7 + s), 0, mt.sin(t * .9 + 2 * s)) * vaiven
        c.location = p; c.rotation_mode = 'QUATERNION'; g = (q - p).to_track_quat('-Z', 'Y'); c.rotation_quaternion = g if n == fr(k, 0) or g.dot(ult) >= 0 else -g; ult = c.rotation_quaternion.copy()
        cd.dof.focus_distance = max(.02, (en(foco, t) - p).dot(c.rotation_quaternion @ V(0, 0, -1)))
        c.keyframe_insert('location', frame=n); c.keyframe_insert('rotation_quaternion', frame=n); cd.dof.keyframe_insert('focus_distance', frame=n)
    mk = scene.timeline_markers.new(k, frame=fr(k, 0)); mk.camera = c; return c
def de(*nombres): return [o for o in bpy.data.objects if o.name.split('.')[0] in nombres]
