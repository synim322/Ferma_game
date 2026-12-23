"""Rebuild Island/Foley and a listening reel with Python, NumPy and SciPy."""
from pathlib import Path
from uuid import NAMESPACE_URL, uuid5
import numpy as np
from scipy import signal
from scipy.io import wavfile

RATE = 48000
HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1] / 'Island/Assets/Audio/Resources/Island/Foley'
rng = np.random.default_rng(12831)
u = rng.uniform
clips = {}


def new(seconds):
    global mix
    mix = np.zeros(round(seconds * RATE))


def layer(at, length, level, attack, decay, source):
    i = round(at * RATE)
    n = min(len(mix)-i, round(length * RATE))
    if n < 2:
        return
    t = np.arange(n) / RATE
    env = -np.expm1(-t / attack) * np.exp(-t / decay)
    env *= np.minimum(1, (t[-1]-t) / .004)
    mix[i:i+n] += source(t) * env * level


def tone(at, hz, level, decay, bend=0, attack=.001):
    # Exponentially settling pitch, particularly audible on hollow bodies.
    layer(at, 7*decay, level, attack, decay,
          lambda t: np.sin(2*np.pi*hz*(t-bend*.024*np.expm1(-t/.024))))


def band(samples, lo, hi):
    sos = signal.butter(2, [lo, hi], btype='bandpass', fs=RATE, output='sos')
    y = signal.sosfilt(sos, samples)
    return y / max(y.std(), 1e-8)


def brush(at, lo, hi, level, decay, attack=.002):
    layer(at, decay*6, level, attack, decay,
          lambda t: band(rng.normal(size=len(t)), lo, hi))


def grains(at, span, count, freq, level, decay):
    for _ in range(count):
        x = u(0, 1)
        tone(at+x*span, freq*u(.52, 1.65), level*u(.2, 1)*(1-.7*x),
             decay*u(.55, 1.6), u(-.3, .3), .00025)


def solid(at, pitch, level, wood=False, sustain=1):
    modes = [(1, 1, .049), (2.12, .43, .029), (3.77, .23, .019),
             (5.36, .18, .012)] if wood else [
             (1, 1, .024), (1.63, .67, .017), (2.71, .36, .013)]
    for ratio, amp, decay in modes:
        tone(at, pitch*ratio, level*amp, decay*sustain, .03)
    brush(at, 460, 4200, level*.36, .009, .00035)


def meta(path, template):
    file = Path(str(path)+'.meta')
    if not file.exists():
        guid = uuid5(NAMESPACE_URL, 'island-jam/foley/'+path.name).hex
        file.write_text('fileFormatVersion: 2\nguid: '+guid+'\n'+template, encoding='utf8')


def save(name, peak=.67, loop=False):
    data = mix.copy()
    if not loop:
        data[-960:] *= np.linspace(1, 0, 960)
        data = np.tanh(data * (1.65/np.max(np.abs(data))))
    data *= peak / np.max(np.abs(data))
    clips[name] = data
    path = ROOT / (name+'.wav')
    wavfile.write(path, RATE, np.round(data*32767).astype('<i2'))
    meta(path, """AudioImporter:
  externalObjects: {}
  serializedVersion: 8
  defaultSettings:
    serializedVersion: 2
    loadType: 0
    sampleRateSetting: 0
    sampleRateOverride: 48000
    compressionFormat: 0
    quality: 1
    conversionMode: 0
    preloadAudioData: 1
  platformSettingOverrides: {}
  forceToMono: 0
  normalize: 0
  loadInBackground: 0
  ambisonic: 0
  3D: 1
""")


def step(kind):
    new(.32)
    toe = u(.054, .091)
    weight = u(.84, 1.14)
    # A heel, a quieter ball of the foot and material displaced on release.
    for a, v in [(0, 1), (toe, u(.38, .68))]:
        brush(a, 65, 228*weight, .42*v, .032)
        tone(a, 86*weight, .34*v, .033, .82)
        if kind == 'Board':
            solid(a, 162*weight, .72*v, True)
            tone(a, 113, .39*v, .065, .04)
        elif kind == 'Gravel':
            brush(a, 310, 1560, .34*v, .02)
            grains(a, .095, 27, 2040, .36*v, .006)
        elif kind == 'Sand':
            brush(a, 260, 1450, .52*v, .053, .012)
            brush(a+.012, 1750, 5400, .17*v, .054, .018)
            grains(a, .14, 85, 3800, .09*v, .0014)
        elif kind == 'Soil':
            brush(a, 130, 560, .55*v, .028)
            grains(a, .075, 19, 920, .24*v, .004)
        else:
            dry = kind == 'Straw'
            brush(a, 390, 1420, .28*v, .036)
            for _ in range(13):
                brush(a+u(0, .096), 1850, u(4100, 8600),
                      u(.06, .19)*v*(1.4 if dry else 1), u(.004, .018))
            if dry:
                grains(a, .12, 27, 2740, .25*v, .003)
            else:
                brush(a+.024, 920, 4200, .15*v, .062, .021)


def object_fx(kind):
    new(.68)
    f = u(.94, 1.06)
    if kind == 'Timber':
        for t, p in [(0, 246), (.082, 334), (.136, 183)]:
            solid(t, p*f, .64, True)
        grains(0, .18, 30, 1800, .23, .004)
    elif kind == 'Stump':
        solid(0, 125*f, .8, True, 1.7)
        brush(.034, 215, 1800, .22, .074)
        grains(.012, .15, 44, 1220, .41, .004)
        solid(.17, 295*f, .38, True)
    elif kind == 'Pebble':
        for t, p in [(0, 532), (.055, 820), (.106, 687), (.163, 1060)]:
            solid(t, p*f, .52)
        grains(.01, .235, 32, 1800, .31, .009)
    elif kind == 'Quartz':
        solid(0, 592*f, .5)
        for t, p in [(0, 1360), (.072, 2034), (.128, 2725)]:
            tone(t, p*f, .19, .112)
            tone(t, p*f*1.48, .07, .054)
    elif kind == 'Dig':
        brush(0, 135, 480, .48, .048)
        brush(.036, 540, 4820, .21, .075, .021)
        grains(.03, .235, 72, 1310, .33, .004)
        tone(.178, 212*f, .47, .047, .91)
    elif kind == 'Pour':
        brush(0, 510, 5800, .17, .18, .084)
        for _ in range(64):
            tone(u(.014, .39), u(420, 2370), u(.046, .24), u(.006, .024), -.48)
        tone(.45, 870*f, .16, .038, -.47)
    elif kind == 'Pluck':
        new(.092)
        brush(0, 920, 5800, .18, .024)
        tone(.009, 517*f, .49, .017, -.61)
        grains(.002, .037, 9, 2510, .18, .002)


def accents():
    new(.79)
    for i, t in enumerate([0, .132, .328]):
        solid(t, 204+i*27, .61, True)
        tone(t, 1324+i*176, .26, .084)
        tone(t, 3150+i*192, .096, .035)
    save('Forge')
    new(.53)
    for i, p in enumerate([1174, 1760, 2349]):
        tone(i*.061, p, .34, .082)
        tone(i*.061, p*1.52, .11, .047)
        brush(i*.061, 1200, 5600, .18, .007)
    save('Coins', .48)
    new(.38)
    brush(0, 650, 4000, .26, .063, .019)
    solid(.109, 341, .56, True)
    save('Parcel')
    new(.29)
    for t, p in [(0, 208), (.082, 158)]:
        tone(t, p, .5, .033, .26)
        brush(t, 156, 790, .12, .019)
    save('Blocked', .52)
    new(.48)
    for t, p in [(0, 854), (.115, 690)]:
        tone(t, p, .42, .065, -.4, .011)
        tone(t, 2*p, .08, .041, -.4, .01)
    save('Pip', .43)
    for i in range(3):
        new(1.7)
        for j in range(2+i):
            a = j*u(.18, .24)
            p = u(1860, 2870)
            bend = u(-940, 870)
            def whistle(t):
                phase = p*t + bend*(t*t*4-.32*t) + .36*np.sin(104*t)
                return np.sin(2*np.pi*phase)
            layer(a, .16, .54, .032, .046, whistle)
        save('Bird'+str(i), .35)


def breeze():
    # Integer-period modulation and warmed filters for a continuous stereo loop.
    global mix
    new(12)
    t = np.arange(len(mix)) * (2*np.pi/len(mix))
    def air(lo, hi):
        x = rng.normal(size=len(t))
        return band(np.r_[x[-RATE:], x], lo, hi)[RATE:]
    shared = air(115, 560) * (.63+.22*np.sin(2*t)+.13*np.cos(5*t))
    mix = np.stack([shared+.31*air(290, 2100)+air(1750, 6700)*(
        .07+.15*(.5+.5*np.cos(3*t+a+.75*np.sin(7*t)))**3)
        for a in [0, .94]], axis=1)
    save('Breeze', .53, True)


def reel():
    out = np.zeros((RATE*21, 2))
    def play(at, key, gain, pan=0):
        audio = clips[key]
        start = round(at*RATE)
        n = min(len(audio), len(out)-start)
        stereo = audio[:n] if audio.ndim == 2 else audio[:n,None]*[1-pan, 1+pan]
        out[start:start+n] += gain*stereo
    for i in [0, 12]:
        play(i, 'Breeze', .22)
    play(.2, 'Bird1', .17, -.41)
    for i, name in enumerate(surfaces):
        for j in range(4):
            play(.64+i*1.71+j*.39, name+str(j), .57, .07*(-1)**j)
    for i, key in enumerate(objects):
        play(11.25+i*.76, key+'0', .75)
    for i, key in enumerate(['Parcel', 'Forge', 'Coins', 'Pip']):
        play(16.6+i*.97, key, .57)
    out[-RATE:] *= np.linspace(1, 0, RATE)[:,None]
    out[:4800] *= np.linspace(0, 1, 4800)[:,None]
    folder = HERE / 'Preview'
    folder.mkdir(exist_ok=True)
    wavfile.write(folder/'IslandFoley.wav', RATE,
                  np.round(out*(27400/np.max(np.abs(out)))).astype('<i2'))


surfaces = ['Grass', 'Sand', 'Gravel', 'Straw', 'Soil', 'Board']
objects = ['Timber', 'Pebble', 'Stump', 'Quartz', 'Dig', 'Pour', 'Pluck']
if __name__ == '__main__':
    ROOT.mkdir(exist_ok=True)
    meta(ROOT, 'folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n')
    for key in surfaces:
        for take in range(4):
            step(key)
            save(key+str(take))
    for key in objects:
        for take in range(3):
            object_fx(key)
            save(key+str(take))
    accents()
    breeze()
    reel()
    print(f'{len(clips)} sounds and IslandFoley.wav')
