"""
Dead Frequency - procesado y generacion del audio (se ejecuta con el Python de Blender: numpy + aud).

  blender -b --python audio/build_audio.py -- <raiz_proyecto>   [blender = herramientas\blender.ps1 -> Blender 5.x]

Entradas:
  audio/lines.json, audio/jobs.json, audio/raw/*.wav   (voces de Windows, ver audio/tts.ps1)
  audio/downloads/**                                   (packs CC0 de Kenney: impact, rpg, interface)
Salidas:
  public/audio/voice/<id>.mp3   voces procesadas por personaje (radio AM, coro, cinta, susurros...)
  public/audio/sfx/*.mp3        efectos
  public/audio/loop/*.wav       bucles sin corte (ambiente, zumbido, estatica, caja de musica)
  src/game/data/audio.json      manifiesto que lee el juego
"""
import aud, numpy as np, json, os, sys, glob, re

argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
ROOT = argv[0] if argv else os.getcwd()
A = os.path.join(ROOT, 'audio')
OUT = os.path.join(ROOT, 'public', 'audio')
for d in ('voice', 'sfx', 'loop', 'opciones'):
    os.makedirs(os.path.join(OUT, d), exist_ok=True)
# Golpe contra la puerta elegido entre las opciones A-D (las muestras quedan en public/audio/opciones).
BANG_OPTION = 'B'
SR = 44100
VSR = 22050
TAU = 2 * np.pi
rng = np.random.default_rng(1987)


# ----------------------------------------------------------------------------- E/S
def resample(x, a, b):
    if a == b:
        return x
    n = max(1, int(round(len(x) * b / a)))
    X = np.fft.rfft(x)
    m = n // 2 + 1
    Y = np.zeros(m, complex)
    k = min(m, len(X))
    Y[:k] = X[:k]
    return np.fft.irfft(Y, n) * (n / len(x))


def load(path, sr=SR):
    s = aud.Sound.file(path)
    rate = int(s.specs[0])
    d = s.data().astype(np.float64)
    x = d.mean(axis=1) if d.ndim > 1 else d
    return resample(x, rate, sr)


def find(pattern):
    r = sorted(glob.glob(os.path.join(A, 'downloads', '**', pattern), recursive=True))
    if not r:
        raise FileNotFoundError(pattern)
    return r


def save(rel, x, sr=SR, kind='mp3', bitrate=96000, peak=0.89):
    x = np.asarray(x, dtype=np.float64)
    m = np.max(np.abs(x)) if len(x) else 0
    if m > 0:
        x = x / m * peak
    buf = aud.Sound.buffer(x.astype(np.float32).reshape(-1, 1), sr)
    path = os.path.join(OUT, rel)
    if kind == 'mp3':
        buf.write(path, rate=sr, channels=aud.CHANNELS_MONO, format=aud.FORMAT_S16, container=aud.CONTAINER_MP3,
                  codec=aud.CODEC_MP3, bitrate=bitrate)
    else:
        buf.write(path, rate=sr, channels=aud.CHANNELS_MONO, format=aud.FORMAT_S16, container=aud.CONTAINER_WAV, codec=aud.CODEC_PCM)
    return len(x) / sr


# ----------------------------------------------------------------------------- DSP
def spectral(x, sr, fn):
    n = len(x)
    N = 1 << int(np.ceil(np.log2(n + 2)))
    X = np.fft.rfft(x, N)
    f = np.fft.rfftfreq(N, 1 / sr)
    return np.fft.irfft(X * fn(f), N)[:n]


def hp(fc, o=2):
    return lambda f: (f / fc) ** (2 * o) / (1 + (f / fc) ** (2 * o))


def lp(fc, o=2):
    return lambda f: 1 / (1 + (f / fc) ** (2 * o))


def band(x, sr, lo, hi, o=2):
    return spectral(x, sr, lambda f: hp(lo, o)(f) * lp(hi, o)(f))


def peak_eq(x, sr, fc, q, g):
    return spectral(x, sr, lambda f: 1 + (g - 1) / (1 + ((f - fc) / (fc / q)) ** 2))


def conv(a, b):
    n = len(a) + len(b) - 1
    N = 1 << int(np.ceil(np.log2(n)))
    return np.fft.irfft(np.fft.rfft(a, N) * np.fft.rfft(b, N), N)[:n]


def reverb(x, sr, rt=1.2, mix=0.25, tone=4000, pre=0.012):
    n = int(sr * rt * 1.1)
    t = np.arange(n) / sr
    ir = rng.standard_normal(n) * np.exp(-6.9 * t / rt)
    ir = spectral(ir, sr, lp(tone, 1))
    ir[: int(pre * sr)] = 0
    ir /= np.sqrt((ir ** 2).sum()) + 1e-9
    wet = conv(x, ir)
    out = np.zeros(len(wet))
    out[: len(x)] += x * (1 - mix)
    out += wet * mix * 0.7
    return out


def drive(x, d):
    m = np.max(np.abs(x)) + 1e-9
    return np.tanh(d * x / m) / np.tanh(d)


def ring(x, sr, f, m):
    t = np.arange(len(x)) / sr
    return x * (1 - m + m * np.sin(TAU * f * t))


def pitch(x, r, sr=SR):
    """Reproducir r veces mas rapido (r < 1 = mas grave y lento)."""
    return resample(x, sr * r, sr)


def env_ad(n, sr, a=0.005, d=0.3):
    t = np.arange(n) / sr
    return np.minimum(1, t / max(a, 1e-4)) * np.exp(-t / d)


def norm(x, p=1.0):
    m = np.max(np.abs(x)) + 1e-9
    return x / m * p


def mix_at(dst, src, t, sr, gain=1.0):
    i = int(t * sr)
    if i >= len(dst):
        return dst
    j = min(len(dst), i + len(src))
    dst[i:j] += src[: j - i] * gain
    return dst


def fit(a, n):
    return a[:n] if len(a) >= n else np.concatenate([a, np.zeros(n - len(a))])


def silence(sec, sr):
    return np.zeros(int(sec * sr))


def noise(sec, sr):
    return rng.standard_normal(int(sec * sr))


def crackle(n, sr, rate=6.0, amp=0.5):
    y = np.zeros(n)
    k = int(n / sr * rate)
    for p in rng.integers(0, max(1, n - 200), k):
        L = int(rng.integers(20, 160))
        y[p:p + L] += rng.standard_normal(L) * np.exp(-np.arange(L) / (L / 4)) * amp * rng.uniform(0.2, 1)
    return y


def static_bed(n, sr, level=0.05, fade=True):
    s = band(rng.standard_normal(n), sr, 350, min(5000, sr / 2 - 100))
    s = norm(s) * level
    if fade:
        t = np.arange(n) / sr
        e = 0.6 + 0.4 * np.sin(TAU * 0.37 * t + rng.uniform(0, 6)) * np.sin(TAU * 0.11 * t)
        s *= e
    return s + crackle(n, sr, 5, level * 1.5)


def whisperize(x, sr, frame=1024, hop=256):
    win = np.hanning(frame)
    n = len(x)
    pad = np.concatenate([np.zeros(frame), x, np.zeros(frame)])
    out = np.zeros(len(pad))
    acc = np.zeros(len(pad))
    k = np.ones(11) / 11
    for i in range(0, len(pad) - frame, hop):
        S = np.fft.rfft(pad[i:i + frame] * win)
        mag = np.convolve(np.abs(S), k, mode='same')
        Y = mag * np.exp(1j * rng.uniform(0, TAU, len(S)))
        out[i:i + frame] += np.fft.irfft(Y, frame) * win
        acc[i:i + frame] += win ** 2
    out /= np.maximum(acc, 1e-6)
    return peak_eq(out[frame:frame + n], sr, 3000, 1.2, 2.0)


def wow(x, sr, depth_ms=2.5, rate=0.55, flutter_ms=0.3, frate=7.0):
    t = np.arange(len(x)) / sr
    d = (depth_ms * np.sin(TAU * rate * t) + flutter_ms * np.sin(TAU * frate * t + 1)) * sr / 1000
    idx = np.arange(len(x)) - d - (depth_ms + flutter_ms) * sr / 1000
    return np.interp(idx, np.arange(len(x)), x)


def stutter(x, sr, times=2):
    for _ in range(times):
        L = int(0.07 * sr)
        p = int(rng.integers(int(0.2 * len(x)), max(int(0.2 * len(x)) + 1, len(x) - L)))
        chunk = x[p:p + L]
        rep = np.concatenate([chunk * g for g in (1, 0.8, 0.6)])
        x = np.concatenate([x[:p], rep, x[p:]])
    return x


def trim(x, thr=0.004):
    idx = np.where(np.abs(x) > thr * np.max(np.abs(x)))[0]
    if len(idx) == 0:
        return x
    return x[max(0, idx[0] - 200): idx[-1] + 2000]


def tone_partials(f, dur, partials, sr=SR):
    t = np.arange(int(dur * sr)) / sr
    y = np.zeros(len(t))
    for r, a, d in partials:
        y += a * np.sin(TAU * f * r * t + rng.uniform(0, TAU)) * np.exp(-t / d)
    return y * np.minimum(1, t / 0.0015)


# ----------------------------------------------------------------------------- sonidos base
TINE = [(1, 1.0, 1.6), (2.0, 0.07, 0.6), (5.4, 0.3, 0.22), (9.1, 0.1, 0.1)]
BELL = [(0.5, 0.5, 3.5), (1, 1.0, 2.8), (1.19, 0.45, 2.2), (1.5, 0.35, 1.8), (2.0, 0.3, 1.4), (2.52, 0.2, 1.0), (3.0, 0.15, 0.7), (4.2, 0.08, 0.4)]
MELODY = [659.25, 587.33, 523.25, 587.33, 659.25, 659.25, 659.25, 0, 587.33, 587.33, 587.33, 0, 659.25, 783.99, 783.99, 0]


def tine(f, sr=SR):
    y = tone_partials(f * (1 + rng.uniform(-0.003, 0.003)), 2.2, TINE, sr)
    click = band(noise(0.004, sr), sr, 2000, 9000) * 0.25
    y[: len(click)] += click
    return y


def music_box(notes, step, sr=SR, loop=False, swing=0.04):
    L = int(len(notes) * step * sr)
    y = np.zeros(L + int(2.5 * sr))
    for i, f in enumerate(notes):
        t = i * step + rng.uniform(0, swing)
        y = mix_at(y, band(noise(0.006, sr), sr, 800, 4000) * 0.03, t - 0.05, sr)  # mecanismo
        if f > 0:
            y = mix_at(y, tine(f, sr), t, sr, 0.5)
    y = reverb(y, sr, rt=0.5, mix=0.15, tone=6000)
    if loop:
        out = y[:L].copy()
        tail = y[L:]
        out[: min(L, len(tail))] += tail[: min(L, len(tail))]
        return out
    return y


def clap_bank(sr, n=40):
    bank = []
    for _ in range(n):
        L = int(0.03 * sr)
        c = rng.standard_normal(L) * np.exp(-np.arange(L) / (0.006 * sr))
        bank.append(band(c, sr, 600 + rng.uniform(0, 900), 3500 + rng.uniform(0, 3000)))
    return bank


def applause(dur, sr=SR, density=45, identical=False):
    y = np.zeros(int((dur + 0.2) * sr))
    bank = clap_bank(sr)
    if identical:
        t, gap, c = 0.0, 0.09, bank[3]
        while t < dur:
            y = mix_at(y, c, t, sr, 0.8)
            t += gap
            gap *= 1.11
        return reverb(y, sr, rt=1.6, mix=0.35)
    k = int(dur * density)
    for t in np.sort(rng.uniform(0, dur, k)):
        e = min(1, t / 0.4) * min(1, (dur - t) / 0.8)
        y = mix_at(y, bank[int(rng.integers(len(bank)))], t, sr, e * rng.uniform(0.3, 1))
    return reverb(y, sr, rt=1.4, mix=0.3)


def hum(dur, sr, f=50):
    t = np.arange(int(dur * sr)) / sr
    return sum(np.sin(TAU * f * k * t) / k ** 1.3 for k in range(1, 6)) * (0.8 + 0.2 * np.sin(TAU * 0.3 * t))


def carrier(dur, sr):
    t = np.arange(int(dur * sr)) / sr
    f = 1610 / 2 + 30 * np.sin(TAU * 0.4 * t)
    y = np.sin(TAU * np.cumsum(f) / sr) * (0.6 + 0.4 * np.sin(TAU * 3.1 * t))
    return band(y + 0.2 * fit(noise(dur + 0.01, sr), len(t)), sr, 300, 3500)


# ----------------------------------------------------------------------------- voces
def answering_machine(x, sr):
    beep = np.sin(TAU * 1000 * np.arange(int(0.35 * sr)) / sr) * 0.4
    x = band(wow(x, sr, 1.2, 0.8, 0.2, 9), sr, 350, 3000)
    x = drive(x, 2.0) + static_bed(len(x), sr, 0.03, fade=False)
    return np.concatenate([beep, silence(0.25, sr), x])


def tape_on_radio(x, sr):
    """Cinta de casete casera reproducida por una radio de onda media."""
    x = wow(x, sr, depth_ms=3.2, rate=0.45, flutter_ms=0.45, frate=6.5)
    x = band(drive(x, 1.7), sr, 330, 3200)
    x = peak_eq(x, sr, 1200, 1.0, 1.4)
    hiss = band(fit(noise(len(x) / sr + 0.01, sr), len(x)), sr, 1800, 8000) * 0.035
    hum_ = fit(hum(len(x) / sr + 0.01, sr), len(x)) * 0.015
    return x + hiss + hum_ + static_bed(len(x), sr, 0.03)


TAPE_CLICK = None


def tape_click(sr):
    global TAPE_CLICK
    if TAPE_CLICK is None:
        try:
            c = load(find('metalClick.ogg')[0], sr)
        except FileNotFoundError:
            c = band(noise(0.04, sr), sr, 800, 5000) * env_ad(int(0.04 * sr), sr, 0.001, 0.01)
        mech = band(noise(0.25, sr), sr, 100, 1500) * env_ad(int(0.25 * sr), sr, 0.02, 0.08) * 0.3
        TAPE_CLICK = np.concatenate([norm(c) * 0.8, mech])
    return TAPE_CLICK


def split_group(x, sr, n, weights=None):
    """Corta una locución larga en n frases. Candidatos: los silencios (separadores [long pause]); se eligen los
    n-1 que mejor encajan con la longitud esperada de cada frase (proporcional a sus caracteres) y que sean largos."""
    if n <= 1:
        return [trim(x)]
    hop = int(0.02 * sr)
    m = len(x) // hop
    env = np.sqrt(np.mean(x[:m * hop].reshape(m, hop) ** 2, axis=1))
    thr = max(np.percentile(env, 90) * 0.06, 1e-4)
    quiet = env < thr
    gaps, i = [], 0
    while i < m:
        if quiet[i]:
            j = i
            while j < m and quiet[j]:
                j += 1
            if i > 0 and j < m and (j - i) * 0.02 >= 0.12:
                gaps.append(((j - i) * 0.02, (i + j) // 2))
            i = j
        else:
            i += 1
    if len(gaps) < n - 1:
        print('[eleven] AVISO: solo', len(gaps) + 1, 'trozos posibles de', n)
        cuts = [c for _, c in gaps]
    else:
        w = np.array(weights if weights else [1] * n, float)
        target = np.cumsum(w)[:-1] / w.sum() * m  # posición esperada de cada corte (en frames)
        pos = np.array([c for _, c in gaps], float)
        glen = np.array([g for g, _ in gaps], float)
        G = len(gaps)
        cost = lambda k, g: abs(pos[g] - target[k]) / m * 6.0 - min(glen[g], 1.5)
        INF = 1e18
        dp = np.full((n - 1, G), INF)
        back = np.zeros((n - 1, G), int)
        for g in range(G):
            dp[0, g] = cost(0, g)
        for k in range(1, n - 1):
            best, bi = INF, -1
            for g in range(G):
                if g > 0 and dp[k - 1, g - 1] < best:
                    best, bi = dp[k - 1, g - 1], g - 1
                if bi >= 0:
                    dp[k, g] = best + cost(k, g)
                    back[k, g] = bi
        g = int(np.argmin(dp[n - 2]))
        sel = [g]
        for k in range(n - 2, 0, -1):
            g = back[k, g]
            sel.append(g)
        cuts = sorted(int(pos[s]) for s in sel)
    bounds = [0] + [c * hop for c in cuts] + [len(x)]
    return [trim(x[bounds[k]:bounds[k + 1]]) for k in range(len(bounds) - 1)]


def load_eleven():
    """Voces de ElevenLabs (audio/eleven/<grupo>.mp3 + groups.json) -> {id: [pasadas]}."""
    gp = os.path.join(A, 'eleven', 'groups.json')
    if not os.path.exists(gp):
        return {}
    groups = json.load(open(gp, encoding='utf-8'))['groups']
    texts = {l['id']: re.sub(r'\[[^\]]*\]|\([^)]*\)|[«»]', '', l['text']).strip()
             for l in json.load(open(os.path.join(A, 'lines.json'), encoding='utf-8-sig'))}
    out = {}
    for name, ids in groups.items():
        if isinstance(ids, str):
            ids = groups[ids]
        f = os.path.join(A, 'eleven', name + '.mp3')
        if not os.path.exists(f):
            print('[eleven] falta', f)
            continue
        weights = [max(8, len(texts.get(i, ''))) for i in ids]
        parts = split_group(load(f, VSR), VSR, len(ids), weights)
        for lid, p in zip(ids, parts):
            # Los grupos "*_fix" son tomas regrabadas: sustituyen a la del grupo original.
            if name.endswith('_fix'):
                out[lid] = [p]
            else:
                out.setdefault(lid, []).append(p)
        print('[eleven]', name, len(parts), '/', len(ids), 'frases')
        if os.environ.get('DF_SPLIT_DEBUG') == name:
            for lid, p, wt in zip(ids, parts, weights):
                print('   ', lid, round(len(p) / VSR, 2), 's', wt, 'car')
    return out


def process_voice(cast, passes, sr, caller, natural=False):
    if natural and cast in ('kilo', 'w_locutor', 'w_coro'):
        # Voz real que ya susurra: solo color de radio, sin vocoder de susurro.
        if cast == 'w_coro':
            L = max(len(p) for p in passes) + int(0.06 * sr)
            y = np.zeros(L)
            for i, p in enumerate(passes):
                y = mix_at(y, norm(p), i * 0.03, sr, 0.8)
            return reverb(band(y, sr, 300, 5500), sr, rt=2.2, mix=0.45)
        x = norm(passes[0])
        if cast == 'kilo':
            x = band(drive(ring(x, sr, 14, 0.12), 1.4), sr, 250, 5000)
            return reverb(x, sr, rt=0.9, mix=0.25)
        return reverb(band(x, sr, 300, 5500), sr, rt=0.8, mix=0.3)
    if caller.startswith(('tutorial', 'briefing')):
        return tape_on_radio(norm(passes[0]), sr)
    if cast == 'coro':
        L = max(len(p) for p in passes) + int(0.06 * sr)
        y = np.zeros(L)
        for i, p in enumerate(passes):
            y = mix_at(y, norm(p), [0, 0.025, 0.041][i % 3], sr, [0.9, 0.8, 0.7][i % 3])
        y = band(drive(y, 1.4), sr, 180, 4200)
        y = reverb(y, sr, rt=2.6, mix=0.42, tone=3500)
        return y + static_bed(len(y), sr, 0.02)
    x = norm(passes[0])
    if cast == 'locutor':
        x = band(drive(ring(x, sr, 32, 0.22), 2.6), sr, 240, 3800)
        x = reverb(x, sr, rt=0.7, mix=0.18)
        return x + fit(hum(len(x) / sr + 0.01, sr), len(x)) * 0.012 + static_bed(len(x), sr, 0.02)
    if cast == 'loquendo':
        # Voz sintética "de ordenador" por la radio: sin humanizar, banda AM, algo de estática.
        x = band(drive(x, 1.6), sr, 280, 3600)
        return x + static_bed(len(x), sr, 0.03)
    if cast == 'robot':
        # Imitación torpe: modulación en anillo metálica, saturación y cortes digitales.
        x = ring(stutter(x, sr), sr, 95, 0.85)
        x = band(drive(x, 3.2), sr, 300, 3400)
        x = reverb(x, sr, rt=0.4, mix=0.15)
        return x + static_bed(len(x), sr, 0.05)
    if cast in ('raul', 'fake'):
        if 'CONTESTADOR' in caller:
            return answering_machine(x, sr)
        if cast == 'fake':
            x = wow(ring(stutter(x, sr), sr, 48, 0.3), sr, 4, 3, 0.4, 11)
        x = band(drive(x, 1.8), sr, 320, 3100)
        return x + static_bed(len(x), sr, 0.045)
    if cast == 'tape':
        x = band(drive(wow(x, sr), 1.5), sr, 120, 4500)
        x = reverb(x, sr, rt=1.4, mix=0.22)
        hiss = band(fit(noise(len(x) / sr + 0.01, sr), len(x)), sr, 2000, 9000) * 0.02
        return x + hiss
    if cast == 'kilo':
        w = whisperize(x, sr)
        y = norm(x) * 0.7 + norm(w) * 0.35
        y = band(drive(ring(y, sr, 14, 0.18), 1.6), sr, 300, 4500)
        return reverb(y, sr, rt=0.9, mix=0.25)
    if cast == 'w_locutor':
        y = band(whisperize(x, sr), sr, 450, 5500)
        return reverb(y, sr, rt=0.8, mix=0.3)
    if cast == 'w_coro':
        L = max(len(p) for p in passes) + int(0.05 * sr)
        y = np.zeros(L)
        for i, p in enumerate(passes):
            y = mix_at(y, norm(whisperize(norm(p), sr)), i * 0.03, sr, 0.8)
        return reverb(band(y, sr, 400, 5500), sr, rt=2.0, mix=0.45)
    return x


def sfx_prefix(text, sr):
    """Acotaciones entre corchetes -> efectos antes de la voz."""
    low = text.lower()
    parts = []
    tags = re.findall(r'\[([^\]]*)\]', low)
    for tag in tags:
        if 'aplaus' in tag:
            creepy = any(w in tag for w in ('idént', 'lentos', 'iguales', 'repiten', 'detienen', 'una y otra'))
            parts.append(norm(applause(3.5 if creepy else 2.2, sr, identical=creepy)) * 0.8)
        if 'sintonía' in tag:
            parts.append(norm(band(music_box([523.25, 659.25, 783.99, 1046.5, 783.99, 1046.5], 0.16, sr), sr, 300, 4000)) * 0.6)
        if 'zumbido' in tag or 'portadora' in tag:
            parts.append(norm(carrier(1.8, sr)) * 0.5)
        if 'silencio' in tag:
            parts.append(silence(0.9, sr))
    return parts


def build_voices():
    lines = json.load(open(os.path.join(A, 'lines.json'), encoding='utf-8-sig'))
    jobs = json.load(open(os.path.join(A, 'jobs.json'), encoding='utf-8-sig'))
    by_id = {}
    for j in jobs:
        by_id.setdefault(j['id'], []).append(j)
    manifest = {}
    eleven = load_eleven()
    for ln in lines:
        lid, text, caller = ln['id'], ln['text'], ln['caller']
        js = sorted(by_id.get(lid, []), key=lambda j: j['pass'])
        voice = None
        if lid in eleven:
            ps = eleven[lid]
            cast = js[0]['cast'] if js else {'menu_locutor': 'locutor', 'menu_mascota': 'kilo', 'menu_coro': 'coro'}.get(caller, 'raul')
            # Noche 4: la emisora imita a R. con una voz robótica (aún no sabe hacerlo bien).
            if lid.startswith('anonimo_n4'):
                cast = 'robot'
            if lid == 'w_coro_pasillo_oeste':
                y = np.zeros(max(len(p) for p in ps) + int(0.05 * VSR))
                for i, p in enumerate(ps):
                    y = mix_at(y, norm(p), i * 0.02, VSR, 0.8)
                voice = reverb(band(drive(y, 3), VSR, 200, 6000), VSR, rt=1.2, mix=0.3)
            else:
                voice = process_voice(cast, ps, VSR, caller, natural=True)
        elif js:
            passes = [trim(load(os.path.join(A, 'raw', f"{lid}__{j['pass']}.wav"), VSR)) for j in js]
            if lid == 'w_coro_pasillo_oeste':
                # El grito del Coro corriendo: sin susurro, desgarrado.
                x = norm(passes[0])
                y = norm(x) + 0.7 * fit(norm(pitch(x, 0.8, VSR)), len(x)) + 0.5 * fit(norm(pitch(x, 1.3, VSR)), len(x))
                voice = reverb(band(drive(ring(y, VSR, 70, 0.4), 5), VSR, 200, 6000), VSR, rt=1.2, mix=0.3)
            else:
                voice = process_voice(js[0]['cast'], passes, VSR, caller)
        pre = sfx_prefix(text, VSR)
        if voice is None and not pre:
            continue
        parts = []
        for p in pre:
            parts += [p, silence(0.15, VSR)]
        if voice is not None:
            voice = norm(voice)
            # La cinta del tutorial: clic de PLAY al empezar y de STOP al terminar.
            if caller.startswith(('tutorial', 'briefing')):
                last = max(int(l['id'].rsplit('_', 1)[1]) for l in lines if l['caller'] == caller)
                idx = int(lid.rsplit('_', 1)[1])
                if idx == 0:
                    parts += [tape_click(VSR), silence(0.35, VSR)]
                parts.append(voice)
                if idx == last:
                    parts += [silence(0.6, VSR), tape_click(VSR)]
                voice = None
            else:
                parts.append(voice)
        y = np.concatenate(parts)
        manifest[lid] = round(save(f'voice/{lid}.mp3', y, VSR, bitrate=64000), 2)
        print('[voz]', lid, manifest[lid], 's')
    return manifest


# ----------------------------------------------------------------------------- efectos
def build_sfx():
    S = {}
    metal_light = [load(p) for p in find('impactMetal_light_*.ogg')]
    metal_med = [load(p) for p in find('impactMetal_medium_*.ogg')]
    metal_heavy = [load(p) for p in find('impactMetal_heavy_*.ogg')]
    plate_heavy = [load(p) for p in find('impactPlate_heavy_*.ogg')]
    concrete = [load(p) for p in find('footstep_concrete_*.ogg')]
    soft_heavy = [load(p) for p in find('impactSoft_heavy_*.ogg')]
    latch = load(find('metalLatch.ogg')[0])
    creaks = [load(p, VSR) for p in find('creak*.ogg')]
    switches = [load(p) for p in find('switch_*.ogg')]
    toggles = [load(p) for p in find('toggle_*.ogg')]
    glitches = [load(p) for p in find('glitch_*.ogg')]

    def add(name, files):
        S[name] = files

    # Persiana: cerrojo + traqueteo de lamas + golpe final.
    for kind in ('close', 'open'):
        y = np.zeros(int(1.3 * SR))
        y = mix_at(y, latch, 0, SR, 0.8)
        t, gap = 0.05, 0.032
        for i in range(13):
            s = metal_light[int(rng.integers(len(metal_light)))]
            r = rng.uniform(0.5, 0.7) if kind == 'close' else rng.uniform(0.75, 0.95)
            y = mix_at(y, pitch(s, r), t, SR, rng.uniform(0.25, 0.5))
            t += gap * rng.uniform(0.8, 1.2)
        rumble = band(noise(t, SR), SR, 60, 900)
        rumble = rumble * np.linspace(0.6, 1, len(rumble))
        y = mix_at(y, norm(rumble) * 0.25, 0.04, SR)
        if kind == 'close':
            y = mix_at(y, pitch(metal_heavy[1], 0.7), t, SR, 1.0)
            y = mix_at(y, pitch(plate_heavy[2], 0.8), t + 0.005, SR, 0.6)
            th = np.sin(TAU * np.cumsum(np.linspace(70, 35, int(0.3 * SR))) / SR) * env_ad(int(0.3 * SR), SR, 0.002, 0.1)
            y = mix_at(y, th, t, SR, 0.7)
        else:
            y = mix_at(y, pitch(metal_med[0], 0.9), t, SR, 0.5)
        add(f'door_{kind}', [f'sfx/door_{kind}.mp3'])
        save(f'sfx/door_{kind}.mp3', reverb(y, SR, rt=0.6, mix=0.15))

    # Pasos de animatronico: pisada + chasquido metalico + servo.
    # Golpe metálico seco (era el golpe contra la persiana; ahora son los PASOS metálicos de los animatrónicos).
    def shutter_hit(heavy, plate, rate, rattle_n, seed_ofs):
        y = np.zeros(int(1.1 * SR))
        click = band(noise(0.02, SR), SR, 1800, 9000) * env_ad(int(0.02 * SR), SR, 0.0005, 0.004)
        y = mix_at(y, norm(click), 0, SR, 0.9)
        y = mix_at(y, norm(pitch(heavy, rate)), 0.002, SR, 1.0)
        y = mix_at(y, norm(pitch(plate, rate * 1.1)), 0.004, SR, 0.6)
        t = 0.05
        for k in range(rattle_n):
            s = metal_light[(k + seed_ofs) % len(metal_light)]
            y = mix_at(y, norm(pitch(s, rng.uniform(0.85, 1.15))), t, SR, 0.45 * (0.8 ** k))
            t += rng.uniform(0.025, 0.045)
        n = int(0.16 * SR)
        y = mix_at(y, np.sin(TAU * 70 * np.arange(n) / SR) * env_ad(n, SR, 0.001, 0.04), 0, SR, 0.35)
        y = peak_eq(band(y, SR, 90, 12000), SR, 3000, 1.0, 2.2)
        return drive(reverb(y, SR, rt=0.45, mix=0.12), 1.6)

    # Pasos: el antiguo golpe de persiana (pisadas de metal sobre el suelo).
    # v0.4: pasos hidráulicos con servo (opción A de audio/step_options.py, que genera los archivos).
    add('step', [f'sfx/step_A_{i}.mp3' for i in range(3)])

    # Opciones para el golpe contra la puerta (se elige una; BANG_OPTION es la que usa el juego).
    def thud(f0, f1, dur, d=0.12):
        n = int(dur * SR)
        return np.sin(TAU * np.cumsum(np.linspace(f0, f1, n)) / SR) * env_ad(n, SR, 0.002, d)

    def opt_a(i):  # Puño contra la persiana: metal grave, golpe de pecho y traqueteo corto.
        y = np.zeros(int(1.2 * SR))
        y = mix_at(y, norm(pitch(metal_heavy[(i + 1) % 5], 0.72)), 0, SR, 1.0)
        y = mix_at(y, norm(pitch(plate_heavy[i], 0.68)), 0.003, SR, 0.7)
        y = mix_at(y, thud(90, 38, 0.4, 0.14), 0, SR, 0.9)
        t = 0.06
        for k in range(4):
            y = mix_at(y, norm(pitch(metal_light[(k + i) % len(metal_light)], rng.uniform(0.6, 0.8))), t, SR, 0.3 * (0.75 ** k))
            t += rng.uniform(0.03, 0.05)
        return drive(reverb(band(y, SR, 40, 9000), SR, rt=0.8, mix=0.18), 1.4)

    def opt_b(i):  # Embestida: el cuerpo entero contra la puerta, larga vibración de las lamas.
        y = np.zeros(int(1.8 * SR))
        y = mix_at(y, norm(pitch(soft_heavy[i % len(soft_heavy)], 0.55)), 0, SR, 1.0)
        y = mix_at(y, norm(pitch(plate_heavy[(i + 1) % len(plate_heavy)], 0.6)), 0.004, SR, 0.8)
        y = mix_at(y, thud(70, 30, 0.6, 0.2), 0, SR, 1.0)
        t = 0.05
        for k in range(12):
            y = mix_at(y, norm(pitch(metal_light[(k + i) % len(metal_light)], rng.uniform(0.7, 1.0))), t, SR, 0.4 * (0.85 ** k))
            t += rng.uniform(0.025, 0.04)
        rum = band(noise(1.0, SR), SR, 40, 300) * np.exp(-np.arange(int(1.0 * SR)) / SR / 0.35)
        y = mix_at(y, norm(rum) * 0.4, 0, SR)
        return reverb(y, SR, rt=1.1, mix=0.22)

    def opt_c(i):  # Golpe sordo: aporreo pesado y amortiguado, casi sin metal.
        y = np.zeros(int(1.0 * SR))
        y = mix_at(y, norm(pitch(soft_heavy[(i + 1) % len(soft_heavy)], 0.7)), 0, SR, 1.0)
        y = mix_at(y, norm(pitch(concrete[i % len(concrete)], 0.45)), 0.002, SR, 0.6)
        y = mix_at(y, thud(110, 45, 0.35, 0.1), 0, SR, 0.8)
        return reverb(band(y, SR, 35, 3500), SR, rt=0.6, mix=0.15)

    def opt_d(i):  # Zarpazo: arañazo metálico que termina en golpe.
        y = np.zeros(int(1.4 * SR))
        n = int(0.38 * SR)
        tt = np.arange(n) / SR
        scr = band(noise(0.39, SR), SR, 1500, 7000)[:n] * (0.5 + 0.5 * np.sin(TAU * 31 * tt)) * np.minimum(1, tt / 0.05)
        sweep = np.sin(TAU * np.cumsum(np.linspace(2600, 1400, n)) / SR) * 0.3
        y = mix_at(y, norm(scr + sweep) * 0.6, 0, SR)
        y = mix_at(y, norm(pitch(metal_heavy[(i + 3) % 5], 0.85)), 0.36, SR, 1.0)
        y = mix_at(y, thud(80, 35, 0.4, 0.12), 0.36, SR, 0.7)
        return reverb(y, SR, rt=0.7, mix=0.18)

    options = {'A': opt_a, 'B': opt_b, 'C': opt_c, 'D': opt_d}
    for key, fn in options.items():
        demo = np.zeros(int(3.2 * SR))
        for i in range(3):
            y = fn(i)
            save(f'opciones/golpe_{key}_{i}.mp3', y, peak=0.97)
            demo = mix_at(demo, norm(y), i * 0.42 + (0.9 if i == 2 else 0), SR, 0.9)
        save(f'opciones/golpe_{key}_demo.mp3', demo, peak=0.97)
    bangs = []
    for i in range(3):
        bangs.append(f'sfx/bang_{i}.mp3')
        save(f'sfx/bang_{i}.mp3', options[BANG_OPTION](i), peak=0.97)
    add('bang', bangs)

    # Nudillos del Locutor contra la persiana: tres llamadas metálicas, secas.
    knocks = []
    for i in range(2):
        y = np.zeros(int(1.3 * SR))
        for k in range(3):
            hit = shutter_hit(metal_med[(k + i) % len(metal_med)], plate_heavy[(k + i) % len(plate_heavy)], 1.15, 2, k + i)
            y = mix_at(y, norm(hit), k * (0.27 + 0.02 * i), SR, 0.85 if k < 2 else 1.0)
        knocks.append(f'sfx/knock_{i}.mp3')
        save(f'sfx/knock_{i}.mp3', y, peak=0.95)
    add('knock', knocks)

    # Grito del susto: voz desgarrada + chirrido metalico + estatica.
    scream_src = os.path.join(A, 'raw', 'w_coro_pasillo_oeste__0.wav')
    v = trim(load(scream_src)) if os.path.exists(scream_src) else noise(1.4, SR)
    v = v[: int(1.5 * SR)]
    y = norm(v) + 0.8 * fit(norm(pitch(v, 0.75)), len(v)) + 0.6 * fit(norm(pitch(v, 1.35)), len(v))
    y = drive(ring(y, SR, 90, 0.5), 6)
    n = int(1.6 * SR)
    f = np.concatenate([np.linspace(900, 2600, int(0.15 * SR)), np.linspace(2600, 1700, n - int(0.15 * SR))])
    saw = sum(np.sin(TAU * np.cumsum(f * k) / SR) / k for k in range(1, 8))
    screech = band(saw, SR, 800, 6000)
    out = np.zeros(n)
    out = mix_at(out, norm(y), 0, SR, 0.9)
    out = mix_at(out, norm(screech) * env_ad(n, SR, 0.01, 0.8), 0, SR, 0.5)
    nb = norm(band(noise(1.2, SR), SR, 1500, 9000))
    out = mix_at(out, nb * env_ad(len(nb), SR, 0.002, 0.4), 0, SR, 0.4)
    out *= np.minimum(1, (n - np.arange(n)) / (0.3 * SR))
    save('sfx/scream.mp3', band(out, SR, 120, 9000))
    add('scream', ['sfx/scream.mp3'])

    # Generador apagandose.
    n = int(2.8 * SR)
    t = np.arange(n) / SR
    f0 = 100 * np.exp(-t / 0.7) + 6
    ph = np.cumsum(f0) / SR
    y = sum(np.sin(TAU * ph * k) / k for k in range(1, 9)) * np.exp(-t / 1.4)
    y = norm(y) * 0.8
    y = mix_at(y, pitch(metal_light[2], 0.9), 0, SR, 0.6)
    y = mix_at(y, tone_partials(2800, 0.4, [(1, 1, 0.08)]), 0.15, SR, 0.15)
    save('sfx/powerdown.mp3', reverb(y, SR, rt=1.0, mix=0.2))
    add('powerdown', ['sfx/powerdown.mp3'])

    # Golpe de tension (cuerdas disonantes + bombo).
    n = int(2.0 * SR)
    t = np.arange(n) / SR
    y = np.zeros(n)
    for fr in (155.6, 164.8, 233.1, 311.1, 330.0, 466.2):
        vib = 1 + 0.006 * np.sin(TAU * 5.5 * t + rng.uniform(0, 6))
        ph = np.cumsum(fr * vib) / SR
        y += sum(np.sin(TAU * ph * k) / k for k in range(1, 12))
    y = band(y, SR, 120, 5000) * np.minimum(1, t / 0.05) * np.exp(-t / 0.9)
    y = norm(y) * 0.7 + fit(band(noise(2.01, SR), SR, 2000, 8000), n) * 0.03 * np.exp(-t / 0.5)
    y = mix_at(y, pitch(soft_heavy[0], 0.5), 0, SR, 1.0)
    save('sfx/sting.mp3', reverb(y, SR, rt=1.8, mix=0.35))
    add('sting', ['sfx/sting.mp3'])

    # Acople de microfono (REPELER).
    n = int(1.15 * SR)
    t = np.arange(n) / SR
    f = 2200 + 1400 * (t / t[-1]) ** 1.5
    ph = np.cumsum(f) / SR
    y = (np.sin(TAU * ph) + 0.3 * np.sin(TAU * 2 * ph) + 0.15 * np.sin(TAU * 3.01 * ph)) * np.minimum(1, t / 0.4) * np.minimum(1, (t[-1] - t) / 0.08)
    y = band(drive(y, 4), SR, 500, 9000) + static_bed(n, SR, 0.05, fade=False)
    save('sfx/feedback.mp3', y)
    add('feedback', ['sfx/feedback.mp3'])

    # Senal entrante: pitidos de radio + estatica.
    y = np.zeros(int(0.9 * SR))
    for i in range(3):
        n = int(0.085 * SR)
        b = np.sign(np.sin(TAU * 1320 * np.arange(n) / SR)) * env_ad(n, SR, 0.003, 0.2)
        y = mix_at(y, band(b, SR, 600, 3000), i * 0.22, SR, 0.6)
    y += static_bed(len(y), SR, 0.06, fade=False)
    save('sfx/incoming.mp3', y)
    add('incoming', ['sfx/incoming.mp3'])

    # Cambio de camara: glitch + rafaga de estatica.
    cams = []
    for i, g in enumerate(glitches[:3]):
        n = int(0.3 * SR)
        st = fit(norm(band(noise(0.31, SR), SR, 900, 7000)), n) * env_ad(n, SR, 0.002, 0.12)
        y = np.zeros(n + len(g))
        y = mix_at(y, st, 0, SR, 0.6)
        y = mix_at(y, g, 0.01, SR, 0.7)
        cams.append(f'sfx/cam_{i}.mp3')
        save(f'sfx/cam_{i}.mp3', y, peak=0.6)
    add('cam', cams)

    gl = []
    for i, g in enumerate(glitches):
        gl.append(f'sfx/glitch_{i}.mp3')
        save(f'sfx/glitch_{i}.mp3', g, peak=0.7)
    add('glitch', gl)
    cl = []
    for i, s in enumerate(switches[:5]):
        cl.append(f'sfx/click_{i}.mp3')
        save(f'sfx/click_{i}.mp3', s, peak=0.7)
    add('click', cl)
    tg = []
    for i, s in enumerate(toggles[:2]):
        tg.append(f'sfx/toggle_{i}.mp3')
        save(f'sfx/toggle_{i}.mp3', s, peak=0.7)
    add('toggle', tg)

    # Fluorescente que arranca (luz del pasillo).
    y = np.zeros(int(0.45 * SR))
    y = mix_at(y, switches[1], 0, SR, 0.7)
    for k in range(3):
        n = int(0.04 * SR)
        b = band(sum(np.sin(TAU * 100 * j * np.arange(n) / SR) / j for j in range(1, 20)), SR, 150, 6000)
        y = mix_at(y, b, 0.05 + k * 0.09, SR, 0.35)
    save('sfx/light_on.mp3', y, peak=0.7)
    add('light_on', ['sfx/light_on.mp3'])

    # Sintonia (CALMAR) y campanadas de las 6 AM con aplausos.
    save('sfx/jingle.mp3', band(music_box([523.25, 659.25, 783.99, 1046.5, 783.99, 1046.5], 0.15), SR, 250, 6000))
    add('jingle', ['sfx/jingle.mp3'])
    notes = [659.25, 523.25, 587.33, 392.0, 392.0, 587.33, 659.25, 523.25]
    y = np.zeros(int(9 * SR))
    for i, f in enumerate(notes):
        y = mix_at(y, tone_partials(f / 2, 4.0, BELL), i * 0.55, SR, 0.5)
    y = mix_at(y, norm(applause(4.5)) * 0.5, 3.6, SR)
    save('sfx/chime.mp3', reverb(y, SR, rt=2.2, mix=0.3))
    add('chime', ['sfx/chime.mp3'])

    # Canto del Coro al llegar a la puerta: tres voces (formantes de "a" que se cierran en "o"), acorde menor que cae.
    def choir_voice(notes, sr, vib_rate, detune, seed):
        r = np.random.default_rng(seed)
        total = sum(d for _, d in notes)
        n = int(total * sr)
        t = np.arange(n) / sr
        f = np.zeros(n)
        i0 = 0
        for fr, d in notes:
            i1 = min(n, i0 + int(d * sr))
            f[i0:i1] = fr
            i0 = i1
        f[i0:] = notes[-1][0]
        k = int(0.07 * sr)
        f = np.convolve(np.concatenate([np.full(k, f[0]), f, np.full(k, f[-1])]), np.ones(k) / k, mode='same')[k:k + n]
        f = f * detune * (1 + 0.013 * np.sin(TAU * vib_rate * t + r.uniform(0, 6)) * np.minimum(1, t / 0.5))
        ph = np.cumsum(f) / sr
        vowel = np.clip((t - (total - 1.5)) / 1.1, 0, 1)
        F1, F2, F3 = 730 - 170 * vowel, 1090 - 260 * vowel, 2440 - 40 * vowel
        y = np.zeros(n)
        for h in range(1, 42):
            fh = f * h
            amp = (np.exp(-((fh - F1) / 110) ** 2) + 0.6 * np.exp(-((fh - F2) / 130) ** 2)
                   + 0.25 * np.exp(-((fh - F3) / 200) ** 2) + 0.015) / h ** 0.6
            amp = np.where(fh < sr / 2 - 800, amp, 0)
            y += amp * np.sin(TAU * h * ph)
        y = norm(y) + band(r.standard_normal(n), sr, 900, 4500) * 0.05
        return y * np.minimum(1, t / 0.22) * np.minimum(1, (t[-1] - t) / 0.7)

    parts = [([(440.0, 0.45), (392.0, 0.45), (329.6, 1.7)], 5.1, 1.0),
             ([(329.6, 0.45), (293.7, 0.45), (261.6, 1.7)], 5.6, 1.004),
             ([(261.6, 0.45), (246.9, 0.45), (220.0, 1.7)], 4.7, 0.997)]
    total = 2.6
    ch = np.zeros(int((total + 0.2) * SR))
    for i, (notes, vr, dt) in enumerate(parts):
        ch = mix_at(ch, choir_voice(notes, SR, vr, dt, 40 + i), i * 0.03, SR, 0.55)
    ch = wow(norm(ch), SR, depth_ms=3.0, rate=0.4)
    save('sfx/coro_canto.mp3', reverb(band(ch, SR, 140, 7000), SR, rt=2.2, mix=0.4), peak=0.85)
    add('coro_canto', ['sfx/coro_canto.mp3'])

    # Fusible que revienta: chispazo, crepitar y golpe sordo.
    y = np.zeros(int(0.9 * SR))
    ns = int(0.12 * SR)
    y = mix_at(y, norm(band(noise(0.12, SR), SR, 2000, 9000))[:ns] * env_ad(ns, SR, 0.001, 0.03), 0, SR, 0.9)
    y = mix_at(y, crackle(int(0.5 * SR), SR, 40, 0.6), 0.02, SR, 0.6)
    y = mix_at(y, pitch(metal_light[0], 1.3), 0.0, SR, 0.45)
    nt = int(0.35 * SR)
    th = np.sin(TAU * np.cumsum(np.linspace(120, 38, nt)) / SR) * env_ad(nt, SR, 0.002, 0.12)
    y = mix_at(y, th, 0.01, SR, 0.8)
    save('sfx/fuse_pop.mp3', reverb(y, SR, rt=0.7, mix=0.2), peak=0.9)
    add('fuse_pop', ['sfx/fuse_pop.mp3'])

    # Fusible reiniciado: palanca pesada y el zumbido que vuelve.
    y = np.zeros(int(1.0 * SR))
    y = mix_at(y, pitch(toggles[0], 0.6), 0, SR, 0.9)
    y = mix_at(y, pitch(metal_med[0], 0.8), 0.02, SR, 0.4)
    nh = int(0.8 * SR)
    th = np.arange(nh) / SR
    fr = 40 + 60 * np.minimum(1, th / 0.5)
    hm = sum(np.sin(TAU * np.cumsum(fr * k) / SR) / k for k in range(1, 8)) * np.minimum(1, th / 0.25) * np.exp(-th / 0.5)
    y = mix_at(y, band(hm, SR, 60, 2000), 0.12, SR, 0.4)
    save('sfx/fuse_on.mp3', y, peak=0.8)
    add('fuse_on', ['sfx/fuse_on.mp3'])

    # ----------------------------------------------------------------- bucles (WAV, sin corte)
    L = {}
    dur, xf = 24.0, 2.0
    n = int((dur + xf) * VSR)
    brown = np.cumsum(rng.standard_normal(n))
    brown = band(brown - np.convolve(brown, np.ones(4001) / 4001, mode='same'), VSR, 25, 320)
    amb = norm(brown) * 0.5 + fit(hum(dur + xf + 0.01, VSR), n) * 0.06
    for k in range(4):
        c = creaks[k % len(creaks)]
        amb = mix_at(amb, norm(band(pitch(c, rng.uniform(0.55, 0.75), VSR), VSR, 80, 2500)) * 0.12, rng.uniform(1, dur - 3), VSR)
    amb = reverb(amb, VSR, rt=1.5, mix=0.2)[:n]
    N = int(dur * VSR)
    X = int(xf * VSR)
    loop = amb[:N].copy()
    ramp = np.linspace(0, 1, X)
    loop[:X] = loop[:X] * ramp + amb[N:N + X] * (1 - ramp)
    save('loop/ambience.wav', loop, VSR, kind='wav', peak=0.7)
    L['ambience'] = 'loop/ambience.wav'

    n = int(2.0 * VSR)
    t = np.arange(n) / VSR
    bz = sum(np.sin(TAU * 100 * k * t + rng.uniform(0, 6)) / k ** 0.7 for k in range(1, 40))
    bz = band(bz, VSR, 150, 7000) * (1 + 0.05 * np.sin(TAU * 0.5 * t))
    bz = norm(bz) + crackle(n, VSR, 3, 0.4)
    save('loop/buzz.wav', bz, VSR, kind='wav', peak=0.6)
    L['buzz'] = 'loop/buzz.wav'

    n = int(4.0 * VSR)
    t = np.arange(n) / VSR
    st = band(rng.standard_normal(n), VSR, 300, 6000)
    st = norm(st) * (0.75 + 0.25 * np.sin(TAU * 0.5 * t) * np.sin(TAU * 1.75 * t))
    st += crackle(n, VSR, 9, 0.5) + 0.04 * np.sin(TAU * np.cumsum(1000 + 300 * np.sin(TAU * 0.25 * t)) / VSR)
    save('loop/static.wav', st, VSR, kind='wav', peak=0.7)
    L['static'] = 'loop/static.wav'

    # Canto gregoriano del Coro en tu puerta (bucle): melodía en modo dórico de re, una voz a la cuarta
    # inferior (organum) y un bordón grave; vocales de "Kyrie eleison", iglesia enorme.
    FORM = {'a': (730, 1090, 2440), 'e': (530, 1840, 2480), 'i': (300, 2200, 2950), 'o': (570, 840, 2410), 'u': (320, 870, 2240)}

    def greg_voice(notes, sr, tilt, seed):
        r = np.random.default_rng(seed)
        total = sum(d for _, d, _ in notes)
        n = int(total * sr)
        t = np.arange(n) / sr
        f = np.zeros(n)
        fv = np.zeros((3, n))
        i0 = 0
        for fr, d, v in notes:
            i1 = min(n, i0 + int(d * sr))
            f[i0:i1] = fr
            fv[:, i0:i1] = np.array(FORM[v])[:, None] * 0.92
            i0 = i1
        k = int(0.08 * sr)
        sm = lambda a: np.convolve(np.concatenate([np.full(k, a[0]), a, np.full(k, a[-1])]), np.ones(k) / k, mode='same')[k:k + n]
        f = sm(f) * (1 + 0.004 * np.sin(TAU * 4.6 * t + r.uniform(0, 6)))
        F1, F2, F3 = sm(fv[0]), sm(fv[1]), sm(fv[2])
        ph = np.cumsum(f) / sr
        y = np.zeros(n)
        for h in range(1, 60):
            fh = f * h
            amp = (np.exp(-((fh - F1) / 100) ** 2) + 0.5 * np.exp(-((fh - F2) / 140) ** 2)
                   + 0.3 * np.exp(-((fh - F3) / 220) ** 2) + 0.01) / h ** tilt
            amp = np.where(fh < sr / 2 - 800, amp, 0)
            y += amp * np.sin(TAU * h * ph)
        return norm(y) + band(r.standard_normal(n), sr, 700, 3500) * 0.03

    D3, E3, F3_, G3, A3, B3, C4 = 146.83, 164.81, 174.61, 196.0, 220.0, 246.94, 261.63
    mel = [(D3, 0.9, 'i'), (F3_, 0.6, 'i'), (G3, 0.6, 'e'), (A3, 1.3, 'e'), (G3, 0.5, 'e'), (A3, 0.5, 'e'), (C4, 0.9, 'e'),
           (B3, 0.5, 'e'), (A3, 1.5, 'i'), (G3, 0.6, 'o'), (F3_, 0.6, 'o'), (G3, 0.8, 'o'), (E3, 0.7, 'i'), (D3, 2.4, 'o'), (D3, 0.9, 'u')]
    gdur = sum(d for _, d, _ in mel)
    gn = int(gdur * VSR)
    g = np.zeros(gn + int(4 * VSR))
    g = mix_at(g, greg_voice(mel, VSR, 0.9, 7), 0, VSR, 0.5)
    g = mix_at(g, greg_voice([(fr * 0.75, d, v) for fr, d, v in mel], VSR, 0.95, 8), 0.02, VSR, 0.38)
    g = mix_at(g, greg_voice([(73.42, gdur, 'o')], VSR, 1.0, 9) * np.minimum(1, np.arange(gn) / VSR / 1.0), 0, VSR, 0.3)
    g = reverb(band(g, VSR, 60, 6000), VSR, rt=3.2, mix=0.45)
    gx = int(2.0 * VSR)
    gl = g[:gn].copy()
    ramp = np.linspace(0, 1, gx)
    gl[:gx] = gl[:gx] * ramp + g[gn:gn + gx] * (1 - ramp)
    save('loop/coro_gregoriano.wav', gl, VSR, kind='wav', peak=0.8)
    L['coro_gregoriano'] = 'loop/coro_gregoriano.wav'

    mb = music_box(MELODY, 0.41, VSR, loop=True)
    save('loop/musicbox.wav', mb, VSR, kind='wav', peak=0.8)
    L['musicbox'] = 'loop/musicbox.wav'
    return S, L


# ----------------------------------------------------------------------------- main
voices = build_voices()
sfx, loops = build_sfx()
manifest = {'voices': voices, 'sfx': sfx, 'loops': loops}
with open(os.path.join(ROOT, 'src', 'game', 'data', 'audio.json'), 'w', encoding='utf-8') as f:
    json.dump(manifest, f, indent=1, ensure_ascii=False)
print('[audio] FIN', len(voices), 'voces,', len(sfx), 'efectos,', len(loops), 'bucles')
