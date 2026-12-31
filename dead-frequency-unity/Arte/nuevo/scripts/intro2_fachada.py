# Planos 16 y 17 de la intro nueva: la fachada y la cerradura, con trazado de rayos. Parte de la escena que monta intro_fachada.py.
# Intro, segunda parte: Kilohercio de noche con lluvia, la llave en la puerta y la entrada al vestíbulo (29-12-2026).
# blender -b --python intro_fachada.py -- montar <escena.blend>            monta la estación del mapa v3 y la guarda
# blender -b --python intro_fachada.py -- grabar <escena.blend> <salida> <fotogramas o rango> [porcentaje]
# Planos (24 fps): H camino · I llave · J entrada (el título sale a los 4,2 s de J).
import sys, os
a = sys.argv[sys.argv.index('--') + 1:]
AQUI = r'D:\Juego de cloud\dead-frequency-unity\Arte\nuevo\scripts'; WEB = r'D:\Juego de cloud\dead-frequency-web'
if a[0] == 'montar':
    os.environ['DF_INTRO_EEVEE'] = '1'; src = open(WEB + r'\blender\build_art.py', encoding='utf-8').read(); corte = '# ----------------------------------------------------------------------------- main'; pre, fin = src.split(corte)
    sys.argv = ['x', '--', WEB, 'intro_door', '32']; exec(compile(pre, 'build_art', 'exec'))
    def _intro_door_eevee(cam, cd, leaves, ex, vx, vy, VW, VD):
        import json; scene['df'] = json.dumps(dict(ex=ex, vx=vx, vy=vy, VW=VW, VD=VD, M={k: m.name for k, m in sys._getframe(1).f_locals['M'].items() if hasattr(m, 'name')}))
        for s, p in leaves: p.name = 'hoja_%d' % s
        bpy.data.objects.remove(cam); bpy.ops.file.make_paths_absolute(); bpy.ops.wm.save_as_mainfile(filepath=a[1])
    exec(compile(fin, 'main', 'exec'))
else:       # las funciones de build_art, la estación guardada, lo de fuera y los planos
    src = open(WEB + r'\blender\build_art.py', encoding='utf-8').read().split('# ----------------------------------------------------------------------------- main')[0]
    sys.argv = ['x', '--', WEB, 'nada', '32']; exec(compile(src, 'build_art', 'exec'))
    import json; bpy.ops.wm.open_mainfile(filepath=a[1]); scene = bpy.context.scene; CUR[0] = scene.collection; d = json.loads(scene['df']); M = {k: bpy.data.materials[n] for k, n in d.pop('M').items() if n in bpy.data.materials}; globals().update(d)
    # fuera lo que no se ve desde la calle ni desde el vestíbulo: el resto de la estación triplicaba el tiempo de cada fotograma
    bpy.context.view_layer.update(); quita = []
    for o in bpy.data.objects:
        if o.type in ('EMPTY', 'ARMATURE', 'CAMERA'): continue
        c = [o.matrix_world @ Vector(v) for v in o.bound_box] if o.type != 'LIGHT' else [o.matrix_world.translation]
        if max(v.x for v in c) < vx - VW / 2 - .6 or min(v.y for v in c) > vy + VD / 2 + 6 or max(v.y for v in c) < vy - VD / 2 - .6 or (o.type == 'MESH' and max(v.x for v in c) > ex + .8 and o.name.startswith(('as_', 'wall_', 'ceil', 'floor'))): quita.append(o)
    print('fuera', len(quita), 'de', len(bpy.data.objects)); [bpy.data.objects.remove(o, do_unlink=True) for o in quita]
    exec(compile(open(AQUI + r'\intro2_fachada_decorado.py', encoding='utf-8').read(), 'decorado', 'exec'))
    planos = open(AQUI + r'\intro2_fachada_planos.py', encoding='utf-8').read()
    exec(compile(planos, 'planos', 'exec'))
