"""Level-match the two Unity exports for a verse/chorus listening comparison."""
from pathlib import Path
import numpy as np
import pyloudnorm as pyln
import soundfile as sf

def compare():
    folder=Path(__file__).resolve().parent/'Preview'
    rate=48000
    meter=pyln.Meter(rate)
    parts=[]
    for start in (5,20):
        pair=[]
        for title in ('Первый рассвет','Первый рассвет 0.18.1'):
            audio,sr=sf.read(folder/(title+'.wav'),start=start*rate,frames=10*rate)
            if sr!=rate or len(audio)!=10*rate:
                raise ValueError(title)
            ramp=np.sin(np.linspace(0,np.pi/2,240))**2
            audio[:240]*=ramp[:,None]
            audio[-240:]*=ramp[::-1,None]
            pair.append((audio,meter.integrated_loudness(audio)))
        target=min(-14.,pair[0][1],pair[1][1])
        parts.extend(x*10**((target-level)/20) for x,level in pair)
    sf.write(folder/'Вокал до и после.wav',np.concatenate(parts),rate,subtype='PCM_24')

if __name__=='__main__':
    compare()
