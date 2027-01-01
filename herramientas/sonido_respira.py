# Respiración que se acerca a oscuras (noche 8, muertes del Locutor y del Coro). Síntesis propia: ruido filtrado por una garganta.
import numpy as np, wave, sys
R=44100; rng=np.random.default_rng(8)
def banda(n,picos):
    f=np.fft.rfftfreq(n,1/R); g=sum(a*np.exp(-((f-c)/w)**2) for c,w,a in picos)
    x=np.fft.irfft(np.fft.rfft(rng.normal(size=n))*g,n); return x/np.abs(x).max()
def soplo(d,picos,sube,ronco):
    n=int(R*d); t=np.linspace(0,1,n); e=np.minimum(t/sube,1)**1.6*np.clip((1-t)/(1-sube),0,1)**1.3
    r=1+ronco*np.sin(2*np.pi*np.cumsum(27+6*np.sin(2*np.pi*3*t))/R)*np.sin(np.pi*t)
    return banda(n,picos)*e*r
b=np.zeros(int(R*2.6))
def pon(x,at,v): i=int(at*R); b[i:i+len(x)]+=x[:len(b)-i]*v
pon(soplo(0.85,[(700,260,1),(1900,500,.55),(3600,900,.25)],.6,.25),0.02,.55)
pon(soplo(1.45,[(380,170,1),(1150,320,.6),(2500,700,.22)],.18,.6),1.0,.9)
b/=np.abs(b).max()/0.85
w=wave.open(sys.argv[1],'wb'); w.setparams((1,2,R,0,'NONE','')); w.writeframes((b*32767).astype('<i2').tobytes()); w.close()
