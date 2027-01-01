# Golpes sonoros de los sustos (uno por personaje), mezclados por capas y guardados en Resources/Audio/sfx/stinger_<id>.wav.
# blender -b --factory-startup -P stingers.py   [blender = herramientas\blender.ps1 -> Blender 5.x]
# Capas: grito afinado · golpe grave (sub) · chirrido de servo · capa propia del personaje · pitido de oídos al final.
import aud, numpy as np, wave, os

SFX = r'D:\Juego de cloud\dead-frequency-unity\Assets\Resources\Audio\sfx'
R = 44100
rng = np.random.default_rng(13)


def load(name):
    for ext in ('.wav', '.mp3', '.ogg'):
        p = os.path.join(SFX, name + ext)
        if os.path.exists(p):
            a = aud.Sound(p).resample(R, False).rechannel(1).data()
            return a[:, 0].astype(np.float32)
    raise FileNotFoundError(name)


def pitch(x, f):
    """Cambia tono y duración a la vez (como el pitch de Unity)."""
    idx = np.arange(0, len(x) - 1, f)
    return np.interp(idx, np.arange(len(x)), x).astype(np.float32)


def env(n, a, d):
    t = np.arange(n) / R
    return np.minimum(1.0, t / max(a, 1e-4)) * np.exp(-t / d)


def sub(dur=1.4, f0=72, f1=26):
    n = int(R * dur); t = np.arange(n) / R
    f = f1 + (f0 - f1) * np.exp(-t * 5)
    ph = 2 * np.pi * np.cumsum(f) / R
    x = np.tanh(2.5 * np.sin(ph)) * env(n, 0.004, 0.45)
    click = rng.standard_normal(n) * env(n, 0.0005, 0.012) * 0.8
    return (x + click).astype(np.float32)


def screech(dur=1.1, f0=420, f1=2300, det=(0.97, 1.0, 1.035)):
    n = int(R * dur); t = np.arange(n) / R
    f = f0 * (f1 / f0) ** np.clip(t / 0.35, 0, 1)
    out = np.zeros(n)
    for d in det:
        ph = np.cumsum(f * d) / R
        out += 2 * (ph % 1.0) - 1                      # diente de sierra
    out *= np.sin(2 * np.pi * 37 * t)                  # modulación en anillo: metálico, inhumano
    out = np.tanh(out * 1.8) * env(n, 0.003, 0.32)
    return (out / 3).astype(np.float32)


def static_burst(dur=0.6):
    n = int(R * dur)
    x = rng.standard_normal(n)
    gate = (rng.random(n // 220 + 1) > 0.35).repeat(220)[:n]   # chasquidos cortados, como una radio que se rompe
    return (np.tanh(x * 2) * gate * env(n, 0.001, 0.2) * 0.7).astype(np.float32)


def tinnitus(dur=3.0, f=3800):
    n = int(R * dur); t = np.arange(n) / R
    return (np.sin(2 * np.pi * f * t) * np.minimum(1, t / 0.15) * np.exp(-t / 1.1) * 0.05).astype(np.float32)


def place(buf, x, at, gain):
    i = int(at * R)
    end = min(len(buf), i + len(x))
    buf[i:end] += x[:end - i] * gain


def bitcrush(x, steps=24, hold=6):
    y = np.round(x * steps) / steps
    return np.repeat(y[::hold], hold)[:len(x)]


def save(name, buf):
    peak = np.max(np.abs(buf)) or 1.0
    buf = np.tanh(buf / peak * 1.6) / np.tanh(1.6) * 0.98     # saturación suave: muy fuerte sin recortar feo
    pcm = (buf * 32767).astype(np.int16)
    with wave.open(os.path.join(SFX, name + '.wav'), 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(R); w.writeframes(pcm.tobytes())
    print('STINGER', name, round(len(buf) / R, 2), 's')


scream = load('scream')
feedback = load('feedback')
chime = load('chime')
choir = load('coro_canto')
metal = load('metal_crash')
glitch = load('glitch_2')
L = 3.6

# Locutor: grito grave con la radio reventando (acople + estática + glitch), chirrido de servo.
b = np.zeros(int(R * L), np.float32)
place(b, sub(), 0, 1.0)
place(b, pitch(scream, 0.8), 0, 0.9)
place(b, pitch(scream, 1.12), 0.03, 0.45)
place(b, bitcrush(pitch(feedback, 1.3)[:int(R * 1.6)]), 0, 0.55)
place(b, static_burst(), 0, 0.6)
place(b, pitch(glitch, 0.7), 0.05, 0.5)
place(b, screech(), 0.02, 0.5)
place(b, tinnitus(), 0.9, 1.0)
# save('stinger_locutor', b)   # 31-12: ahora sale de herramientas/sonido/susto_locutor.py (grito que dio fran)

# Kila: la caja de música desafinada y rota bajo un grito agudo, chirrido metálico.
b = np.zeros(int(R * L), np.float32)
place(b, sub(f0=90, f1=34), 0, 0.9)
place(b, pitch(scream, 1.25), 0, 0.85)
place(b, pitch(scream, 0.9), 0.04, 0.4)
mb = pitch(chime, 0.55)
place(b, bitcrush(mb, 12, 9), 0, 0.6)
place(b, pitch(chime, 0.53), 0.01, 0.5)                       # dos cajas desafinadas entre sí
place(b, screech(f0=700, f1=3200), 0, 0.55)
place(b, pitch(metal, 1.3), 0, 0.5)
place(b, tinnitus(f=4200), 0.9, 1.0)
# save('stinger_mascota', b)   # 31-12: ahora sale de herramientas/sonido/susto_kila.py (grito que dio fran)

# Coro: un acorde de voces graves y disonantes (canto a tres tonos) bajo el grito y el golpe.
b = np.zeros(int(R * L), np.float32)
place(b, sub(f0=60, f1=22, dur=1.8), 0, 1.0)
for p_, g in ((0.62, 0.55), (0.66, 0.45), (0.89, 0.35)):
    v = pitch(choir, p_)[:int(R * 2.6)]
    place(b, v * env(len(v), 0.01, 1.4), 0, g)
place(b, pitch(scream, 0.72), 0, 0.9)
place(b, pitch(scream, 0.95), 0.06, 0.4)
place(b, screech(f0=260, f1=1400), 0.03, 0.4)
place(b, tinnitus(f=3500), 1.0, 1.0)
# save('stinger_coro', b)   # 31-12: ahora sale de herramientas/sonido/susto_coro.py (multitud que dio fran)
