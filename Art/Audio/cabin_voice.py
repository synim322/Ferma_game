"""One second per word, mono. Keep row order stable for existing verses."""
from pathlib import Path
import numpy as np
from piper_tts import PiperVoice
import soundfile as sf

root = Path(__file__).resolve().parents[2]
out = root / 'Island/Assets/Audio/Resources/Island'
rows = [
    'Ветер Берег Остров Город Вечер',
    'ловит помнит ищет прячет будит',
    'тёплый тихий яркий лунный первый',
    'свет след рассвет секрет силуэт',
    'Море Небо Сердце Солнце Эхо',
    'шлёт поёт дарит шепчет пишет',
    'мне нам всем вдаль вновь',
    'привет ответ куплет сонет совет',
]
# Piper ru_RU-denis-medium (CC0 dataset), used only during asset authoring.
model = PiperVoice.load(str(root / '.audio-tools/voices/denis-ru_RU-denis-medium.onnx'))
rate = model.config.sample_rate

def word_sample(word):
    x = np.concatenate([c.audio_float_array for c in model.synthesize(word + '.')])
    peak = np.max(np.abs(x))
    voiced = np.flatnonzero(np.abs(x) > peak * .016)
    x = x[max(0, voiced[0]-210):voiced[-1]+700] * (.86/peak)
    # Leave headroom for a little melodic pitch variation even at 180 BPM.
    n = min(len(x), int(.63 * rate))
    if n < len(x):
        x = np.interp(np.linspace(0, len(x)-1, n), np.arange(len(x)), x)
    x[:80] *= np.linspace(0, 1, 80)
    x[-220:] *= np.linspace(1, 0, 220)
    return np.pad(x, (0, rate-n))

bank = np.concatenate([word_sample(w) for row in rows for w in row.split()])
sf.write(out / 'DenisWords.wav', bank, rate, subtype='PCM_16')
(out / 'VerseWords.txt').write_text('\n'.join(rows), encoding='utf8')
print(f'{len(bank)//rate} words, {rate} Hz')
