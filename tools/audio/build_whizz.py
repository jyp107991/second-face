"""build_whizz.py [out folder] : two rounds that pass a listener, worked out from how such a pass sounds (no recording; replaces two arrows).

A round is a noise carried past the ear. What it gives off at place x = v*u is heard at t = u + r/c, r the distance then: so the pitch heard is the
pitch given off times du/dt, and the loudness goes with 1/r. A round faster than sound is heard first where the sound of its whole way piles up (the
crack: the N-shaped wave its nose and tail drag along), then its hiss going away, falling in pitch; one slower than sound swells, drops in pitch as it
goes by, and is gone. The ground gives each back once, a little later and duller, and the open country a short tail.
"""
import os, subprocess, sys
import numpy as np
from scipy import signal

SR = 44100; OV = 4; HI = SR * OV; C = 343.0


def given(rng, seconds, low, high, buzz, depth):
    """The noise the round gives off: turbulence between two pitches, beaten by its wobble (Hz)."""
    n = int(seconds * HI); x = signal.sosfilt(signal.butter(2, [low, high], 'band', fs=HI, output='sos'), rng.standard_normal(n))
    t = np.arange(n) / HI
    return x / np.std(x) * (1 + depth * np.sin(2 * np.pi * buzz * t + 1.1 * np.sin(2 * np.pi * 37 * t)))


def passes(s, v, miss, seconds, before):
    """What is heard of s, given off along a straight line at v m/s that goes by `miss` metres off, from `before` s before to the end."""
    u = np.arange(len(s)) / HI - before; r = np.hypot(v * u, miss); t = u + r / C
    out = np.zeros(int(seconds * HI)); at = np.arange(len(out)) / HI
    k = int(np.argmin(t)); t0 = t[k]
    for a, b, turn in ((0, k + 1, True), (k, len(s), False)):       # (faster than sound: the way up to the crack is heard backwards)
        if b - a < 8: continue
        tt, ss, rr = t[a:b], s[a:b], r[a:b]
        if turn: tt, ss, rr = tt[::-1], ss[::-1], rr[::-1]
        if np.any(np.diff(tt) <= 0): keep = np.concatenate([[True], np.diff(np.maximum.accumulate(tt)) > 0]); tt, ss, rr = tt[keep], ss[keep], rr[keep]
        h = at + (t0 if v > C else t[0])
        out += np.interp(h, tt, ss * miss / rr, left=0, right=0)
    return out


def crack(at, length, sharp):
    """The N wave: up at once, straight down through nothing, up again at once; `sharp` Hz is what the air has left of its edges."""
    n = int(0.02 * HI); t = np.arange(n) / HI - at; y = np.where((t >= 0) & (t < length), 1 - 2 * t / length, 0.0)
    return signal.sosfilt(signal.butter(1, sharp, fs=HI, output='sos'), y)


def low(x, hz): return signal.sosfilt(signal.butter(1, hz, fs=HI, output='sos'), x)


def country(rng, x, seconds, level, hz):
    """The open ground's answer: thin noise dying away."""
    n = int(seconds * HI); e = rng.standard_normal(n) * 10 ** (-3 * np.arange(n) / n) * (rng.random(n) < 0.02)
    w = signal.fftconvolve(low(x, hz), e)[:len(x)]
    return x + w / (np.abs(w).max() + 1e-9) * np.abs(x).max() * level


def add(y, x, at, g):
    i = int(at * HI); n = min(len(x), len(y) - i)
    if n > 0: y[i:i + n] += g * x[:n]


def full(x, drive):
    """The peaks pressed down as a recorder's are, so that the hiss is heard beside the crack."""
    return np.tanh(x / np.abs(x).max() * drive)


def fast(rng):
    """A rifle's round, 820 m/s, 1.6 m off the ear."""
    y = np.zeros(int(0.42 * HI)); hiss = passes(given(rng, 0.40, 1800, 15000, 410, .35), 820, 1.6, 0.36, 0.02); hiss /= np.abs(hiss).max()
    c = crack(0.0005, 0.00042, 11000); c /= np.abs(c).max()
    add(y, c, 0.004, 1.0); add(y, hiss, 0.0042, 0.80)
    add(y, low(c, 3200), 0.0098, 0.45); add(y, low(hiss, 3500), 0.0100, 0.35)      # the ground
    return full(country(rng, y, 0.30, 0.12, 2600), 4.0)


def slow(rng):
    """A round that has lost its speed or a pistol's, 250 m/s, 2 m off the ear, wobbling."""
    y = np.zeros(int(0.40 * HI)); z = passes(given(rng, 0.36, 900, 7000, 640, .75), 250, 2.0, 0.36, 0.16)
    k = int(np.argmax(np.abs(signal.hilbert(z)))); z = z[max(0, k - int(0.075 * HI)):]; z /= np.abs(z).max()
    add(y, z, 0.0, 1.0); add(y, low(z, 3000), 0.0052, 0.35)
    return full(country(rng, y, 0.28, 0.14, 2400), 2.5)


def write(x, path):
    """As lib.save writes a one-shot: mono, 5 ms trimmed in and faded, its peak at -3 dBFS as it is decoded, Ogg Vorbis q5."""
    x = signal.resample_poly(x, 1, OV); e = np.abs(x) > np.abs(x).max() * 0.012; a = max(0, int(np.argmax(e)) - int(.002 * SR)); b = len(x) - int(np.argmax(e[::-1]))
    x = x[a:b].copy(); f = int(.02 * SR); x[-f:] *= np.linspace(1, 0, f) ** 2; g = 10 ** (-3 / 20) / np.abs(x).max()
    for k in range(12):
        p = subprocess.run(['ffmpeg', '-v', 'error', '-y', '-f', 'f32le', '-ar', str(SR), '-ac', '1', '-i', '-', '-map_metadata', '-1', '-fflags', '+bitexact', '-flags:a', '+bitexact', '-c:a', 'libvorbis', '-q:a', '5', path],
                           input=(x * g).astype(np.float32).tobytes(), stderr=subprocess.PIPE)
        if p.returncode: raise RuntimeError(p.stderr.decode())
        d = np.frombuffer(subprocess.run(['ffmpeg', '-v', 'error', '-i', path, '-f', 'f32le', '-ac', '1', '-ar', str(SR), '-'], stdout=subprocess.PIPE).stdout, np.float32)
        off = -3 - 20 * np.log10(np.abs(d).max())
        if abs(off) < .12: break
        g *= 10 ** (off / 20 * (1 if k < 4 else .5))
    spec = np.abs(np.fft.rfft(d)) ** 2; fr = np.fft.rfftfreq(len(d), 1 / SR)
    print(f"{os.path.basename(path)}: {len(d) / SR:.3f} s, {os.path.getsize(path)} bytes, peak {20 * np.log10(np.abs(d).max()):.2f} dBFS, centroid {np.sum(spec * fr) / np.sum(spec):.0f} Hz")


if __name__ == '__main__':
    out = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(__file__), '..', '..', 'unity', 'Assets', 'SecondFace', 'Sounds')
    write(fast(np.random.default_rng(20261226)), os.path.join(out, 'whizz_2.ogg'))
    write(slow(np.random.default_rng(20261227)), os.path.join(out, 'whizz_3.ogg'))
