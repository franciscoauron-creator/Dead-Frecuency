# Graba las voces de la historia (historia.tsv): 3 tomas de cada frase en <salida>/<carpeta>/<nombre>_t<k>.wav, a 22050 Hz (lo que da Piper).
# Va con prioridad baja y en 2 núcleos (máscara NUCLEOS) para no estorbar. Después, historia_elige.ps1 se queda con la toma que mejor se entiende.
# uso: python historia.py <salida> [texto que debe llevar el nombre]
import sys, os, wave, shlex, ctypes, numpy as np
k = ctypes.windll.kernel32; k.GetCurrentProcess.restype = ctypes.c_void_p; h = ctypes.c_void_p(k.GetCurrentProcess()); k.SetPriorityClass(h, 0x40); k.SetProcessAffinityMask(h, ctypes.c_size_t(int(os.environ.get("NUCLEOS", "3"))))
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); import decir as d
v = d.PiperVoice.load(os.path.join(d.PIPER, 'voz', 'es_ES-sharvard-medium.onnx')); d.SR = v.config.sample_rate
for l in open(os.path.join(d.AQUI, 'historia.tsv'), encoding='utf-8'):
    if l.startswith('#') or (len(sys.argv) > 2 and sys.argv[2] not in l.split('\t')[0]): continue
    n, t, o = l.rstrip('\n').split('\t'); os.makedirs(os.path.dirname(os.path.join(sys.argv[1], n)), exist_ok=True)
    for i in range(int(os.environ.get("TOMAS", "3"))):
        y = d.di(v, t, d.opciones(shlex.split(o)))
        with wave.open(os.path.join(sys.argv[1], f'{n}_t{i}.wav'), 'wb') as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(d.SR); w.writeframes((np.clip(y, -1, 1) * 32767).astype('<i2').tobytes())
    print(n, f'{len(y)/d.SR:.1f} s', flush=True)
