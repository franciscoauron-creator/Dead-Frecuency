# Suaviza el movimiento de cámara del vídeo de la intro (puerta.mp4) (04-12-2026, fran: «en la animación inicial que
# el movimiento de la cámara al caminar no sea tan agresivo, suavízalo»).
#   blender -b --factory-startup --python intro_estabilizar.py -- <entrada.mp4> <salida.mp4> <carpeta_temporal> [fuerza 0..1]
# 1) Saca los fotogramas con el secuenciador. 2) Mide el desplazamiento entre fotogramas (correlación de fase sobre
# una copia pequeña en grises). 3) Suaviza la trayectoria (gaussiana) y calcula la corrección = suave - real (por la
# fuerza). 4) Con el compositor aplica la corrección (desplazar + un poco de zoom para no ver bordes) y codifica H.264.
import bpy, os, sys, math
import numpy as np

argv = sys.argv[sys.argv.index('--') + 1:]
SRC, DST, TMP = argv[0], argv[1], argv[2]
STRENGTH = float(argv[3]) if len(argv) > 3 else 0.85
os.makedirs(TMP, exist_ok=True)
FR = os.path.join(TMP, 'f')

bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene
clip = bpy.data.movieclips.load(SRC)
W, H = clip.size
n = clip.frame_duration
fps = clip.fps if clip.fps > 0 else 30
print('[estab] vídeo', W, 'x', H, n, 'fotogramas a', fps, 'fps')
sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = W, H, 100
sc.render.fps = int(round(fps)); sc.render.fps_base = sc.render.fps / fps
sc.frame_start, sc.frame_end = 1, n

# ---- 1 · fotogramas pequeños en grises para medir (con el compositor: clip -> escala -> archivo)
sc.render.engine = 'BLENDER_EEVEE' if 'BLENDER_EEVEE' in [i.identifier for i in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items] else 'BLENDER_EEVEE_NEXT'
sc.use_nodes = True
def build_tree(dx=None, dy=None, zoom=1.0, out_small=False):
    nt = sc.node_tree if hasattr(sc, 'node_tree') and sc.node_tree else None
    if nt is None:
        nt = bpy.data.node_groups.new('estab', 'CompositorNodeTree'); sc.compositing_node_group = nt
    for nd in list(nt.nodes): nt.nodes.remove(nd)
    mc = nt.nodes.new('CompositorNodeMovieClip'); mc.clip = clip
    last = mc.outputs['Image']
    if dx is not None:
        tr = nt.nodes.new('CompositorNodeTranslate')
        nt.links.new(last, tr.inputs['Image']); last = tr.outputs['Image']
        sc_ = nt.nodes.new('CompositorNodeScale')
        if hasattr(sc_, 'space'): sc_.space = 'RELATIVE'
        elif 'Type' in sc_.inputs: sc_.inputs['Type'].default_value = 'Relative'
        print('[estab] nodo escala:', [i.name for i in sc_.inputs])
        sc_.inputs['X'].default_value = zoom; sc_.inputs['Y'].default_value = zoom
        nt.links.new(last, sc_.inputs['Image']); last = sc_.outputs['Image']
        nodes = (tr,)
    else:
        nodes = ()
    out = nt.nodes.new('CompositorNodeComposite') if 'CompositorNodeComposite' in dir(bpy.types) else nt.nodes.new('NodeGroupOutput')
    if out.bl_idname == 'NodeGroupOutput':
        nt.interface.new_socket('Image', in_out='OUTPUT', socket_type='NodeSocketColor')
        nt.links.new(last, out.inputs[0])
    else:
        nt.links.new(last, out.inputs['Image'])
    return nt, nodes

# medir: render de cada fotograma a PNG pequeño
sc.render.resolution_percentage = 25
sc.render.image_settings.file_format = 'PNG'; sc.render.image_settings.color_mode = 'BW'
sc.render.filepath = FR + '_'
build_tree()
sc.render.use_compositing = True; sc.render.use_sequencer = False
bpy.ops.render.render(animation=True)
files = [FR + '_%04d.png' % f for f in range(1, n + 1)]
frames = []
for fp in files:
    im = bpy.data.images.load(fp); w, h = im.size
    a = np.array(im.pixels[:], dtype=np.float32).reshape(h, w, 4)[..., 0]
    # el vídeo es muy oscuro: se realzan las zonas claras (altavoces, luces) para que la correlación las siga
    a = np.clip((a - 0.12) * 3.0, 0.0, 1.0)
    frames.append(a - a.mean()); bpy.data.images.remove(im)
h, w = frames[0].shape
win = np.outer(np.hanning(h), np.hanning(w)).astype(np.float32)

def shift(a, b):
    A = np.fft.fft2(a * win); B = np.fft.fft2(b * win)
    R = A * np.conj(B); R /= np.abs(R) + 1e-6
    r = np.fft.ifft2(R).real
    y, x = np.unravel_index(np.argmax(r), r.shape)
    # subpíxel (parábola)
    def sub(c, m, p): d = (m - p) / (2 * (m - 2 * c + p) + 1e-9); return d
    yy = y + sub(r[y, x], r[(y - 1) % h, x], r[(y + 1) % h, x]); xx = x + sub(r[y, x], r[y, (x - 1) % w], r[y, (x + 1) % w])
    if yy > h / 2: yy -= h
    if xx > w / 2: xx -= w
    return xx, yy, float(r.max())

tx, ty = [0.0], [0.0]; PK = [1.0]
for i in range(1, len(frames)):
    dx, dy, pk = shift(frames[i - 1], frames[i]); PK.append(pk)
    # A·conj(B) da el pico en -d (convención de numpy): el desplazamiento real del fotograma es el opuesto
    tx.append(tx[-1] - dx); ty.append(ty[-1] - dy)
tx = np.array(tx) * (W / w); ty = np.array(ty) * (H / h)
def gauss(v, s):
    r = int(math.ceil(3 * s)); k = np.arange(-r, r + 1); g = np.exp(-k ** 2 / (2 * s * s)); g /= g.sum()
    p = np.pad(v, (len(k) // 2, len(k) // 2), mode='edge'); return np.convolve(p, g, mode='valid')
sig = max(4, int(fps * 0.45))
# el cabeceo de los pasos es vertical: se corrige casi entero; en horizontal hay un giro de verdad (al final), así
# que solo se suaviza el arranque y la parada del giro (la mitad, como mucho 40 px)
# solo se quita la banda del paso (no el ruido de la medida, que es de un fotograma a otro)
tyl = gauss(ty, 1.6); txl = gauss(tx, 1.6)
cy = (gauss(ty, sig) - tyl) * STRENGTH
cx = np.clip((gauss(tx, sig * 1.5) - txl) * STRENGTH * 0.55, -40, 40)
print('[estab] temblor medido: x ±%.1f px, y ±%.1f px; corrección máx. %.1f / %.1f px' % (np.std(tx - gauss(tx, sig)), np.std(ty - gauss(ty, sig)), np.abs(cx).max(), np.abs(cy).max()))
if STRENGTH <= 0:
    d_ = np.diff(tx); e_ = np.diff(ty)
    for i in range(0, len(d_), 6): print('[estab] f%3d dx %6.1f dy %6.1f pico %.3f' % (i + 1, d_[i], e_[i], PK[i + 1]))
    print('[estab] solo medir'); sys.exit(0)
margin = max(np.abs(cx).max() / W, np.abs(cy).max() / H) * 2.1
zoom = min(1.12, 1.0 + margin + 0.01)
print('[estab] zoom', round(zoom, 3))

# ---- 2 · vídeo corregido
sc.render.resolution_percentage = 100
sc.render.image_settings.color_mode = 'RGB'
if hasattr(sc.render.image_settings, 'media_type'): sc.render.image_settings.media_type = 'VIDEO'
sc.render.image_settings.file_format = 'FFMPEG'
sc.render.ffmpeg.format = 'MPEG4'; sc.render.ffmpeg.codec = 'H264'
sc.render.ffmpeg.constant_rate_factor = 'HIGH'; sc.render.ffmpeg.ffmpeg_preset = 'GOOD'
sc.render.ffmpeg.audio_codec = 'NONE'
sc.render.filepath = DST
nt, (tr,) = build_tree(0, 0, zoom)
# los píxeles de Blender empiezan por la fila de ABAJO: la y medida ya va hacia arriba, como en el compositor
for f in range(1, n + 1):
    tr.inputs['X'].default_value = float(cx[f - 1]); tr.inputs['X'].keyframe_insert('default_value', frame=f)
    tr.inputs['Y'].default_value = float(cy[f - 1]); tr.inputs['Y'].keyframe_insert('default_value', frame=f)
bpy.ops.render.render(animation=True)
print('[estab] FIN', DST)
