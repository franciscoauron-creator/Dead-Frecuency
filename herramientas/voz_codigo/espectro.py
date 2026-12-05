import sys, wave, numpy as np
sys.path.insert(0, r'D:\Juego de cloud\dead-frequency-unity\Arte\nuevo\scripts')
from dfraster import write_png
f = sys.argv[sys.argv.index('--')+1]; out = sys.argv[sys.argv.index('--')+2]
w = wave.open(f); sr = w.getframerate(); y = np.frombuffer(w.readframes(w.getnframes()), np.int16).astype(float)/32768
print('STATS', sr, len(y), 'rms', round(float(np.sqrt(np.mean(y**2))),4), 'max', round(float(np.max(np.abs(y))),3))
n=512; hop=128; frames=[y[i:i+n]*np.hanning(n) for i in range(0,len(y)-n,hop)]
S=np.abs(np.fft.rfft(np.array(frames),axis=1)).T; S=20*np.log10(S+1e-6); S=np.clip((S-S.max()+70)/70,0,1)
img=(np.flipud(S)*255).astype(np.uint8); rgb=np.stack([img]*3,-1)
write_png(out, rgb)
