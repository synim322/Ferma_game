"""Prepare the 40 sung words from two isolated vocal takes.
From the project root: .audio-tools/venv/Scripts/python.exe Art/Audio/pop_bank.py.
Runtime never needs Python, a model, or a full song recording.
"""
from pathlib import Path
import numpy as np
from scipy import signal
from pedalboard import time_stretch
import soundfile as sf

here=Path(__file__).resolve().parent
bank=here.parents[1]/'Island/Assets/Audio/Resources/Island'
rate=24000
vowels=[
[(.778,1.49),(1.49,2.38),(2.38,3.31),(3.31,4.05)],
[(5.90,6.531),(6.531,7.44),(7.657,8.35),(8.365,9.82)],
[(10.59,11.44),(11.45,12.39),(12.39,13.3),(13.32,14.01)],
[(14.55,15.68),(15.68,17.54),(17.596,18.17),(18.17,20.44)],
[(31.14,31.831),(31.831,32.57),(32.68,33.48),(33.48,34.75)],
[(36.119,36.9),(36.9,37.689),(37.689,38.336),(38.35,39.889)],
[(40.55,41.24),(41.24,42.15),(42.15,42.784),(42.784,43.985)],
[(44.31,45.325),(45.325,46.67),(47.055,47.82),(47.82,48.95)],
[(51.04,51.631),(51.631,52.523),(52.523,53.302),(53.302,54.754)],
[(56.442,57.4),(57.522,58.239),(58.29,58.727),(58.727,59.937)]
]
# Each column is one position in the word game. Tune the sustained syllables,
# keeping their original scoops, consonants and timing within the word.
notes=np.array([[64,67,66,64,67,67,62,67],
                [67,67,66,64,66,62,67,67],
                [67,67,62,60,67,67,66,67],
                [64,67,67,66,66,64,67,67],
                [67,67,67,64,62,64,62,60]])
melodies=[[64,67,65,62,64,67,65,65],
          [67,69,69,65,67,69,69,69],
          [64,67,69,65,67,64,62,65],
          [52,55,53,50,52,55,53,53]]
duration=[.864,.875,.864,1.37,.852,.871,.675,1.43]

def pull():
    x,r=sf.read(here/'SungSession.wav',dtype='float32')
    assert r==44100
    return signal.resample_poly(x,80,147,axis=0).astype(np.float32)
def fade(x,head,tail):
    x[:head]*=np.sin(np.linspace(0,np.pi/2,head))**2
    x[-tail:]*=np.cos(np.linspace(0,np.pi/2,tail))**2
    return x
def segment(x,t,u):
    return x[round(t*rate):round(u*rate)].copy()
def emit(name,data):
    if np.max(abs(data))>=1:raise ValueError(name)
    sf.write(bank/(name+'.wav'),data,rate,subtype='PCM_16')
def stretch(x,length,shift,formants=True):
    y=time_stretch(np.ascontiguousarray(x,dtype='float32'),rate,len(x)/length,
        pitch_shift_in_semitones=float(shift),high_quality=True,preserve_formants=formants,
        transient_mode='mixed')[0]
    return np.pad(y[:length],(0,max(0,length-len(y))))

def vocal_banks():
    vocal=pull().mean(axis=1)
    vocal=signal.sosfilt(signal.butter(2,115,'highpass',fs=rate,output='sos'),vocal)
    for singer,melody in enumerate(melodies):
        samples=np.zeros((40,int(rate*1.5)),dtype='float32')
        for k,edges in enumerate(vowels):
            for j,(a,b) in enumerate(edges):
                pos=k%2*4+j
                choice=k//2
                n=round(duration[pos]*rate)
                x=fade(segment(vocal,a,b),120,370)
                shift=melody[pos]-notes[choice,pos]
                if singer==3:
                    # Lower the formants by five semitones, then tune the bass octave.
                    x=signal.resample(x,round(len(x)*2**(5/12)))
                    shift+=5
                y=stretch(x,n,shift,singer!=1)
                if singer==3:y=np.tanh(y*2.7)
                y=fade(y,215,1320 if pos in (3,7) else 540)
                y*=.137/np.sqrt(np.mean(y*y)+1e-8)
                samples[pos*5+choice,:n]=.85*np.tanh(y/.85)
        emit('Sung'+str(singer),samples.ravel())

if __name__=='__main__':
    vocal_banks()
