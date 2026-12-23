"""Local production tools. Render into Preview before importing selected takes."""
import argparse
import json
from pathlib import Path
import os
import secrets
import sys

HERE = Path(__file__).resolve().parent
TOOLS = HERE.parents[1] / ".audio-tools"
ACE = TOOLS / "ace"
STABLE = "stabilityai/stable-audio-open-1.0"


def check():
    import shutil
    import subprocess
    def complete(path):
        if not path.is_file() or not path.stat().st_size:
            return False
        if path.suffix != ".safetensors":
            return True
        with path.open("rb") as stream:
            size = int.from_bytes(stream.read(8), "little")
            if not 0 < size < 100_000_000:
                return False
            try:
                header = json.loads(stream.read(size))
                end = max(v["data_offsets"][1] for k, v in header.items() if k != "__metadata__")
                return stream.seek(0, 2) == 8 + size + end
            except (ValueError, KeyError, TypeError):
                return False
    required = {
        "MIDI": ["GeneralUser-GS.sf2", "venv/Lib/site-packages/tinysoundfont/__init__.py"],
        "Piper": [f"voices/{v}-ru_RU-{v}-medium.onnx" for v in ("denis", "irina")],
        "Silero": ["v5_ru.pt"],
        "Demucs": ["torch/hub/checkpoints/955717e8-8726e21a.th", "studio/Lib/site-packages/demucs/apply.py"],
        "ACE-Step": ["ace/.venv/Scripts/acestep.exe",
                     "ace/checkpoints/vae/diffusion_pytorch_model.safetensors",
                     "ace/checkpoints/Qwen3-Embedding-0.6B/model.safetensors",
                     "ace/checkpoints/acestep-v15-turbo/model.safetensors",
                     "ace/checkpoints/acestep-5Hz-lm-1.7B/model.safetensors"],
        "Audacity": ["Audacity/audacity-win-3.7.9-64bit/Audacity.exe"],
        "FFmpeg": ["bin/ffmpeg.exe"],
        "Stable Audio (optional)": ["stable/model_index.json", "stable/transformer/diffusion_pytorch_model.safetensors",
                                    "stable/text_encoder/model.safetensors", "stable/vae/diffusion_pytorch_model.safetensors"],
    }
    for engine, files in required.items():
        missing = [f for f in files if not complete(TOOLS/f)]
        print(engine, "missing or incomplete " + ", ".join(missing) if missing else "files present", flush=True)
    if shutil.which("nvidia-smi"):
        subprocess.run(["nvidia-smi", "--query-gpu=name,memory.free", "--format=csv"])


def song(args, out):
    sys.path.insert(0, str(ACE))
    os.chdir(ACE)
    from acestep.handler import AceStepHandler
    from acestep.inference import GenerationParams, GenerationConfig, generate_music
    handler = AceStepHandler()
    status, ok = handler.initialize_service(str(ACE), "acestep-v15-turbo",
                                            device="cuda", offload_to_cpu=True)
    if not ok:
        raise RuntimeError(status)
    lyrics = args.lyrics.read_text(encoding="utf-8-sig") if args.lyrics else ""
    params = GenerationParams(caption=args.prompt, lyrics=lyrics or "[Instrumental]",
                              instrumental=not lyrics, duration=args.seconds,
                              thinking=False, use_cot_metas=False, use_cot_caption=False,
                              use_cot_language=False, vocal_language="ru" if lyrics else "unknown")
    config = GenerationConfig(batch_size=1, audio_format="wav", use_random_seed=False,
                              seeds=[args.seed])
    result = generate_music(handler, None, params, config, str(out))
    if not result.success:
        raise RuntimeError(result.error)
    for item in result.audios:
        print(item.get("path"))


def split(args, out):
    from demucs.pretrained import get_model
    from demucs.apply import apply_model
    from demucs.audio import convert_audio
    import torch
    import soundfile as sf
    model = get_model("htdemucs").eval()
    data, rate = sf.read(args.input, dtype="float32", always_2d=True)
    audio = convert_audio(torch.from_numpy(data.T.copy()), rate, model.samplerate, 2)
    ref = audio.mean(0)
    scale = ref.std().clamp_min(1e-7)
    with torch.inference_mode():
        sources = apply_model(model, ((audio-ref.mean())/scale)[None], device="cuda",
                              shifts=0, split=True)[0] * scale + ref.mean()
    for name, source in zip(model.sources, sources):
        sf.write(out / (name+".wav"), source.cpu().numpy().T, model.samplerate, subtype="FLOAT")


def main():
    parser = argparse.ArgumentParser(description="Island Jam | studio.cmd edit (Audacity), ui (ACE-Step)")
    modes = parser.add_subparsers(dest="mode", required=True)
    modes.add_parser("check")
    modes.add_parser("sfx").add_argument("--seed", type=int, default=27)
    export = modes.add_parser("import")
    export.add_argument("input", type=Path)
    export.add_argument("name")
    export.add_argument("--island", action="store_true", help="Loadable island sound bank")
    for name in ("song", "fx"):
        sub = modes.add_parser(name)
        sub.add_argument("prompt")
        sub.add_argument("--seconds", type=int, default=20 if name == "song" else 5)
        if name == "song":
            sub.add_argument("--lyrics", type=Path)
            sub.add_argument("--seed", type=int, default=secrets.randbelow(2**31))
    modes.add_parser("split").add_argument("input", type=Path)
    modes.add_parser("voice").add_argument("text")
    modes.add_parser("download")
    args = parser.parse_args()
    if args.mode == "check":
        return check()
    if args.mode == "import":
        from effects import export_clip
        folder = HERE.parents[1] / "Island/Assets/Audio"
        if args.island:
            folder = folder / "Resources/Island"
            folder.mkdir(parents=True, exist_ok=True)
        return export_clip(args.input, folder, args.name)
    from datetime import datetime
    out = HERE / "Preview" / (args.mode + "-" + datetime.now().strftime("%Y%m%d-%H%M%S-%f"))
    if args.mode == "download":
        from huggingface_hub import snapshot_download
        snapshot_download(STABLE, local_dir=TOOLS / "stable", allow_patterns=[
            "model_index.json", "scheduler/*", "text_encoder/*", "tokenizer/*",
            "projection_model/*", "transformer/*", "vae/*", "LICENSE.md"])
        return
    if args.mode == "fx" and not (TOOLS / "stable/model_index.json").exists():
        parser.error("Stable Audio Open requires Hugging Face access and studio.cmd download")
    if args.mode == "song" and args.lyrics:
        args.lyrics = args.lyrics.resolve()
    out.mkdir(parents=True)
    if args.mode == "song" and args.lyrics:
        (out / "lyrics.txt").write_bytes(args.lyrics.read_bytes())
    (out / "request.json").write_text(json.dumps(vars(args), ensure_ascii=False,
                                                 indent=2, default=str), encoding="utf-8")
    print(out, flush=True)
    if args.mode == "sfx":
        from effects import render
        return render(out, args.seed)
    if args.mode == "song":
        return song(args, out)
    if args.mode == "split":
        return split(args, out)
    import torch
    import soundfile as sf
    if args.mode == "voice":
        model = torch.package.PackageImporter(str(TOOLS / "v5_ru.pt")).load_pickle("tts_models", "model")
        model.to(torch.device("cpu"))
        audio = model.apply_tts(text=args.text, speaker="xenia", sample_rate=48000)
        sf.write(out / "silero-draft.wav", audio.detach().cpu().numpy(), 48000, subtype="PCM_24")
    else:
        from diffusers import StableAudioPipeline
        pipe = StableAudioPipeline.from_pretrained(str(TOOLS / "stable"), torch_dtype=torch.float16)
        pipe.enable_model_cpu_offload()
        audio = pipe(args.prompt, audio_end_in_s=args.seconds, num_inference_steps=100).audios[0]
        sf.write(out / "fx.wav", audio.float().cpu().numpy().T, pipe.vae.sampling_rate, subtype="FLOAT")


if __name__ == "__main__":
    main()
