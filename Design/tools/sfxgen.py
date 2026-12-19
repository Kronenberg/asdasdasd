"""Retro (sfxr-style) sound effects for Axiom Playground, generated from code.
Soft and quiet on purpose: this is a calm kids game ("Cozy Dusk Pixel").

usage: python sfxgen.py <output folder>
Every sound is a list of "voices"; tweak the numbers below and run again.
Only the standard library is used.
"""
import math
import os
import random
import struct
import sys
import wave

RATE = 44100


def osc(kind, phase):
    """One sample of a waveform; phase is in cycles."""
    p = phase % 1.0
    if kind == "square":
        return 1.0 if p < 0.5 else -1.0
    if kind == "pulse25":
        return 1.0 if p < 0.25 else -1.0
    if kind == "triangle":
        return 4.0 * p - 1.0 if p < 0.5 else 3.0 - 4.0 * p
    if kind == "sine":
        return math.sin(2 * math.pi * p)
    raise ValueError(kind)


def voice(kind="square", f0=440.0, f1=None, dur=0.1, attack=0.005, release=None, vol=1.0,
          delay=0.0, vibrato=0.0, vib_rate=6.0, curve=1.0, seed=1):
    """A single tone (or noise) with a pitch slide f0 -> f1 and an attack/release envelope.
    curve > 1 makes the slide start slowly, < 1 start fast."""
    f1 = f0 if f1 is None else f1
    release = dur * 0.7 if release is None else release
    n = int(dur * RATE)
    out = [0.0] * (int(delay * RATE) + n)
    rnd = random.Random(seed)
    phase = 0.0
    noise_val, noise_phase = 0.0, 0.0
    lp = 0.0
    for i in range(n):
        t = i / RATE
        k = (t / dur) ** curve
        f = f0 + (f1 - f0) * k
        if vibrato:
            f *= 1.0 + vibrato * math.sin(2 * math.pi * vib_rate * t)
        if kind == "noise":
            # sample-and-hold noise, pitch = how often it changes; then a soft low-pass
            noise_phase += f / RATE
            if noise_phase >= 1.0:
                noise_phase -= 1.0
                noise_val = rnd.uniform(-1, 1)
            lp += (noise_val - lp) * 0.35
            s = lp
        else:
            phase += f / RATE
            s = osc(kind, phase)
        env = min(1.0, t / attack) if attack > 0 else 1.0
        rel_start = dur - release
        if t > rel_start:
            env *= max(0.0, 1.0 - (t - rel_start) / release) ** 1.5
        out[int(delay * RATE) + i] = s * env * vol
    return out


def mix(*voices):
    n = max(len(v) for v in voices)
    out = [0.0] * n
    for v in voices:
        for i, s in enumerate(v):
            out[i] += s
    return out


def arp(kind, notes, step, vol, note_dur=None, **kw):
    """Notes (Hz) played one after another, like a tiny jingle."""
    note_dur = note_dur or step * 1.6
    return mix(*[voice(kind, f, dur=note_dur, delay=i * step, vol=vol, **kw) for i, f in enumerate(notes)])


def soften(samples, amount=0.25):
    """One-pole low-pass: takes the harsh edge off square waves."""
    out, lp = [], 0.0
    for s in samples:
        lp += (s - lp) * (1.0 - amount)
        out.append(lp)
    return out


def save(path, samples, peak):
    """Normalise to the given peak (0..1) and write 16-bit mono WAV; tiny fades avoid clicks."""
    m = max(1e-9, max(abs(s) for s in samples))
    fade = int(0.003 * RATE)
    data = bytearray()
    for i, s in enumerate(samples):
        g = peak / m
        if i < fade:
            g *= i / fade
        if i > len(samples) - fade:
            g *= (len(samples) - i) / fade
        data += struct.pack("<h", int(max(-1.0, min(1.0, s * g)) * 32767))
    with wave.open(path, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(RATE)
        w.writeframes(bytes(data))


# notes (Hz)
C5, D5, E5, G5, A5 = 523.25, 587.33, 659.25, 783.99, 880.0
C6, E6, G6, C7 = 1046.5, 1318.5, 1568.0, 2093.0
G4, C4 = 392.0, 261.63


def bell(f, dur, delay=0.0, vol=1.0):
    """Soft bell / marimba note: sine + a quiet octave, gentle attack, long smooth decay."""
    return mix(voice("sine", f, dur=dur, delay=delay, attack=0.008, release=dur * 0.95, vol=vol),
               voice("sine", f * 2, dur=dur * 0.6, delay=delay, attack=0.008, release=dur * 0.55, vol=vol * 0.18))


def bells(notes, step, note_dur, vol=1.0):
    return mix(*[bell(f, note_dur, delay=i * step, vol=vol) for i, f in enumerate(notes)])


def sounds():
    """Soft version: no square waves, mostly sine bells, low-passed, quiet peaks."""
    s = {}
    # UI: a soft wooden "pop" and a barely audible hover tick
    s["sfx_click"] = (soften(voice("sine", 560, 430, dur=0.08, attack=0.006, curve=0.6), 0.5), 0.26)
    s["sfx_hover"] = (soften(voice("sine", 760, 800, dur=0.05, attack=0.01), 0.5), 0.06)
    # drag and drop: a gentle rising "bloop" and a soft low "tuk"
    s["sfx_pick"] = (soften(voice("sine", 380, 560, dur=0.11, attack=0.012, curve=0.7), 0.5), 0.22)
    s["sfx_drop"] = (soften(voice("sine", 240, 150, dur=0.13, attack=0.004, curve=0.5), 0.6), 0.28)
    # answers: three warm bells up / two soft notes down
    s["sfx_correct"] = (soften(bells([C5, E5, G5], 0.1, 0.45), 0.45), 0.3)
    s["sfx_wrong"] = (soften(mix(voice("sine", 294, 262, dur=0.22, attack=0.02),
                                 voice("sine", 247, 220, dur=0.34, delay=0.16, attack=0.02)), 0.55), 0.22)
    # sparkle / stars / confetti
    s["sfx_sparkle"] = (soften(bells([G5 * 2, C6 * 1.5, E6], 0.06, 0.3, vol=0.8), 0.4), 0.12)
    s["sfx_star"] = (soften(mix(bell(G5, 0.25), bell(C6, 0.6, delay=0.09)), 0.4), 0.24)
    s["sfx_confetti"] = (mix(soften(voice("noise", 2200, 900, dur=0.3, attack=0.03, curve=0.5, seed=7), 0.7),
                             bells([E5 * 2, G5 * 2], 0.07, 0.3, vol=0.3)), 0.14)
    # screens: airy, very soft whoosh
    s["sfx_whoosh"] = (soften(voice("noise", 700, 2200, dur=0.5, attack=0.22, release=0.26, curve=1.3, seed=11), 0.75), 0.12)
    # space mission
    s["sfx_pack"] = (soften(mix(bell(E5, 0.18), bell(A5, 0.3, delay=0.08)), 0.45), 0.24)
    s["sfx_launch"] = (mix(soften(voice("noise", 300, 1100, dur=1.4, attack=0.35, release=0.7, curve=1.4, seed=5), 0.8),
                           soften(voice("sine", 110, 260, dur=1.3, attack=0.3, release=0.6, curve=1.5, vol=0.5), 0.5)), 0.26)
    s["sfx_engine"] = (soften(mix(voice("noise", 180, dur=2.0, attack=0.0, release=0.0001, seed=13),
                                  voice("sine", 55, dur=2.0, attack=0.0, release=0.0001, vol=0.6)), 0.8), 0.1)
    s["sfx_arrive"] = (soften(bells([G4, C5, E5, G5], 0.13, 0.6), 0.45), 0.28)
    return s


if __name__ == "__main__":
    out_dir = sys.argv[1] if len(sys.argv) > 1 else "."
    os.makedirs(out_dir, exist_ok=True)
    for name, (samples, peak) in sounds().items():
        path = os.path.join(out_dir, name + ".wav")
        save(path, samples, peak)
        print(f"{name}.wav  {len(samples) / RATE:.2f}s  peak {peak}")
