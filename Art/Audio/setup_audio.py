"""Install Island Jam audio tools locally. Run with uv and Python 3.11."""
import argparse
import hashlib
import os
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile
from urllib.request import urlopen


HERE = Path(__file__).resolve().parent
TOOLS = HERE.parents[1] / ".audio-tools"
PIPER = "https://huggingface.co/rhasspy/piper-voices/resolve/main/ru/ru_RU"
# Checksums of the workstation's medium voice, config and model card, in that order.
VOICES = {
    "denis": (
        "879bc365cb14d1380e3f5ed6044162ccf54c99f6161871569b7f830aec3ce841",
        "5891b94580ae739a8cdc5d17591db6800333f85164d13599aca893883d99b9eb",
        "917110d5056810771fd3daea2644bbadf1341816b7631f2043b33be245903432",
    ),
    "irina": (
        "4b728cb782e535c3042df35a7f29c08a720e72ceb3ad681d5bc786db4011fadd",
        "f525573fbc96f2f8c07cb4a1299496bd1aee3b807c81a27f408a6a282310491f",
        "7c600e11a097c8a4ef23d37cdc3b728133b78bbe97cd832b218e832e9b438cdd",
    ),
}


def fetch(url, target, digest):
    def verify(path):
        with path.open("rb") as stream:
            if hashlib.file_digest(stream, "sha256").hexdigest() != digest:
                raise SystemExit(f"Unexpected version of {target.name}. Check {url}. "
                                 "No local file was replaced.")

    if target.exists():
        verify(target)
        return
    print(f"Downloading {target.name}", flush=True)
    target.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(dir=target.parent) as temp:
        part = Path(temp) / target.name
        with urlopen(url, timeout=90) as response, part.open("wb") as stream:
            shutil.copyfileobj(response, stream)
        verify(part)
        part.rename(target)


def install(studio):
    env = TOOLS / ("studio" if studio else "venv")
    python = env / ("Scripts/python.exe" if os.name == "nt" else "bin/python")
    if not env.exists():
        subprocess.run(["uv", "venv", "--python", "3.11", env], check=True)
    if not python.is_file() or not (env / "pyvenv.cfg").is_file():
        raise SystemExit(f"Check the existing virtual environment: {env}")
    req = HERE / ("studio-requirements.txt" if studio else "requirements.txt")
    packages = ["-r", req]
    if sys.platform == "darwin":
        if studio:
            # Use native PyTorch wheels. The project's CUDA presets are Windows-only.
            packages = ["torch<=2.8.0", "torchaudio<=2.8.0", "demucs==4.0.1",
                        "soundfile", "omegaconf", "numpy<2"]
        else:
            prefix = subprocess.check_output(["brew", "--prefix", "portaudio"], text=True).strip()
            os.environ["CFLAGS"] = f"-I{prefix}/include " + os.getenv("CFLAGS", "")
            os.environ["LDFLAGS"] = f"-L{prefix}/lib " + os.getenv("LDFLAGS", "")
            # Allow the resolver to select a compatible ONNX Runtime for the Mac.
            packages = [p for p in req.read_text().splitlines() if not p.startswith("onnxruntime==")]
    elif studio:
        # Keep unrelated pinned dependencies on PyPI.
        for package in ("torch", "torchaudio", "torchvision"):
            packages.extend(["--find-links", f"https://download.pytorch.org/whl/cu128/{package}/"])
    subprocess.run(["uv", "pip", "install", "--python", python, *packages], check=True)
    if studio:
        fetch("https://models.silero.ai/models/tts/ru/v5_ru.pt", TOOLS / "v5_ru.pt",
              "7ba04d42340fe0398042eed2e0d12d62e23096d626b1b9feff4dcb1309197ab4")
        return
    fetch("https://raw.githubusercontent.com/mrbumpy409/GeneralUser-GS/main/GeneralUser-GS.sf2",
          TOOLS / "GeneralUser-GS.sf2",
          "9575028c7a1f589f5770fccc8cff2734566af40cd26ed836944e9a5152688cfe")
    for voice, hashes in VOICES.items():
        model = f"ru_RU-{voice}-medium.onnx"
        for name, digest in zip((model, model + ".json", "MODEL_CARD"), hashes):
            fetch(f"{PIPER}/{voice}/medium/{name}", TOOLS / "voices" / f"{voice}-{name}", digest)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--studio", action="store_true", help="Install Silero and Demucs separately")
    install(parser.parse_args().studio)
