# Espejo viejo de los aseos: azogue comido por los bordes, chorretones, un golpe con grietas y trozos que faltan. Imagen propia.
# uso: python hacer_espejo.py <carpeta>   ->  espejo_color.png y espejo_mask.png (R metal, G oclusión, A brillo)
import sys, zlib, struct, numpy as np
W, H = 1024, 512; r = np.random.default_rng(83); Y, X = np.mgrid[0:H, 0:W].astype(float)
def ruido(k, sx=1, sy=1):
    f = np.fft.fft2(r.normal(size=(H, W))); q = np.hypot(np.fft.fftfreq(W)[None] * W * sx, np.fft.fftfreq(H)[:, None] * H * sy)
    n = np.real(np.fft.ifft2(f / (1 + (q / k) ** 2.2))); return (n - n.min()) / np.ptp(n)
borde = np.minimum(np.minimum(X, W - X), np.minimum(Y, H - Y) * 1.2)
comido = np.clip((ruido(7) * 120 - borde * 1.3 - 34) / 22, 0, 1); comido = np.maximum(comido, np.clip((ruido(40) - .80) * 14, 0, 1))
sucio = ruido(5) * .5 + ruido(30, .05, 1) * .5; sucio = np.clip((sucio - .35) * 1.9, 0, 1)
# grietas: trozos irregulares (Voronoi) cada vez más grandes al alejarse del golpe
cx, cy = 390, 235; n = 95; t = r.uniform(0, 2 * np.pi, n); q = 7 * np.exp(np.linspace(0, 4.9, n)); sx, sy = cx + q * np.cos(t), cy + q * np.sin(t) * .8
xx, yy = X + (ruido(10) - .5) * 26, Y + (ruido(10) - .5) * 26
D = np.stack([np.hypot(xx - i, yy - j) for i, j in zip(sx, sy)]); o = np.argsort(D, 0)[:2]; f1, f2 = np.take_along_axis(D, o, 0); cel = o[0]
d = np.hypot(X - cx, Y - cy); g = ((f2 - f1) < 2.2 + 2.5 * np.exp(-d / 60)) * (d < 330 + 160 * ruido(6)) * 1.
fuera = (q > 9) & (q < 230) & (r.random(n) < .34); falta = fuera[cel] * 1.
tono = (r.random(n) * .10 - .05)[cel] * (d < 400)          # cada trozo refleja un poco distinto
base = np.dstack([v + tono for v in (.50, .54, .53)]) * (1 - .55 * sucio)[..., None]; base = base * (1 - comido[..., None]) + np.array((.05, .045, .04)) * comido[..., None]
tabla = np.dstack([(.10 + .07 * ruido(12, 1, .1)) * v for v in (1, .74, .5)]); base = np.where(falta[..., None] > 0, tabla, base); base = np.where(g[..., None] > 0, .03, base)
metal = (1 - comido) * (1 - falta) * (1 - g) * (1 - .35 * sucio); brillo = np.clip(.93 - .5 * sucio - .5 * comido, .12, 1) * (1 - falta * .8) * (1 - .6 * g)
def png(f, im):
    im = (np.clip(im, 0, 1) * 255).astype(np.uint8); c = im.shape[2]; raw = b''.join(b'\0' + l.tobytes() for l in im)
    ch = lambda t, b: struct.pack('>I', len(b)) + t + b + struct.pack('>I', zlib.crc32(t + b))
    open(f, 'wb').write(b'\x89PNG\r\n\x1a\n' + ch(b'IHDR', struct.pack('>IIBBBBB', W, H, 8, {3: 2, 4: 6}[c], 0, 0, 0)) + ch(b'IDAT', zlib.compress(raw, 9)) + ch(b'IEND', b''))
png(sys.argv[1] + '/espejo_color.png', base ** (1 / 2.2)); png(sys.argv[1] + '/espejo_mask.png', np.dstack([metal, np.ones((H, W)), np.zeros((H, W)), brillo]))
