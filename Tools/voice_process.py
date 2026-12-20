# Cleans the recorded takes and gives each character a voice.
#   in:  SourceArt/VoiceTakes/VO_*.wav  (raw takes from Tools/voice_recorder.html)
#   out: SourceArt/VoiceProcessed/VO_*.wav  (nothing is copied into Unity)
# Run: py -3 Tools/voice_process.py
import os, subprocess, numpy as np
from scipy.io import wavfile
from scipy.signal import butter, sosfilt

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
SRC = os.path.join(ROOT, "SourceArt", "VoiceTakes"); OUT = os.path.join(ROOT, "SourceArt", "VoiceProcessed")
TMP = os.path.join(OUT, "_clean"); os.makedirs(TMP, exist_ok=True)

SPEAKER = {
    "Bilal": ["Home_02", "Home_04", "Office_02", "Bike_01", "Ride_01", "Ride_03", "Lane_02", "Refuse_01", "Give_01"],
    "Sana": ["Home_01", "Home_03", "Home_05", "Home_06", "Bike_02"],
    "Boss": ["Office_01", "Office_03"],
    "Robber2": ["Ride_02", "Lane_01", "Give_02"],
}
COMMON_IN = "highpass=f=75,adeclick=w=10:o=50,afftdn=nf=-30"
COMMON_OUT = "acompressor=threshold=-20dB:ratio=3:attack=8:release=120,loudnorm=I=-18:TP=-2:LRA=9"
def shift(pitch, formant):
    """Pitch and timbre moved separately: resampling moves both by `formant`,
    then a formant-preserving shift sets the pitch to `pitch`."""
    return (f"asetrate=48000*{formant},aresample=48000,atempo={1/formant:.5f},"
            f"rubberband=pitch={pitch/formant:.5f}:formant=preserved:pitchq=quality")

VOICE = {
    # your own voice, just cleaned
    "Bilal": "equalizer=f=180:t=q:w=1:g=1.5,equalizer=f=3500:t=q:w=1.2:g=1.5",
    # female: pitch up ~7.5 semitones but the vocal tract only ~17% smaller, so it reads as a woman, not a sped-up man;
    # less chest, more air
    "Sana": shift(1.55, 1.17) + ",highpass=f=170,equalizer=f=300:t=q:w=1:g=-3,equalizer=f=2800:t=q:w=1.2:g=1.5,"
            "equalizer=f=7000:t=q:w=1:g=3",
    # older, bigger man: pitch down 2 semitones, larger vocal tract (different timbre from yours), warmer and a little gravelly
    "Boss": shift(0.89, 0.88) + ",equalizer=f=140:t=q:w=1:g=2,equalizer=f=1200:t=q:w=1.5:g=-1.5,equalizer=f=2400:t=q:w=1:g=1",
    # slightly lower and rougher, muffled through the cloth mask
    "Robber2": shift(0.94, 0.96) + ",lowpass=f=3400,equalizer=f=900:t=q:w=1:g=3,equalizer=f=200:t=q:w=1:g=-2",
}

def declick(x, sr):
    """Removes short sharp clicks (mouse, keyboard) that sit in quiet parts of the take."""
    hp = sosfilt(butter(4, 2500, 'hp', fs=sr, output='sos'), x)
    hop = int(sr * 0.002); n = len(x) // hop
    e = np.sqrt(np.add.reduceat(hp[:n * hop] ** 2, np.arange(0, n * hop, hop)) / hop + 1e-12)
    full = np.sqrt(np.add.reduceat(x[:n * hop] ** 2, np.arange(0, n * hop, hop)) / hop + 1e-12)
    out = x.copy(); removed = 0
    w = int(0.06 / 0.002)
    for i in range(n):
        lo, hi = max(0, i - w), min(n, i + w)
        around = np.median(e[lo:hi]); speech = np.median(full[lo:hi])
        burst = e[i] > 10 * around and e[i] > 0.01
        if not burst: continue
        j = i
        while j < n and e[j] > 4 * around: j += 1
        dur = (j - i) * 0.002
        quiet = speech < 0.6 * np.percentile(full, 80)        # not in the middle of a word
        if dur < 0.03 and quiet:
            a, b = max(0, (i - 2) * hop), min(len(x), (j + 2) * hop)
            fade = np.hanning(b - a); out[a:b] *= 1 - fade * 0.97
            removed += 1
    # a click right at the start or end (pressing record/stop): fade the first/last 60 ms
    f = int(sr * 0.06); out[:f] *= np.linspace(0, 1, f); out[-f:] *= np.linspace(1, 0, f)
    return out, removed

for who, cues in SPEAKER.items():
    for c in cues:
        name = f"VO_{c}.wav"; src = os.path.join(SRC, name)
        if not os.path.exists(src): print("missing", name); continue
        sr, x = wavfile.read(src)
        x = x.astype(np.float32) / (32768 if x.dtype == np.int16 else 1)
        if x.ndim > 1: x = x.mean(1)
        y, k = declick(x, sr)
        clean = os.path.join(TMP, name)
        wavfile.write(clean, sr, (np.clip(y, -1, 1) * 32767).astype(np.int16))
        chain = ",".join([COMMON_IN, VOICE[who], COMMON_OUT])
        subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", clean, "-af", chain, "-ar", "48000", "-ac", "1",
                        "-c:a", "pcm_s16le", os.path.join(OUT, name)], check=True)
        print(f"{name:20s} {who:8s} clicks removed: {k}")
