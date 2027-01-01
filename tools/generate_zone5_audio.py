#!/usr/bin/env python3
"""
Sintesis audio placeholder untuk Echo Breaker - Zona 5.
Semua suara dibuat dari nol (gelombang sine/square/saw/noise), tanpa sampel pihak ketiga,
sehingga bebas lisensi dan bisa diganti kapan saja dengan aset final.

Jalankan:  python3 generate_zone5_audio.py <folder_output>
Butuh: numpy, scipy
"""
import os
import sys
import wave

import numpy as np
from scipy import signal

SR = 44100          # sample rate SFX
MUSIC_SR = 22050    # sample rate musik (hemat ukuran, musik chiptune/synth tidak butuh lebih)
RNG = np.random.default_rng(5)


# --------------------------------------------------------------------------- dasar
def t_axis(dur, sr=SR):
    return np.arange(int(dur * sr)) / sr


def osc(kind, freq, sr=SR):
    """freq: array frekuensi per-sampel (Hz). Fase diintegrasikan agar sweep mulus."""
    phase = 2 * np.pi * np.cumsum(freq) / sr
    if kind == "sine":
        return np.sin(phase)
    if kind == "square":
        return np.sign(np.sin(phase))
    if kind == "saw":
        return 2 * ((phase / (2 * np.pi)) % 1.0) - 1
    if kind == "tri":
        return 2 * np.abs(2 * ((phase / (2 * np.pi)) % 1.0) - 1) - 1
    raise ValueError(kind)


def sweep(f0, f1, n, curve=1.0):
    x = np.linspace(0, 1, n) ** curve
    return f0 + (f1 - f0) * x


def noise(n):
    return RNG.uniform(-1, 1, n)


def env(n, attack=0.003, decay=0.1, sr=SR, hold=0.0):
    """Envelope: attack linear, hold, lalu peluruhan eksponensial."""
    t = np.arange(n) / sr
    e = np.minimum(1.0, t / max(attack, 1e-4))
    d = np.where(t < attack + hold, 1.0, np.exp(-(t - attack - hold) / max(decay, 1e-4)))
    return e * d


def lowpass(x, cutoff, sr=SR, order=2):
    b, a = signal.butter(order, min(cutoff, sr * 0.45) / (sr / 2), "low")
    return signal.lfilter(b, a, x)


def highpass(x, cutoff, sr=SR, order=2):
    b, a = signal.butter(order, cutoff / (sr / 2), "high")
    return signal.lfilter(b, a, x)


def bandpass(x, lo, hi, sr=SR, order=2):
    b, a = signal.butter(order, [lo / (sr / 2), min(hi, sr * 0.45) / (sr / 2)], "band")
    return signal.lfilter(b, a, x)


def fade_edges(x, ms=3, sr=SR):
    n = int(ms / 1000 * sr)
    if n > 1 and len(x) > 2 * n:
        x[:n] *= np.linspace(0, 1, n)
        x[-n:] *= np.linspace(1, 0, n)
    return x


def normalize(x, peak=0.9):
    m = np.max(np.abs(x))
    return x * (peak / m) if m > 0 else x


def pad(x, dur, sr=SR):
    out = np.zeros(int(dur * sr))
    out[: min(len(out), len(x))] = x[: len(out)]
    return out


def mix_at(buf, start, x, vol=1.0, sr=SR):
    i = int(start * sr)
    if i >= len(buf):
        return
    n = min(len(x), len(buf) - i)
    buf[i : i + n] += x[:n] * vol


def save(path, x, sr=SR):
    x = np.clip(x, -1.0, 1.0)
    data = (x * 32767).astype(np.int16)
    with wave.open(path, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(sr)
        w.writeframes(data.tobytes())


# --------------------------------------------------------------------------- SFX
def sfx_pulse_shot():
    n = int(0.11 * SR)
    x = osc("square", sweep(1500, 520, n, 0.6)) * 0.6 + osc("sine", sweep(900, 300, n)) * 0.4
    return normalize(fade_edges(x * env(n, 0.001, 0.035)), 0.8)


def sfx_pierce_shot():
    n = int(0.34 * SR)
    body = osc("saw", sweep(260, 70, n, 0.5)) * 0.6
    zap = lowpass(noise(n), 4000) * env(n, 0.001, 0.05) * 0.5
    thump = osc("sine", sweep(120, 40, n, 0.4)) * 0.7 * env(n, 0.001, 0.12)
    x = (body * env(n, 0.001, 0.11) + zap + thump)
    return normalize(fade_edges(x), 0.9)


def sfx_arc_shot():
    n = int(0.30 * SR)
    t = t_axis(0.30)
    vib = 1 + 0.06 * np.sin(2 * np.pi * 28 * t)
    f = sweep(480, 1250, n, 0.8) * vib
    x = osc("sine", f) * 0.7 + osc("tri", f * 2) * 0.25
    x *= (0.75 + 0.25 * np.sin(2 * np.pi * 22 * t)) * env(n, 0.004, 0.12)
    return normalize(fade_edges(x), 0.8)


def sfx_hit():
    n = int(0.07 * SR)
    x = highpass(noise(n), 800) * env(n, 0.0005, 0.02)
    x += osc("sine", sweep(420, 140, n)) * env(n, 0.0005, 0.03) * 0.6
    return normalize(fade_edges(x, 1), 0.7)


def sfx_weak_hit():
    n = int(0.22 * SR)
    a = osc("square", np.full(n, 1175.0)) * env(n, 0.001, 0.06) * 0.35
    b = osc("square", np.full(n, 1568.0)) * env(n, 0.001, 0.08) * 0.35
    b = np.concatenate([np.zeros(int(0.05 * SR)), b])[:n]
    hit = pad(sfx_hit(), 0.22) * 0.8
    return normalize(fade_edges(a + b + hit), 0.85)


def sfx_enemy_death():
    n = int(0.5 * SR)
    boom = osc("sine", sweep(380, 45, n, 0.35)) * env(n, 0.002, 0.16)
    grit = lowpass(noise(n), 2500) * env(n, 0.001, 0.12) * 0.8
    crackle = highpass(noise(n), 3000) * env(n, 0.001, 0.05) * 0.4
    return normalize(fade_edges(boom + grit + crackle), 0.9)


def sfx_player_hurt():
    n = int(0.28 * SR)
    x = osc("saw", sweep(330, 110, n, 0.7)) * env(n, 0.001, 0.1) * 0.7
    x += lowpass(noise(n), 1800) * env(n, 0.001, 0.07) * 0.5
    return normalize(fade_edges(x), 0.85)


def sfx_dodge():
    n = int(0.30 * SR)
    sw = bandpass(noise(n), 500, 5000)
    # pusat frekuensi naik: efek "swoosh" (disimulasikan lewat modulasi amplitudo + sweep sine tipis)
    hump = np.sin(np.linspace(0, np.pi, n)) ** 1.5
    x = sw * hump * 0.9 + osc("sine", sweep(300, 1400, n, 1.3)) * hump * 0.18
    return normalize(fade_edges(x), 0.75)


def sfx_dodge_avoid():
    n = int(0.16 * SR)
    x = osc("sine", sweep(1800, 2600, n)) * env(n, 0.001, 0.05)
    x += osc("sine", sweep(2700, 3500, n)) * env(n, 0.001, 0.04) * 0.4
    return normalize(fade_edges(x), 0.6)


def sfx_phase_shift():
    out = np.zeros(int(0.26 * SR))
    for i, f in enumerate([523.25, 659.25, 783.99]):
        n = int(0.09 * SR)
        x = osc("square", np.full(n, f)) * env(n, 0.001, 0.035) * 0.5
        mix_at(out, i * 0.055, x)
    return normalize(fade_edges(out), 0.75)


def sfx_enemy_shot():
    n = int(0.17 * SR)
    x = osc("square", sweep(900, 260, n, 0.7)) * env(n, 0.001, 0.06) * 0.5
    x += lowpass(noise(n), 3000) * env(n, 0.001, 0.03) * 0.3
    return normalize(fade_edges(x), 0.7)


def sfx_laser_on():
    n = int(0.45 * SR)
    t = t_axis(0.45)
    base = osc("saw", np.full(n, 110.0)) * 0.5 + osc("square", np.full(n, 220.0)) * 0.25
    zap = bandpass(noise(n), 1500, 7000) * 0.35
    am = 0.7 + 0.3 * np.sin(2 * np.pi * 60 * t)
    x = (base + zap) * am * env(n, 0.003, 0.22)
    return normalize(fade_edges(lowpass(x, 5000)), 0.8)


def sfx_alarm():
    out = np.zeros(int(1.6 * SR))
    for i in range(4):
        n = int(0.4 * SR)
        f = np.concatenate([np.full(n // 2, 720.0), np.full(n - n // 2, 520.0)])
        x = osc("square", f) * 0.45
        x = lowpass(x, 3500) * env(n, 0.005, 0.5, hold=0.25)
        mix_at(out, i * 0.4, x)
    return normalize(fade_edges(out), 0.7)


def sfx_boss_strike():
    n = int(0.7 * SR)
    boom = osc("sine", sweep(95, 28, n, 0.4)) * env(n, 0.002, 0.28)
    rumble = lowpass(noise(n), 600) * env(n, 0.002, 0.3) * 0.9
    crack = highpass(noise(n), 2000) * env(n, 0.001, 0.05) * 0.6
    return normalize(fade_edges(boom + rumble + crack), 0.95)


def sfx_core_open():
    n = int(0.45 * SR)
    f = sweep(660, 1320, n, 0.7)
    x = osc("sine", f) * 0.6 + osc("sine", f * 1.5) * 0.25
    x *= env(n, 0.005, 0.18, hold=0.08)
    return normalize(fade_edges(x), 0.7)


def sfx_boss_phase():
    n = int(0.9 * SR)
    a = osc("saw", sweep(180, 90, n, 0.6)) * 0.5
    b = osc("saw", sweep(190, 95, n, 0.6)) * 0.5   # detune -> bergetar
    sirene = osc("square", sweep(900, 400, n, 1.2)) * 0.18
    x = (a + b + sirene) * env(n, 0.005, 0.4, hold=0.15)
    return normalize(fade_edges(lowpass(x, 4500)), 0.85)


def add_pad(a, b):
    """Jumlahkan dua array dengan panjang berbeda (yang pendek diisi nol)."""
    n = max(len(a), len(b))
    out = np.zeros(n)
    out[: len(a)] += a
    out[: len(b)] += b
    return out


def _arp(freqs, step, note_dur, kind="square", vol=0.45, sr=SR):
    total = step * (len(freqs) - 1) + note_dur
    out = np.zeros(int(total * sr) + 1)
    for i, f in enumerate(freqs):
        n = int(note_dur * sr)
        x = osc(kind, np.full(n, f), sr) * env(n, 0.002, note_dur * 0.35, sr) * vol
        mix_at(out, i * step, x, 1.0, sr)
    return out


def sfx_checkpoint():
    x = add_pad(_arp([523.25, 659.25, 783.99, 1046.5], 0.09, 0.35, "sine", 0.55),
                _arp([523.25, 659.25, 783.99, 1046.5], 0.09, 0.25, "square", 0.12))
    return normalize(fade_edges(x), 0.75)


def sfx_game_over():
    x = _arp([392.0, 349.23, 311.13, 261.63, 196.0], 0.22, 0.55, "saw", 0.4)
    return normalize(fade_edges(lowpass(x, 2500)), 0.8)


def sfx_zone_clear():
    x = add_pad(_arp([523.25, 659.25, 783.99, 1046.5, 783.99, 1046.5, 1318.5], 0.13, 0.5, "square", 0.3),
                _arp([261.63, 329.63, 392.0, 523.25, 392.0, 523.25, 659.25], 0.13, 0.5, "tri", 0.4))
    return normalize(fade_edges(x), 0.8)


def sfx_ui_click():
    n = int(0.05 * SR)
    x = osc("square", np.full(n, 1200.0)) * env(n, 0.0005, 0.012) * 0.5
    x += highpass(noise(n), 3000) * env(n, 0.0005, 0.008) * 0.3
    return normalize(fade_edges(x, 1), 0.6)


SFX = {
    "sfx_pulse_shot": sfx_pulse_shot,
    "sfx_pierce_shot": sfx_pierce_shot,
    "sfx_arc_shot": sfx_arc_shot,
    "sfx_hit": sfx_hit,
    "sfx_weak_hit": sfx_weak_hit,
    "sfx_enemy_death": sfx_enemy_death,
    "sfx_player_hurt": sfx_player_hurt,
    "sfx_dodge": sfx_dodge,
    "sfx_dodge_avoid": sfx_dodge_avoid,
    "sfx_phase_shift": sfx_phase_shift,
    "sfx_enemy_shot": sfx_enemy_shot,
    "sfx_laser_on": sfx_laser_on,
    "sfx_alarm": sfx_alarm,
    "sfx_boss_strike": sfx_boss_strike,
    "sfx_core_open": sfx_core_open,
    "sfx_boss_phase": sfx_boss_phase,
    "sfx_checkpoint": sfx_checkpoint,
    "sfx_game_over": sfx_game_over,
    "sfx_zone_clear": sfx_zone_clear,
    "sfx_ui_click": sfx_ui_click,
}


# --------------------------------------------------------------------------- musik
def midi(n):
    return 440.0 * 2 ** ((n - 69) / 12)


NOTE = {"C": 0, "D": 2, "E": 4, "F": 5, "G": 7, "A": 9, "B": 11}


def m(name):
    """'A2' -> nomor MIDI. 'Bb3' / 'F#3' didukung."""
    letter = name[0]
    acc = 0
    i = 1
    if name[i] in "#b":
        acc = 1 if name[i] == "#" else -1
        i += 1
    octave = int(name[i:])
    return 12 * (octave + 1) + NOTE[letter] + acc


def inst_bass(freq, dur, sr, cutoff=900, kind="saw", vol=0.55):
    n = int(dur * sr)
    x = osc(kind, np.full(n, freq), sr) + 0.5 * osc("sine", np.full(n, freq / 2), sr)
    x = lowpass(x, cutoff, sr) * env(n, 0.004, dur * 0.7, sr) * vol
    return x


def inst_pluck(freq, dur, sr, vol=0.22, kind="square", decay=0.09):
    n = int(dur * sr)
    x = osc(kind, np.full(n, freq), sr)
    x = lowpass(x, 5200, sr) * env(n, 0.002, decay, sr) * vol
    return x


def inst_pad(freqs, dur, sr, vol=0.07, cutoff=1400):
    n = int(dur * sr)
    out = np.zeros(n)
    for f in freqs:
        for det in (-0.004, 0.0, 0.004):
            out += osc("saw", np.full(n, f * (1 + det)), sr)
    out = lowpass(out, cutoff, sr)
    e = np.minimum(1.0, np.arange(n) / (0.25 * sr)) * np.minimum(1.0, (n - np.arange(n)) / (0.2 * sr))
    return out * e * vol / max(1, len(freqs))


def inst_lead(freq, dur, sr, vol=0.20):
    n = int(dur * sr)
    t = np.arange(n) / sr
    vib = 1 + 0.008 * np.sin(2 * np.pi * 5.5 * t) * np.minimum(1.0, t / 0.15)
    x = osc("square", freq * vib, sr) * 0.6 + osc("tri", freq * vib, sr) * 0.5
    return lowpass(x, 4200, sr) * env(n, 0.006, dur * 0.8, sr) * vol


def drum_kick(sr, vol=0.9):
    n = int(0.22 * sr)
    x = osc("sine", sweep(170, 42, n, 0.35), sr) * env(n, 0.001, 0.09, sr)
    x += highpass(noise(n), 1500, sr) * env(n, 0.0005, 0.01, sr) * 0.25
    return x * vol


def drum_snare(sr, vol=0.6):
    n = int(0.2 * sr)
    x = bandpass(noise(n), 1200, 8000, sr) * env(n, 0.001, 0.07, sr) * 0.8
    x += osc("tri", sweep(240, 160, n), sr) * env(n, 0.001, 0.05, sr) * 0.5
    return x * vol


def drum_hat(sr, open_=False, vol=0.22):
    n = int((0.16 if open_ else 0.045) * sr)
    x = highpass(noise(n), 6500, sr) * env(n, 0.0005, 0.07 if open_ else 0.012, sr)
    return x * vol


def render_track(bpm, bars, chords, bass_pattern, arp_pattern, drum_fn, lead_fn=None,
                 sr=MUSIC_SR, bass_kind="saw", bass_cut=900, pad_vol=0.07):
    beat = 60.0 / bpm
    bar = beat * 4
    total = bar * bars
    tail = 1.5
    buf = np.zeros(int((total + tail) * sr))
    step16 = beat / 4

    for b in range(bars):
        root, tones = chords[b % len(chords)]
        t0 = b * bar
        # pad
        mix_at(buf, t0, inst_pad([midi(m(x)) for x in tones], bar * 1.02, sr, pad_vol), 1.0, sr)
        # bass
        for i, oct_shift in enumerate(bass_pattern):
            if oct_shift is None:
                continue
            f = midi(m(root) + 12 * oct_shift)
            mix_at(buf, t0 + i * step16, inst_bass(f, step16 * 1.8, sr, bass_cut, bass_kind), 1.0, sr)
        # arpeggio
        for i, idx in enumerate(arp_pattern):
            if idx is None:
                continue
            f = midi(m(tones[idx % len(tones)]) + 12 * (idx // len(tones)))
            mix_at(buf, t0 + i * step16, inst_pluck(f, step16 * 2.2, sr), 1.0, sr)
        # drum
        drum_fn(buf, t0, beat, sr, b)
        # lead
        if lead_fn is not None:
            lead_fn(buf, t0, beat, sr, b)

    # loop mulus: ekor yang melewati akhir dilipat ke awal
    L = int(total * sr)
    tail_len = len(buf) - L
    buf[:tail_len] += buf[L:]
    buf = buf[:L]
    buf = np.tanh(buf * 1.2) / np.tanh(1.2)
    return normalize(buf, 0.85)


def music_zone():
    bpm, bars = 118, 16
    A = (("A2", ("A3", "C4", "E4")), ("F2", ("F3", "A3", "C4")), ("C3", ("C4", "E4", "G4")),
         ("G2", ("G3", "B3", "D4")))
    chords = []
    prog = [A[0], A[1], A[2], A[3], A[0], A[1], A[3], ("E2", ("E3", "G3", "B3"))]
    chords = prog
    bass = [0, None, 1, None, 0, None, 0, 1, 0, None, 1, None, 0, 0, 1, None]
    arp = [0, 1, 2, 3, 2, 1, 0, 1, 2, 3, 4, 3, 2, 1, 2, 3]

    def drums(buf, t0, beat, sr, b):
        for i in range(4):
            if i in (0, 2):
                mix_at(buf, t0 + i * beat, drum_kick(sr), 1.0, sr)
            if i in (1, 3):
                mix_at(buf, t0 + i * beat, drum_snare(sr), 1.0, sr)
            mix_at(buf, t0 + i * beat, drum_hat(sr), 1.0, sr)
            mix_at(buf, t0 + i * beat + beat / 2, drum_hat(sr, open_=(i == 3)), 0.8, sr)
        if b % 4 == 3:
            mix_at(buf, t0 + 3.5 * beat, drum_kick(sr), 0.8, sr)

    melody = [("E5", 1.0), ("D5", 0.5), ("C5", 0.5), ("D5", 1.0), ("A4", 1.0)]

    def lead(buf, t0, beat, sr, b):
        if b < 8 or b % 2 == 1:
            return
        pos = 0.0
        for name, beats in melody:
            mix_at(buf, t0 + pos * beat, inst_lead(midi(m(name)), beats * beat * 0.95, sr), 1.0, sr)
            pos += beats

    return render_track(bpm, bars, chords, bass, arp, drums, lead, MUSIC_SR, "saw", 850)


def music_boss():
    bpm, bars = 148, 16
    D = (("D2", ("D3", "F3", "A3")), ("Bb1", ("Bb2", "D3", "F3")), ("G1", ("G2", "Bb2", "D3")),
         ("A1", ("A2", "C#3", "E3")))
    chords = [D[0], D[1], D[2], D[3]]
    bass = [0, 0, 1, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 1, 0, 1]
    arp = [0, 2, 1, 2, 0, 2, 1, 2, 0, 2, 3, 2, 1, 2, 3, 4]

    def drums(buf, t0, beat, sr, b):
        for i in range(4):
            mix_at(buf, t0 + i * beat, drum_kick(sr, 0.95), 1.0, sr)       # four-on-the-floor
            if i in (1, 3):
                mix_at(buf, t0 + i * beat, drum_snare(sr, 0.7), 1.0, sr)
            for k in range(4):
                mix_at(buf, t0 + i * beat + k * beat / 4, drum_hat(sr, open_=(k == 2 and i == 3)), 0.75, sr)
        if b % 4 == 3:
            for k in range(4):
                mix_at(buf, t0 + 3 * beat + k * beat / 4, drum_snare(sr, 0.45), 1.0, sr)

    riff = [("A4", 0.5), ("A4", 0.5), ("C5", 0.5), ("A4", 0.5), ("G4", 0.5), ("F4", 0.5), ("E4", 1.0)]

    def lead(buf, t0, beat, sr, b):
        if b % 2 == 1:
            return
        pos = 0.0
        for name, beats in riff:
            mix_at(buf, t0 + pos * beat, inst_lead(midi(m(name)), beats * beat * 0.9, sr, 0.22), 1.0, sr)
            pos += beats

    return render_track(bpm, bars, chords, bass, arp, drums, lead, MUSIC_SR, "saw", 1500, pad_vol=0.09)


MUSIC = {"music_zone5": music_zone, "music_boss": music_boss}


# --------------------------------------------------------------------------- main
def main():
    out_dir = sys.argv[1] if len(sys.argv) > 1 else "."
    os.makedirs(out_dir, exist_ok=True)

    for name, fn in SFX.items():
        x = fn()
        save(os.path.join(out_dir, name + ".wav"), x, SR)
        print("sfx  %-18s %.2fs" % (name, len(x) / SR))

    for name, fn in MUSIC.items():
        x = fn()
        save(os.path.join(out_dir, name + ".wav"), x, MUSIC_SR)
        print("music %-17s %.2fs" % (name, len(x) / MUSIC_SR))


if __name__ == "__main__":
    main()
