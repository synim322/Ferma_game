"""Original procedural sounds for Island Jam. No external samples."""
import math
import re
import numpy as np
from scipy import signal
import soundfile as sf

RATE = 48000


def export_clip(source, folder, name):
    if not re.fullmatch(r"[a-zA-Z0-9_-]{1,80}", name):
        raise ValueError("Use letters A-Z, numbers, - or _")
    data, rate = sf.read(source, always_2d=True)
    if data.shape[1] > 2 or not data.size or not np.isfinite(data).all() or not data.any():
        raise ValueError("Expected a non-silent mono or stereo file")
    if rate != RATE:
        g = math.gcd(rate, RATE)
        data = signal.resample_poly(data, RATE//g, rate//g, axis=0)
    data *= min(1, .89/np.max(np.abs(data)))
    folder.mkdir(exist_ok=True)
    dest = folder / (name + ".wav")
    if dest.with_suffix(".wav.meta").exists():
        raise FileExistsError(dest)
    with dest.open("xb") as stream:
        sf.write(stream, data, RATE, format="WAV", subtype="PCM_24")
    print(dest)


def render(out, seed):
    rng = np.random.default_rng(seed)

    def noise(t, low, high):
        sos = signal.butter(3, [low, high], btype="bandpass", fs=RATE, output="sos")
        return signal.sosfilt(sos, rng.normal(size=t.size))

    def save(name, y):
        y = y - y.mean(axis=0)
        sf.write(out / (name + ".wav"), .62*y/np.max(np.abs(y)), RATE, subtype="PCM_24")

    def bell(t, f):
        phase = 2*np.pi*f*t
        return (np.sin(phase)+.25*np.sin(2.01*phase)*np.exp(-14*t)
                + .08*np.sin(4.09*phase)*np.exp(-35*t))

    t = np.arange(RATE*2)/RATE
    for name, notes, decay, length in [
        ("Select", [784], 36, .18), ("Harvest", [587, 880, 1175], 8, 1.25),
        ("Unlock", [392, 494, 587, 880, 988], 5, 2)]:
        y = np.zeros_like(t)
        for i, f in enumerate(notes):
            u = np.maximum(0, t-i*.092)
            y += bell(u, f)*(1-np.exp(-420*u))*np.exp(-decay*u)
        save(name, y[:int(length*RATE)])
    y = noise(t, 260, 4400)*(1-np.exp(-50*t))*np.exp(-16*t)
    for start in rng.uniform(.01, .23, 36):
        u = np.maximum(t-start, 0)
        y += .18*bell(u, rng.uniform(110, 510))*np.exp(-95*u)
    save("Plant", y[:RATE//2])

    # Soft bamboo keys, a wooden joint and a short falling disassembly cue.
    for name, notes, life, click in [
        ("Key", [515, 775], .085, .08), ("Button", [680, 1020], .12, .035),
        ("Build", [196, 392, 587], .44, .17), ("Lift", [510, 340, 255], .28, .09),
        ("Turn", [430, 645], .14, .06), ("Step", [102], .105, .31)]:
        u = t[:round(life*RATE)]
        y = noise(u, 180, 2400)*click*np.exp(-55*u)
        for i, f in enumerate(notes):
            a = np.maximum(0, u-i*life*.14)
            y += .22*bell(a, f)*(1-np.exp(-1500*a))*np.exp(-11*a/life)
        save(name, y*np.minimum(1, u*1800)*np.minimum(1, (life-u)*500))

    # Crossfade the last two seconds into the intro for continuous playback.
    t = np.arange(22*RATE)/RATE
    channels = []
    for offset in [0, .35]:
        wave = .5+.5*np.cos(2*np.pi*(t+offset)/6.7)
        y = noise(t, 70, 680)*(.28+wave)
        y += noise(t, 700, 5200)*(.035+.22*wave**3)
        n = 2*RATE
        angle = np.linspace(0, np.pi/2, n)
        y[:n] = y[:n]*np.sin(angle)+y[-n:]*np.cos(angle)
        channels.append(y[:-n])
    save("Shore", np.column_stack(channels))
    # 7 rows x 5 one-second mono pads. Fixed boundaries keep extraction sample-accurate.
    t = np.arange(RATE)/RATE
    pads = []
    for row in range(7):
        for key, hz in enumerate([261.63, 329.63, 392, 440, 293.66]):
            p = 2*np.pi*hz*t
            e = np.exp(-(3.1+.63*key)*t)
            air = noise(t, 480, 6200)
            if row == 0:
                v = [np.sin(2*np.pi*51*t+16*(1-np.exp(-58*t)))*np.exp(-10*t),
                     bell(t, 1140)*np.exp(-85*t),
                     air*sum(np.exp(-39*np.maximum(0,t-a))*(t>=a) for a in [0,.013,.024,.044]),
                     np.sin(p*.42+4*(1-np.exp(-40*t)))*e**2,
                     noise(t, 3900, 11500)*np.exp(-31*t)][key]
            elif row == 1:
                v = e*(np.sin(p*.25+.25*key*e*np.sin(p*.5))+.31*np.sin(p*.5)+.19*np.sin(.75*p))
            elif row == 2:
                v = np.sin(p*(3+3*t))*e**3 if key%2==0 else noise(t, 160, 2400)*e*(1+.35*np.sin(23*t))
            elif row == 3:
                v = e*(np.sin(p+.008*key*np.sin(26*t))+.39*np.sin(2.003*p)*e+.16*np.sin(3*p)*e**2)
                if key==3:
                    v += e*(.65*np.sin(p*1.25)+.6*np.sin(p*1.5))
                if key==4:
                    v = v*(1-np.exp(-21*t))+.028*air*e
            elif row == 4:
                v = e*(bell(t,hz*3)+.19*np.sin(7.12*p)*e+.18*np.sin(3.018*p))
            elif row == 5:
                v = e**2*(np.sin(p*.83+5*(1-np.exp(-74*t)))+.35*np.sin(p*1.4)*e+.2*air*np.exp(-25*t))
            else:
                v = e*(np.sin(p*2+np.sin(p*4)*e)+.4*np.sin(p*3.01))*(.7+.3*np.cos(25*t))
                v += .29*np.roll(v, 8500)*np.minimum(1,t*5)
            v *= np.minimum(1,t*850)*np.minimum(1,(1-t)*80)
            pads.append(v/np.max(np.abs(v)))
    sf.write(out/"GardenPads.wav", .55*np.concatenate(pads), RATE, subtype="PCM_24")
