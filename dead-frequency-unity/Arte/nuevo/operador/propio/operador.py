# El Operador (29-12-2026): modelo propio hecho en Blender, sin material de terceros.
# blender -b -P operador.py -- <carpeta de salida> [--rapido]     [blender = herramientas\blender.ps1]
#   --rapido: solo el modelo y las vistas de revisión (sin hornear texturas ni exportar).
# Sale: operador.fbx (una malla con esqueleto), operador_base/normal/mask.png, operador.blend y vistas op_*.png.
# Convención: metros, origen entre los pies, frente -Y de Blender. La postura encorvada es la de reposo.
# Huesos: los mismos nombres que Locutor/Kila (Marcha.cs los busca) + carrete_a, carrete_b, manivela, ojo.
import bpy, bmesh, sys, os, math, random
from mathutils import Vector as V, Matrix, noise
import numpy as np

args = sys.argv[sys.argv.index('--') + 1:]
OUT = os.path.abspath(args[0]); RAPIDO = '--rapido' in args
os.makedirs(OUT, exist_ok=True)
random.seed(1983)
bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene

# ------------------------------------------------------------------ Esqueleto (x>0 = su izquierda)
J = {
    'cadera': V((0, 0.03, 1.00)), 'cintura': V((0, 0.05, 1.16)), 'pecho': V((0, -0.02, 1.38)), 'cuello': V((0, -0.13, 1.56)),
    'nuca': V((0, -0.24, 1.63)), 'cabeza': V((0, -0.36, 1.70)),
    'hombro.L': V((0.185, -0.08, 1.52)), 'codo.L': V((0.33, -0.33, 1.22)), 'muneca.L': V((0.17, -0.70, 1.33)), 'mano.L': V((0.14, -0.79, 1.37)),
    'hombro.R': V((-0.185, -0.08, 1.52)), 'codo.R': V((-0.47, -0.10, 1.27)), 'muneca.R': V((-0.29, -0.36, 1.585)), 'mano.R': V((-0.215, -0.405, 1.655)),
    'muslo.L': V((0.085, 0.03, 0.97)), 'rodilla.L': V((0.10, -0.05, 0.53)), 'tobillo.L': V((0.095, 0.04, 0.085)), 'punta.L': V((0.115, -0.12, 0.03)),
    'muslo.R': V((-0.085, 0.03, 0.97)), 'rodilla.R': V((-0.10, -0.04, 0.53)), 'tobillo.R': V((-0.095, 0.05, 0.085)), 'punta.R': V((-0.12, -0.11, 0.03)),
}
CAM = V((0, -0.42, 1.735))             # centro del cuerpo de la cámara
REEL_A, REEL_B = V((0.0, -0.50, 1.945)), V((0.0, -0.265, 1.955))
CRANK = V((-0.105, -0.40, 1.71))       # eje de la manivela, en el costado derecho
LENS_Y = CAM.y - 0.29                  # boca del objetivo


# ------------------------------------------------------------------ Herramientas de malla
def obj_from_bm(bm, name):
    me = bpy.data.meshes.new(name); bm.normal_update(); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(name, me); sc.collection.objects.link(o); return o


def spline(pts, n):
    """Catmull-Rom por los puntos (lista de Vector o tuplas de números) con n pasos por tramo."""
    P = [np.array(p, float) for p in pts]; P = [2 * P[0] - P[1]] + P + [2 * P[-1] - P[-2]]; out = []
    for i in range(1, len(P) - 2):
        for k in range(n):
            t = k / n; a, b, c, d = P[i - 1:i + 3]
            out.append(0.5 * ((2 * b) + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    out.append(P[-2]); return out


def tube(bm, pts, rad, seg=16, sub=5, side=V((1, 0, 0)), cap=True, arc=None):
    """Tubo por pts con radio (r) o (r_lado, r_frente). arc=(a0,a1) en grados: abierto (0 = lado, 90 = atrás)."""
    R = [(r, r) if not isinstance(r, (tuple, list)) else tuple(r) for r in rad]
    data = spline([tuple(p) + r for p, r in zip(pts, R)], sub)
    C = [V(d[:3]) for d in data]; rings = []
    for i, d in enumerate(data):
        tan = (C[min(i + 1, len(C) - 1)] - C[max(i - 1, 0)]).normalized()
        s = (side - tan * side.dot(tan)); s = s.normalized() if s.length > 1e-4 else tan.orthogonal().normalized()
        f = tan.cross(s).normalized(); ring = []
        n = seg if arc is None else seg + 1
        for k in range(n):
            a = 2 * math.pi * k / seg if arc is None else math.radians(arc[0] + (arc[1] - arc[0]) * k / seg)
            ring.append(bm.verts.new(C[i] + s * math.cos(a) * max(d[3], 1e-4) + f * math.sin(a) * max(d[4], 1e-4)))
        rings.append(ring)
    for r0, r1 in zip(rings, rings[1:]):
        for k in range(len(r0) if arc is None else len(r0) - 1):
            bm.faces.new((r0[k], r0[(k + 1) % len(r0)], r1[(k + 1) % len(r0)], r1[k]))
    if cap and arc is None:
        bm.faces.new(rings[0][::-1]); bm.faces.new(rings[-1])
    return rings


def ball(bm, c, r, u=20, v=14, rot=None):
    r = (r, r, r) if not isinstance(r, tuple) else r
    m = Matrix.Translation(c) @ (rot or Matrix()) @ Matrix.Diagonal((*r, 1))
    return bmesh.ops.create_uvsphere(bm, u_segments=u, v_segments=v, radius=1, matrix=m)['verts']


def box(bm, c, size, rot=None, bevel=0.0, seg=2):
    b2 = bmesh.new()
    bmesh.ops.create_cube(b2, size=1, matrix=Matrix.Diagonal((*size, 1)))
    if bevel: bmesh.ops.bevel(b2, geom=b2.edges[:], offset=bevel, segments=seg, affect='EDGES', profile=0.6)
    b2.transform(Matrix.Translation(c) @ (rot or Matrix()))
    me = bpy.data.meshes.new('t'); b2.to_mesh(me); b2.free(); bm.from_mesh(me); bpy.data.meshes.remove(me)


def cyl(bm, c, axis, r, h, seg=32, r2=None, bevel=0.0):
    b2 = bmesh.new()
    bmesh.ops.create_cone(b2, cap_ends=True, segments=seg, radius1=r, radius2=r if r2 is None else r2, depth=h)
    if bevel:
        e = [x for x in b2.edges if len(x.link_faces) == 2 and any(len(f.verts) > 4 for f in x.link_faces)]
        bmesh.ops.bevel(b2, geom=e, offset=bevel, segments=2, affect='EDGES')
    b2.transform(Matrix.Translation(c) @ V(axis).to_track_quat('Z', 'Y').to_matrix().to_4x4())
    me = bpy.data.meshes.new('t'); b2.to_mesh(me); b2.free(); bm.from_mesh(me); bpy.data.meshes.remove(me)


def act(o):
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o


def apply_mod(o, kind, **kw):
    m = o.modifiers.new('m', kind)
    for k, v in kw.items(): setattr(m, k, v)
    act(o); bpy.ops.object.modifier_apply(modifier=m.name)


def organic(bm, name, voxel, smooth=6, tris=None, fn=None):
    """Funde las piezas en una sola superficie, la suaviza, le da relieve (fn(co, normal) → metros) y la aligera."""
    o = obj_from_bm(bm, name)
    apply_mod(o, 'REMESH', mode='VOXEL', voxel_size=voxel)
    apply_mod(o, 'SMOOTH', factor=0.5, iterations=smooth)
    if fn:
        me = o.data; N = [v.normal.copy() for v in me.vertices]
        for v, n in zip(me.vertices, N): v.co = v.co + n * fn(v.co, n)
        me.update()
    if tris:
        me = o.data; me.calc_loop_triangles(); k = tris / max(1, len(me.loop_triangles))
        if k < 1: apply_mod(o, 'DECIMATE', ratio=k)
    for p in o.data.polygons: p.use_smooth = True
    return o


def fbm(p, s, o=4): return noise.fractal(p * s, 1.0, 2.0, o)          # aprox. -1..1
def ridge(p, s): return 1 - abs(noise.noise(p * s)) * 2                 # crestas en 1


def near(p, name, r):
    return math.exp(-((p - J[name]).length / r) ** 2)


def wrinkles(amp, joints):
    """Arrugas de tela: pliegues atravesados que se marcan en las articulaciones."""
    def f(p, n):
        w = 0.35 + sum(k * near(p, j, r) for j, r, k in joints)
        q = V((p.x * 0.7 + p.z * 0.35, p.y * 0.7, p.z * 1.5)) + noise.noise_vector(p * 6) * 0.05
        return amp * w * (max(0, ridge(q, 9)) ** 2 * 0.9 - 0.3 + 0.35 * fbm(p, 16, 3))
    return f


# ------------------------------------------------------------------ Materiales (nodos; luego se hornean)
def mat(name, build):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree; nt.nodes.clear(); L = nt.links
    out = nt.nodes.new('ShaderNodeOutputMaterial'); bs = nt.nodes.new('ShaderNodeBsdfPrincipled'); L.new(bs.outputs[0], out.inputs[0])
    geo = nt.nodes.new('ShaderNodeNewGeometry').outputs['Position']

    class N:
        @staticmethod
        def rgb(c):
            n = nt.nodes.new('ShaderNodeRGB'); n.outputs[0].default_value = (*c, 1); return n.outputs[0]

        @staticmethod
        def val(x):
            n = nt.nodes.new('ShaderNodeValue'); n.outputs[0].default_value = x; return n.outputs[0]

        @staticmethod
        def pos(scale=(1, 1, 1)):
            n = nt.nodes.new('ShaderNodeMapping'); L.new(geo, n.inputs[0]); n.inputs['Scale'].default_value = scale; return n.outputs[0]

        @staticmethod
        def noise(s, detail=6, rough=0.6, vec=None, dist=0.0):
            n = nt.nodes.new('ShaderNodeTexNoise'); L.new(vec or geo, n.inputs['Vector'])
            n.inputs['Scale'].default_value = s; n.inputs['Detail'].default_value = detail; n.inputs['Roughness'].default_value = rough
            n.inputs['Distortion'].default_value = dist; return n.outputs[0]

        @staticmethod
        def voro(s, vec=None, feature='DISTANCE_TO_EDGE'):
            n = nt.nodes.new('ShaderNodeTexVoronoi'); n.feature = feature; L.new(vec or geo, n.inputs['Vector']); n.inputs['Scale'].default_value = s; return n.outputs[0]

        @staticmethod
        def ramp(x, a, b, ca=0.0, cb=1.0):
            n = nt.nodes.new('ShaderNodeMapRange'); L.new(x, n.inputs[0]); n.clamp = True
            for i, v in enumerate((a, b, ca, cb)): n.inputs[i + 1].default_value = v
            return n.outputs[0]

        @staticmethod
        def math(op, a, b=None):
            n = nt.nodes.new('ShaderNodeMath'); n.operation = op
            for i, x in enumerate((a, b)):
                if x is None: continue
                if isinstance(x, (int, float)): n.inputs[i].default_value = x
                else: L.new(x, n.inputs[i])
            return n.outputs[0]

        @staticmethod
        def mix(f, a, b):
            n = nt.nodes.new('ShaderNodeMixRGB')
            for i, x in enumerate((f, a, b)):
                if isinstance(x, tuple): n.inputs[i].default_value = (*x, 1)
                elif isinstance(x, (int, float)): n.inputs[i].default_value = x
                else: L.new(x, n.inputs[i])
            return n.outputs[0]

        @staticmethod
        def axis(i):
            n = nt.nodes.new('ShaderNodeSeparateXYZ'); L.new(geo, n.inputs[0]); return n.outputs[i]

        @staticmethod
        def attr(name, comp='Fac'):
            n = nt.nodes.new('ShaderNodeAttribute'); n.attribute_name = name; return n.outputs[comp]

    col, metal, rough, bump, strength = build(N)
    L.new(col, bs.inputs['Base Color'])
    L.new(metal if not isinstance(metal, (int, float)) else N.val(metal), bs.inputs['Metallic'])
    L.new(rough if not isinstance(rough, (int, float)) else N.val(rough), bs.inputs['Roughness'])
    if bump is not None:
        b = nt.nodes.new('ShaderNodeBump'); b.inputs['Strength'].default_value = 1.0; b.inputs['Distance'].default_value = strength
        L.new(bump, b.inputs['Height']); L.new(b.outputs[0], bs.inputs['Normal'])
    return m


def m_piel(N):
    man = N.ramp(N.noise(7, 5), 0.42, 0.62); poro = N.noise(140, 3); venas = N.ramp(N.voro(16, N.pos((1, 1, 0.45))), 0.0, 0.05, 1, 0)
    c = N.mix(man, (0.30, 0.285, 0.26), (0.17, 0.155, 0.145))
    c = N.mix(N.math('MULTIPLY', venas, 0.35), c, (0.10, 0.07, 0.085))
    hollin = N.ramp(N.noise(4.5, 8, 0.7), 0.53, 0.66)
    c = N.mix(N.math('MULTIPLY', hollin, 0.8), c, (0.025, 0.021, 0.02))
    c = N.mix(N.math('MULTIPLY', N.attr('quemado'), 0.9), c, (0.055, 0.02, 0.014))
    grieta = N.math('MULTIPLY', N.ramp(N.voro(95, N.pos((1, 1, 0.55))), 0, 0.05, 1, 0), N.ramp(N.noise(9, 4), 0.45, 0.65))     # reseca solo a trozos
    fibra = N.noise(55, 6, 0.65, N.pos((1, 1, 0.25)))
    return c, 0.0, N.ramp(man, 0, 1, 0.60, 0.42), N.math('SUBTRACT', N.math('ADD', N.math('MULTIPLY', poro, 0.35), fibra), N.math('MULTIPLY', grieta, 0.6)), 0.0022


def m_camisa(N):
    suc = N.noise(5, 8, 0.65); sudor = N.ramp(N.noise(3.2, 4), 0.47, 0.60)
    c = N.mix(sudor, (0.40, 0.345, 0.225), (0.21, 0.155, 0.080))
    c = N.mix(N.ramp(suc, 0.47, 0.66), c, (0.045, 0.037, 0.030))
    trama = N.math('ADD', N.noise(420, 1, 0.5, N.pos((1, 1, 0.15))), N.noise(420, 1, 0.5, N.pos((0.15, 0.15, 1))))
    return c, 0.0, 0.88, trama, 0.0007


def m_chaleco(N):
    c = N.mix(N.ramp(N.noise(6, 8, 0.65), 0.40, 0.66), (0.115, 0.10, 0.062), (0.030, 0.026, 0.020))
    c = N.mix(N.ramp(N.noise(24, 6, 0.7), 0.60, 0.72), c, (0.22, 0.19, 0.13))
    return c, 0.0, 0.84, N.math('ADD', N.noise(300, 1, 0.5, N.pos((1, 1, 0.3))), N.noise(30, 4)), 0.0009


def m_pana(N):
    ang = N.math('ARCTAN2', N.axis(1), N.math('SUBTRACT', N.math('ABSOLUTE', N.axis(0)), 0.092))
    raya = N.math('SINE', N.math('MULTIPLY', ang, 46.0))
    c = N.mix(N.ramp(N.noise(6, 8, 0.65), 0.38, 0.68), (0.085, 0.052, 0.030), (0.022, 0.017, 0.014))
    c = N.mix(N.ramp(raya, -1, 1, 0.35, 0.0), c, (0.012, 0.009, 0.007))
    return c, 0.0, 0.9, raya, 0.0012


def m_zapato(N):
    c = N.mix(N.ramp(N.noise(14, 8, 0.7), 0.48, 0.66), (0.020, 0.014, 0.011), (0.085, 0.07, 0.055))
    return c, 0.0, N.ramp(N.noise(14, 8, 0.7), 0.4, 0.66, 0.38, 0.85), N.noise(60, 6), 0.0008


def m_metal(N):
    desc = N.ramp(N.noise(17, 9, 0.72), 0.555, 0.585)                    # pintura saltada
    oxid = N.ramp(N.noise(9, 7, 0.7), 0.52, 0.66)
    c = N.mix(desc, (0.013, 0.013, 0.014), (0.34, 0.32, 0.29))
    c = N.mix(N.math('MULTIPLY', oxid, 0.75), c, (0.085, 0.034, 0.015))
    r = N.mix(desc, (0.42,) * 3, (0.32,) * 3); r = N.mix(oxid, r, (0.85,) * 3)
    return c, N.math('MULTIPLY', desc, N.math('SUBTRACT', 1.0, oxid)), r, N.math('SUBTRACT', N.noise(90, 4), N.math('MULTIPLY', desc, 1.2)), 0.0008


def m_aluminio(N):
    ra = N.noise(60, 5, 0.6, N.pos((0.2, 1, 1)))
    c = N.mix(N.ramp(N.noise(10, 8, 0.7), 0.46, 0.68), (0.42, 0.40, 0.37), (0.07, 0.05, 0.035))
    return c, 0.9, N.ramp(ra, 0.3, 0.7, 0.28, 0.55), ra, 0.0003


def m_pelicula(N):
    # atributo «film» = (u a lo ancho 0..1, v a lo largo en fotogramas)
    n = N.attr('film', 'Vector')
    sep = n.node.id_data.nodes.new('ShaderNodeSeparateXYZ'); n.node.id_data.links.new(n, sep.inputs[0])
    u, v = sep.outputs[0], sep.outputs[1]
    borde = N.math('GREATER_THAN', N.math('ABSOLUTE', N.math('SUBTRACT', u, 0.5)), 0.34)
    dentro = N.math('LESS_THAN', N.math('ABSOLUTE', N.math('SUBTRACT', u, 0.5)), 0.45)
    perf = N.math('MULTIPLY', N.math('MULTIPLY', borde, dentro), N.math('LESS_THAN', N.math('FRACT', N.math('MULTIPLY', v, 2.0)), 0.45))
    foto = N.math('MULTIPLY', N.math('SUBTRACT', 1.0, borde), N.math('GREATER_THAN', N.math('FRACT', v), 0.14))
    c = N.mix(foto, (0.012, 0.007, 0.005), (0.075, 0.036, 0.018))
    c = N.mix(perf, c, (0.42, 0.36, 0.27))
    return c, 0.0, 0.22, None, 0


def liso(c, metal, rough): return lambda N: (N.rgb(c), metal, rough, None, 0)


def m_ojo(N):
    d = N.attr('iris')                                                   # 0 en el centro de la pupila, 1 atrás
    ven = N.ramp(N.voro(110), 0.0, 0.07, 1, 0)
    c = N.mix(N.math('MULTIPLY', ven, 0.75), (0.40, 0.33, 0.24), (0.22, 0.02, 0.014))
    c = N.mix(N.ramp(d, 0.21, 0.24, 1, 0), c, (0.19, 0.22, 0.17))
    c = N.mix(N.ramp(d, 0.09, 0.11, 1, 0), c, (0.002, 0.002, 0.002))
    return c, 0.0, 0.05, None, 0


M = {
    'piel': mat('piel', m_piel), 'camisa': mat('camisa', m_camisa), 'chaleco': mat('chaleco', m_chaleco), 'pana': mat('pana', m_pana),
    'zapato': mat('zapato', m_zapato), 'metal': mat('metal', m_metal), 'aluminio': mat('aluminio', m_aluminio), 'pelicula': mat('pelicula', m_pelicula),
    'ojo': mat('ojo', m_ojo), 'negro': mat('negro', liso((0.004, 0.0035, 0.0035), 0, 0.7)), 'boca': mat('boca', liso((0.035, 0.006, 0.006), 0, 0.3)),
    'dientes': mat('dientes', liso((0.33, 0.27, 0.15), 0, 0.35)), 'hilo': mat('hilo', liso((0.02, 0.014, 0.012), 0, 0.8)),
    'papel': mat('papel', liso((0.46, 0.41, 0.30), 0, 0.6)), 'rojo': mat('rojo', liso((0.30, 0.02, 0.018), 0, 0.5)),
    'cristal': mat('cristal', liso((0.55, 0.62, 0.62), 0, 0.08)), 'goma': mat('goma', liso((0.03, 0.027, 0.025), 0, 0.75)),
    'herida': mat('herida', liso((0.075, 0.008, 0.007), 0, 0.25)),
}
pil = bpy.data.materials.new('piloto'); pil.use_nodes = True
_p = next(n for n in pil.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
_p.inputs['Base Color'].default_value = (0.5, 0.01, 0.01, 1)
_p.inputs['Emission Color'].default_value = (1, 0.03, 0.02, 1); _p.inputs['Emission Strength'].default_value = 14
PIEZAS = []        # (objeto, pesos: función(co) → {hueso: peso} o nombre de hueso)


def pieza(o, m, w):
    o.data.materials.clear(); o.data.materials.append(M[m] if m in M else pil); PIEZAS.append((o, w)); return o


# ------------------------------------------------------------------ Pesos
SEG = {
    'root': (J['cadera'] - V((0, 0, 0.06)), J['cadera']), 'spine': (J['cadera'], J['cintura'] + V((0, -0.01, 0.07))), 'chest': (J['cintura'] + V((0, -0.01, 0.07)), J['cuello']),
    'neck': (J['cuello'], J['nuca']), 'head': (J['nuca'], CAM + V((0, -0.1, 0))),
}
for s in 'LR':
    SEG['shoulder.' + s] = (J['pecho'] + V((0.04 if s == 'L' else -0.04, -0.05, 0.12)), J['hombro.' + s])
    SEG['arm.' + s] = (J['hombro.' + s], J['codo.' + s]); SEG['forearm.' + s] = (J['codo.' + s], J['muneca.' + s])
    SEG['hand.' + s] = (J['muneca.' + s], J['mano.' + s] + (J['mano.' + s] - J['muneca.' + s]))
    SEG['thigh.' + s] = (J['muslo.' + s], J['rodilla.' + s]); SEG['shin.' + s] = (J['rodilla.' + s], J['tobillo.' + s])
    SEG['foot.' + s] = (J['tobillo.' + s], J['punta.' + s])


def seg_dist(p, a, b):
    ab = b - a; t = max(0, min(1, (p - a).dot(ab) / max(ab.length_squared, 1e-9))); return (p - (a + ab * t)).length


def pesos(names):
    def f(p):
        ns = [n for n in names if not (n.endswith('.L') and p.x < -0.004) and not (n.endswith('.R') and p.x > 0.004)] or names
        ds = sorted((seg_dist(p, *SEG[n]), n) for n in ns)[:3]
        ws = [1 / (d + 0.004) ** 4 for d, _ in ds]; t = sum(ws)
        return {n: w / t for (_, n), w in zip(ds, ws) if w / t > 0.02}
    return f


TORSO = ['spine', 'chest', 'root', 'shoulder.L', 'shoulder.R']
BRAZOS = ['arm.L', 'arm.R', 'forearm.L', 'forearm.R', 'hand.L', 'hand.R']
PIERNAS = ['root', 'thigh.L', 'thigh.R', 'shin.L', 'shin.R', 'foot.L', 'foot.R']

# ------------------------------------------------------------------ Piel: cuello, cara, antebrazos, manos, pie descalzo
bm = bmesh.new()
tube(bm, [J['pecho'] + V((0, 0.0, 0.10)), J['cuello'], J['nuca'], J['cabeza'] + V((0, 0.02, -0.03))], [(0.085, 0.07), (0.058, 0.056), (0.050, 0.052), (0.055, 0.06)], side=V((1, 0, 0)))
for sx in (-1, 1):      # tendones del cuello, tirantes por el peso
    tube(bm, [V((sx * 0.055, -0.09, 1.50)), V((sx * 0.053, -0.185, 1.565)), V((sx * 0.050, -0.30, 1.625))], [0.013, 0.010, 0.013], seg=8)
ball(bm, V((0, -0.325, 1.705)), (0.080, 0.100, 0.112))                          # cráneo
ball(bm, V((0, -0.285, 1.66)), (0.066, 0.075, 0.075))
tube(bm, [V((0.066, -0.305, 1.655)), V((0.058, -0.375, 1.600)), V((0.030, -0.440, 1.572)), V((0, -0.455, 1.568)), V((-0.030, -0.440, 1.572)), V((-0.058, -0.375, 1.600)), V((-0.066, -0.305, 1.655))],
     [0.019, 0.020, 0.019, 0.020, 0.019, 0.020, 0.019], seg=12, side=V((0, 0, 1)))            # mandíbula
ball(bm, V((0, -0.375, 1.600)), (0.045, 0.055, 0.022))                          # suelo de la boca
tube(bm, [V((0.060, -0.34, 1.665)), V((0.045, -0.445, 1.645)), V((0, -0.480, 1.640)), V((-0.045, -0.445, 1.645)), V((-0.060, -0.34, 1.665))], [0.018, 0.016, 0.015, 0.016, 0.018], seg=12, side=V((0, 0, 1)))  # labio de arriba
ball(bm, V((0.083, -0.300, 1.690)), (0.010, 0.026, 0.036))                      # oreja izquierda
# La piel ha crecido sobre la cámara: colgajos y tiras por las aristas
for x0, y0, z0, x1, y1, z1, x2, y2, z2, r in [
    (0.07, -0.33, 1.66, 0.092, -0.40, 1.675, 0.090, -0.52, 1.685, 0.017), (-0.07, -0.33, 1.66, -0.092, -0.40, 1.675, -0.088, -0.50, 1.69, 0.017),
    (0.06, -0.30, 1.78, 0.088, -0.36, 1.80, 0.086, -0.46, 1.822, 0.015), (-0.06, -0.30, 1.78, -0.088, -0.35, 1.80, -0.080, -0.44, 1.826, 0.015),
    (0.075, -0.30, 1.72, 0.094, -0.38, 1.735, 0.093, -0.45, 1.75, 0.013), (-0.075, -0.30, 1.72, -0.094, -0.37, 1.755, -0.092, -0.47, 1.765, 0.012),
    (0.03, -0.44, 1.640, 0.035, -0.53, 1.645, 0.045, -0.575, 1.675, 0.015), (-0.03, -0.44, 1.640, -0.04, -0.53, 1.645, -0.055, -0.575, 1.685, 0.014),
    (0.0, -0.30, 1.80, 0.02, -0.34, 1.835, 0.03, -0.41, 1.838, 0.014)]:
    lado = V((0, 0, 1)) if abs(x2) > 0.06 else V((1, 0, 0))
    tube(bm, [V((x0, y0, z0)), V((x1, y1, z1)), V((x2, y2, z2))], [(r * 2.3, r * 0.9), (r * 1.7, r * 0.55), (r * 0.5, r * 0.25)], seg=12, side=lado)
cuerpo_piel = bm


def mano(bm, s, dirs, largo, base=None):
    w, m = J['muneca.' + s], J['mano.' + s]; d = (m - w).normalized()
    lat, up = dirs; lat = (lat - d * lat.dot(d)).normalized(); up = d.cross(lat) * (1 if d.cross(lat).dot(up) > 0 else -1)
    p0 = w + d * 0.02; p1 = w + d * 0.095
    for k in range(5):
        q = (k - 2) / 2; tube(bm, [p0 + lat * q * 0.018, p1 + lat * q * 0.034], [0.0135, 0.0115], seg=8, sub=3)
    return p1, d, lat, up


PUNTAS = []
def dedo(bm, base, vs, r=0.0092):
    pts = [base]
    for v in vs: pts.append(pts[-1] + v)
    rr = [r * 1.05] + [r * k for k in (0.98, 0.86, 0.62)][:len(vs)]
    # nudillos marcados: dos anillos por falange
    P, R_ = [], []
    for i in range(len(pts) - 1):
        P += [pts[i], pts[i].lerp(pts[i + 1], 0.5)]; R_ += [rr[i] * 1.18, rr[i] * 0.80]
    P.append(pts[-1]); R_.append(rr[-1]); tube(bm, P, R_, seg=8, sub=3); PUNTAS.append(pts[-1])


bm = cuerpo_piel
for s in 'LR':
    e, w = J['codo.' + s], J['muneca.' + s]
    tube(bm, [e.lerp(w, 0.10), e.lerp(w, 0.35), e.lerp(w, 0.75), w, w.lerp(J['mano.' + s], 0.4)], [0.034, 0.037, 0.025, (0.024, 0.018), (0.026, 0.017)], seg=14)
# izquierda: por delante, dedos larguísimos cerrándose sobre un foco que no existe
p1, d, lat, up = mano(bm, 'L', (V((0.75, 0.1, 0.65)), V((0.6, 0, -0.8))), 1)
for k in range(4):
    q = k - 1.5; b = p1 + lat * q * 0.021; ab = lat * q * 0.012; L = (0.052, 0.060, 0.057, 0.045)[k]
    dedo(bm, b, [(d * 0.94 + ab * 6 + up * 0.22).normalized() * L * 1.05, (d * 0.72 + ab * 3 - up * 0.72).normalized() * L * 0.85, (d * 0.25 - up * 0.97).normalized() * L * 0.72], 0.0088)
dedo(bm, p1 - lat * 0.030 - d * 0.055, [(-lat * 0.75 + d * 0.55 - up * 0.45).normalized() * 0.05, (d * 0.85 - up * 0.50).normalized() * 0.046, (d * 0.7 - up * 0.55 + lat * 0.3).normalized() * 0.036], 0.0100)
# derecha: agarrada a la manivela
MANGO = CRANK + V((-0.062, -0.052, 0.0))                                         # puño de la manivela en reposo
p1, d, lat, up = mano(bm, 'R', (V((0, 0.75, -0.65)), V((-1, 0, 0.3))), 1)
for k in range(4):
    q = k - 1.5; b = p1 + lat * q * 0.018; hacia = (MANGO - b).normalized(); L = (0.042, 0.047, 0.044, 0.036)[k]
    dedo(bm, b, [(hacia * 0.8 + V((0.3, 0, 0.55))).normalized() * L, (V((0.35, -0.75, 0.1))).normalized() * L * 0.85, (V((0.1, -0.35, -0.95))).normalized() * L * 0.7], 0.0090)
dedo(bm, p1 - d * 0.05 - lat * 0.026, [(V((0.2, -0.8, 0.35))).normalized() * 0.042, (V((0.45, -0.3, 0.6))).normalized() * 0.036], 0.0100)
# pie izquierdo descalzo (el zapato que falta) y tobillos
t, pu = J['tobillo.L'], J['punta.L']
tube(bm, [J['rodilla.L'].lerp(t, 0.7), t, t + V((0.002, 0.035, -0.045))], [0.030, (0.027, 0.032), 0.030], seg=12)
tube(bm, [t + V((0, 0.05, -0.055)), t + V((0.004, -0.02, -0.040)), t + V((0.012, -0.10, -0.055)), pu + V((0.0, -0.015, -0.006))], [(0.028, 0.028), (0.031, 0.036), (0.041, 0.024), (0.043, 0.016)], seg=14)
for k in range(5): dedo(bm, pu + V((0.038 - k * 0.019, 0.000 - (2 - abs(k - 3)) * 0.004, -0.008)), [V((0.001, -0.024, -0.002)), V((0, -0.016 - 0.003 * k, -0.007))], 0.0088 + 0.0012 * (k == 4) * 2)


def f_piel(p, n):
    h = 0.0012 * fbm(p, 38, 4) + 0.0008 * max(0, ridge(p, 60)) ** 3
    if p.z > 1.55 and p.y < -0.25: h += 0.0028 * max(0, ridge(V((p.x, p.y * 0.5, p.z * 1.6)), 26)) ** 2 - 0.001     # tirantez alrededor de la cámara
    return h


piel = organic(bm, 'piel', 0.0040, 4, 17000, f_piel)
# boca entreabierta: hueco por delante, entre el labio y la mandíbula
bb = bmesh.new(); ball(bb, V((0.002, -0.462, 1.605)), (0.034, 0.062, 0.0165)); hueco = obj_from_bm(bb, 'hueco')
apply_mod(piel, 'BOOLEAN', object=hueco, operation='DIFFERENCE', solver='EXACT'); bpy.data.objects.remove(hueco)
q = piel.data.attributes.new('quemado', 'FLOAT', 'POINT')
for v in piel.data.vertices:
    dd = min((v.co - x).length for x in PUNTAS[:10]); q.data[v.index].value = max(0, min(1, 1.25 - dd / 0.045)) * (0.6 + 0.6 * noise.noise(v.co * 55))
for p in piel.data.polygons: p.use_smooth = True


def w_piel(p):
    if p.z > 1.585 and p.y < -0.215 and abs(p.x) < 0.13: return {'head': 1.0}
    if p.z < 0.6: return pesos(['shin.L', 'foot.L'])(p)
    if abs(p.x) < 0.10 and p.z > 1.35 and p.y > -0.55: return pesos(['chest', 'neck', 'head'])(p)
    return pesos(BRAZOS)(p)


pieza(piel, 'piel', w_piel)
bm = bmesh.new(); ball(bm, V((0, -0.408, 1.606)), (0.040, 0.034, 0.021)); pieza(obj_from_bm(bm, 'boca'), 'boca', 'head')
bm = bmesh.new()
for k in range(8):
    a = math.radians(-58 + k * 116 / 7); x, y = 0.031 * math.sin(a), -0.427 - 0.034 * math.cos(a)
    if k != 5: box(bm, V((x, y, 1.6185 - 0.001 * (k % 3))), (0.0068, 0.0045, 0.0105), Matrix.Rotation(a, 4, 'Z'), 0.0014, 1)
    if k not in (2, 6): box(bm, V((x * 0.93, y + 0.003, 1.5945 + 0.0012 * (k % 2))), (0.0062, 0.0045, 0.010), Matrix.Rotation(a + 0.12 * (k % 3 - 1), 4, 'Z'), 0.0014, 1)
pieza(obj_from_bm(bm, 'dientes'), 'dientes', 'head')

# ------------------------------------------------------------------ Camisa, pantalón, zapato, chaleco
bm = bmesh.new()
ESP = [J['cadera'] + V((0, 0, -0.03)), J['cintura'], J['pecho'], J['cuello'] + V((0, 0.02, -0.03)), J['cuello'] + V((0, -0.015, 0.01))]
tube(bm, ESP, [(0.138, 0.092), (0.128, 0.086), (0.168, 0.108), (0.120, 0.080), (0.066, 0.062)], seg=24)
for s in 'LR':
    h, e, w = J['hombro.' + s], J['codo.' + s], J['muneca.' + s]; sx = 1 if s == 'L' else -1
    tube(bm, [J['pecho'] + V((sx * 0.06, -0.03, 0.10)), h, h.lerp(e, 0.45), e, e.lerp(w, 0.20)], [0.070, 0.060, 0.050, 0.050, 0.048], seg=16)
    tube(bm, [e.lerp(w, 0.13), e.lerp(w, 0.24)], [0.055, 0.053], seg=16, sub=3)          # manga remangada
AR = [('codo.L', 0.13, 1.5), ('codo.R', 0.13, 1.5), ('hombro.L', 0.12, 0.8), ('hombro.R', 0.12, 0.8), ('cintura', 0.16, 1.0)]
camisa = organic(bm, 'camisa', 0.0085, 5, 9500, wrinkles(0.0120, AR))
bb = bmesh.new(); ball(bb, V((0.045, -0.135, 1.385)), (0.030, 0.050, 0.048), rot=Matrix.Rotation(0.4, 4, 'Y')); hueco = obj_from_bm(bb, 'h')
apply_mod(camisa, 'BOOLEAN', object=hueco, operation='DIFFERENCE', solver='EXACT'); bpy.data.objects.remove(hueco)
for p in camisa.data.polygons: p.use_smooth = True
pieza(camisa, 'camisa', lambda p: pesos(TORSO + BRAZOS[:4])(p) if abs(p.x) > 0.13 else pesos(['spine', 'chest', 'root'])(p))
bm = bmesh.new(); ball(bm, V((0.045, -0.108, 1.385)), (0.031, 0.022, 0.049), rot=Matrix.Rotation(0.4, 4, 'Y'))
for k in range(9):       # labios de la herida
    a = k / 9 * 2 * math.pi; ball(bm, V((0.045 + 0.027 * math.cos(a) + 0.018 * math.sin(a), -0.121, 1.385 + 0.044 * math.sin(a))), 0.0095, 8, 6)
pieza(organic(bm, 'herida', 0.004, 3, 900), 'herida', 'chest')

bm = bmesh.new()
tube(bm, [J['cadera'] + V((0, 0, -0.10)), J['cadera'] + V((0, 0.0, -0.02)), J['cadera'] + V((0, 0.0, 0.065))], [(0.135, 0.092), (0.150, 0.104), (0.136, 0.094)], seg=24)
for s in 'LR':
    m, r, t = J['muslo.' + s], J['rodilla.' + s], J['tobillo.' + s]
    tube(bm, [m, m.lerp(r, 0.4), r, r.lerp(t, 0.45), t + V((0, 0.004, 0.055))], [0.082, 0.068, 0.056, 0.060, 0.070], seg=18)
AP = [('rodilla.L', 0.13, 1.4), ('rodilla.R', 0.13, 1.4), ('tobillo.L', 0.14, 1.8), ('tobillo.R', 0.14, 1.8), ('muslo.L', 0.10, 0.6), ('muslo.R', 0.10, 0.6)]
pieza(organic(bm, 'pantalon', 0.0085, 5, 7000, wrinkles(0.0130, AP)), 'pana', pesos(PIERNAS))
bm = bmesh.new()      # cinturón
tube(bm, [J['cadera'] + V((0, 0, 0.040)), J['cadera'] + V((0, 0, 0.074))], [(0.143, 0.101), (0.143, 0.101)], seg=32, sub=1)
pieza(obj_from_bm(bm, 'cinturon'), 'zapato', 'root')
t, pu = J['tobillo.R'], J['punta.R']; bm = bmesh.new()
tube(bm, [t + V((0, 0.045, -0.030)), t + V((-0.003, -0.015, -0.025)), t + V((-0.014, -0.10, -0.043)), pu + V((-0.004, -0.045, 0.004)), pu + V((-0.004, -0.075, 0.0))], [(0.036, 0.046), (0.040, 0.050), (0.049, 0.038), (0.046, 0.027), (0.020, 0.016)], seg=18)
tube(bm, [t + V((0, 0.005, -0.02)), t + V((0, 0.012, 0.045))], [0.040, 0.041], seg=16)
box(bm, V((-0.108, -0.058, 0.008)), (0.090, 0.262, 0.016), Matrix.Rotation(-0.10, 4, 'Z'), 0.006)
pieza(organic(bm, 'zapato', 0.005, 4, 1500, lambda p, n: 0.0012 * fbm(p, 40, 3)), 'zapato', 'foot.R')

bm = bmesh.new()      # chaleco abierto por delante
A = (-62, 242)
rs = tube(bm, [J['cadera'] + V((0, 0.0, -0.045)), J['cintura'], J['pecho'], J['pecho'] + V((0, -0.035, 0.085)), J['cuello'] + V((0, 0.012, -0.030))], [(0.166, 0.122), (0.154, 0.113), (0.187, 0.130), (0.178, 0.116), (0.112, 0.088)], seg=54, sub=8, arc=A)
ch = obj_from_bm(bm, 'chaleco')
bm = bmesh.new(); bm.from_mesh(ch.data)      # sisas
bmesh.ops.delete(bm, geom=[v for v in bm.verts if any((v.co - (J['hombro.' + s] + V((0, 0, -0.022)))).length < 0.082 for s in 'LR')], context='VERTS')
for v in bm.verts:      # el borde de la sisa, redondo
    if not v.is_boundary: continue
    for s in 'LR':
        c_ = J['hombro.' + s] + V((0, 0, -0.022)); d_ = v.co - c_
        if d_.length < 0.100: v.co = c_ + d_.normalized() * 0.084
bm.to_mesh(ch.data); bm.free()
fw = wrinkles(0.0105, [('cintura', 0.2, 0.9)])
for v, n in zip(ch.data.vertices, [v.normal.copy() for v in ch.data.vertices]):
    v.co += n * (fw(v.co, n) + 0.004) * (1 if n.dot(v.co - V((0, v.co.y * 0.3, v.co.z))) > 0 else -1)
    if v.co.z < 1.0: v.co.z += 0.018 * noise.noise(v.co * 22)                     # bajo deshilachado
apply_mod(ch, 'SOLIDIFY', thickness=0.009, offset=0.0)
for p in ch.data.polygons: p.use_smooth = True
pieza(ch, 'chaleco', pesos(['spine', 'chest', 'root']))


def sup(x, z):        # punto de la superficie delantera del chaleco
    r = ch.ray_cast(V((x, -0.6, z)), V((0, 1, 0))); return (r[1], r[2]) if r[0] else (V((x, -0.14, z)), V((0, -1, 0)))


bpy.context.view_layer.update()
bols, tiras = bmesh.new(), []
for x, z, w_, h_, dep in [(0.105, 1.10, 0.085, 0.100, 0.034), (-0.105, 1.10, 0.085, 0.100, 0.038), (0.110, 1.265, 0.070, 0.070, 0.026), (-0.108, 1.27, 0.072, 0.074, 0.030)]:
    c, n = sup(x, z); n = n if n.y < 0 else -n; rot = (-n).to_track_quat('Y', 'Z').to_matrix().to_4x4()
    box(bols, c + n * dep * 0.35, (w_, dep, h_), rot, 0.010, 3)
    box(bols, c + n * dep * 0.62 + V((0, 0, h_ * 0.40)), (w_ * 1.06, dep * 0.7, h_ * 0.30), rot, 0.007, 2)
    tiras.append((c + n * dep * 0.45 + V((0, 0, h_ * 0.5)), n))
o = obj_from_bm(bols, 'bolsillos')
for v, n in zip(o.data.vertices, [v.normal.copy() for v in o.data.vertices]): v.co += n * 0.004 * fbm(v.co, 25, 3)
for p in o.data.polygons: p.use_smooth = True
pieza(o, 'chaleco', pesos(['spine', 'chest', 'root']))

# ------------------------------------------------------------------ Cámara de cine
bm = bmesh.new()
box(bm, CAM, (0.150, 0.285, 0.185), None, 0.012, 3)
box(bm, CAM + V((0.081, 0.015, 0.0)), (0.014, 0.205, 0.140), None, 0.005)                   # tapa lateral
for dy in (-0.075, 0.09):
    for dz in (-0.055, 0.055): cyl(bm, CAM + V((0.089, dy, dz)), (1, 0, 0), 0.0065, 0.006, 10)
box(bm, CAM + V((0, -0.150, 0)), (0.125, 0.030, 0.150), None, 0.008)                        # frontal
cyl(bm, V((0, CAM.y - 0.185, CAM.z)), (0, 1, 0), 0.064, 0.055, 40, bevel=0.004)
cyl(bm, CRANK + V((0.022, 0, 0)), (1, 0, 0), 0.026, 0.024, 24, bevel=0.003)
box(bm, V((0, -0.385, 1.850)), (0.050, 0.200, 0.045), None, 0.008)                           # soporte de los carretes
for c in (REEL_A, REEL_B): tube(bm, [V((0, c.y * 0.6 - 0.385 * 0.4, 1.850)), c + V((0, 0, 0))], [(0.011, 0.018), (0.009, 0.013)], seg=10, sub=2)
box(bm, CAM + V((0.052, -0.030, 0.112)), (0.028, 0.120, 0.030), None, 0.006)                 # visor
box(bm, CAM + V((0.053, -0.166, 0.066)), (0.030, 0.012, 0.024), None, 0.004)                 # base del piloto
o = obj_from_bm(bm, 'camara')
for v, n in zip(o.data.vertices, [v.normal.copy() for v in o.data.vertices]): v.co += n * 0.0016 * fbm(v.co, 18, 2)     # abollada
pieza(o, 'metal', 'head')
bm = bmesh.new()       # cañón del objetivo: tubo abierto con aros
def aro(y0, y1, r, ri):
    n = 48; R0 = []
    for (y, rr) in ((y0, ri), (y0, r), (y1, r), (y1, ri)): R0.append([bm.verts.new((rr * math.cos(2 * math.pi * k / n), y, CAM.z + rr * math.sin(2 * math.pi * k / n))) for k in range(n)])
    for a_, b_ in zip(R0, R0[1:] + R0[:1]):
        for k in range(n): bm.faces.new((a_[k], a_[(k + 1) % n], b_[(k + 1) % n], b_[k]))
y = CAM.y - 0.205
for a_, b_, r in ((0, 0.022, 0.056), (0.023, 0.050, 0.060), (0.051, 0.058, 0.054), (0.059, 0.086, 0.062)): aro(y - a_, y - b_, r, 0.046)
for k in range(28):    # estriado del aro de enfoque
    a_ = 2 * math.pi * k / 28; box(bm, V((0.0605 * math.cos(a_), y - 0.0365, CAM.z + 0.0605 * math.sin(a_))), (0.004, 0.024, 0.005), Matrix.Rotation(-a_, 4, 'Y'))
o = obj_from_bm(bm, 'objetivo'); bpy.context.view_layer.objects.active = o
pieza(o, 'metal', 'head')
bm = bmesh.new(); cyl(bm, V((0, CAM.y - 0.216, CAM.z)), (0, 1, 0), 0.046, 0.003, 40); pieza(obj_from_bm(bm, 'fondo'), 'negro', 'head')
OJO = V((0, CAM.y - 0.232, CAM.z)); bm = bmesh.new(); ball(bm, OJO, 0.036, 32, 24, Matrix.Rotation(math.pi / 2, 4, 'X'))
o = obj_from_bm(bm, 'ojo'); at = o.data.attributes.new('iris', 'FLOAT', 'POINT')
for v in o.data.vertices: at.data[v.index].value = math.acos(max(-1, min(1, -(v.co - OJO).normalized().y))) / math.pi * 2.0
for p in o.data.polygons: p.use_smooth = True
pieza(o, 'ojo', 'ojo')
bm = bmesh.new()       # cristal rajado: las aristas de la rotura
cx, cz, yy = 0.014, CAM.z + 0.012, y - 0.066
for k in range(9):
    a_ = k / 9 * 2 * math.pi + random.uniform(-0.25, 0.25); p = V((cx, yy, cz)); pts = [p.copy()]
    for _ in range(6):
        a_ += random.uniform(-0.35, 0.35); p = p + V((math.cos(a_), 0, math.sin(a_))) * 0.013
        if math.hypot(p.x, p.z - CAM.z) > 0.046: break
        pts.append(p.copy())
    if len(pts) > 1: tube(bm, pts, [0.00038] * len(pts), seg=4, sub=1)
pieza(obj_from_bm(bm, 'raja'), 'cristal', 'head')
bm = bmesh.new(); ball(bm, CAM + V((0.053, -0.175, 0.066)), (0.0085, 0.0075, 0.0085), 16, 10); pieza(obj_from_bm(bm, 'piloto'), 'piloto', 'head')


def carrete(c, nombre, r, lleno):
    bm = bmesh.new()
    for sx in (-1, 1):
        cyl(bm, c + V((sx * 0.0135, 0, 0)), (1, 0, 0), r, 0.0022, 56)
    d_ = obj_from_bm(bm, nombre); bb = bmesh.new()
    for k in range(5):
        a_ = 2 * math.pi * k / 5 + 0.3; cyl(bb, c + V((0, math.cos(a_), math.sin(a_))) * r * 0.60, (1, 0, 0), r * 0.215, 0.06, 20)
    h = obj_from_bm(bb, 'h'); apply_mod(d_, 'BOOLEAN', object=h, operation='DIFFERENCE', solver='EXACT'); bpy.data.objects.remove(h)
    bm = bmesh.new(); bm.from_mesh(d_.data); cyl(bm, c, (1, 0, 0), r * 0.19, 0.040, 20, bevel=0.002); bm.to_mesh(d_.data); bm.free()
    pieza(d_, 'aluminio', nombre)
    bm = bmesh.new(); cyl(bm, c, (1, 0, 0), lleno, 0.023, 48); pieza(obj_from_bm(bm, nombre + '_rollo'), 'negro', nombre)


carrete(REEL_A, 'carrete_a', 0.112, 0.056); carrete(REEL_B, 'carrete_b', 0.112, 0.090)
bm = bmesh.new()
cyl(bm, CRANK + V((-0.004, 0, 0)), (1, 0, 0), 0.011, 0.034, 16)
tube(bm, [CRANK + V((-0.018, 0.010, 0)), CRANK + V((-0.018, -0.052, 0))], [(0.0045, 0.008), (0.0045, 0.007)], seg=10, sub=2)
cyl(bm, CRANK + V((-0.044, -0.052, 0)), (1, 0, 0), 0.0095, 0.055, 16, bevel=0.002)
pieza(obj_from_bm(bm, 'manivela'), 'aluminio', 'manivela')
bm = bmesh.new()       # auricular viejo: diadema y almohadilla en la oreja izquierda
tube(bm, [V((0.088, -0.285, 1.71)), V((0.075, -0.255, 1.79)), V((0.0, -0.245, 1.832)), V((-0.075, -0.255, 1.79)), V((-0.085, -0.28, 1.73))], [(0.003, 0.008)] * 5, seg=8)
cyl(bm, V((0.100, -0.298, 1.690)), (1, 0, 0), 0.034, 0.024, 28, bevel=0.006)
tube(bm, [V((0.106, -0.292, 1.660)), V((0.115, -0.20, 1.55)), V((0.135, -0.17, 1.42)), V((0.120, -0.17, 1.30))], [0.0028] * 4, seg=6)
pieza(obj_from_bm(bm, 'auricular'), 'goma', lambda p: {'head': 1.0} if p.z > 1.62 else pesos(['chest', 'neck'])(p))
bm = bmesh.new()       # puntadas que cosen la piel al metal
for sx in (-1, 1):
    for k in range(11):
        y_ = -0.335 - k * 0.0155; z_ = 1.677 + 0.006 * math.sin(k * 1.3); x_ = sx * 0.0955
        tube(bm, [V((x_ - sx * 0.012, y_, z_ - 0.017)), V((x_ + sx * 0.0035, y_ - 0.004, z_)), V((x_ - sx * 0.010, y_ - 0.003, z_ + 0.017))], [0.0014] * 3, seg=5, sub=3)
pieza(obj_from_bm(bm, 'puntadas'), 'hilo', 'head')


# ------------------------------------------------------------------ Película suelta
def cinta(nombre, pts, ancho=0.024, n=14, giro=lambda t: 0.0, w='head'):
    C = [V(p) for p in spline([tuple(p) for p in pts], n)]; bm = bmesh.new(); prev = None; L = 0.0; at = []
    side = V((1, 0, 0))
    for i, c in enumerate(C):
        tan = (C[min(i + 1, len(C) - 1)] - C[max(i - 1, 0)]).normalized(); side = (side - tan * side.dot(tan)).normalized()
        s = Matrix.Rotation(giro(i / (len(C) - 1)), 3, tan) @ side
        if i: L += (c - C[i - 1]).length
        row = [bm.verts.new(c + s * ancho * (k / 6 - 0.5)) for k in range(7)]
        at += [(k / 6, L / 0.019, 0) for k in range(7)]
        if prev:
            for k in range(6): bm.faces.new((prev[k], prev[k + 1], row[k + 1], row[k]))
        prev = row
    o = obj_from_bm(bm, nombre); a = o.data.attributes.new('film', 'FLOAT_VECTOR', 'POINT')
    for v in o.data.vertices: a.data[v.index].vector = at[v.index]
    apply_mod(o, 'SOLIDIFY', thickness=0.0012, offset=0)
    for p in o.data.polygons: p.use_smooth = True
    pieza(o, 'pelicula', w); return o


wc = lambda p: {'head': 1.0} if p.z > 1.74 else pesos(['chest', 'neck', 'head'])(p)
cinta('film_ab', [REEL_A + V((0, 0.03, 0.05)), REEL_A.lerp(REEL_B, 0.5) + V((0, 0, 0.018)), REEL_B + V((0, -0.05, 0.065))])
cinta('film_cuello', [REEL_B + V((0, 0.080, 0.02)), V((0.02, -0.165, 1.86)), V((0.085, -0.13, 1.70)), V((0.088, -0.215, 1.585)), V((0.0, -0.315, 1.545)), V((-0.088, -0.23, 1.590)), V((-0.075, -0.105, 1.645)),
                      V((0.02, -0.080, 1.640)), V((0.098, -0.150, 1.590)), V((0.060, -0.290, 1.505)), V((-0.060, -0.290, 1.480)), V((-0.075, -0.235, 1.420)), V((0.0, -0.215, 1.355)), V((0.047, -0.165, 1.380)), V((0.045, -0.100, 1.388))], w=wc, giro=lambda t: 0.5 * math.sin(t * 9))
cinta('film_cae', [REEL_A + V((0.004, -0.050, 0.0)), V((0.055, -0.60, 1.86)), V((0.125, -0.52, 1.70)), V((0.150, -0.36, 1.50)), V((0.185, -0.27, 1.28)), V((0.165, -0.26, 1.05)), V((0.205, -0.22, 0.86)), V((0.180, -0.25, 0.74))], w=lambda p: {'head': 1.0} if p.z > 1.62 else pesos(['chest', 'spine', 'root'])(p), giro=lambda t: 1.6 * math.sin(t * 7))
for i, (c, n) in enumerate(tiras):     # rizos que asoman de los bolsillos
    r = 0.021 + 0.004 * (i % 2)
    cinta(f'film_b{i}', [c + n * (0.004 + 0.003 * k) + V(((-1) ** i * 0.030 * math.sin(k * 0.9), 0, 0)) + V((0, 0, 0)) + V((math.cos(k * 1.05) * r * 0.6, 0, math.sin(k * 1.05) * r + 0.004)) for k in range(9)], 0.020, 6, w=pesos(['spine', 'chest', 'root']))

# ------------------------------------------------------------------ Pase de prensa
c, n = sup(-0.055, 1.215); PC = V((-0.052, min(c.y, -0.140) - 0.020, 1.205)); R_ = Matrix.Rotation(0.13, 4, 'Y')
bm = bmesh.new(); box(bm, PC, (0.062, 0.0025, 0.088), R_, 0.0008, 1); pieza(obj_from_bm(bm, 'pase'), 'papel', 'chest')
bm = bmesh.new(); box(bm, PC + R_ @ V((0, -0.0018, 0.031)), (0.062, 0.0012, 0.018), R_); pieza(obj_from_bm(bm, 'pase_banda'), 'rojo', 'chest')
bm = bmesh.new(); ball(bm, PC + R_ @ V((-0.009, -0.0012, 0.002)), (0.017, 0.0014, 0.019), 14, 8)           # foto quemada
for v in bm.verts: v.co += V((noise.noise(v.co * 90), 0, noise.noise(v.co * 90 + V((5, 5, 5))))) * 0.006
for z, w_ in ((-0.024, 0.044), (-0.030, 0.036), (-0.036, 0.040)): box(bm, PC + R_ @ V((0, -0.0016, z)), (w_, 0.0010, 0.0022), R_)
pieza(obj_from_bm(bm, 'pase_foto'), 'negro', 'chest')
cu = bpy.data.curves.new('t', 'FONT'); cu.body = 'PRENSA'; cu.size = 0.0165; cu.align_x = 'CENTER'; cu.align_y = 'CENTER'; cu.extrude = 0.0004
o = bpy.data.objects.new('pase_texto', cu); sc.collection.objects.link(o); o.matrix_world = Matrix.Translation(PC + R_ @ V((0, -0.0030, 0.031))) @ R_ @ Matrix.Rotation(math.pi / 2, 4, 'X')
act(o); bpy.ops.object.convert(target='MESH'); bpy.ops.object.transform_apply(); pieza(bpy.context.view_layer.objects.active, 'papel', 'chest')
bm = bmesh.new()
for sx in (-1, 1): tube(bm, [PC + V((0, 0, 0.045)), V((sx * 0.05 - 0.02, -0.200, 1.36)), V((sx * 0.078, -0.185, 1.50)), V((sx * 0.066, -0.09, 1.585)), V((0, -0.045, 1.60))], [(0.0045, 0.0012)] * 5, seg=6)
pieza(obj_from_bm(bm, 'pase_cordon'), 'rojo', pesos(['chest', 'neck']))

# ------------------------------------------------------------------ Esqueleto, pesos y unión
arm = bpy.data.armatures.new('operador_rig'); rig = bpy.data.objects.new('operador_rig', arm); sc.collection.objects.link(rig)
act(rig); bpy.ops.object.mode_set(mode='EDIT')
PAD = {'root': None, 'spine': 'root', 'chest': 'spine', 'neck': 'chest', 'head': 'neck'}
for s in 'LR': PAD.update({f'shoulder.{s}': 'chest', f'arm.{s}': f'shoulder.{s}', f'forearm.{s}': f'arm.{s}', f'hand.{s}': f'forearm.{s}', f'thigh.{s}': 'root', f'shin.{s}': f'thigh.{s}', f'foot.{s}': f'shin.{s}'})
H = dict(SEG); H['root'] = (V((0, 0, 0)), V((0, 0, 0.3)))
H.update({'carrete_a': (REEL_A, REEL_A + V((0, 0, 0.08))), 'carrete_b': (REEL_B, REEL_B + V((0, 0, 0.08))), 'manivela': (CRANK, CRANK + V((0, 0, 0.06))), 'ojo': (OJO, OJO + V((0, -0.05, 0)))})
for k in ('carrete_a', 'carrete_b', 'manivela', 'ojo'): PAD[k] = 'head'
for n_ in PAD:
    e = arm.edit_bones.new(n_); e.head, e.tail = H[n_]
    if PAD[n_]: e.parent = arm.edit_bones[PAD[n_]]
bpy.ops.object.mode_set(mode='OBJECT')
for o, w in PIEZAS:
    G = {}
    for v in o.data.vertices:
        for b, x in ({w: 1.0} if isinstance(w, str) else w(v.co)).items():
            g = G.get(b) or o.vertex_groups.new(name=b); G[b] = g; g.add([v.index], x, 'REPLACE')
    if o.name not in ('piel', 'camisa', 'chaleco', 'pantalon', 'zapato', 'bolsillos', 'herida') and not o.name.startswith('film'):
        act(o); bpy.ops.object.shade_smooth_by_angle(angle=math.radians(35))
        for m in list(o.modifiers): bpy.ops.object.modifier_apply(modifier=m.name)
bpy.ops.object.select_all(action='DESELECT')
for o, _ in PIEZAS: o.select_set(True)
bpy.context.view_layer.objects.active = PIEZAS[0][0]; bpy.ops.object.join()
body = bpy.context.view_layer.objects.active; body.name = body.data.name = 'operador'
body.data.calc_loop_triangles()
zs = [v.co.z for v in body.data.vertices]
print(f'[OP] {len(body.data.vertices)} vértices, {len(body.data.loop_triangles)} triángulos, alto {min(zs):.3f}..{max(zs):.3f}, {len(body.data.materials)} materiales')
sin = [v.index for v in body.data.vertices if not v.groups]; print('[OP] vértices sin peso:', len(sin))

# ------------------------------------------------------------------ Vistas de revisión
sc.render.engine = 'CYCLES'; sc.cycles.samples = 48; sc.cycles.use_denoising = True
try:
    pr = bpy.context.preferences.addons['cycles'].preferences
    for t_ in ('OPTIX', 'CUDA'):
        try:
            pr.compute_device_type = t_; pr.get_devices()
            for d_ in pr.devices: d_.use = True
            sc.cycles.device = 'GPU'; break
        except Exception: pass
except Exception: pass
wd = bpy.data.worlds.new('w'); sc.world = wd; wd.use_nodes = True
bg = next((n for n in wd.node_tree.nodes if n.type == 'BACKGROUND'), None)
if bg: bg.inputs[0].default_value = (0.05, 0.055, 0.065, 1)
LUCES = []
for n_, loc, e, col, sz in (('k', (1.6, -2.2, 2.8), 95, (1, 0.93, 0.82), 0.7), ('f', (-2.2, -1.6, 1.4), 22, (0.7, 0.82, 1), 1.5), ('r', (-0.8, 2.2, 2.6), 90, (0.8, 0.9, 1), 0.6)):
    l = bpy.data.lights.new(n_, 'AREA'); l.energy = e; l.color = col; l.size = sz; o = bpy.data.objects.new(n_, l); sc.collection.objects.link(o)
    o.location = loc; o.rotation_euler = (V((0, -0.1, 1.2)) - V(loc)).to_track_quat('-Z', 'Y').to_euler(); LUCES.append(o)
sc.view_settings.view_transform = 'AgX'


def vista(n_, loc, mira, lente=50, res=(800, 1100)):
    c = bpy.data.cameras.new(n_); c.lens = lente; o = bpy.data.objects.new(n_, c); sc.collection.objects.link(o); sc.camera = o
    o.location = loc; o.rotation_euler = (V(mira) - V(loc)).to_track_quat('-Z', 'Y').to_euler()
    sc.render.resolution_x, sc.render.resolution_y = res; sc.render.filepath = os.path.join(OUT, f'op_{n_}.png'); bpy.ops.render.render(write_still=True); bpy.data.objects.remove(o)


def vistas(pre=''):
    vista(pre + 'frente', (0.9, -4.2, 1.5), (0, -0.15, 1.02), 55); vista(pre + 'perfil', (-4.3, -0.5, 1.4), (0, -0.2, 1.02), 55)
    vista(pre + 'cabeza', (0.55, -1.75, 1.70), (0, -0.36, 1.70), 60, (1000, 900))


if RAPIDO:
    vistas(); vista('espalda', (2.6, 3.2, 1.7), (0, -0.1, 1.02), 55); vista('cabeza_d', (-1.0, -1.35, 1.75), (0, -0.36, 1.68), 60, (1000, 900))
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, 'operador.blend')); print('[OP] rápido listo'); sys.exit(0)

# ------------------------------------------------------------------ UV y horneado
act(body)
for l in list(body.data.uv_layers): body.data.uv_layers.remove(l)
body.data.uv_layers.new(name='UVMap')
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.uv.smart_project(angle_limit=math.radians(60), island_margin=0.0015, area_weight=0.3)
bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.average_islands_scale(); bpy.ops.uv.pack_islands(margin=0.0015)
bpy.ops.object.mode_set(mode='OBJECT')
T = 2048; sc.cycles.samples = 8; sc.render.bake.margin = 6; sc.render.bake.use_clear = False
mats = [m for m in body.data.materials if m.name != 'piloto']; IM = {}


def hornear(nombre, tipo, sock):
    im = bpy.data.images.new(nombre, T, T, alpha=False, float_buffer=False); im.colorspace_settings.name = 'sRGB' if nombre == 'base' else 'Non-Color'; IM[nombre] = im; undo = []
    for m in list(mats) + [pil]:
        nt = m.node_tree; tx = nt.nodes.new('ShaderNodeTexImage'); tx.image = im; nt.nodes.active = tx; tx.select = True
        if sock:
            bs = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'); out = next(n for n in nt.nodes if n.type == 'OUTPUT_MATERIAL'); em = nt.nodes.new('ShaderNodeEmission')
            if bs.inputs[sock].is_linked: nt.links.new(bs.inputs[sock].links[0].from_socket, em.inputs[0])
            nt.links.new(em.outputs[0], out.inputs[0]); undo.append((nt, bs, out))
    act(body); bpy.ops.object.bake(type=tipo)
    for nt, bs, out in undo: nt.links.new(bs.outputs[0], out.inputs[0])
    a = np.zeros(T * T * 4, np.float32); im.pixels.foreach_get(a); print('[OP] horneado', nombre, float(a.reshape(-1, 4)[:, :3].mean())); return a.reshape(T, T, 4)


base = hornear('base', 'EMIT', 'Base Color'); nor = hornear('normal', 'NORMAL', None); met = hornear('metal', 'EMIT', 'Metallic'); rou = hornear('rough', 'EMIT', 'Roughness')
IM['base'].filepath_raw = os.path.join(OUT, 'operador_base.png'); IM['base'].file_format = 'PNG'; IM['base'].save()
IM['normal'].filepath_raw = os.path.join(OUT, 'operador_normal.png'); IM['normal'].file_format = 'PNG'; IM['normal'].save()
mk = np.zeros((T, T, 4), np.float32); mk[..., 0] = met[..., 0]; mk[..., 1] = 1; mk[..., 3] = 1 - rou[..., 0]
im = bpy.data.images.new('mask', T, T, alpha=True); im.colorspace_settings.name = 'Non-Color'; im.alpha_mode = 'CHANNEL_PACKED'; im.pixels.foreach_set(mk.ravel())
im.filepath_raw = os.path.join(OUT, 'operador_mask.png'); im.file_format = 'PNG'; im.save()

# Un material con las texturas horneadas (lo que verá Unity) y el piloto aparte
fin = bpy.data.materials.new('operador'); fin.use_nodes = True; nt = fin.node_tree; bs = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED')
def tex(im_): n = nt.nodes.new('ShaderNodeTexImage'); n.image = im_; return n.outputs[0]
nt.links.new(tex(IM['base']), bs.inputs['Base Color']); nt.links.new(tex(IM['metal']), bs.inputs['Metallic']); nt.links.new(tex(IM['rough']), bs.inputs['Roughness'])
nm = nt.nodes.new('ShaderNodeNormalMap'); nt.links.new(tex(IM['normal']), nm.inputs['Color']); nt.links.new(nm.outputs[0], bs.inputs['Normal'])
idx = [0 if body.data.materials[p.material_index].name != 'piloto' else 1 for p in body.data.polygons]
body.data.materials.clear(); body.data.materials.append(fin); body.data.materials.append(pil); body.data.polygons.foreach_set('material_index', idx); body.data.update()
for a in [a.name for a in body.data.attributes if a.name in ('quemado', 'film', 'iris')]: body.data.attributes.remove(body.data.attributes[a])

body.parent = rig; md = body.modifiers.new('Armature', 'ARMATURE'); md.object = rig
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, 'operador.blend'))
sc.cycles.samples = 48; vistas('fin_')
# postura de prueba, para ver los pesos
for n_, r in {'head': (0.0, 0.5, 0.15), 'arm.L': (0.35, 0, 0.2), 'thigh.L': (-0.5, 0, 0), 'shin.L': (0.6, 0, 0), 'thigh.R': (0.3, 0, 0), 'chest': (0.1, 0.1, 0)}.items():
    b = rig.pose.bones[n_]; b.rotation_mode = 'XYZ'; b.rotation_euler = r
vista('pose', (1.6, -3.9, 1.5), (0, -0.15, 1.02), 55)
for b in rig.pose.bones: b.rotation_euler = (0, 0, 0)
bpy.context.view_layer.update()
bpy.ops.object.select_all(action='DESELECT'); body.select_set(True); rig.select_set(True); bpy.context.view_layer.objects.active = rig
bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, 'operador.fbx'), use_selection=True, object_types={'ARMATURE', 'MESH'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL',
                         axis_forward='-Z', axis_up='Y', add_leaf_bones=False, use_armature_deform_only=False, bake_anim=False, mesh_smooth_type='FACE', primary_bone_axis='Y', secondary_bone_axis='X',
                         path_mode='STRIP', embed_textures=False)
print('[OP] exportado')
