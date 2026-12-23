"""Re-cut the original sung takes for Island Jam 0.18.1. Leave Sung0..3 intact."""
import numpy as np
from scipy import signal
import soundfile as sf
from pop_bank import bank, here, melodies, fade, time_stretch

rate=48000
# Seconds in SungSession. Include the final stops and keep consonants with
# their own word even when two words shared a held note in the source.
edges=[
[(.772,1.506),(1.485,2.392),(2.354,3.319),(3.298,4.117)],
[(5.864,6.533),(6.522,7.353),(7.782,8.345),(8.365,9.885)],
[(10.584,11.468),(11.459,12.407),(12.357,13.311),(13.305,14.187)],
[(14.565,15.711),(15.687,17.392),(17.598,18.335),(18.442,20.787)],
[(31.231,31.942),(31.899,32.594),(32.671,33.484),(33.474,34.878)],
[(36.115,36.909),(36.888,37.706),(37.656,38.388),(38.351,39.99)],
[(40.568,41.226),(41.202,42.189),(42.158,42.795),(42.772,44.009)],
[(44.206,45.32),(45.298,46.451),(47.13,47.753),(47.708,49.066)],
[(51.04,51.944),(51.932,52.533),(52.523,53.302),(53.298,54.807)],
[(56.442,57.4),(57.522,58.239),(58.29,58.756),(58.717,60.051)]
]

# Reference pitch of each sustained syllable, in MIDI notes. Retain the slides
# within a word. New cuts change which note carries a few of the stresses.
notes=[[64,67,65,64,64,67,62,67],
       [66,67,65,64,65,62,67,67],
       [67,67,62,60,67,67,66,67],
       [64,67,67,66,66,65,67,66],
       [67,67,66,64,62,64,62,60]]
lengths=(.902,.894,.895,1.355,.907,.902,.736,1.465)
stress=np.array([1.01,.954,1.018,.978,1.014,.99,.886,1.01])

def perform(x, singer, diff, n):
    # Move the vocal tract independently of the sung pitch. Near-unison
    # takes can stay in their original waveform with no phase vocoder.
    color=(0,1.35,.15,-5)[singer]
    if singer==1 and 0<=diff<=2:color=diff
    if color:
        x=signal.resample(x,round(len(x)*2**(-color/12)))
    if diff==color and n*.91<len(x)<=n:
        y=np.pad(x,(0,n-len(x)))
    else:
        y=time_stretch(np.ascontiguousarray(x,dtype='float32'),rate,len(x)/n,
            pitch_shift_in_semitones=float(diff-color),high_quality=True,
            preserve_formants=True,transient_mode='mixed')[0]
        y=np.pad(y[:n],(0,max(0,n-len(y))))
    return y

def polish(y,singer,pos):
    # Level the voiced part of each word without pulling up quiet tails.
    rms=np.sqrt(np.mean(y[:len(y)//480*480].reshape(-1,480)**2,axis=1))
    y*=.182/(np.percentile(rms,77)+1e-6)
    if singer==3:y=np.tanh(y*1.52)/1.44
    high=signal.sosfiltfilt(signal.butter(2,5350,fs=rate,btype='highpass',output='sos'),y)
    env=signal.sosfiltfilt(signal.butter(1,38,fs=rate,output='sos'),high**2)
    reduction=np.clip((np.sqrt(np.maximum(0,env))-.036)*6,0,.51)
    y=y-high*reduction
    y*=np.clip(.135/(np.sqrt(np.mean(y*y))+1e-6),.82,1.25)*stress[pos]
    return fade(.96*np.tanh(y/.96),144,1250 if pos in (3,7) else 420)

def render():
    raw,fs=sf.read(here/'SungSession.wav',dtype='float32')
    mono=signal.resample_poly(raw.mean(axis=1),rate,fs)
    voice=signal.sosfiltfilt(signal.butter(2,99,fs=rate,btype='highpass',output='sos'),mono)
    # Unvoiced final /t/ in след and привет. Keep these short transients at
    # their original speed, even when the preceding vowel changes pitch.
    stops=[]
    for a,b in [(14.066,14.148),(9.996,10.063)]:
        stop=voice[round(a*rate):round(b*rate)].copy()
        stop=signal.sosfiltfilt(signal.butter(2,1850,fs=rate,btype='highpass',output='sos'),stop)
        stops.append(fade(stop,96,540)/np.max(np.abs(stop)))
    for singer,melody in enumerate(melodies):
        samples=np.zeros((40,rate*3//2),dtype='float32')
        for k,line in enumerate(edges):
            for j,(a,b) in enumerate(line):
                pos=k%2*4+j
                choice=k//2
                x=voice[round(a*rate):round(b*rate)].copy()
                if k==1 and j==2:
                    # The initial /m/ of мне is almost silent. Join the nasal
                    # from нам on the same note, leaving the following /n/ intact.
                    nasal=voice[round(18.216*rate):round(18.324*rate)].copy()
                    x=np.concatenate((fade(nasal,480,740)*.72,x))
                # The final stop of шепчет is separated by a breath in the take.
                if k==7 and j==1:
                    x=np.concatenate((fade(x,64,630),voice[round(47.039*rate):round(47.144*rate)]))
                n=round(rate*lengths[pos])
                y=perform(fade(x,96,260),singer,melody[pos]-notes[choice][pos],n)
                samples[pos*5+choice,:n]=polish(y,singer,pos)
                if (pos,choice) in ((3,0),(3,2),(5,0),(7,0),(7,1),(7,2),(7,3),(7,4)):
                    stop=stops[(choice+singer+pos//4)%2]
                    start=n-round(rate*(.089 if pos==5 else .071))
                    samples[pos*5+choice,start:start+len(stop)]+=.091*stop
        sf.write(bank/f'StudioVoice{singer}.wav',samples.ravel(),rate,subtype='PCM_16')

if __name__=='__main__':
    render()
