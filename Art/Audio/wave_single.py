"""Island Jam / Поймай волну. Render two original vocal takes and local game layers."""
from pathlib import Path
import math
import subprocess
import sys
import numpy as np
import pyloudnorm as pyln
import soundfile as sf
from scipy import signal

here=Path(__file__).resolve().parent
root=here.parents[1]
bank=root/'Island/Assets/Audio/Resources/Island'
rate=48000
beat=60/95
def frames(t):
    return round(t*rate)
def read(path):
    data,sr=sf.read(path,dtype='float32')
    if sr!=rate:raise ValueError(f'Expected 48 kHz: {path}')
    return data
def crop(a,start,end):
    return a[frames(start):frames(end)]
def cross(a,b,duration):
    n=frames(duration)
    angle=np.linspace(0,np.pi/2,n,dtype=np.float32)[:,None]
    return np.concatenate([a[:-n],np.cos(angle)*a[-n:]+np.sin(angle)*b[:n],b[n:]])
def bell(n):
    return np.sin(np.linspace(0,np.pi/2,n,dtype=np.float32))**2

def arrange(a,b):
    # The first verse leads into take B's refrain. Insert the marimba turnaround.
    one=crop(a,0,21.917).copy()
    one[:frames(.36)]*=bell(frames(.36))[:,None]
    two=crop(b,52.95,71.43)
    middle=crop(b,10.436,20.602)
    main=cross(one,two,.148)
    bstart=len(main)/rate-len(two)/rate
    main=cross(main,middle,.06)
    bridge=len(main)/rate-len(middle)/rate
    main=cross(main,a[frames(50.542):],.06)
    offset=len(main)/rate-len(a)/rate
    main[-frames(.4):]*=bell(frames(.4))[::-1,None]
    start=1.42
    main=np.pad(main,((frames(start),frames(3.2)),(0,0)))
    def lay(t,clip,vol,pan=0):
        i=frames(t)
        clip=clip[:len(main)-i]
        if clip.ndim==1:clip=clip[:,None]
        main[i:i+len(clip)]+=clip*vol*np.array([math.sqrt(1-pan),math.sqrt(1+pan)])
    # Keep broadband surf out of the vocal range. Use separate swells on the bridge.
    surf=read(bank/'Shore.wav')
    surf=signal.sosfilt(signal.butter(2,[120,6900],fs=rate,btype='bandpass',output='sos'),surf,axis=0)
    def swell(t,duration,vol,pan):
        wave=surf[:frames(duration)].copy()
        wave[:frames(.22)]*=bell(frames(.22))[:,None]
        wave[frames(.22):]*=bell(len(wave)-frames(.22))[::-1,None]
        lay(t,wave,vol,pan)
    swell(.0,7.4,.31,-.1)
    swell(start+21.41,2.4,.095,.35)
    swell(start+offset+64.88,4.2,.17,-.25)
    swell(start+offset+105.45,7.6,.245,.2)
    pads=read(bank/'GardenPads.wav').reshape(-1,rate)
    # Offbeat shakers, an alternating side stick, and claps on the chorus backbeat.
    for down,n in [(start+10.49,16),(start+bstart+55.17,24),(start+bridge+.052,16),
                   (start+offset+70.49,32)]:
        for i in range(n):
            t=down+beat*i
            lay(t+beat*.51,pads[4],.095 if i%2 else .075,.38 if i%2 else -.38)
            if n>16 and i%2:lay(t+.009,pads[2],.103,-.2)
            if n==16 and i%4==3:
                lay(t+beat*.756,pads[1],.098,.39)
                lay(t+beat*.88,pads[1],.047,-.5)
    # Clear DC and inaudible rumble, then measure the finished stereo file.
    master=signal.sosfilt(signal.butter(2,26,fs=rate,btype='highpass',output='sos'),main,axis=0)
    meter=pyln.Meter(rate)
    initial=meter.integrated_loudness(master)
    peak=max(abs(signal.resample_poly(master[i:i+rate*5],4,1,axis=0)).max()
             for i in range(0,len(master),rate*5))
    gain=min(10**((-14-initial)/20),10**(-1.35/20)/peak)
    print(f'{len(master)/rate:.2f} s, {initial+20*math.log10(gain):.2f} LUFS, {20*math.log10(gain*peak):.2f} dBTP')
    return master*gain

if __name__=='__main__':
    source=sys.argv[1:] or [
        here/'Preview/song-20261222-094852-897566/67988cdf-b7e3-1697-057d-b85f2bd50596.wav',
        here/'Preview/song-20261222-095014-431249/02faba00-4259-0496-6ea6-30eb3a5a0401.wav']
    master=arrange(*map(read,source))
    title='Поймай волну'
    out=here/title
    sf.write(out.with_suffix('.wav'),master,rate,subtype='PCM_24')
    subprocess.run([str(root/'.audio-tools/bin/ffmpeg.exe'),'-y','-loglevel','error','-i',
        str(out.with_suffix('.wav')),'-codec:a','libmp3lame','-b:a','320k','-id3v2_version','3',
        '-metadata','title='+title,'-metadata','artist=Island Jam','-metadata','album=Музыкальный остров',
        str(out.with_suffix('.mp3'))],check=True)
