import sys,wave,glob,os,numpy as np
src,dst=sys.argv[1:3]
for f in sorted(glob.glob(os.path.join(src,'n8_em_*.wav'))):
    w=wave.open(f); p=w.getparams(); a=np.frombuffer(w.readframes(p.nframes),dtype=np.int16).astype(float)/32768
    n=os.path.basename(f); voz=n[6:8].isdigit(); g=10**((5 if voz else 0)/20)   # las voces, +5 dB con limitador suave; los efectos, igual
    b=a*g
    if voz:
        k=0.6; m=0.88; s=np.abs(b); b=np.where(s>k,np.sign(b)*(k+(m-k)*np.tanh((s-k)/(m-k))),b)
    o=wave.open(os.path.join(dst,n),'w'); o.setparams(p); o.writeframes((b*32767).astype(np.int16).tobytes()); o.close()
    r=np.sqrt((b[np.abs(b)>0.01]**2).mean()) if (np.abs(b)>0.01).any() else 0
    print(n,p.nchannels,p.framerate,round(p.nframes/p.framerate,2),'pico',round(20*np.log10(np.abs(b).max()),1),'rms',round(20*np.log10(r+1e-9),1))
