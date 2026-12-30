# Rehace los pesos del Locutor y de Kila para que no se deformen al andar ni al correr (30-12-2026, fran: «los modelos se deforman»).
#   blender -b -P pesos_locutor_kila.py -- <entrada.fbx> <salida.fbx> <locutor|mascota>
# Antes (rig_meshy.py) cada vértice iba con los dos huesos más cercanos sin mirar de qué pieza era: el faldón iba con el brazo, la
# barriga con la pata y un zapato con la pierna contraria. Ahora mandan las piezas:
#  · Locutor: el pantalón y los zapatos son una pieza suelta de la chaqueta, así que la chaqueta (con los brazos y el micro) va
#    entera con el tronco y las piernas giran a la altura del faldón. La cabeza-radio, de una pieza.
#  · Kila: cuerpo, brazos y radio, de una pieza; se mueven las patas y la cabeza.
# Los huesos conservan nombre y jerarquía (los usa Marcha.cs); los de los brazos se quedan sin nada que mover.
import bpy, sys, numpy as np
src, out, who = sys.argv[sys.argv.index('--') + 1:][:3]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=src)
rig = next(o for o in bpy.data.objects if o.type == 'ARMATURE'); body = next(o for o in bpy.data.objects if o.type == 'MESH')
W = np.array(body.matrix_world); V = np.array([v.co for v in body.data.vertices]) @ W[:3, :3].T + W[:3, 3]
E = np.array([e.vertices for e in body.data.edges])


def sm(x, a, b):
    """0 en a, 1 en b, suave."""
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def piezas():
    _, inv = np.unique((V * 20000).round().astype(int), axis=0, return_inverse=True); inv = inv.ravel()   # junta las costuras
    p = np.arange(inv.max() + 1)
    def find(a):
        while p[a] != a:
            p[a] = p[p[a]]; a = p[a]
        return a
    for a, b in inv[E]:
        a, b = find(a), find(b)
        if a != b: p[a] = b
    return np.array([find(i) for i in inv])


x, y, z = V.T
w = {n: np.zeros(len(V)) for n in ('root', 'spine', 'head', 'thigh.L', 'thigh.R', 'shin.L', 'shin.R', 'foot.L', 'foot.R')}
if who == 'locutor':
    comp = piezas(); piernas = np.zeros(len(V), bool); zapato = piernas.copy()
    for c in np.unique(comp):
        if z[comp == c].max() < 0.8: piernas |= comp == c
        if z[comp == c].max() < 0.3: zapato |= comp == c          # el derecho es pieza aparte de su pernera
    print('[PESOS] vértices de piernas y zapatos:', piernas.sum(), 'de', len(V))
    CAD, ROD, TOB = 0.68, 0.37, 0.09
    leg = sm(z, 0.735, 0.60) * (1 - sm(z, 0.60, 0.67) * (1 - sm(np.abs(x), 0.0, 0.05)))
    shin = sm(z, ROD + 0.09, ROD - 0.09); foot = np.where(zapato, 1.0, np.where(x > 0, sm(z, TOB + 0.06, TOB - 0.03), 0.0))
    leg = np.where(piernas, leg, 0.0)
    head = np.where(piernas, 0, sm(z, 1.24, 1.31)); sp = np.where(piernas, 0, sm(z, 0.75, 1.05))
    huesos = {'thigh': CAD, 'shin': ROD, 'foot': TOB}; cuello = (1.24, 1.29); LX = 0.095
else:
    CAD, ROD, TOB = 0.29, 0.17, 0.08
    leg = sm(z, 0.33, 0.17) * (1 - sm(z, 0.15, 0.21) * (1 - sm(np.abs(x), 0.0, 0.10)))
    shin = 0 * z; foot = sm(z - 0.6 * np.clip(-0.04 - y, 0, 1), 0.15, 0.03)   # los dedos, más altos, también son pie
    head = sm(z, 0.98, 1.10); sp = sm(z, 0.30, 0.55)
    huesos = {'thigh': CAD, 'shin': ROD, 'foot': TOB}; cuello = (0.98, 1.06); LX = 0.15
for s, m in (('L', x > 0), ('R', x <= 0)):
    l = np.where(m, leg, 0)
    w['foot.' + s] = l * foot; w['shin.' + s] = l * (1 - foot) * shin; w['thigh.' + s] = l * (1 - foot) * (1 - shin)
resto = 1 - leg
w['head'] = resto * head; w['spine'] = resto * (1 - head) * sp; w['root'] = resto * (1 - head) * (1 - sp)

body.vertex_groups.clear()
for b in rig.data.bones: body.vertex_groups.new(name=b.name)
for n, a in w.items():
    g = body.vertex_groups[n]
    for i in np.nonzero(a > 1e-3)[0]: g.add([int(i)], float(a[i]), 'REPLACE')

# Los giros, donde se dobla la pieza de verdad.
bpy.context.view_layer.objects.active = rig
bpy.ops.object.mode_set(mode='EDIT')
eb = rig.data.edit_bones; M = rig.matrix_world.inverted()
from mathutils import Vector
def pon(n, h, t): eb[n].use_connect = False; eb[n].head = M @ Vector(h); eb[n].tail = M @ Vector(t)
for s, k in (('L', 1), ('R', -1)):
    yy = 0.06 if who == 'locutor' else 0.02
    pon('thigh.' + s, (k * LX, yy, huesos['thigh']), (k * LX, yy, huesos['shin']))
    pon('shin.' + s, (k * LX, yy, huesos['shin']), (k * LX, yy, huesos['foot']))
    pon('foot.' + s, (k * LX, yy, huesos['foot']), (k * LX, yy - 0.12, 0.04))
top = eb['head'].tail.copy()
pon('neck', (0, 0, cuello[0]), (0, 0, cuello[1])); pon('head', (0, 0, cuello[1]), M.inverted() @ top)
bpy.ops.object.mode_set(mode='OBJECT')

bpy.ops.object.select_all(action='DESELECT'); body.select_set(True); rig.select_set(True)
bpy.ops.export_scene.fbx(filepath=out, use_selection=True, object_types={'ARMATURE', 'MESH'}, apply_unit_scale=True,
                         apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', add_leaf_bones=False,   # los _end ya vienen
                         use_armature_deform_only=False, bake_anim=False, mesh_smooth_type='FACE', primary_bone_axis='Y',
                         secondary_bone_axis='X', path_mode='COPY', embed_textures=True)
print('[PESOS] exportado', out)
