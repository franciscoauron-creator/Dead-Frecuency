"""
Sonidos de la intro (periódico, puerta y calle), a partir de muestras CC0 de Kenney + síntesis.

  blender -b --python audio/intro_sfx.py -- <raiz_proyecto>   [blender = herramientas\blender.ps1 -> Blender 5.x]

Salidas: public/audio/intro/{paper_pickup,paper_turn,door_creak,street_rain}.mp3
"""
import os, sys
_src = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'build_audio.py'), encoding='utf-8').read()
exec(_src[: _src.index('def load_eleven')])  # solo E/S y DSP

rng = np.random.default_rng(1991)
os.makedirs(os.path.join(OUT, 'intro'), exist_ok=True)
t_ = lambda sec: np.arange(int(sec * SR)) / SR


def crinkle(sec, density=60, lo=1800, hi=9000, amp=0.6):
    """Crujido de papel: ráfagas cortas de ruido filtrado con densidad irregular."""
    n = int(sec * SR)
    y = np.zeros(n)
    k = int(density * sec)
    for _ in range(k):
        p = rng.integers(0, max(1, n - 2000))
        L = int(rng.uniform(0.004, 0.03) * SR)
        g = rng.uniform(0.2, 1.0)
        y[p:p + L] += rng.standard_normal(L) * g * np.exp(-np.arange(L) / (L * 0.35))
    return band(y, SR, lo, hi) * amp


def place(dst, src, t, gain=1.0):
    mix_at(dst, src, t, SR, gain)


def k(name):
    return load(find(name)[0])


# ---------------------------------------------------------------- coger el periódico (~3 s)
y = silence(3.2, SR)
place(y, k('bookPlace1.ogg'), 0.05, 0.5)               # roce con la mesa
place(y, k('cloth1.ogg'), 0.25, 0.35)
place(y, crinkle(1.2, 70) * env_ad(int(1.2 * SR), SR, 0.15, 0.9), 0.35, 0.8)
place(y, k('bookOpen.ogg'), 1.25, 0.8)                 # se despliega
place(y, crinkle(0.6, 90, 2500, 10000) * env_ad(int(0.6 * SR), SR, 0.01, 0.4), 1.35, 0.6)
place(y, crinkle(0.35, 50) * env_ad(int(0.35 * SR), SR, 0.01, 0.25), 2.45, 0.45)  # pequeño rebote
save('intro/paper_pickup.mp3', reverb(y, SR, rt=0.35, mix=0.12, tone=6000))

# ---------------------------------------------------------------- pasar página (~1.6 s)
y = silence(1.8, SR)
place(y, crinkle(0.25, 80, 2500, 10000) * env_ad(int(0.25 * SR), SR, 0.01, 0.2), 0.0, 0.5)
place(y, k('bookFlip2.ogg'), 0.15, 0.9)
place(y, k('bookFlip1.ogg'), 0.55, 0.5)
place(y, crinkle(0.5, 60) * env_ad(int(0.5 * SR), SR, 0.05, 0.35), 0.6, 0.5)
place(y, k('bookPlace2.ogg'), 1.3, 0.25)
save('intro/paper_turn.mp3', reverb(y, SR, rt=0.35, mix=0.12, tone=6000))

# ---------------------------------------------------------------- puerta de cristal del vestíbulo (~3 s)
y = silence(3.4, SR)
place(y, k('doorOpen_1.ogg'), 0.0, 0.7)                # cerradura/empuje
cr = pitch(k('creak2.ogg'), 0.8)
place(y, cr, 0.35, 0.55)                               # bisagra
place(y, pitch(k('creak1.ogg'), 0.7), 1.1, 0.35)
t = t_(2.2)
rattle = band(rng.standard_normal(len(t)), SR, 2500, 7000) * (0.5 + 0.5 * np.sign(np.sin(TAU * 23 * t))) * np.exp(-t / 0.5) * 0.08
place(y, rattle, 0.2, 1.0)                             # el cristal vibra en el marco
save('intro/door_creak.mp3', reverb(y, SR, rt=1.4, mix=0.3, tone=3500))

# ---------------------------------------------------------------- calle de noche con lluvia (bucle 10 s)
sec = 10.0
n = int(sec * SR)
rain = band(rng.standard_normal(n + SR), SR, 600, 9000) * 0.18
rain += band(rng.standard_normal(n + SR), SR, 80, 400) * 0.10       # rumor grave
drops = np.zeros(n + SR)
for _ in range(int(sec * 14)):
    p = rng.integers(0, n)
    L = int(0.012 * SR)
    f = rng.uniform(1800, 4200)
    tt = np.arange(L) / SR
    drops[p:p + L] += np.sin(TAU * f * tt) * np.exp(-tt / 0.003) * rng.uniform(0.05, 0.25)
traffic = band(rng.standard_normal(n + SR), SR, 40, 180)
tt = np.arange(n + SR) / SR
traffic *= 0.06 * (0.6 + 0.4 * np.sin(TAU * tt / sec))
x = rain + drops + traffic
# bucle sin costura: fundido cruzado del segundo extra con el principio
fade = np.linspace(0, 1, SR)
x[:SR] = x[:SR] * fade + x[n:n + SR] * (1 - fade)
x = x[:n]
save('intro/street_rain.mp3', x, peak=0.6)
print('[DF] sonidos de la intro listos')
