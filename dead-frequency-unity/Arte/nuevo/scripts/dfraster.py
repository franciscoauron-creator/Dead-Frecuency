"""Mini rasterizador vectorial (numpy) + escritor PNG/ICO sin dependencias.
Todo original, para Dead Frequency. Uso: python de Blender (trae numpy)."""
import math, struct, zlib
import numpy as np


def hexc(h, a=1.0):
    h = h.lstrip('#')
    return (int(h[0:2], 16) / 255, int(h[2:4], 16) / 255, int(h[4:6], 16) / 255, a)


class Canvas:
    """Lienzo RGBA premultiplicado en float."""

    def __init__(self, w, h, bg=None):
        self.w, self.h = w, h
        self.px = np.zeros((h, w, 4), np.float32)
        if bg is not None:
            r, g, b, a = bg
            self.px[...] = (r * a, g * a, b * a, a)

    def _comp(self, cov, x0, y0, color):
        r, g, b, a = color
        k = (cov * a)[..., None]
        reg = self.px[y0:y0 + cov.shape[0], x0:x0 + cov.shape[1]]
        src = np.array([r * a, g * a, b * a, a], np.float32) / max(a, 1e-6)
        reg[...] = src * k + reg * (1 - k)

    def _grid(self, x0, y0, x1, y1):
        x0 = max(int(math.floor(x0)), 0); y0 = max(int(math.floor(y0)), 0)
        x1 = min(int(math.ceil(x1)) + 1, self.w); y1 = min(int(math.ceil(y1)) + 1, self.h)
        if x1 <= x0 or y1 <= y0:
            return None
        ys, xs = np.mgrid[y0:y1, x0:x1].astype(np.float32)
        return x0, y0, xs + 0.5, ys + 0.5

    def polyline(self, pts, width, color, closed=False):
        pts = [tuple(map(float, p)) for p in pts]
        if closed:
            pts = pts + [pts[0]]
        xs_ = [p[0] for p in pts]; ys_ = [p[1] for p in pts]
        m = width / 2 + 2
        g = self._grid(min(xs_) - m, min(ys_) - m, max(xs_) + m, max(ys_) + m)
        if g is None:
            return
        x0, y0, X, Y = g
        d = np.full(X.shape, 1e9, np.float32)
        for (ax, ay), (bx, by) in zip(pts[:-1], pts[1:]):
            vx, vy = bx - ax, by - ay
            L = vx * vx + vy * vy
            if L < 1e-9:
                t = 0.0
            else:
                t = np.clip(((X - ax) * vx + (Y - ay) * vy) / L, 0, 1)
            dx = X - (ax + t * vx); dy = Y - (ay + t * vy)
            d = np.minimum(d, np.sqrt(dx * dx + dy * dy))
        cov = np.clip(width / 2 - d + 0.5, 0, 1)
        self._comp(cov, x0, y0, color)

    def disc(self, cx, cy, r, color):
        g = self._grid(cx - r - 2, cy - r - 2, cx + r + 2, cy + r + 2)
        if g is None:
            return
        x0, y0, X, Y = g
        d = np.sqrt((X - cx) ** 2 + (Y - cy) ** 2) - r
        self._comp(np.clip(0.5 - d, 0, 1), x0, y0, color)

    def ring(self, cx, cy, r, width, color):
        g = self._grid(cx - r - width - 2, cy - r - width - 2, cx + r + width + 2, cy + r + width + 2)
        x0, y0, X, Y = g
        d = np.abs(np.sqrt((X - cx) ** 2 + (Y - cy) ** 2) - r)
        self._comp(np.clip(width / 2 - d + 0.5, 0, 1), x0, y0, color)

    def to_u8(self):
        a = self.px[..., 3:4]
        rgb = np.where(a > 1e-6, self.px[..., :3] / np.maximum(a, 1e-6), 0)
        out = np.concatenate([rgb, a], -1)
        return (np.clip(out, 0, 1) * 255 + 0.5).astype(np.uint8)


def arc(cx, cy, r, a0, a1, n=24):
    return [(cx + r * math.cos(math.radians(a0 + (a1 - a0) * i / n)),
             cy + r * math.sin(math.radians(a0 + (a1 - a0) * i / n))) for i in range(n + 1)]


def downsample(u8, f):
    h, w = u8.shape[:2]
    a = u8.astype(np.float32).reshape(h // f, f, w // f, f, 4)
    al = a[..., 3:4] / 255
    rgbp = (a[..., :3] * al).sum((1, 3))
    alp = al.sum((1, 3))
    rgb = np.where(alp > 1e-6, rgbp / np.maximum(alp, 1e-6), 0)
    out = np.concatenate([rgb, alp / (f * f) * 255], -1)
    return (np.clip(out, 0, 255) + 0.5).astype(np.uint8)


def nearest_upscale(u8, f):
    return np.repeat(np.repeat(u8, f, 0), f, 1)


def png_bytes(u8):
    h, w, c = u8.shape
    ctype = 6 if c == 4 else 2
    raw = b''.join(b'\x00' + u8[y].tobytes() for y in range(h))

    def chunk(t, d):
        return struct.pack('>I', len(d)) + t + d + struct.pack('>I', zlib.crc32(t + d) & 0xffffffff)
    return (b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', struct.pack('>IIBBBBB', w, h, 8, ctype, 0, 0, 0))
            + chunk(b'IDAT', zlib.compress(raw, 9)) + chunk(b'IEND', b''))


def write_png(path, u8):
    with open(path, 'wb') as f:
        f.write(png_bytes(u8))


def write_ico(path, images):
    """images: lista de arrays RGBA uint8 cuadrados. <256 como DIB 32bpp, 256 como PNG."""
    blobs = []
    for im in images:
        s = im.shape[0]
        if s >= 256:
            blobs.append(png_bytes(im))
        else:
            bgra = im[::-1, :, [2, 1, 0, 3]].tobytes()
            mask_row = ((s + 31) // 32) * 4
            hdr = struct.pack('<IiiHHIIiiII', 40, s, s * 2, 1, 32, 0, len(bgra) + mask_row * s, 0, 0, 0, 0)
            blobs.append(hdr + bgra + b'\x00' * (mask_row * s))
    out = struct.pack('<HHH', 0, 1, len(images))
    off = 6 + 16 * len(images)
    for im, b in zip(images, blobs):
        s = im.shape[0]
        out += struct.pack('<BBBBHHII', s % 256, s % 256, 0, 0, 1, 32, len(b), off)
        off += len(b)
    with open(path, 'wb') as f:
        f.write(out + b''.join(blobs))
