"""Synthesises the non-recorded sounds of Earwitness (plain Python, no libraries).

Output: WAV, 48 kHz, 16-bit, peak -1 dB. Mono for world sounds, stereo for beds.
Usage:  python Tools/generate_sounds.py            creates only missing files
        python Tools/generate_sounds.py --force    overwrites every sound in the JOBS list below
"""
import math, os, random, struct, sys, wave
from array import array

SR = 48000
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "Audio")
FORCE = "--force" in sys.argv
TAU = 2 * math.pi


def buf(sec):
    return [0.0] * int(sec * SR)


def lowpass(x, fc):
    a = 1 - math.exp(-TAU * fc / SR)
    y, out = 0.0, []
    for v in x:
        y += a * (v - y)
        out.append(y)
    return out


def highpass(x, fc):
    return [v - l for v, l in zip(x, lowpass(x, fc))]


def noise(n, r):
    return [r.uniform(-1, 1) for _ in range(n)]


def modes(out, at, partials, amp=1.0):
    """Adds decaying sines (freq, level, decay seconds) at time `at`."""
    s = int(at * SR)
    for f, a, d in partials:
        n = min(int(d * 7 * SR), len(out) - s)
        w, k = TAU * f / SR, 1.0 / (d * SR)
        for i in range(n):
            out[s + i] += amp * a * math.sin(w * i) * math.exp(-i * k)


def burst(out, at, sec, amp, r, lp=20000, hp=20):
    """Adds a short filtered noise hit."""
    s = int(at * SR)
    n = min(int(sec * 6 * SR), len(out) - s)
    x = highpass(lowpass(noise(n, r), lp), hp)
    for i in range(n):
        out[s + i] += amp * x[i] * math.exp(-i / (sec * SR))


def tail(x, sec=0.02):
    n = min(len(x), int(sec * SR))
    for i in range(n):
        x[-1 - i] *= i / n
    return x


def seamless(x, n):
    """Equal-power crossfade of the surplus into the head, so the loop has no seam."""
    k = len(x) - n
    out = x[:n]
    for i in range(k):
        t = i / k * math.pi / 2
        out[i] = x[i] * math.sin(t) + x[n + i] * math.cos(t)
    return out


def save(folder, name, *chans):
    path = os.path.join(ROOT, folder, name + ".wav")
    if os.path.exists(path) and not FORCE:
        print("keep ", name)
        return
    means = [sum(c) / len(c) for c in chans]
    chans = [[v - m for v in c] for c, m in zip(chans, means)] if "loop" in name else chans
    g = 0.891 / max(max(abs(v) for v in c) for c in chans)
    data = array("h", (int(v * g * 32767) for frame in zip(*chans) for v in frame))
    with wave.open(path, "wb") as w:
        w.setnchannels(len(chans)); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes(data.tobytes())
    print("write", name, "%.2fs" % (len(chans[0]) / SR))


# ---------- Foley ----------


def resonate(x, f, q):
    """Band-pass resonator: gives noise the body of a wooden box."""
    w = TAU * f / SR
    al = math.sin(w) / (2 * q)
    b, a1, a2, a0 = al, -2 * math.cos(w), 1 - al, 1 + al
    x1 = x2 = y1 = y2 = 0.0
    out = []
    for v in x:
        y = (b * v - b * x2 - a1 * y1 - a2 * y2) / a0
        x2, x1, y2, y1 = x1, v, y1, y
        out.append(y)
    return out


def drawer():
    # Pulled open, contents rattle, pushed shut with a wooden bang
    r, o = random.Random(3), buf(1.9)

    def slide(at, sec, amp, push):
        n = int(sec * SR)
        src = noise(n, r)
        wood = [0.0] * n
        for f, q, g in ((150, 4, 1.6), (270, 5, 1.3), (430, 5, 1.0), (690, 4, .7), (1150, 3, .45), (2100, 2, .22)):
            for i, v in enumerate(resonate(src, f, q)):
                wood[i] += g * v
        wob = lowpass(lowpass(noise(n, r), 14), 14)
        m, p = max(map(abs, wob)), max(map(abs, wood))
        s = int(at * SR)
        for i in range(n):
            k = i / n
            speed = k ** 1.3 * min(1, (1 - k) * 25) if push else math.sin(math.pi * k ** .7)
            o[s + i] += amp * wood[i] / p * speed * (.75 + .25 * wob[i] / m)

    def knock(at, amp):
        modes(o, at, [(92, 1, .05), (165, .9, .04), (310, .6, .025), (560, .35, .015), (980, .2, .008)], amp)
        burst(o, at, .006, .35 * amp, r, 2500)

    def rattle(at, count, amp):  # cutlery and small things moving inside
        for j in range(count):
            f = r.uniform(1900, 3600)
            modes(o, at, [(f, .5, .02), (f * 1.52, .3, .014), (f * .31, .5, .012)], amp * .8 ** j)
            at += r.uniform(.025, .06)

    knock(0, .18)                 # hand on the handle
    slide(.03, .6, .5, False)
    knock(.6, .45)
    rattle(.61, 6, .2)
    slide(.98, .38, .6, True)
    knock(1.36, 1.0)
    rattle(1.38, 7, .2)
    return tail(o)


def footstep(seed):
    r, o = random.Random(10 + seed), buf(.32)
    f = r.uniform(75, 105)
    modes(o, 0, [(f, 1, .03), (f * 2.1, .5, .02)])
    burst(o, 0, .012, .7, r, r.uniform(900, 1600))
    burst(o, r.uniform(.07, .1), .018, .35, r, r.uniform(1500, 2600), 200)
    return tail(o)


def footstep_tile(seed):
    r, o = random.Random(110 + seed), buf(.35)
    f = r.uniform(1500, 2100)
    modes(o, 0, [(f, .5, .006), (f * 1.8, .3, .004), (r.uniform(170, 210), .8, .014)])
    burst(o, 0, .005, .9, r, 9000, 300)
    burst(o, r.uniform(.075, .1), .01, .4, r, 7000, 700)
    return tail(o)


def footstep_carpet(seed):
    r, o = random.Random(120 + seed), buf(.35)
    modes(o, 0, [(r.uniform(60, 80), 1, .025)])
    burst(o, 0, .03, 1.0, r, r.uniform(380, 520))
    burst(o, r.uniform(.08, .11), .035, .5, r, 700, 100)
    return tail(o)


def pan():
    r, o = random.Random(130), buf(1.8)
    modes(o, 0, [(412, 1, .3), (988, .7, .35), (1630, .6, .22), (2710, .45, .14), (4350, .3, .07)])
    burst(o, 0, .005, .7, r, 9000)
    return tail(o, .2)


def can(seed):
    r, o = random.Random(20 + seed), buf(.6)
    j = lambda f: f * r.uniform(.94, 1.06)
    modes(o, 0, [(j(870), 1, .05), (j(1460), .8, .07), (j(2350), .6, .05), (j(3900), .4, .03)])
    burst(o, 0, .006, .6, r)
    return tail(o)


# ---------- SFX ----------


def music_box():
    o = buf(3.4)
    for i, n in enumerate((76, 79, 83, 81, 79, 74, 76)):
        f = 440 * 2 ** ((n - 69) / 12) * 2
        modes(o, i * .3, [(f, 1, .3), (f * 2.98, .25, .08), (f * 5.6, .12, .03)], .8)
    return tail(o, .2)


def phone():
    o = buf(2.2)
    for ring in (0, .95):
        for k in range(14):
            f = 1480 if k % 2 else 1240
            modes(o, ring + k * .045, [(f, 1, .06), (f * 2.71, .4, .035), (f * 5.1, .15, .015)], .6)
    return tail(o, .1)


def tap_water():
    r, n = random.Random(140), int(1.9 * SR)
    x = lowpass(highpass(noise(n, r), 700), 6000)
    low = lowpass(noise(n, r), 350)
    o = [(a + 1.2 * b) * min(1, i / 1500) * min(1, (n - i) / 9000) for i, (a, b) in enumerate(zip(x, low))]
    for _ in range(90):
        modes(o, r.uniform(0, 1.6), [(r.uniform(500, 1700), 1, r.uniform(.006, .016))], r.uniform(.1, .35))
    return tail(o)


def fridge():
    r, n = random.Random(141), 4 * SR
    x = seamless(lowpass(noise(n + SR // 2, r), 400), n)
    return [1.2 * v + sum(a * math.sin(TAU * f * i / SR + f) for f, a in ((50, .5), (100, .4), (150, .15), (200, .12), (350, .04)))
            * (1 + .12 * math.sin(TAU * 2 * i / n)) for i, v in enumerate(x)]


def drip():
    r, o = random.Random(142), buf(5.0)
    for t in (0, 1.35, 2.5, 4.05):
        s, f, ph = int(t * SR), r.uniform(900, 1300), 0.0
        for i in range(int(.12 * SR)):
            ph += TAU * f * (1 + 6 * i / SR) / SR
            o[s + i] += math.sin(ph) * math.exp(-i / (.018 * SR)) * min(1, i / 40)
        modes(o, t + .012, [(f * 2.6, .25, .01)])
    return tail(o)


def tape_button():
    # One soft, low clunk. Two sharp clicks sounded like a camera shutter.
    r, o = random.Random(40), buf(.3)
    modes(o, 0, [(120, 1, .035), (240, .5, .02), (430, .2, .01)])
    burst(o, 0, .012, .25, r, 700)
    return tail(o)


def tape_hiss():
    r, n = random.Random(41), 4 * SR
    x = highpass(noise(n + SR // 2, r), 2500)
    c = lowpass([1.0 if r.random() < .0004 else 0.0 for _ in range(n + SR // 2)], 3000)
    y = seamless([a * .35 + b * 3 for a, b in zip(x, c)], n)
    return [v + .05 * math.sin(TAU * 50 * i / SR) for i, v in enumerate(y)]


def correct():
    o = buf(1.3)
    for t, f in ((0, 659.3), (.13, 987.8)):
        modes(o, t, [(f, 1, .22), (f * 2, .3, .12), (f * 3, .1, .06)])
    return tail(o, .1)


def wrong():
    o = buf(1.0)
    for i in range(len(o)):
        t = i / SR
        p = TAU * (118 * t - 22 * t * t)
        v = sum(math.sin(p * k) / k for k in (1, 2, 3, 5)) + .8 * sum(math.sin(p * 1.06 * k) / k for k in (1, 2, 3))
        o[i] = math.tanh(v) * min(1, t * 400) * math.exp(-t * 4)
    return tail(o, .05)


def heartbeat():
    r, o = random.Random(50), buf(1.0)
    for t, a in ((0, 1), (.28, .7)):
        modes(o, t, [(52, 1, .05), (88, .5, .03)], a)
        burst(o, t, .015, .25 * a, r, 300)
    return tail(o)


def door():
    r, o = random.Random(60), buf(2.3)
    modes(o, 0, [(700, 1, .012), (1900, .7, .008), (240, .8, .03)], .9)
    burst(o, 0, .006, .8, r, 6000)
    modes(o, .12, [(520, 1, .015), (1500, .5, .01)], .7)
    s, n, ph = int(.35 * SR), int(1.5 * SR), 0.0
    raw = [0.0] * n
    for i in range(n):  # stick-slip pulses = creak
        t = i / n
        ph += (38 + 45 * math.sin(math.pi * t) + 9 * math.sin(TAU * 3.3 * t)) / SR
        if ph >= 1:
            ph -= 1
            raw[i] = r.uniform(.6, 1)
    for f, g, d in ((620, 1, .004), (1180, .8, .003), (2050, .4, .002)):
        w, k = TAU * f / SR, math.exp(-1 / (d * SR))
        b1, b2, y1, y2 = 2 * k * math.cos(w), -k * k, 0.0, 0.0
        for i in range(n):
            y = raw[i] + b1 * y1 + b2 * y2
            y2, y1 = y1, y
            o[s + i] += .13 * g * y * math.sin(math.pi * i / n) ** .5
    modes(o, 1.9, [(85, 1, .05), (170, .5, .03)], .6)
    return tail(o)


def thunder():
    r, n = random.Random(70), int(5 * SR)
    lo = lowpass(lowpass(noise(n, r), 110), 200)
    mid = lowpass(noise(n, r), 700)
    wob = lowpass(noise(n, r), 3)
    m = max(map(abs, wob))
    o = []
    for i in range(n):
        t = i / SR
        roll = .45 + .55 * abs(wob[i]) / m
        o.append((lo[i] * 5 * roll * math.exp(-t * .7) + mid[i] * 1.6 * math.exp(-t * 5)) * min(1, t * 60))
    return tail(o, .6)


def bulb():
    r, o = random.Random(80), buf(.6)
    burst(o, 0, .003, .7, r, 7000)
    modes(o, 0, [(1100, .5, .006), (5600, .35, .08), (100, .4, .06)])
    return tail(o)


# ---------- Ambience and music ----------
def rain():
    r, n = random.Random(90), 10 * SR
    m = n + SR
    x = lowpass(highpass(noise(m, r), 500), 5000)
    d = [0.0] * m
    for _ in range(260):
        s, f, a = r.randrange(m - 2000), r.uniform(900, 3200), r.uniform(.05, .3)
        for i in range(1500):
            d[s + i] += a * math.sin(TAU * f * i / SR) * math.exp(-i / 200)
    return seamless([a * .5 + b for a, b in zip(x, d)], n)


def room_tone(seed):
    r, n = random.Random(seed), 12 * SR
    x = seamless(lowpass(lowpass(noise(n + SR, r), 260), 500), n)
    return [v * 3 + .10 * math.sin(TAU * 50 * i / SR) + .05 * math.sin(TAU * 100 * i / SR + seed)
            for i, v in enumerate(x)]


def tension(side):
    """Every oscillator and LFO completes whole cycles in 24 s, so the loop point is exact."""
    sec, n = 24, 24 * SR
    q = lambda f: round(f * sec) / sec
    voices = [(55, .9, 1), (82.4, .5, 2), (110.3, .4, 3), (164.8, .22, 2), (174.6, .2, 5), (233.1, .12, 3), (659.3, .035, 4)]
    o = [0.0] * n
    for j, (f, a, l) in enumerate(voices):
        w, lw, ph = TAU * q(f + side * .17) / SR, TAU * l / n, j * 1.3 + side * .8
        for i in range(n):
            o[i] += a * math.sin(w * i + ph) * (.55 + .45 * math.sin(lw * i + ph))
    return o


# ---------- UI ----------
def hover():
    o = buf(.09)
    modes(o, 0, [(1400, 1, .012)])
    return tail(o)


def click():
    r, o = random.Random(95), buf(.15)
    modes(o, 0, [(720, 1, .015), (1440, .4, .008)])
    burst(o, 0, .002, .5, r, 8000)
    return tail(o)


def melody(notes, step, dec):
    o = buf(len(notes) * step + dec * 5)
    for i, n in enumerate(notes):
        f = 440 * 2 ** ((n - 69) / 12)
        modes(o, i * step, [(f, 1, dec), (f * 2, .35, dec * .6), (f * 3, .12, dec * .3)], .7)
    return tail(o, .2)


JOBS = [
    ("Foley", "foley_drawer_open_01", drawer),
    *[("Foley", "foley_footstep_wood_%02d" % (i + 1), (lambda i=i: footstep(i))) for i in range(4)],
    *[("Foley", "foley_footstep_tile_%02d" % (i + 1), (lambda i=i: footstep_tile(i))) for i in range(4)],
    *[("Foley", "foley_footstep_carpet_%02d" % (i + 1), (lambda i=i: footstep_carpet(i))) for i in range(4)],
    ("Foley", "foley_pan_hit_01", pan),
    ("SFX", "sfx_phone_ring_01", phone), ("SFX", "sfx_tap_water_01", tap_water),
    ("SFX", "sfx_tap_drip_loop_01", drip), ("Ambience", "amb_fridge_hum_loop_01", fridge),
    *[("Foley", "foley_can_hit_%02d" % (i + 1), (lambda i=i: can(i))) for i in range(3)],
    ("SFX", "sfx_musicbox_play_01", music_box),
    ("SFX", "sfx_tape_button_01", tape_button), ("SFX", "sfx_tape_hiss_loop_01", tape_hiss),
    ("SFX", "sfx_guess_correct_01", correct), ("SFX", "sfx_guess_wrong_01", wrong),
    ("SFX", "sfx_heartbeat_loop_01", heartbeat), ("SFX", "sfx_door_open_01", door),
    ("SFX", "sfx_thunder_strike_01", thunder), ("SFX", "sfx_bulb_on_01", bulb),
    ("Ambience", "amb_rain_window_loop_01", rain),
    ("Ambience", "amb_room_tone_loop_01", lambda: (room_tone(1), room_tone(2))),
    ("Music", "mus_tension_loop_01", lambda: (tension(0), tension(1))),
    ("UI", "ui_button_hover_01", hover), ("UI", "ui_button_click_01", click),
    ("UI", "ui_game_win_01", lambda: melody((64, 68, 71, 76, 80), .14, .35)),
    ("UI", "ui_game_lose_01", lambda: melody((57, 56, 52, 45), .3, .45)),
]

for folder, name, fn in JOBS:
    result = fn()
    save(folder, name, *(result if isinstance(result, tuple) else (result,)))
