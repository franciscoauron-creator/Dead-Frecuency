# Zumbido del fluorescente (Audio/loop/buzz), 31-12-2026: síntesis propia, 12 s en bucle exacto.
# Imita lo que suena en un tubo viejo: chapas de la reactancia vibrando a 100 Hz (golpecitos desiguales que excitan la carcasa),
# siseo del gas dos veces por ciclo de red, vibración que afloja y aprieta, y algún chasquido del tubo.
# Todo se hace y se filtra en círculo, así que el final empalma con el principio sin corte. Uso: python zumbido_luz.py salida.wav
import sys, wave
import numpy as np
SR, S = 44100, 12
N = SR * S; t = np.arange(N) / SR; R = np.random.default_rng(1983)
F = np.fft.rfftfreq(N, 1 / SR)

def resp(x, h): return np.fft.irfft(np.fft.rfft(x) * h, N)
def banda(a, b, p=2): return 1 / np.sqrt(1 + (a / np.maximum(F, 1e-6)) ** (2 * p)) / np.sqrt(1 + (F / b) ** (2 * p))
def lento(f):                                    # variación lenta, media 0 y desviación 1, también circular
    x = resp(R.standard_normal(N), np.exp(-(F / f) ** 2)); x -= x.mean(); return x / x.std()
def rms(x): return x / np.sqrt((x ** 2).mean())

fase = 2 * np.pi * 50 * t + .05 * lento(.4)      # la red no es un reloj perfecto
# 1 · zumbido grave del hierro: 100 Hz y armónicos, cada uno respirando por su cuenta
hierro = sum(a * (1 + .10 * lento(.5)) * np.cos(2 * h * fase + R.uniform(0, 6.28))
             for h, a in ((1, 1), (2, .55), (3, .34), (4, .2), (5, .13), (6, .09), (8, .05)))
hierro += .10 * np.cos(fase)                     # pizca de 50 Hz: los dos semiciclos no son iguales
# 2 · chapa suelta: un toque por semiciclo, de fuerza desigual, que resuena en la carcasa metálica
s = np.sin(fase); toque = np.clip(np.abs(s) - .80, 0, None) ** 1.5 * np.where(s > 0, 1, .72)
toque *= (1 + .22 * lento(35)) * np.clip(1 + .35 * lento(.7), .25, 2)
carcasa = sum(g / (1 + 1j * q * (F / f - f / np.maximum(F, 1e-6))) for f, q, g in
              ((410, 7, .6), (930, 11, 1), (1730, 14, .8), (2640, 16, .55), (4100, 14, .3)))
chapa = resp(toque, carcasa * banda(250, 7000))
# 3 · siseo del gas, que se enciende y se apaga 100 veces por segundo
gas = resp(R.standard_normal(N), banda(2200, 9500)) * (.35 + .65 * np.abs(s) ** 3) * np.clip(1 + .25 * lento(2), .3, 2)
# 4 · chasquidos sueltos del tubo, flojos y a destiempo
ch = np.zeros(N)
for p in (1.37, 1.45, 4.92, 7.61, 7.66, 7.78, 10.53): ch[int(p * SR)] = R.uniform(.4, 1) * R.choice((-1, 1))
ch = resp(ch, sum(1 / (1 + 1j * 9 * (F / f - f / np.maximum(F, 1e-6))) for f in (1500, 3100, 5200)))
x = rms(hierro) * .60 + rms(chapa) * .50 + rms(gas) * .085 + ch / np.abs(ch).max() * .55
x *= 1 + .05 * lento(.6)
# 5 · suena en un pasillo: primeras reflexiones y un altavoz que no baja de 70 Hz
eco = sum(g * np.roll(x, int(d * SR)) for d, g in ((.0071, .22), (.0133, -.16), (.0212, .12), (.0347, -.08)))
x = resp(x + resp(eco, banda(150, 3500)), banda(75, 9000))
x = rms(x) * 10 ** (-16 / 20); x = np.where(np.abs(x) > .6, np.sign(x) * (.6 + .35 * np.tanh((np.abs(x) - .6) / .35)), x)
with wave.open(sys.argv[1], 'wb') as w:
    w.setparams((1, 2, SR, N, 'NONE', '')); w.writeframes((x * 32767).astype('<i2').tobytes())
d = np.abs(np.diff(np.append(x, x[0]))); print('pico %.2f  rms %.1f dB  salto en el empalme %.4f (máximo dentro %.4f)' % (np.abs(x).max(), 20 * np.log10(np.sqrt((x ** 2).mean())), d[-1], d.max()))
