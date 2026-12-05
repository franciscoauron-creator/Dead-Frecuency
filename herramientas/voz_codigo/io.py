import sys, wave, struct, numpy as np, os
src = sys.argv[sys.argv.index('--')+1]; out = sys.argv[sys.argv.index('--')+2]
for i in range(10):
    w = wave.open(os.path.join(src, f'code_{i}.wav')); sr = w.getframerate(); ch=w.getnchannels(); sw=w.getsampwidth()
    y = np.frombuffer(w.readframes(w.getnframes()), np.int16).astype(float)/32768
    if i==0: print('REF', sr, ch, sw)
    with wave.open(os.path.join(out, f'code_{i}.wav'), 'wb') as o:
        o.setnchannels(1); o.setsampwidth(2); o.setframerate(sr)
        o.writeframes(b''.join(struct.pack('<h', int(max(-1,min(1,v))*32767)) for v in y))
