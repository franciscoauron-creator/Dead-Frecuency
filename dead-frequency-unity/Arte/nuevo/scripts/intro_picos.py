import bpy, sys, numpy as np
c = sys.argv[-1]; P = {}
def lee(n):
    im = bpy.data.images.load('%s/c_%04d.png' % (c, n)); im.scale(320, 180); a = np.empty(320 * 180 * 4, 'f'); im.pixels.foreach_get(a); bpy.data.images.remove(im); return a.reshape(180, 320, 4)[:, :, :3].mean(2)
F = [lee(n) for n in range(1, 2161)]
def d(a, b): x = np.abs(a - b).reshape(18, 10, 32, 10).mean((1, 3)); return x.max()
D = np.array([d(F[i], F[i + 1]) for i in range(2159)])
cor = [i + 2 for i in range(2159) if np.abs(F[i] - F[i + 1]).mean() > .06]; print('CORTES', cor)
for i in range(1, 2158):
    ida, vuelta, sal = D[i - 1], D[i], d(F[i - 1], F[i + 1])
    if min(ida, vuelta) > .05 and sal < .6 * min(ida, vuelta): print('PICO', i + 1, round(float(ida), 3), round(float(vuelta), 3), round(float(sal), 3))
for i in range(3, 2155):
    v = np.median(np.r_[D[i - 3:i], D[i + 1:i + 4]])
    if D[i] > .08 and D[i] > 3 * v and (i + 2) not in cor: print('SALTO', i + 1, '->', i + 2, round(float(D[i]), 3), 'normal', round(float(v), 3))
