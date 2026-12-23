"""One-second garden instruments. D minor pentatonic, mono 48 kHz PCM."""
from pathlib import Path
import wave
import numpy as np

rate=48000
t=np.arange(rate)/rate
rng=np.random.default_rng(140)
tau=2*np.pi
sin=np.sin
exp=np.exp
out=Path(__file__).resolve().parents[2]/'Island/Assets/Audio/Resources/Island/EnsemblePads.wav'

def note(f,group,k):
    noise=rng.normal(size=rate)
    breath=np.convolve(noise,np.hanning(17)/5,mode='same')
    phase=tau*f*t+.145*sin(tau*5*t)*np.minimum(1,t*5)
    if group==0:
        # Air jet and a soft attack scoop.
        p=phase+.42*exp(-48*t)
        s=(sin(p)+.095*sin(2*p)+.14*sin(3*p)+breath*(.085+.49*exp(-23*t)))
        s*=np.minimum(1,t*33)*exp(-3.9*t)
    elif group==1:
        p=phase*.5+1.4*exp(-31*t)
        tone=sum(sin(n*p)*exp(-t*(2.5+.92*n))/n**.56 for n in range(1,10))
        s=np.tanh(tone*1.07)*np.minimum(1,t*56)*np.minimum(1,np.maximum(.0,.48-t)*17)
    elif group==2:
        s=sum(sin(phase*ratio)*amp*exp(-t*decay) for ratio,amp,decay in
              ((2,1,4.7),(4.007,.52,6.8),(5.51,.31,9),(8.29,.17,16),(2.015,.38,5.1)))
        s*=np.minimum(1,t*520)
    else:
        base=(74,102,137,172,226)[k]
        p=tau*base*(t+.012*(1-exp(-74*t)))
        s=sin(p)*exp(-(10+k*1.9)*t)+.38*sin(p*1.61)*exp(-22*t)+.18*sin(p*2.12)*exp(-36*t)
        s+=(.57*breath+.055*k*noise)*exp(-95*t)
        s*=np.minimum(1,t*1500)
    if group!=3:
        for ms,gain in ((63,.121),(117,.075),(179,.046)):
            n=rate*ms//1000
            s[n:]+=s[:-n]*gain
    s*=np.minimum(1,(1-t)*15)
    return (s*(.68*32767/np.max(np.abs(s)))).astype('<i2').tobytes()

with wave.open(str(out),'wb') as w:
    w.setparams((1,2,rate,0,'NONE','not compressed'))
    for g in range(4):
        for k,f in enumerate((293.665,349.228,391.995,440,523.251)):
            w.writeframes(note(f,g,k))

# Four bars at 96 BPM, made only from the shipped samples.
with wave.open(str(out),'rb') as w:
    pads=np.frombuffer(w.readframes(rate*20),dtype='<i2').reshape(4,5,rate)
step=rate*60//(96*4)
mix=np.zeros(64*step+rate)
def play(group,key,pos,gain):
    start=int(step*pos)
    mix[start:start+rate]+=gain*pads[group,key]

for bar in range(4):
    start=bar*16
    for pos,key in ((0,0),(3,2),(4,1),(6,3),(8,0),(10,4),(12,1),(15,2)):
        play(3,key,start+pos,.61 if pos%4==0 else .34)
    phrase=(0,2,1,4,3,0) if bar%2 else (0,1,3,2,1,0)
    for pos,key in zip((0,3,6,9,12,14),phrase):
        play(0,key,start+pos,.42)
    if bar:
        play(2,bar,start+2,.28)
        play(2,4,start+10,.25)
    if bar>=2:
        for pos,key in ((0,0),(5,3),(8,2),(12,0)):play(1,key,start+pos,.31)
with wave.open(str(Path(__file__).with_name('Ensemble014.wav')),'wb') as w:
    w.setparams((1,2,rate,0,'NONE','not compressed'))
    w.writeframes((mix*(28700/np.max(np.abs(mix)))).astype('<i2').tobytes())
