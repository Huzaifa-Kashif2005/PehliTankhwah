"""Makes every music track and sound effect for Pehli Tankhwah from scratch.

Run:  python Tools/make_audio.py
Everything is synthesised here, so there is nothing to license or credit.
Loops are rendered with their tail wrapped to the start, so they repeat without a click.
"""
import sys
import wave
from pathlib import Path

import numpy as np

SR = 44100
OUT = Path(sys.argv[1]) if len(sys.argv) > 1 else Path(__file__).parent.parent / "Assets/Audio/Resources"
rng = np.random.default_rng(1947)


# ---------- building blocks ----------

def t(seconds):
    return np.arange(int(seconds * SR)) / SR


def noise(seconds):
    return rng.standard_normal(int(seconds * SR))


def band(x, low=None, high=None, order=3):
    """Zero-phase filter in the frequency domain (circular, so loops stay seamless)."""
    f = np.fft.rfftfreq(len(x), 1 / SR)
    gain = np.ones_like(f)
    if low:
        gain *= 1 / np.sqrt(1 + (low / np.maximum(f, 1e-3)) ** (2 * order))
    if high:
        gain *= 1 / np.sqrt(1 + (f / high) ** (2 * order))
    return np.fft.irfft(np.fft.rfft(x) * gain, len(x))


def decay(n, seconds):
    return np.exp(-np.arange(n) / (seconds * SR))


def fade(x, start=0.004, end=0.02):
    x = x.copy()
    a, b = min(int(start * SR), len(x) // 2), min(int(end * SR), len(x) // 2)
    if a:
        x[:a] *= np.linspace(0, 1, a)
    if b:
        x[-b:] *= np.linspace(1, 0, b)
    return x


def add(track, sound, at, gain=1.0):
    """Mix a sound in at a time; anything past the end wraps to the start."""
    i = int(at * SR) % len(track)
    while len(sound):
        n = min(len(sound), len(track) - i)
        track[i:i + n] += sound[:n] * gain
        sound, i = sound[n:], 0


def reverb(x, seconds=1.8, wet=0.3, tone=3500, loop=True):
    """Stereo room from two different noise tails."""
    n = len(x) if loop else len(x) + int(seconds * SR)
    channels = []
    for _ in range(2):
        tail = band(rng.standard_normal(int(seconds * SR * 1.5)), 150, tone, 1)
        tail *= decay(len(tail), seconds / 3)
        tail /= np.sqrt(np.sum(tail ** 2))
        if loop and len(tail) > n:
            tail = tail[:n]
        size = n if loop else n + len(tail)
        dry = np.pad(x, (0, size - len(x)))
        wet_part = np.fft.irfft(np.fft.rfft(dry) * np.fft.rfft(tail, size), size)
        channels.append((dry * (1 - wet) + wet_part * wet)[:n])
    return np.stack(channels, 1)


def save(name, x, peak=0.85):
    x = np.asarray(x, float)
    x = x - x.mean(axis=0)
    x *= peak / max(1e-9, np.abs(x).max())
    path = OUT / f"{name}.wav"
    path.parent.mkdir(parents=True, exist_ok=True)
    data = (np.clip(x, -1, 1) * 32767).astype("<i2")
    with wave.open(str(path), "wb") as f:
        f.setnchannels(1 if x.ndim == 1 else x.shape[1])
        f.setsampwidth(2)
        f.setframerate(SR)
        f.writeframes(data.tobytes())


def hz(midi):
    return 440.0 * 2 ** ((midi - 69) / 12)


# ---------- instruments ----------

def pluck(midi, seconds=3.0, bright=0.5, damp=0.997):
    """Plucked string, close to a rubab."""
    freq = hz(midi)
    n = int(seconds * SR)
    period = SR / freq
    size = int(period)
    string = band(rng.uniform(-1, 1, size), None, 1500 + 6000 * bright, 1)
    frac = period - size
    out = np.zeros(n + size + 1)
    out[:size] = string
    # Work one period at a time: each repeat is the last one, slightly softened.
    for start in range(size, n, size - 1):
        end = min(start + size - 1, n)
        idx = np.arange(start, end)
        a, b = out[idx - size], out[idx - size - 1] if start > size else out[np.maximum(idx - size - 1, 0)]
        mix = min(0.85, max(0.15, frac))  # fractional delay keeps it in tune
        out[start:end] = damp * ((1 - mix) * a + mix * b)
    y = out[:n]
    body = band(y, 180, 420, 1) * 0.5
    return fade((y + body) * decay(n, seconds / 2.2), 0.002, 0.1)


def tanpura(midi, seconds=5.0):
    """Slow string whose overtones bloom after the pluck."""
    x = t(seconds)
    f = hz(midi)
    y = np.zeros_like(x)
    for k in range(1, 18):
        if f * k > 7000:
            break
        bloom = np.exp(-((x - 0.07 * k) ** 2) / (0.25 + 0.05 * k)) + 0.35 * np.exp(-x / 1.6)
        y += np.sin(2 * np.pi * f * k * x * (1 + 0.00015 * k) + rng.uniform(0, 6)) * bloom / k ** 0.8
    return fade(y * np.exp(-x / (seconds / 2.6)), 0.02, 0.3)


def flute(midi, seconds, slide_from=None):
    """Breathy bansuri-like lead with slow vibrato."""
    x = t(seconds)
    target = np.full_like(x, float(midi))
    if slide_from is not None:
        target += (slide_from - midi) * np.exp(-x / 0.07)
    vibrato = 0.18 * np.sin(2 * np.pi * 5.1 * x) * np.clip((x - 0.35) / 0.5, 0, 1)
    phase = 2 * np.pi * np.cumsum(hz(target + vibrato)) / SR
    y = np.sin(phase) + 0.22 * np.sin(2 * phase) + 0.07 * np.sin(3 * phase)
    breath = band(noise(seconds), hz(midi) * 0.9, hz(midi) * 2.5, 2) * 0.12
    env = np.clip(x / 0.09, 0, 1) * np.clip((seconds - x) / 0.22, 0, 1)
    return (y + breath) * env


def pad(midis, seconds, high=900):
    x = t(seconds)
    y = np.zeros_like(x)
    for m in midis:
        for detune in (-0.07, 0.0, 0.08):
            f = hz(m + detune)
            for k in range(1, 7):
                y += np.sin(2 * np.pi * f * k * x + rng.uniform(0, 6)) / k ** 1.4
    y = band(y, 60, high, 1)
    edge = min(seconds / 3, 1.6)
    return y * np.clip(x / edge, 0, 1) * np.clip((seconds - x) / edge, 0, 1)


def dhol_low(gain=1.0):
    x = t(0.5)
    f = 58 + 75 * np.exp(-x / 0.035)
    body = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-x / 0.16)
    slap = band(noise(0.5), 300, 2500, 1) * np.exp(-x / 0.012) * 0.35
    return fade(np.tanh((body + slap) * 1.8) * gain)


def dhol_high(gain=1.0):
    x = t(0.22)
    body = np.sin(2 * np.pi * (330 * x + 12 * np.exp(-x / 0.02))) * np.exp(-x / 0.04)
    slap = band(noise(0.22), 1200, 7000, 1) * np.exp(-x / 0.022)
    return fade((body * 0.6 + slap * 0.7) * gain)


# ---------- music ----------

def music_home():
    """Warm, slow, hopeful. Sits in E with a raised fourth, like raag Yaman."""
    beat = 60 / 72
    track = np.zeros(int(64 * beat * SR))
    low = np.zeros_like(track)
    for bar in range(16):
        at = bar * 4 * beat
        for i, note in enumerate((47, 52, 52, 40)):
            add(low, tanpura(note), at + i * beat, 0.30)
    for bar, chord in enumerate([(52, 56, 59), (52, 56, 59), (49, 56, 61), (47, 54, 59)] * 4):
        add(low, pad(chord, 4 * beat + 1.5), bar * 4 * beat, 0.05)
    phrase = [  # beat, note
        (0, 64), (1, 68), (1.5, 70), (2, 71), (3.5, 73), (4, 71), (6, 68), (7, 66),
        (8, 68), (9, 70), (10, 71), (11, 75), (11.5, 73), (12, 71), (14, 66), (15, 68),
        (16, 64), (17, 66), (18, 68), (19.5, 70), (20, 71), (22, 73), (23, 76),
        (24, 75), (25, 73), (26, 71), (27, 68), (28, 66), (29, 63), (30, 64)]
    for rep in (0, 32):
        for b, note in phrase:
            human = rng.uniform(-0.012, 0.012)
            add(track, pluck(note, 2.8, 0.45), (b + rep) * beat + human + 0.02, rng.uniform(0.42, 0.55))
    for b, length, note, frm in [(32, 3.4, 71, 70), (36, 2.6, 68, 70), (39, 0.9, 66, None), (40, 3.6, 68, 66),
                                 (44, 1.8, 71, 68), (46, 1.8, 73, 71), (48, 3.6, 76, 75), (52, 1.8, 75, 76),
                                 (54, 1.8, 73, None), (56, 3.4, 71, 73), (60, 3.2, 64, 66)]:
        add(track, flute(note, length * beat, frm), b * beat, 0.11)
    return reverb(track + low * 0.8, 2.2, 0.28, 4000)


def music_chase():
    """140 bpm dhol, a grinding bass and rising strings. 32 bars."""
    beat = 60 / 140
    bars = 32
    total = bars * 4 * beat
    drums, tense = np.zeros(int(total * SR)), np.zeros(int(total * SR))
    low_hits = (0, 0.75, 1.5, 2, 2.75, 3.5)
    high_hits = (0.5, 1, 1.25, 2.25, 2.5, 3, 3.25, 3.75)
    for bar in range(bars):
        at = bar * 4 * beat
        section = bar // 8
        for h in low_hits:
            add(drums, dhol_low(), at + h * beat, rng.uniform(0.8, 1.0))
        if section > 0:
            for h in high_hits:
                add(drums, dhol_high(), at + h * beat, rng.uniform(0.28, 0.5))
        if bar % 8 == 7:  # roll into the next section
            for k in range(16):
                add(drums, dhol_high(), at + (2 + k / 8) * beat, 0.2 + 0.03 * k)
        root = (28, 28, 29, 28, 28, 28, 31, 29)[bar % 8]
        for k in range(8):
            x = t(beat * 0.48)
            f = hz(root + 12 if k in (3, 6) else root)
            saw = sum(np.sin(2 * np.pi * f * j * x) / j for j in range(1, 14))
            add(tense, fade(np.tanh(saw * 1.5) * np.exp(-x / 0.16), 0.003, 0.02), at + k * beat / 2, 0.34)
        if section >= 1 and bar % 2 == 0:
            cluster = [(64, 65), (64, 65, 68), (65, 68, 71)][section - 1]
            swell = pad(cluster, 8 * beat, 2600)
            x = t(8 * beat)
            tremolo = 0.6 + 0.4 * np.sin(2 * np.pi * (2 / beat) * x)
            add(tense, swell[:len(x)] * tremolo, at, 0.045)
    return np.tanh(reverb(drums * 0.62 + tense * 0.75, 0.9, 0.16, 5000) * 1.15)


def music_drone():
    """The sound of being followed. No beat, only pressure."""
    seconds = 40.0
    x = t(seconds)

    def whole(freq):  # nearest frequency that fits the loop exactly
        return round(freq * seconds) / seconds

    y = np.zeros_like(x)
    for f, g in ((41.2, 1.0), (41.6, 0.9), (61.7, 0.45), (82.9, 0.35), (87.3, 0.28), (123.0, 0.10)):
        wobble = 0.65 + 0.35 * np.sin(2 * np.pi * whole(rng.uniform(0.05, 0.16)) * x + rng.uniform(0, 6))
        y += g * wobble * np.sin(2 * np.pi * whole(f) * x)
    air = band(noise(seconds), 180, 700, 2)
    air *= 0.5 + 0.5 * np.sin(2 * np.pi * whole(0.075) * x)
    y = np.tanh(y * 0.9) + air / np.abs(air).max() * 0.22
    for at, f in ((6, 1244.5), (17.5, 1318.5), (29, 1174.7)):  # thin glassy scrapes
        s = t(5)
        glass = np.sin(2 * np.pi * f * s + 2.2 * np.sin(2 * np.pi * 3.1 * s)) * np.sin(np.pi * s / 5) ** 2
        add(y, glass, at, 0.05)
    return reverb(y, 3.0, 0.35, 2200)


def music_after():
    """The home tune again: slower, lower, with notes missing."""
    beat = 60 / 50
    track = np.zeros(int(40 * beat * SR))
    for bar in range(10):
        add(track, tanpura(40 if bar % 2 == 0 else 35, 6), bar * 4 * beat, 0.22)
    for b, note in [(1, 52), (3, 55), (4, 59), (8, 55), (9.5, 54), (11, 52), (16, 52), (18, 55), (19, 59),
                    (21, 60), (24, 59), (27, 54), (32, 55), (34, 54), (36, 52)]:
        add(track, pluck(note + 12, 4.5, 0.2, 0.996), b * beat, 0.5)
    return reverb(track, 3.4, 0.45, 2600)


# ---------- engines ----------

def engine(fire_hz, seconds, rough, high, rattle):
    """Single-cylinder engine: one thump per firing, each slightly different."""
    count = round(fire_hz * seconds)
    out = np.zeros(int(seconds * SR))
    for i in range(count):
        n = 0.09
        x = t(n)
        f = rng.uniform(0.94, 1.06)
        thump = np.sin(2 * np.pi * 92 * f * x) * np.exp(-x / 0.014) + 0.6 * np.sin(2 * np.pi * 188 * f * x) * np.exp(-x / 0.008)
        crack = band(noise(n), 250, high, 1) * np.exp(-x / 0.006)
        add(out, fade(thump + crack * rough), (i + rng.normal(0, 0.02)) / fire_hz, rng.uniform(0.8, 1.0))
    if rattle:
        metal = band(noise(seconds), 2200, 5200, 2)
        phase = 2 * np.pi * count / seconds * t(seconds)
        out += metal / np.abs(metal).max() * rattle * (0.5 + 0.5 * np.sin(phase)) ** 4
    return np.tanh(out * 1.3)


def kick_fail():
    x = t(0.75)
    ratchet = band(noise(0.75), 900, 4500, 2) * (np.sin(2 * np.pi * 27 * x) > 0.75) * np.exp(-x / 0.14)
    clunk = np.sin(2 * np.pi * 140 * x) * np.exp(-x / 0.03)
    y = ratchet * 0.9 + clunk
    for k in range(3):  # two or three dying coughs
        add(y, dhol_low()[:6000] * np.linspace(1, 0, 6000), 0.2 + k * 0.11, 0.5 - 0.14 * k)
    return fade(y, 0.002, 0.1)


def engine_start(loop):
    y = np.zeros(int(1.9 * SR))
    add(y, kick_fail(), 0, 0.8)
    roar = np.tile(loop, 2)[:int(1.6 * SR)]
    x = t(1.6)
    positions = np.cumsum(0.55 + 0.75 * np.exp(-((x - 0.45) / 0.35) ** 2) + 0.4 * np.clip(x, 0, 1))
    roar = np.interp(positions % len(loop), np.arange(len(loop)), loop)
    y[-len(roar):] += roar * np.clip(x / 0.1, 0, 1) * np.clip((1.6 - x) / 0.7, 0, 1)
    return fade(y, 0.002, 0.05)


def engine_die(loop):
    x = t(2.4)
    rate = np.clip(1 - x / 2.2, 0.12, 1) * (1 - 0.35 * (np.sin(2 * np.pi * 3.3 * x) > 0.4))
    y = np.interp(np.cumsum(rate) % len(loop), np.arange(len(loop)), loop)
    y *= np.clip(1.15 - x / 2.1, 0, 1) * (1 - 0.75 * (np.sin(2 * np.pi * 4.1 * x + 1) > 0.55))
    return fade(band(np.pad(y, (0, 4000)), 40, 5000, 1), 0.01, 0.1)


# ---------- effects ----------

def gunshot():
    x = t(2.6)
    crack = noise(2.6) * np.exp(-x / 0.011)
    blast = band(noise(2.6), 40, 1400, 1) * np.exp(-x / 0.085) * 1.8
    thump = np.sin(2 * np.pi * np.cumsum(45 + 110 * np.exp(-x / 0.03)) / SR) * np.exp(-x / 0.13) * 1.6
    y = np.tanh((crack + blast + thump) * 2.2)
    for delay, g in ((0.13, 0.22), (0.29, 0.14), (0.52, 0.08)):  # off the buildings
        add(y, band(y[:int(0.5 * SR)], 120, 1800, 1), delay, g)
    return reverb(fade(y, 0, 0.2), 2.4, 0.22, 2500, loop=False)


def glass():
    y = noise(1.3) * np.exp(-t(1.3) / 0.012) * 0.7
    for _ in range(34):
        f, d = rng.uniform(2300, 9800), rng.uniform(0.03, 0.16)
        x = t(d * 4)
        add(y[: int(1.2 * SR)], np.sin(2 * np.pi * f * x) * np.exp(-x / d), rng.exponential(0.11) % 0.5, rng.uniform(0.05, 0.22))
    return fade(y, 0, 0.15)


def skid():
    x = t(1.1)
    f = 1050 - 260 * x + 35 * np.sin(2 * np.pi * 31 * x)
    tone = np.tanh(np.sin(2 * np.pi * np.cumsum(f) / SR) * 2) + 0.5 * np.sin(2 * np.pi * np.cumsum(f * 2.02) / SR)
    return fade((tone * 0.5 + band(noise(1.1), 700, 4200, 2) * 0.7) * np.exp(-x / 0.5), 0.02, 0.2)


def crash():
    x = t(1.0)
    y = np.sin(2 * np.pi * 70 * x) * np.exp(-x / 0.07) * 1.2 + band(noise(1.0), 200, 3500, 1) * np.exp(-x / 0.05)
    for f in (412, 733, 1180, 1934, 2711):
        y += np.sin(2 * np.pi * f * x + rng.uniform(0, 6)) * np.exp(-x / rng.uniform(0.05, 0.2)) * 0.22
    return fade(np.tanh(y * 1.5), 0, 0.15)


def horn(freqs, seconds):
    x = t(seconds)
    y = sum(np.tanh(3 * np.sin(2 * np.pi * f * x)) for f in freqs)
    return fade(band(y, 300, 4500, 1), 0.012, 0.05)


def ringtone():
    """An original old-phone melody, 4 seconds, loops."""
    y = np.zeros(int(4 * SR))
    for i, note in enumerate((88, 86, 78, 80, 85, 83, 74, 76)):
        x = t(0.17)
        tone = np.sign(np.sin(2 * np.pi * hz(note - 3) * x)) * 0.5 + np.sin(2 * np.pi * hz(note - 3) * x)
        add(y, fade(tone, 0.004, 0.02), i * 0.18)
        add(y, fade(tone, 0.004, 0.02), 1.6 + i * 0.18, 0.95)
    return band(y, 700, 6000, 1)


def message():
    y = np.zeros(int(0.8 * SR))
    for i, note in enumerate((84, 91)):
        x = t(0.5)
        add(y[: int(0.75 * SR)], np.sin(2 * np.pi * hz(note) * x) * np.exp(-x / 0.12), i * 0.12)
    return fade(y, 0.002, 0.1)


def heartbeat():
    """Two beats a second and a half apart, loops. The game changes its pitch to speed it up."""
    y = np.zeros(int(1.0 * SR))
    for at, f, g in ((0.02, 52, 1.0), (0.27, 44, 0.75)):
        x = t(0.28)
        add(y, fade(np.sin(2 * np.pi * np.cumsum(f + 28 * np.exp(-x / 0.02)) / SR) * np.exp(-x / 0.07), 0.004, 0.05), at, g)
    return y


def breathing():
    """Fast, frightened breaths. 3.2 seconds, loops."""
    y = np.zeros(int(3.2 * SR))
    for i in range(4):
        for at, length, lo, hi, g in ((0.0, 0.32, 900, 3800, 0.55), (0.38, 0.40, 450, 2300, 1.0)):
            x = t(length)
            puff = band(noise(length), lo, hi, 2) * np.sin(np.pi * x / length) ** 1.5
            add(y, puff, i * 0.8 + at, g * rng.uniform(0.85, 1.0))
    return y


def fan():
    seconds = 4.0
    x = t(seconds)
    wash = band(noise(seconds), 90, 900, 1)
    tick = np.zeros_like(x)
    for i in range(6):  # the loose blade
        add(tick, fade(band(noise(0.03), 1200, 4000, 1) * np.exp(-t(0.03) / 0.005)), i * seconds / 6)
    return wash / np.abs(wash).max() * (0.7 + 0.3 * np.sin(2 * np.pi * 4.5 * x)) + tick * 0.12 + 0.1 * np.sin(2 * np.pi * 50 * x)


def tube_buzz():
    seconds = 4.0
    x = t(seconds)
    y = sum(np.sin(2 * np.pi * 100 * k * x + k) / k ** 0.7 for k in range(1, 16))
    level = np.ones_like(x)
    for at in (1.31, 1.42, 3.05):
        level[int(at * SR):int((at + 0.05) * SR)] = 0.25
    return y * band(level, None, 60, 1)


def city(seconds, traffic, high):
    """Distant traffic, plus a few far-off horns."""
    x = t(seconds)
    rumble = band(noise(seconds), 35, high, 1)
    rumble /= np.abs(rumble).max()
    rumble *= 0.75 + 0.25 * np.sin(2 * np.pi * 2 * x / seconds)
    for _ in range(traffic):
        f = rng.uniform(340, 520)
        far = band(np.pad(horn((f, f * 1.26), rng.uniform(0.12, 0.45)), 2000), 300, 1300, 2)
        add(rumble, far, rng.uniform(0, seconds), rng.uniform(0.02, 0.06))
    return rumble


def night():
    """Crickets, mains hum and a low wind."""
    seconds = 12.0
    x = t(seconds)
    chirp = np.sin(2 * np.pi * 4350 * x) * (np.sin(2 * np.pi * 29 * x) > 0) * (np.sin(2 * np.pi * 1.25 * x) > 0.25)
    wind = band(noise(seconds), 60, 350, 1)
    return wind / np.abs(wind).max() * 0.8 + band(chirp, 3000, 6000, 1) * 0.06 + 0.05 * np.sin(2 * np.pi * 100 * x)


def wind_rush():
    seconds = 4.0
    y = band(noise(seconds), 250, 1800, 1)
    return y / np.abs(y).max() * (0.8 + 0.2 * np.sin(2 * np.pi * 0.5 * t(seconds)))


def lamp_off():
    x = t(0.5)
    return fade(band(noise(0.5), 600, 5000, 1) * np.exp(-x / 0.006) + 0.5 * np.sin(2 * np.pi * 100 * x) * np.exp(-x / 0.09), 0, 0.05)


def paper():
    y = np.zeros(int(0.9 * SR))
    for _ in range(26):
        n = rng.uniform(0.01, 0.06)
        add(y[: int(0.85 * SR)], fade(band(noise(n), 1500, 9000, 1) * np.sin(np.pi * t(n) / n)), rng.uniform(0, 0.78), rng.uniform(0.2, 1))
    return y


def whoosh():
    x = t(0.7)
    return band(noise(0.7), 300, 2600, 1) * np.sin(np.pi * x / 0.7) ** 3


def click():
    x = t(0.12)
    return fade(np.sin(2 * np.pi * 900 * x) * np.exp(-x / 0.012), 0.001, 0.02)


def boom():
    """Low hit for titles and fact cards."""
    x = t(3.0)
    y = np.sin(2 * np.pi * np.cumsum(38 + 40 * np.exp(-x / 0.05)) / SR) * np.exp(-x / 0.6)
    return reverb(fade(y + band(noise(3.0), 60, 500, 1) * np.exp(-x / 0.1) * 0.5, 0, 0.3), 2.5, 0.35, 1200, loop=False)


def main():
    save("Music/home", music_home(), 0.7)
    save("Music/chase", music_chase(), 0.85)
    save("Music/drone", music_drone(), 0.7)
    save("Music/after", music_after(), 0.65)

    old = engine(34, 2.0, 0.55, 3200, 0.10)
    save("SFX/engine_old", old, 0.7)
    save("SFX/engine_robber", engine(46, 2.0, 0.35, 2200, 0.0), 0.7)
    save("SFX/engine_start", engine_start(old), 0.85)
    save("SFX/engine_die", engine_die(old), 0.8)
    save("SFX/kick_fail", kick_fail(), 0.8)

    save("SFX/gunshot", gunshot(), 0.98)
    save("SFX/glass", glass(), 0.8)
    save("SFX/skid", skid(), 0.6)
    save("SFX/crash", crash(), 0.9)
    save("SFX/horn_car", horn((415, 523), 0.7), 0.6)
    save("SFX/horn_bus", horn((277, 349, 415), 1.1), 0.7)
    save("SFX/ringtone", ringtone(), 0.6)
    save("SFX/message", message(), 0.6)
    save("SFX/heartbeat", heartbeat(), 0.9)
    save("SFX/breathing", breathing(), 0.5)
    save("SFX/fan", fan(), 0.4)
    save("SFX/tube_buzz", tube_buzz(), 0.25)
    save("SFX/city_day", city(14, 12, 900), 0.5)
    save("SFX/city_night", city(14, 4, 450), 0.45)
    save("SFX/night", night(), 0.4)
    save("SFX/wind_rush", wind_rush(), 0.5)
    save("SFX/lamp_off", lamp_off(), 0.6)
    save("SFX/paper", paper(), 0.5)
    save("SFX/whoosh", whoosh(), 0.6)
    save("SFX/click", click(), 0.5)
    save("SFX/boom", boom(), 0.85)


def check():
    """Loops must not click, and nothing may be silent or clipped."""
    loops = {"engine_old", "engine_robber", "heartbeat", "breathing", "fan", "tube_buzz", "city_day", "city_night",
             "night", "wind_rush", "home", "chase", "drone", "after"}
    bad = 0
    for path in sorted(OUT.rglob("*.wav")):
        with wave.open(str(path)) as f:
            x = np.frombuffer(f.readframes(f.getnframes()), "<i2").reshape(-1, f.getnchannels()) / 32767
        rms = np.sqrt((x ** 2).mean())
        seam = np.abs(x[0] - x[-1]).max()
        step = np.percentile(np.abs(np.diff(x, axis=0)), 99.9)
        clipped = (np.abs(x) > 0.995).mean()
        ok = rms > 0.01 and clipped < 0.001 and (path.stem not in loops or seam <= max(step * 1.5, 0.01))
        bad += not ok
        print(f"{'ok ' if ok else 'BAD'} {path.stem:14s} {len(x) / SR:6.1f}s rms {rms:.3f} peak {np.abs(x).max():.2f} seam {seam:.4f} step {step:.4f}")
    return bad


if __name__ == "__main__":
    main()
    sys.exit(1 if check() else 0)
