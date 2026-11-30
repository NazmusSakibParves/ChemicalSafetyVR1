"""Scenario 20 shower water sound, smooth and realistic (2026-11-30, client feedback): a broad, soft stream of water on tile,
no sharp clicks. Several decorrelated layers of low-passed noise (body, patter, a little air) with slow level movement, and a seamless
loop (equal-power cross-fade of the tail into the head). Writes Assets/Art/Audio/Sc20/Shower_Loop.wav (mono 44.1 kHz).
Run: python -I Tools/generate_sc20_shower.py
"""
import os
import wave

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(os.path.dirname(HERE), "Assets", "Art", "Audio", "Sc20", "Shower_Loop.wav")
SR = 44100
rng = np.random.default_rng(2030)
LOOP = 7.0
XF = 1.5  # cross-fade seconds


def shape(x, lo, hi, lo_w=0.6, hi_w=0.5):
    """Smooth band-pass in the frequency domain (raised-cosine skirts, no ringing)."""
    f = np.fft.rfftfreq(len(x), 1.0 / SR)
    g = np.ones_like(f)
    g *= 0.5 - 0.5 * np.cos(np.pi * np.clip((f - lo * (1 - lo_w)) / (lo * lo_w * 2 + 1e-6), 0, 1))
    g *= 0.5 + 0.5 * np.cos(np.pi * np.clip((f - hi * (1 - hi_w)) / (hi * hi_w * 2 + 1e-6), 0, 1))
    return np.fft.irfft(np.fft.rfft(x) * g, len(x))


def slow(n, rate, depth):
    """Slowly wandering level around 1.0 (water never sounds perfectly constant)."""
    k = max(2, int(n / SR * rate) + 2)
    pts = 1 + depth * rng.uniform(-1, 1, k)
    x = np.interp(np.linspace(0, k - 1, n), np.arange(k), pts)
    return x


n = int((LOOP + XF) * SR)
body = shape(rng.standard_normal(n), 180, 2200) * slow(n, 0.35, 0.10)        # the main rush
mid = shape(rng.standard_normal(n), 1200, 5200) * slow(n, 0.6, 0.14)         # water on the floor
air = shape(rng.standard_normal(n), 3500, 9500) * slow(n, 0.8, 0.18)         # fine spray, kept low
patter = shape(rng.standard_normal(n), 700, 3000)
for a in (body, mid, air, patter):
    a /= np.std(a)
mix = 1.0 * body + 0.55 * mid + 0.22 * air + 0.25 * patter
# gentle tilt: no harsh top end
mix = shape(mix, 120, 7800, 0.5, 0.6)
# seamless loop: cross-fade the tail (equal power) into the head
m = int(XF * SR)
t = np.linspace(0, 1, m)
head, tail = mix[:m], mix[-m:]
loop = mix[:-m].copy()
loop[:m] = head * np.sin(t * np.pi / 2) + tail * np.cos(t * np.pi / 2)
loop -= np.mean(loop)
loop = loop / np.max(np.abs(loop)) * 0.5
os.makedirs(os.path.dirname(OUT), exist_ok=True)
with wave.open(OUT, "wb") as w:
    w.setnchannels(1)
    w.setsampwidth(2)
    w.setframerate(SR)
    w.writeframes((loop * 32767).astype(np.int16).tobytes())
print("wrote", OUT, len(loop) / SR, "s")
