"""
Opciones de pasos hidráulicos/servo para los animatrónicos.

  blender -b --python audio/step_options.py -- <raiz_proyecto>   [blender = herramientas\blender.ps1 -> Blender 5.x]

Salidas: public/audio/opciones/pasos_<X>.mp3 (demo: 4 pasos) y public/audio/sfx/step_<X>_<i>.mp3.
"""
import os, sys
_src = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'build_audio.py'), encoding='utf-8').read()
exec(_src[: _src.index('def load_eleven')])  # solo E/S y DSP

metal_heavy = [load(p) for p in find('impactMetal_heavy_*.ogg')]
metal_med = [load(p) for p in find('impactMetal_medium_*.ogg')]
metal_light = [load(p) for p in find('impactMetal_light_*.ogg')]
plate_heavy = [load(p) for p in find('impactPlate_heavy_*.ogg')]
soft_heavy = [load(p) for p in find('impactSoft_heavy_*.ogg')]
t_ = lambda sec: np.arange(int(sec * SR)) / SR


def servo(sec, f0, f1, grit=0.5, am=38):
    """Zumbido de servomotor: diente de sierra que sube de tono, con engranajes (AM) y filtrado."""
    t = t_(sec)
    f = f0 + (f1 - f0) * (t / sec) ** 0.7
    ph = np.cumsum(f) / SR
    saw = 2 * (ph % 1) - 1
    y = saw * (1 - grit + grit * (0.5 + 0.5 * np.sign(np.sin(TAU * am * t))))
    y = band(y, SR, 300, 5000)
    e = np.minimum(1, t / 0.03) * np.minimum(1, (sec - t) / 0.04)
    return y * e


def hiss(sec, lo=1500, hi=7000, d=0.25):
    """Escape de aire/aceite a presión (pssshh)."""
    n = int(sec * SR)
    return band(noise(sec, SR), SR, lo, hi) * env_ad(n, SR, 0.008, d)


def groan(sec, f0, f1):
    """Gemido de presión hidráulica: grave, con vibrato."""
    t = t_(sec)
    f = f0 + (f1 - f0) * t / sec + 3 * np.sin(TAU * 7 * t)
    ph = np.cumsum(f) / SR
    y = (2 * (ph % 1) - 1)
    y = band(y, SR, 40, 600)
    return y * np.minimum(1, t / 0.05) * np.exp(-t / (sec * 0.7))


def thunk(i, rate=0.8):
    y = norm(pitch(metal_heavy[i % len(metal_heavy)], rate))
    y = mix_at(np.zeros(len(y) + 2000), norm(pitch(soft_heavy[i % len(soft_heavy)], 0.85)), 0, SR, 0.7)[: len(y)] + y
    n = int(0.18 * SR)
    return y + fit(np.sin(TAU * 55 * np.arange(n) / SR) * env_ad(n, SR, 0.001, 0.035), len(y)) * 0.5


def opt_A(i):
    """Pistón: servo que sube, pisada metálica y suspiro hidráulico al apoyar."""
    y = np.zeros(int(1.2 * SR))
    y = mix_at(y, norm(servo(0.1, 520 + 30 * i, 900 + 40 * i, 0.4)), 0.0, SR, 0.22)
    y = mix_at(y, norm(thunk(i)), 0.1, SR, 1.0)
    y = mix_at(y, norm(pitch(plate_heavy[i % len(plate_heavy)], 0.9)), 0.102, SR, 0.35)
    y = mix_at(y, norm(hiss(0.22, 1800, 6500, 0.08)), 0.12, SR, 0.3)
    y = mix_at(y, norm(groan(0.15, 95, 70)), 0.11, SR, 0.25)
    return drive(reverb(band(y, SR, 45, 11000), SR, rt=0.35, mix=0.12), 1.5)


def opt_B(i):
    """Servo pesado: motores con engranajes antes y después, golpe metálico corto."""
    y = np.zeros(int(1.2 * SR))
    y = mix_at(y, norm(servo(0.13, 300 + 20 * i, 760, 0.7, 34)), 0.0, SR, 0.35)
    y = mix_at(y, norm(thunk(i + 1, 0.95)), 0.13, SR, 0.85)
    y = mix_at(y, norm(metal_light[i % len(metal_light)]), 0.15, SR, 0.25)
    y = mix_at(y, norm(servo(0.1, 820, 420, 0.7, 30)), 0.18, SR, 0.25)
    return drive(reverb(band(y, SR, 60, 11000), SR, rt=0.35, mix=0.12), 1.4)


def opt_C(i):
    """Hidráulico puro: gemido de presión, golpe sordo y escape de aire largo."""
    y = np.zeros(int(1.4 * SR))
    y = mix_at(y, norm(groan(0.16, 60 + 5 * i, 110)), 0.0, SR, 0.45)
    y = mix_at(y, norm(thunk(i + 2, 0.7)), 0.14, SR, 0.9)
    y = mix_at(y, norm(hiss(0.35, 1200, 5500, 0.14)), 0.16, SR, 0.45)
    y = mix_at(y, norm(hiss(0.06, 4000, 9000, 0.02)), 0.16, SR, 0.3)  # chasquido de válvula
    return drive(reverb(band(y, SR, 35, 10000), SR, rt=0.35, mix=0.12), 1.5)


for name, fn in (('A', opt_A), ('B', opt_B), ('C', opt_C)):
    takes = [fn(i) for i in range(3)]
    for i, y in enumerate(takes):
        n = int(1.0 * SR)
        y = fit(y, n) * np.minimum(1, (n - np.arange(n)) / (0.2 * SR))
        takes[i] = y
        save(f'sfx/step_{name}_{i}.mp3', y, peak=0.8)
    demo = np.zeros(int(2.0 * SR))
    for k in range(2):
        demo = mix_at(demo, norm(takes[k % 3]) * (0.7 + 0.2 * k), 0.15 + k * 0.46, SR)
    save(f'opciones/pasos_{name}.mp3', demo, bitrate=128000)
print('[DF] opciones de pasos listas')
