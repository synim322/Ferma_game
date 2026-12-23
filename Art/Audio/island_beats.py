"""Original 96 BPM performances for Island Jam. No recorded loops or song files.
Run with .audio-tools/venv/Scripts/python.exe Art/Audio/island_beats.py.
Each score has separate A/B variations. Render instruments with GeneralUser GS;
synthesize percussion and bass from oscillators and shaped noise.
"""
from pathlib import Path
import numpy as np
from scipy import signal
from tinysoundfont import Synth
import soundfile as sf

root=Path(__file__).resolve().parents[2]
assets=root/'Island/Assets/Audio/Resources/Island'
rate=24000
step=rate*60//96//4
frames=rate*10
pi=np.pi
def level(x,target):
    return x*(target/np.sqrt(np.mean(x*x)+1e-10))

# Pitch voicings, bass roots, and melodic responses in sixteenth-note time.
scores=[
    ('Манго',[[55,60,64,69],[57,60,62,65],[55,60,64,67],[57,60,65,69]],
     [36,38,33,41],[
      [(2,76),(5,79),(7,81),(11,79),(14,76)],[(1,74),(6,77),(9,76),(12,74)],
      [(2,76),(5,79),(7,81),(11,84),(14,81)],[(2,77),(6,76),(9,72),(14,74)]]),
    ('Полночь',[[55,59,62,64],[53,57,60,64],[52,55,59,62],[53,57,60,67]],
     [40,38,36,41],[
      [(0,71),(3,74),(10,67),(14,64)],[(4,69),(7,72),(10,69)],
      [(0,67),(6,71),(10,74),(14,76)],[(2,72),(5,69),(11,67),(15,71)]]),
    ('Искры',[[60,64,67,72],[57,62,65,69],[55,60,64,69],[57,60,65,72]],
     [36,38,40,41],[
      [(0,72),(3,76),(6,79),(8,76),(10,79),(13,81)],
      [(0,77),(3,74),(6,69),(9,72),(12,74)],
      [(0,76),(3,79),(6,84),(8,83),(10,79),(13,76)],
      [(0,77),(3,81),(6,84),(9,81),(11,79),(14,77)]]),
]
def take(style,chorus):
    name,chords,roots,hook=scores[style]
    rng=np.random.default_rng(2831+style*37+chorus)
    swing=(.05,.17,.025)[style]
    def at(t):
        return round((t+(swing if int(t)%2==1 else 0))*step)
    def play(dst,t,voice):
        pos=at(t)
        end=pos+len(voice)
        dst[pos:min(frames,end)]+=voice[:frames-pos]
        if end>frames:dst[:end-frames]+=voice[frames-pos:]
    drums=np.zeros(frames);bass=np.zeros(frames);top=np.zeros(frames)
    def pluck(t,n,vel):
        x=np.arange(int(rate*.78))/rate
        hz=440*2**((n-69)/12)
        p=2*pi*hz*x+.057*np.sin(2*pi*5*x)
        if style==0:
            tone=np.sin(p+.62*np.sin(p*3)*np.exp(-22*x))+.21*np.sin(p*4.01)*np.exp(-26*x)
        elif style==1:
            tone=np.sin(p+.49*np.sin(p*2.003)*np.exp(-6*x))+.19*np.sin(p*2.002)
        else:
            tone=np.sin(p+.87*np.sin(p*2.005)*np.exp(-16*x))+.26*np.sin(p*2.01)
        env=np.exp(-(8,4,10)[style]*x)*np.minimum(1,x*320)*np.minimum(1,(x[-1]-x)*24)
        play(top,t,tone*env*vel)
    def hit(t,kind,velocity):
        x=np.arange(int(rate*.49))/rate
        noise=rng.standard_normal(len(x))
        def band(lo,hi):
            return signal.sosfilt(signal.butter(2,[lo,hi],fs=rate,btype='bandpass',output='sos'),noise)
        if kind=='kick':
            v=np.sin(2*pi*(51*x+1.68*(1-np.exp(-52*x))))*np.exp(-10*x)
            v+=band(1600,5400)*np.exp(-510*x)*.3
        elif kind=='snap':
            snap=band(650,7400)
            env=sum(np.exp(-85*np.maximum(0,x-n))*(x>=n) for n in (0,.009,.021))
            v=snap*(env*.35+.46*np.exp(-16*x))
            v+=.37*np.sin(2*pi*(181*x+.21*(1-np.exp(-62*x))))*np.exp(-24*x)
        elif kind=='stick':
            v=(np.sin(2*pi*782*x)+.7*np.sin(2*pi*1234*x))*np.exp(-99*x)+band(520,5100)*np.exp(-65*x)*.32
        else:
            v=band(5600,11100)*np.exp((-25 if kind=='open' else -94)*x)
        play(drums,t,velocity*np.tanh(v*1.7)*np.minimum(1,x*3000))
    def low(t,n,length,vel):
        x=np.arange(round(step*length))/rate
        hz=440*2**((n-69)/12)
        phase=2*pi*hz*x+.38*(1-np.exp(-54*x))
        tone=np.sin(phase)+(.25+.32*np.exp(-11*x))*np.sin(2*phase)+.12*np.sin(3*phase)
        if style==2:tone+=.21*np.cos(4*phase)*np.exp(-7*x)
        env=np.minimum(1,x*110)*np.minimum(1,(x[-1]-x)*24)*np.exp(-(2.5 if style==0 else 1.2)*x)
        play(bass,t,vel*env*tone)
    events=[]
    def note(track,t,n,duration,velocity):
        start=max(0,min(frames-2,at(t)+rng.integers(-80,85)))
        events.append((start,track,n,velocity))
        events.append((start+int(duration*step),track,n,0))
    for bar,(chord,base) in enumerate(zip(chords,roots)):
        p=bar*16
        kicks=([0,6,10] if bar%2==0 else [0,7,10,14],[0,7,10] if bar%2==0 else [0,3,11],[0,4,8,12])[style]
        for j in kicks:hit(p+j,'kick',1 if j==0 else .78)
        for j in ([8] if style==1 else [4,12]):
            hit(p+j+.065 if style!=2 else p+j,'snap',.53 if chorus else .4)
            if style==0:hit(p+j+.015,'stick',.18)
        for j in range(0,16,2):
            vel=(.16 if j%4 else .075)*rng.uniform(.8,1.1)
            hit(p+j,'open' if j==14 or (style==2 and j%4) else 'hat',vel)
            if chorus and j in (2,10,14):hit(p+j+1,'hat',vel*.54)
        if bar in (1,3):hit(p+15,'stick',.15)
        if style==0:
            pattern=[(0,0,4.7),(6,7,1.5),(9,12,1.7),(12,0,2.4)]
            comp=[(2,1.45),(6,1.37),(11,1.21),(14,1.32)]
        elif style==1:
            pattern=[(0,0,6.6),(7,12,1.67),(10,0,4.25)]
            comp=[(.075,6.6),(7.22,2.38),(10.14,4.9)]
        else:
            pattern=[(0,0,1.4),(2,12,1.6),(5,0,1.6),(7,7,1.2),(10,12,1.58),(12,0,1.37),(14,7,1.42)]
            comp=[(1,1.45),(4,1.23),(7,1.35),(10,.98),(13,1.63)]
        for t,offset,d in pattern:low(p+t,base+offset,d,.8 if offset else 1.)
        if bar%2:low(p+15,roots[(bar+1)%4]-1,.89,.53)
        for t,length in comp:
            for j,n in enumerate(chord):
                note(0,p+t+j*.045,n,length,rng.integers(61,82))
        for j,n in enumerate(chord):
            if style==1:
                note(1,p+.10*j,n+12,11,43)
            else:
                note(1,p+.35*j,n,6.5,50)
                note(1,p+8+.15*j,n,4,48)
        for j,(t,n) in enumerate(hook[bar]):
            # Space for the singer in A. The full answering motif is in B.
            if chorus or j>=len(hook[bar])-2:
                note(2,p+t,n,1.55 if style!=1 else 2.95,76 if chorus else 52)
                pluck(p+t,n,1 if j%2==0 else .8)
    synth=Synth(samplerate=rate)
    soundfont=synth.sfload(str(root/'.audio-tools/GeneralUser-GS.sf2'))
    for i,program in enumerate(((24,4,12),(4,89,11),(28,5,81))[style]):
        synth.program_select(i,soundfont,0,program)
        synth.control_change(i,10,[47,79,67][i])
        synth.control_change(i,7,[100,70,91 if style!=2 else 61][i])
    # Wrap sustained notes from the preceding cycle. Delay the higher voice across the stereo field.
    out=np.zeros((frames+rate*3,2),dtype=np.float32)
    pos=0
    for end,track,n,vel in sorted(events):
        if end>pos:
            out[pos:end]=np.frombuffer(synth.generate(int(end-pos)),np.float32).reshape(-1,2)
            pos=end
        if vel:synth.noteon(track,n,int(vel))
        else:synth.noteoff(track,n)
    out[pos:]=np.frombuffer(synth.generate(len(out)-pos),np.float32).reshape(-1,2)
    music=out[:frames].copy()
    music[:3*rate]+=out[frames:]*np.linspace(1,0,3*rate)[:,None]
    music=signal.sosfilt(signal.butter(2,128,fs=rate,btype='highpass',output='sos'),music,axis=0)
    music+=.124*np.roll(music[:,::-1],3*step,axis=0)+.066*np.roll(music,5*step,axis=0)
    if style==1:
        music=signal.sosfilt(signal.butter(2,6700,fs=rate,output='sos'),music,axis=0)
    side=np.ones(frames)
    for i in range(4):
        t=np.arange(4*step)/rate
        side[i*4*step:(i+1)*4*step]-=(.24 if style==2 else .11)*np.exp(-17*t)
    keys=level(music*side[:,None],.084 if chorus else .077)
    melody=level(top,.044 if chorus else .021)
    keys+=np.stack([melody+.21*np.roll(melody,step*3),.87*melody+.24*np.roll(melody,step*5)],axis=1)
    pair=np.stack((level(bass*side,.088),level(drums,.082)),axis=1)
    return np.tanh(keys),np.tanh(pair)

if __name__=='__main__':
    clips=[take(n,c) for n in range(3) for c in (0,1)]
    for i,name in enumerate(('JamKeys','JamRhythm')):
        sf.write(assets/(name+'.wav'),np.concatenate([v[i] for v in clips]),rate,subtype='PCM_16')
