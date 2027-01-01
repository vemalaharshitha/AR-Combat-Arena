"""Synthesises the game's music, ambience and interface sounds.

Usage: python Tools/make_audio.py Assets/ARCombatArena/Audio
Needs Python with numpy. Loops are written in a circle: what rings past the end continues at the beginning, so they repeat without a seam.
"""
import os, sys, wave
import numpy as np

RATE = 32000
rng = np.random.default_rng(7)


def note(name):
    steps = {'C': -9, 'D': -7, 'E': -5, 'F': -4, 'G': -2, 'A': 0, 'B': 2}
    n = steps[name[0]] + (1 if '#' in name else -1 if 'b' in name else 0)
    return 440 * 2 ** ((n + 12 * (int(name[-1]) - 4)) / 12)


def t(seconds): return np.arange(int(seconds * RATE)) / RATE


def noise(count, low, high, slope=0.0):
    """Noise between two frequencies. It is made from its spectrum, so its end meets its beginning."""
    f = np.fft.rfftfreq(count, 1 / RATE)
    gain = np.where(f > 0, np.maximum(f, 1) ** slope, 0)
    gain *= 1 / (1 + (np.maximum(low, 1e-3) / np.maximum(f, 1e-3)) ** 4) / (1 + (f / high) ** 4)
    out = np.fft.irfft(gain * np.exp(2j * np.pi * rng.random(len(f))), count)
    return out / np.max(np.abs(out))


def swell(count, cycles, low, high, phase=0.0):
    """A slow wave that fits the loop exactly."""
    return low + (high - low) * (0.5 - 0.5 * np.cos(2 * np.pi * cycles * np.arange(count) / count + phase))


def voice(freq, seconds, bright=1.5, partials=24, detune=0.0, drift=0.0):
    """A string-like tone: harmonics that fade with their number."""
    x, out = t(seconds), 0
    for k in range(1, partials + 1):
        f = freq * k * (1 + detune)
        if f > RATE * 0.42: break
        out = out + np.sin(2 * np.pi * f * x + k * 1.7 + drift * np.sin(2 * np.pi * 0.23 * x)) / k ** bright
    return out


def shape(count, attack, release):
    e = np.ones(count)
    a, r = min(int(attack * RATE), count), min(int(release * RATE), count)
    e[:a] *= np.sin(np.linspace(0, np.pi / 2, a)) ** 2
    e[count - r:] *= np.cos(np.linspace(0, np.pi / 2, r)) ** 2
    return e


def decay(seconds, rate): return np.exp(-t(seconds) * rate)


def add(track, sound, at, gain=1.0, pan=0.0):
    """Adds a sound to a looping stereo track, wrapping round its end."""
    i = (int(at * RATE) + np.arange(len(sound))) % track.shape[1]
    np.add.at(track[0], i, sound * gain * np.sqrt(0.5 - pan / 2))
    np.add.at(track[1], i, sound * gain * np.sqrt(0.5 + pan / 2))


def hall(track, seconds=2.6, wet=0.3, dark=3500):
    """A large room, calculated in a circle as well."""
    n = track.shape[1]
    out = []
    for channel in track:
        tail = np.zeros(n)
        m = min(n, int(seconds * 2.2 * RATE))
        tail[:m] = noise(m, 120, dark) * np.exp(-np.arange(m) / RATE * 6.9 / seconds)
        tail /= np.sqrt(np.sum(tail ** 2))
        out.append(channel + wet * np.fft.irfft(np.fft.rfft(channel) * np.fft.rfft(tail), n))
    return np.array(out)


def low(signal, cut):
    f = np.fft.rfftfreq(signal.shape[-1], 1 / RATE)
    return np.fft.irfft(np.fft.rfft(signal) / (1 + (f / cut) ** 4), signal.shape[-1])


def save(folder, name, signal, peak=0.85):
    signal = np.atleast_2d(signal)
    signal = signal / np.max(np.abs(signal)) * peak
    os.makedirs(folder, exist_ok=True)
    with wave.open(f'{folder}/{name}.wav', 'wb') as w:
        w.setnchannels(signal.shape[0]); w.setsampwidth(2); w.setframerate(RATE)
        w.writeframes((signal.T * 32767).astype('<i2').tobytes())
    print(f'{name}: {signal.shape[1] / RATE:.1f} s, rms {20 * np.log10(np.sqrt(np.mean(signal ** 2))):.1f} dB')


# ---- Music ----

def menu_music():
    bar = 4 * 60 / 80  # 80 beats a minute.
    chords = [('D2', 'A3', 'D4', 'F4', 'E4'), ('Bb1', 'F3', 'D4', 'F4', 'A4'), ('G1', 'G3', 'D4', 'Bb3', 'A4'), ('A1', 'E3', 'C4', 'E4', 'G4')]
    track = np.zeros((2, int(bar * 16 * RATE)))
    for i in range(8):  # Each chord lasts two bars, twice round.
        c, at, long = chords[i % 4], i * bar * 2, bar * 2 + 2.2
        for j, n in enumerate(c[1:]):
            for side in (-1, 1):
                pad = voice(note(n), long, 2.0 - 0.25 * (i >= 4), 14, side * 0.0022, 1.3) * shape(int(long * RATE), 1.8, 2.4)
                add(track, pad, at, 0.10, side * (0.35 + 0.12 * j))
        bass = voice(note(c[0]), long, 1.9, 9) * shape(int(long * RATE), 0.5, 2.0)
        add(track, bass, at, 0.34)
        # A sparse line of glassy notes; the second time round it says more.
        line = [0, 3, 6, 9, 11, 14] if i >= 4 else [0, 6, 11]
        for k, step in enumerate(line):
            f = note(c[1 + (k * 2 + i) % 4]) * 2
            x = t(2.4)
            bell = (np.sin(2 * np.pi * f * x + 1.4 * np.sin(2 * np.pi * f * 2.005 * x) * np.exp(-x * 5)) * np.exp(-x * 2.6)) * shape(len(x), 0.004, 0.3)
            for echo in range(4):
                add(track, bell, at + (step / 2 + echo * 0.75) * bar / 4, 0.085 * 0.52 ** echo, (-1) ** (k + echo) * 0.55)
        if i >= 4:
            for beat in range(4):  # A pulse far below.
                x = t(0.7)
                add(track, np.sin(2 * np.pi * (46 * x + 9 * (1 - np.exp(-x * 22)))) * np.exp(-x * 6), at + beat * bar / 2, 0.42)
    return low(hall(track, 3.6, 0.42), 7000)


def fight_music():
    beat = 60 / 124
    bars = 24
    track = np.zeros((2, int(beat * 4 * bars * RATE)))
    drums = np.zeros_like(track)
    roots = ['D1', 'D1', 'F1', 'C1', 'D1', 'D1', 'Bb1', 'A1']
    x = t(0.42)
    kick = (np.sin(2 * np.pi * (44 * x + 11 * (1 - np.exp(-x * 34)))) * np.exp(-x * 8.5)) + 0.18 * noise(len(x), 1500, 7000) * np.exp(-x * 220)
    x = t(0.5)
    hit = noise(len(x), 500, 6500) * np.exp(-x * 17) + 0.7 * np.sin(2 * np.pi * 178 * x) * np.exp(-x * 20)
    plate = sum(np.sin(2 * np.pi * f * t(1.1) + k) * np.exp(-t(1.1) * (4 + k)) for k, f in enumerate((311, 523, 867, 1290, 1811)))  # Struck steel.
    hat = noise(int(0.07 * RATE), 6000, 14000) * np.exp(-t(0.07) * 70)[:int(0.07 * RATE)]
    for b in range(bars):
        at, root, part = b * beat * 4, note(roots[b % 8]), b // 8
        for step in range(16):
            when = at + step * beat / 4
            accent = 1.0 if step in (0, 3, 6, 10, 12) else 0.55
            bass = voice(root * 2 * (1.5 if step in (10, 11) and b % 2 else 1), beat / 4 + 0.05, 1.05 + 0.45 * (0.5 + 0.5 * np.cos(2 * np.pi * (b * 16 + step) / 128)), 22)
            add(track, bass * shape(len(bass), 0.004, 0.09), when, 0.20 * accent)
            if part != 1 or step % 4 == 2: add(drums, hat, when, 0.10 * (1.0 if step % 4 == 2 else 0.5), 0.3 * (-1) ** step)
        for s in ((0, 6, 8) if part != 1 else (0, 8)): add(drums, kick, at + s * beat / 4, 0.95)
        for s in (4, 12): add(drums, hit, at + s * beat / 4, 0.42)
        if b % 2: add(drums, plate, at + 14 * beat / 4, 0.055, -0.5)
        if b % 8 == 7:
            for s in range(8): add(drums, hit, at + (8 + s) * beat / 4, 0.12 + 0.035 * s, 0.1)
        if b % 2 == 0:
            long = beat * 8 + 0.6
            for j, ratio in enumerate((4, 6, 9.514 if b % 8 == 6 else 9.0)):
                for side in (-1, 1): add(track, voice(root * ratio, long, 1.7, 12, side * 0.003, 2) * shape(int(long * RATE), 0.7, 0.9), at, 0.05 + 0.02 * (part == 2), side * 0.6)
        if part == 2:
            tune = ['D4', 'F4', 'E4', 'C4', 'D4', 'A4', 'G4', 'E4'][b % 8]
            lead = voice(note(tune), beat * 3, 1.25, 16, 0.001, 1) * shape(int(beat * 3 * RATE), 0.05, 0.8)
            add(track, lead, at, 0.085, 0.2)
    return hall(track, 1.8, 0.22, 4500) + hall(drums, 0.9, 0.12, 5000)


# ---- Ambience ----

def city():
    n = int(36 * RATE)
    out = np.zeros((2, n))
    for c in range(2):
        out[c] += noise(n, 60, 420, -0.6) * swell(n, 5, 0.35, 1, c) * 0.75           # Wind between the towers.
        out[c] += noise(n, 700, 2600, -0.4) * swell(n, 7, 0.0, 1, c * 2) ** 2 * 0.10   # Its whistle round an edge.
        out[c] += noise(n, 25, 110, -0.5) * 0.8                                         # Distant traffic.
    for at, pan, long in ((4, -0.7, 9), (19, 0.6, 11)):                                  # A craft passes high above.
        m = int(long * RATE)
        x = np.linspace(-1, 1, m)
        body = noise(m, 90, 700, -0.5) + 0.3 * np.sin(2 * np.pi * np.cumsum(84 - 9 * np.tanh(x * 3)) / RATE)
        add(out, body * np.exp(-(x * 2.2) ** 2), at, 0.45, pan)
    for at, f, pan in ((12.5, 73.4, 0.5), (29, 65.4, -0.6)):                              # A far-off signal horn.
        add(out, low(voice(f, 3.2, 1.3, 14), 500) * shape(int(3.2 * RATE), 0.5, 1.4), at, 0.10, pan)
    return hall(out, 3.5, 0.3, 2500)


def foundry():
    n = int(30 * RATE)
    x = np.arange(n) / RATE
    out = np.zeros((2, n))
    hum = sum(np.sin(2 * np.pi * 50 * k * x + k) / k ** 1.5 for k in (1, 2, 3, 4, 6))
    for c in range(2):
        out[c] += hum * 0.10 * swell(n, 3, 0.7, 1) + noise(n, 40, 260, -0.4) * 0.75 * swell(n, 6, 0.6, 1, c) + noise(n, 300, 1500, -0.5) * 0.14 * swell(n, 11, 0.3, 1, c * 2)
    for at, pan, f, g in ((3.2, -0.8, 190, 1), (9.6, 0.7, 143, .7), (10.1, 0.7, 151, .5), (17.4, -0.4, 231, .6), (24.8, 0.5, 120, 1)):  # Steel settling somewhere in the hall.
        y = t(2.5)
        add(out, sum(np.sin(2 * np.pi * f * r * y + r) * np.exp(-y * (2.2 + r)) / r for r in (1, 2.32, 4.25, 6.63)), at, 0.12 * g, pan)
    for at, pan in ((6.3, 0.8), (21.0, -0.8)):                                              # A valve lets off steam.
        m = int(1.9 * RATE)
        add(out, noise(m, 2500, 9000) * shape(m, 0.06, 1.5), at, 0.07, pan)
    return hall(out, 3.0, 0.45, 3000)


# ---- Short sounds ----

def tone(f, seconds, rate, bend=0.0):
    x = t(seconds)
    return np.sin(2 * np.pi * (f * x + bend * (1 - np.exp(-x * 30)) / 30)) * np.exp(-x * rate) * shape(len(x), 0.001, min(0.02, seconds / 3))


def click(seconds, a, b, rate): return noise(int(seconds * RATE), a, b) * decay(seconds, rate) * shape(int(seconds * RATE), 0.0006, 0.01)


def mix(seconds, *parts):
    out = np.zeros(int(seconds * RATE))
    for at, gain, sound in parts:
        i = int(at * RATE)
        m = min(len(sound), len(out) - i)
        out[i:i + m] += sound[:m] * gain
    return out


def room(signal, seconds, wet, dark=5000):
    """Adds a tail to a sound that does not loop."""
    padded = np.concatenate([signal, np.zeros(int(seconds * RATE))])
    return hall(np.array([padded]), seconds, wet, dark)[0] * shape(len(padded), 0.0005, 0.1)


def sting(chords, step, bright, last):
    total = step * len(chords) + last
    track = np.zeros((2, int((total + 0.2) * RATE)))
    for i, chord in enumerate(chords):
        long = last + step if i == len(chords) - 1 else step * 1.25
        for j, n in enumerate(chord):
            for side in (-1, 1):
                add(track, voice(note(n), long, bright, 18, side * 0.002) * shape(int(long * RATE), 0.03, long * 0.6), i * step, 0.16, side * 0.4)
        x = t(1.2)
        add(track, np.sin(2 * np.pi * (50 * x + 9 * (1 - np.exp(-x * 25)))) * np.exp(-x * 4), i * step, 0.75)
    track = hall(track, 2.2, 0.35)
    return track * shape(track.shape[1], 0.001, 0.6)


def main(root):
    save(root + '/Music', 'Menu', menu_music(), 0.7)
    save(root + '/Music', 'Fight', fight_music(), 0.8)
    save(root + '/Music', 'Victory', sting([('D2', 'D4', 'F#4', 'A4'), ('G2', 'D4', 'G4', 'B4'), ('A2', 'E4', 'A4', 'C#5'), ('D2', 'D4', 'F#4', 'A4', 'D5')], 0.42, 1.35, 3.0))
    save(root + '/Music', 'Defeat', sting([('D2', 'A3', 'D4', 'F4'), ('C2', 'G3', 'C4', 'Eb4'), ('Bb1', 'F3', 'Bb3', 'D4')], 0.75, 1.8, 2.6))
    save(root + '/Ambience', 'City', city(), 0.6)
    save(root + '/Ambience', 'Foundry', foundry(), 0.6)
    ui = root + '/Interface'
    save(ui, 'Hover', mix(0.05, (0, 1, tone(1900, 0.04, 130)), (0, 0.25, click(0.015, 3000, 9000, 300))), 0.28)
    save(ui, 'Click', mix(0.16, (0, 0.7, click(0.03, 1200, 7000, 160)), (0, 1, tone(520, 0.12, 38, 500)), (0.035, 0.45, tone(1040, 0.1, 45))), 0.55)
    save(ui, 'Back', mix(0.18, (0, 0.5, click(0.03, 900, 5000, 160)), (0, 1, tone(460, 0.1, 40)), (0.05, 0.8, tone(330, 0.12, 34))), 0.5)
    save(ui, 'Equip', room(mix(0.45, (0, 1, click(0.05, 700, 5000, 90)), (0, 0.6, tone(210, 0.1, 40)), (0.13, 1.1, click(0.07, 400, 6000, 60)), (0.13, 0.8, tone(150, 0.16, 26)), (0.15, 0.25, tone(2350, 0.25, 18))), 0.4, 0.2), 0.7)
    save(ui, 'Buy', room(mix(0.6, (0, 0.8, tone(587, 0.3, 11)), (0.1, 0.8, tone(880, 0.35, 10)), (0.2, 0.9, tone(1175, 0.4, 8)), (0, 0.4, click(0.03, 2000, 8000, 150))), 0.7, 0.25), 0.55)
    rise = t(0.55)
    sweep = np.sin(2 * np.pi * (90 * rise + 260 * rise ** 2)) * (rise / 0.55) ** 2
    save(ui, 'Deploy', room(mix(1.4, (0, 0.35, sweep), (0, 0.25, noise(len(rise), 400, 5000) * (rise / 0.55) ** 3), (0.53, 1.2, tone(52, 0.8, 5, 420)), (0.53, 0.5, click(0.12, 500, 6000, 40))), 1.2, 0.3), 0.8)
    guns = root + '/Combat'
    save(guns, 'ShotSidearm', room(mix(0.25, (0, 1, click(0.09, 900, 9000, 60)), (0, 0.8, tone(310, 0.12, 36, 2600)), (0, 0.4, tone(120, 0.1, 40))), 0.35, 0.16), 0.8)
    save(guns, 'ShotBreacher', room(mix(0.5, (0, 1.2, click(0.28, 150, 4500, 17)), (0, 1.3, tone(62, 0.4, 11, 900)), (0, 0.5, click(0.04, 3000, 11000, 120)), (0.3, 0.25, click(0.05, 900, 5000, 90))), 0.9, 0.25), 0.95)
    save(guns, 'ShotLongshot', room(mix(0.5, (0, 1.3, click(0.1, 1200, 12000, 75)), (0, 1.1, tone(88, 0.35, 12, 2400)), (0, 0.5, tone(700, 0.2, 24, 6000))), 1.5, 0.32), 0.95)
    save(guns, 'Switch', mix(0.3, (0, 0.8, click(0.05, 600, 5000, 90)), (0.11, 1, click(0.06, 500, 6000, 70)), (0.11, 0.6, tone(190, 0.1, 36))), 0.6)
    reality(guns)


def reality(guns):
    """Lock, combo, scan and boss sounds of Reality Combat."""
    buzz = voice(190, 0.11, 0.7, 30, 0.01) * decay(0.11, 30) * shape(int(0.11 * RATE), 0.001, 0.02)
    save(guns, 'ShotArc', mix(0.2, (0, 0.9, buzz / np.abs(buzz).max()), (0, 0.7, click(0.05, 2500, 11000, 90)), (0, 0.5, tone(900, 0.08, 50, 9000))), 0.7)
    save(guns, 'Lock', mix(0.2, (0, 0.8, tone(1180, 0.06, 45)), (0.07, 1, tone(1570, 0.11, 32))), 0.5)
    save(guns, 'Critical', room(mix(0.4, (0, 0.8, click(0.05, 2500, 10000, 110)), (0, 1, tone(1320, 0.3, 15)), (0.02, 0.6, tone(1980, 0.3, 18)), (0, 0.6, tone(140, 0.12, 30, 1500))), 0.4, 0.15), 0.75)
    save(guns, 'Combo', room(mix(0.5, (0, 0.8, tone(660, 0.16, 18)), (0.08, 0.9, tone(880, 0.18, 16)), (0.16, 1, tone(1320, 0.32, 10))), 0.5, 0.2), 0.65)
    save(guns, 'ScanPulse', room(mix(0.35, (0, 1, tone(980, 0.2, 20)), (0, 0.25, click(0.03, 3000, 9000, 150))), 0.6, 0.3), 0.45)
    save(guns, 'ScanComplete', room(mix(0.9, (0, 0.8, tone(523, 0.4, 8)), (0.12, 0.8, tone(784, 0.4, 8)), (0.24, 1, tone(1046, 0.6, 5)), (0.24, 0.4, tone(261, 0.6, 5))), 0.9, 0.3), 0.6)
    save(guns, 'BossPhase', room(mix(1.5, (0, 1, tone(58, 1.2, 3, 300)), (0, 0.5, click(0.3, 120, 2500, 14)), (0.05, 0.5, tone(147, 1.0, 3.2)), (0.05, 0.4, tone(208, 1.0, 3.4)), (0.5, 0.4, tone(139, 0.8, 4))), 1.3, 0.35), 0.9)


if __name__ == '__main__':
    main(sys.argv[1])
