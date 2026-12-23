from pathlib import Path
import argparse
import numpy as np
import soundfile as sf

HERE = Path(__file__).resolve().parent
TOOLS = HERE.parents[1] / ".audio-tools"
RATE = 48000


def save(name, samples):
    peak = np.max(np.abs(samples))
    if not np.isfinite(peak) or peak < 1e-6:
        raise ValueError("Invalid or silent audio")
    path = output / (name + ".wav")
    sf.write(path, samples * (.79 / peak), RATE, subtype="PCM_24")
    print(path)


def speech(voice, text):
    from piper_tts import PiperVoice
    from scipy.signal import resample_poly
    model = PiperVoice.load(str(TOOLS / "voices" / f"{voice}-ru_RU-{voice}-medium.onnx"))
    audio = np.concatenate([chunk.audio_float_array for chunk in model.synthesize(text)])
    save(voice, resample_poly(audio, RATE, model.config.sample_rate))


def water(rng):
    audio = np.zeros(RATE * 2)
    t = np.arange(RATE // 2) / RATE
    for start in sorted(rng.integers(0, RATE, 14)):
        freq = rng.uniform(380, 1500)
        phase = 2*np.pi*freq*(t + .7*t*t)
        env = (1 - np.exp(-900*t))*np.exp(-rng.uniform(16, 38)*t)
        audio[start:start+len(t)] += env*(np.sin(phase)+.12*np.sin(2.03*phase))
    save("bubbles", audio[:RATE * 3 // 2])


def music(rng, bpm, preset):
    from tinysoundfont import Synth
    import mido
    synth = Synth(samplerate=RATE)
    bank = synth.sfload(str(TOOLS / "GeneralUser-GS.sf2"))
    midi = mido.MidiFile(ticks_per_beat=480)
    track = midi.add_track()
    track.append(mido.MetaMessage("set_tempo", tempo=mido.bpm2tempo(bpm)))
    for ch, program in enumerate([preset, 4, 32]):
        synth.program_select(ch, bank, 0, program)
        track.append(mido.Message("program_change", channel=ch, program=program))
    events = []

    def note(ch, pitch, start, duration, volume):
        events.append((start, ch, int(pitch), volume))
        events.append((start+duration, ch, int(pitch), 0))

    motif = rng.choice([0, 1, 2, 3], 6)
    for bar, chord in enumerate([[60,64,67,71], [57,60,64,67], [53,57,60,64], [55,59,62,69]]):
        start = bar*1920
        note(2, chord[0]-24, start, 1680, 79)
        for i, pitch in enumerate(chord):
            note(1, pitch, start+12*i, 1500, 54)
        for i, step in enumerate([0, 2, 3, 4, 5, 7]):
            note(0, chord[motif[i]]+12, start+240*step, 210, 88 if step%2==0 else 68)

    length = round(RATE*960/bpm)
    loop = np.zeros((length, 2))
    last = pos = 0
    for tick, ch, pitch, vel in sorted(events):
        end = round(tick*length/7680)
        if end > pos:
            loop[pos:end] = np.frombuffer(synth.generate(end-pos), np.float32).reshape(-1, 2)
        action = "note_on" if vel else "note_off"
        track.append(mido.Message(action, channel=ch, note=pitch, velocity=vel, time=tick-last))
        synth.noteon(ch, pitch, vel) if vel else synth.noteoff(ch, pitch)
        last, pos = tick, end
    track.append(mido.MetaMessage("end_of_track", time=7680-last))
    midi.save(str(output / "island.mid"))
    # Wrap instrument releases into the beginning of the loop.
    tail = np.frombuffer(synth.generate(length-pos+2*RATE), np.float32).reshape(-1, 2)
    loop[pos:] = tail[:length-pos]
    loop[:2*RATE] += tail[length-pos:] * np.linspace(1, 0, 2*RATE)[:, None]
    save("island", loop)


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("mode", choices=["demo", "speech", "music", "water"], nargs="?", default="demo")
    parser.add_argument("--text", default="Добро пожаловать на остров! Давай сыграем вместе.")
    parser.add_argument("--voice", choices=["denis", "irina"], default="denis")
    parser.add_argument("--seed", type=int, default=42)
    parser.add_argument("--bpm", type=int, choices=range(60, 181), metavar="60-180", default=96)
    parser.add_argument("--preset", type=int, choices=range(128), metavar="0-127", default=11)
    parser.add_argument("--out", type=Path, default=HERE / "Preview")
    args = parser.parse_args()
    output = args.out
    output.mkdir(parents=True, exist_ok=True)
    if args.mode in ("demo", "water"):
        water(np.random.default_rng(args.seed))
    if args.mode in ("demo", "music"):
        music(np.random.default_rng(args.seed), args.bpm, args.preset)
    if args.mode in ("demo", "speech"):
        speech(args.voice, args.text)
