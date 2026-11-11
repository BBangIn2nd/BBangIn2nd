# 17차: 배경 음악(BGM) 4곡을 코드로 합성합니다. 외부 음원 없음(라이선스 걱정 없음).
# - day     : 낮 숲 왈츠(F장조 3/4, 92bpm). 하프 반주 + 칼림바 선율 + 옅은 패드. 타이틀 화면도 이 곡.
# - prep    : 오후 준비(C장조 4/4, 70bpm). 부드러운 일렉 피아노 + 오르골 선율.
# - service : 밤 영업(D단조 스윙 4/4, 100bpm). 일렉 피아노 컴핑 + 워킹 베이스 + 브러시 + 비브라폰.
# - night   : 해가 진 숲(A단조, 60bpm). 낮은 패드와 드문드문 하프 · 먼 종소리. 가장 작게.
# "튀지 않게": 날카로운 고음 · 북 · 큰 음량 변화 없이, 밝기를 눌러(저역 통과) 배경에 깔리게 만들어요.
# 반복 이음새가 없도록 곡 끝에서 울리는 꼬리(잔향 포함)를 곡 앞에 겹쳐 넣습니다(원형 합성).
# 사용: python3 ClaudeTools/music17.py [출력 폴더]  → day.ogg · prep.ogg · service.ogg · night.ogg (+ .meta)
import hashlib, os, subprocess, sys
import numpy as np
from scipy.signal import lfilter, butter, sosfilt

SR = 44100
OUT = sys.argv[1] if len(sys.argv) > 1 else "/home/claude/work/Assets/Resources/Bbang/Music"


def hz(m):
    return 440.0 * 2 ** ((m - 69) / 12.0)


NOTE = {"C": 0, "C#": 1, "Db": 1, "D": 2, "D#": 3, "Eb": 3, "E": 4, "F": 5, "F#": 6, "Gb": 6, "G": 7, "G#": 8, "Ab": 8,
        "A": 9, "A#": 10, "Bb": 10, "B": 11}


def m(name):
    """'A4' → 69, 'Bb3' → 58"""
    p, o = (name[:2], name[2:]) if len(name) > 2 and name[1] in "#b" else (name[:1], name[1:])
    return 12 * (int(o) + 1) + NOTE[p]


# ── 악기 ────────────────────────────────────────────────────────────
def env_ar(n, attack, release_at, release):
    t = np.arange(n) / SR
    e = np.clip(t / max(attack, 1e-4), 0, 1)
    rel = np.clip(1 - (t - release_at) / max(release, 1e-4), 0, 1)
    return e * np.where(t > release_at, rel, 1.0)


def harp(f, dur, vel, rng):
    """부드럽게 뜯는 줄(하프 · 나일론 기타 사이). 높은 배음일수록 빨리 사라져요."""
    ring = min(4.5, 1.2 + 2.2 * (220 / f) ** 0.35)
    n = int(SR * (ring + .05))
    t = np.arange(n) / SR
    y = np.zeros(n)
    base_tau = .45 * (220 / f) ** .3 + .25
    for k in range(1, 11):
        fk = k * f * np.sqrt(1 + .00012 * k * k)
        if fk > 6000:
            break
        a = abs(np.sin(np.pi * k * .19)) / k ** 1.25
        if fk > 2200:
            a *= (2200 / fk) ** 1.5
        tau = base_tau / (1 + .55 * (k - 1))
        y += a * np.sin(2 * np.pi * fk * t + rng.uniform(0, 6.28)) * np.exp(-t / tau)
    y *= np.clip(t / .004, 0, 1)
    fade = np.clip((ring - t) / .4, 0, 1)
    return y * fade * vel * .5


def kalimba(f, dur, vel, rng):
    """칼림바(엄지 피아노): 둥근 기음 + 살짝 어긋난 높은 배음이 금방 사라짐."""
    n = int(SR * 2.4)
    t = np.arange(n) / SR
    y = np.sin(2 * np.pi * f * t) * np.exp(-t / .75)
    y += .16 * np.sin(2 * np.pi * f * 2.0 * t) * np.exp(-t / .35)
    y += .06 * np.sin(2 * np.pi * f * 5.4 * t) * np.exp(-t / .06)
    y *= np.clip(t / .003, 0, 1) * np.clip((2.4 - t) / .3, 0, 1)
    return y * vel * .42


def epiano(f, dur, vel, rng):
    """둥근 일렉 피아노(FM): 치는 순간만 살짝 밝았다가 금방 부드러워져요."""
    tail = .35
    n = int(SR * (dur + tail))
    t = np.arange(n) / SR
    idx = (.9 + .9 * vel) * np.exp(-t / .35)
    y = np.sin(2 * np.pi * f * t + idx * np.sin(2 * np.pi * f * t))
    y += .05 * vel * np.sin(2 * np.pi * f * 7.0 * t) * np.exp(-t / .03)  # 아주 옅은 쇳소리
    amp = np.exp(-t / (1.8 * (262 / f) ** .25)) * env_ar(n, .006, dur, tail)
    return y * amp * vel * .30


def vibes(f, dur, vel, rng):
    """비브라폰: 맑은 기음 + 4배 배음, 천천히 떨림(트레몰로)."""
    ring = max(dur + .3, 1.2)
    n = int(SR * (ring + .2))
    t = np.arange(n) / SR
    y = np.sin(2 * np.pi * f * t) + .14 * np.sin(2 * np.pi * f * 4.0 * t) * np.exp(-t / .12)
    trem = 1 - .22 * (.5 + .5 * np.sin(2 * np.pi * 4.6 * t))
    amp = np.exp(-t / 1.6) * env_ar(n, .004, ring, .2)
    return y * trem * amp * vel * .30


def musicbox(f, dur, vel, rng):
    """오르골: 맑고 작은 종소리. 높은 쇳소리는 일부러 약하게."""
    n = int(SR * 2.6)
    t = np.arange(n) / SR
    y = np.sin(2 * np.pi * f * t) * np.exp(-t / 1.1)
    y += .22 * np.sin(2 * np.pi * f * 2.0 * t) * np.exp(-t / .4)
    y += .05 * np.sin(2 * np.pi * f * 5.1 * t) * np.exp(-t / .05)
    y *= np.clip(t / .002, 0, 1) * np.clip((2.6 - t) / .3, 0, 1)
    return y * vel * .30


def bell(f, dur, vel, rng):
    """먼 종소리(밤): 어긋난 배음이 천천히 사라짐."""
    n = int(SR * 5.0)
    t = np.arange(n) / SR
    y = np.zeros(n)
    for r, a, tau in ((1, 1, 2.6), (2.76, .35, 1.2), (5.4, .12, .5), (.5, .25, 3.0)):
        y += a * np.sin(2 * np.pi * f * r * t) * np.exp(-t / tau)
    y *= np.clip(t / .01, 0, 1) * np.clip((5.0 - t) / .5, 0, 1)
    return y * vel * .22


def bass(f, dur, vel, rng):
    """둥근 콘트라베이스: 기음 위주, 손가락으로 튕긴 듯 시작."""
    n = int(SR * (dur + .12))
    t = np.arange(n) / SR
    y = np.sin(2 * np.pi * f * t) + .32 * np.sin(2 * np.pi * 2 * f * t) * np.exp(-t / .25) + .1 * np.sin(2 * np.pi * 3 * f * t) * np.exp(-t / .12)
    amp = np.exp(-t / .9) * env_ar(n, .012, dur, .12)
    return y * amp * vel * .55


def pad(freqs, dur, vel, rng, attack=1.2, release=1.6, bright=1.0):
    """옅은 현악 패드: 세 줄을 살짝 어긋나게 겹친 부드러운 톱니파(배음을 많이 깎음)."""
    n = int(SR * (dur + release))
    t = np.arange(n) / SR
    left = np.zeros(n)
    right = np.zeros(n)
    for f in freqs:
        for cents, side in ((-7, 0), (0, .5), (6, 1)):
            ff = f * 2 ** (cents / 1200)
            ph = rng.uniform(0, 6.28)
            v = np.zeros(n)
            for k in range(1, 9):
                if k * ff > 3000 * bright:
                    break
                v += np.sin(2 * np.pi * k * ff * t + ph * k) / k ** 1.9
            left += v * (1 - side)
            right += v * side
    e = np.clip(t / attack, 0, 1) ** 1.5 * np.where(t > dur, np.clip(1 - (t - dur) / release, 0, 1), 1)
    lfo = 1 + .08 * np.sin(2 * np.pi * .23 * t + rng.uniform(0, 6))
    k = vel * .10 / max(1, len(freqs)) ** .5
    return np.stack([left * e * lfo * k, right * e * lfo * k])


def brush(kind, vel, rng):
    """브러시: 'tap'(2 · 4박 툭) · 'tick'(살짝 스침)."""
    length = .09 if kind == "tap" else .05
    n = int(SR * length)
    t = np.arange(n) / SR
    noise = rng.standard_normal(n)
    sos = butter(2, [1500, 6500] if kind == "tap" else [3000, 8000], btype="band", fs=SR, output="sos")
    y = sosfilt(sos, noise) * np.exp(-t / (.03 if kind == "tap" else .012))
    return y * vel * (.11 if kind == "tap" else .05)


# ── 곡 버퍼 ─────────────────────────────────────────────────────────
class Track:
    def __init__(self, seconds, seed):
        self.total = int(round(seconds * SR))
        self.buf = np.zeros((2, self.total + SR * 8))
        self.rng = np.random.default_rng(seed)

    def add(self, at, y, pan=0.0, gain=1.0):
        """at: 초. y: 모노(1차원) 또는 스테레오(2 x n). pan -1 ~ 1."""
        i = int(round(at * SR))
        if i < 0:
            i += self.total
        if y.ndim == 1:
            a = (pan + 1) * np.pi / 4
            y = np.stack([y * np.cos(a), y * np.sin(a)])
        n = min(y.shape[1], self.buf.shape[1] - i)
        self.buf[:, i:i + n] += y[:, :n] * gain

    def note(self, inst, at, midi, dur, vel, pan=0.0, jitter=.006):
        at = at + self.rng.uniform(-jitter, jitter)
        vel = vel * self.rng.uniform(.9, 1.06)
        self.add(at, inst(hz(midi), dur, vel, self.rng), pan)

    def render(self, wet=.22, rt60=1.8, lowpass=8000, rms_db=-21.0):
        # 원형으로 접기: 끝에서 울리던 소리가 처음으로 이어지게.
        dry = self.buf[:, :self.total].copy()
        rest = self.buf[:, self.total:]
        k = 0
        while k < rest.shape[1]:
            n = min(self.total, rest.shape[1] - k)
            dry[:, :n] += rest[:, k:k + n]
            k += n
        # 잔향(원형 합성곱이라 잔향 꼬리도 이음새 없이 처음으로)
        ir_len = int(SR * rt60 * 1.1)
        t = np.arange(ir_len) / SR
        tau = rt60 / 6.91
        out = np.zeros_like(dry)
        for ch in range(2):
            noise = self.rng.standard_normal(ir_len)
            b, a = butter(1, 3200, fs=SR)
            ir = lfilter(b, a, noise) * np.exp(-t / tau)
            pre = int(SR * .022)
            ir = np.concatenate([np.zeros(pre), ir])[:ir_len]
            ir /= np.sqrt(np.sum(ir ** 2))
            spec = np.fft.rfft(dry[ch], self.total) * np.fft.rfft(ir, self.total)
            rev = np.fft.irfft(spec, self.total)
            out[ch] = dry[ch] + rev * wet * 1.6
        # 저역 잡음 걷기 · 밝기 누르기(원형 필터라 처음 몇 ms 이음새가 생기지 않게 두 바퀴 돌려 뒤 바퀴만 씀)
        sos_hp = butter(2, 35, btype="high", fs=SR, output="sos")
        sos_lp = butter(2, lowpass, fs=SR, output="sos")
        twice = np.concatenate([out, out], axis=1)
        twice = sosfilt(sos_lp, sosfilt(sos_hp, twice, axis=1), axis=1)
        out = twice[:, self.total:]
        # 크기 맞추기 + 부드러운 제한
        rms = np.sqrt(np.mean(out ** 2))
        out *= 10 ** (rms_db / 20) / max(rms, 1e-9)
        out = np.tanh(out * 1.2) / 1.2
        return out


# ── 화성 도우미 ─────────────────────────────────────────────────────
CHORDS = {  # 근음에서의 반음 간격
    "": (0, 4, 7), "m": (0, 3, 7), "maj7": (0, 4, 7, 11), "m7": (0, 3, 7, 10), "7": (0, 4, 7, 10),
    "m7b5": (0, 3, 6, 10), "sus4": (0, 5, 7), "7sus4": (0, 5, 7, 10), "m9": (0, 3, 7, 10, 14), "maj9": (0, 4, 7, 11, 14),
    "add9": (0, 4, 7, 14), "madd9": (0, 3, 7, 14), "7b9": (0, 4, 7, 10, 13),
}


def chord(sym):
    """'Dm7' → (근음 반음 0~11, 간격들). 'C/E'처럼 베이스 지정 가능."""
    bass_note = None
    if "/" in sym:
        sym, bass_note = sym.split("/")
    root = sym[:2] if len(sym) > 1 and sym[1] in "#b" else sym[:1]
    q = sym[len(root):]
    r = NOTE[root]
    return r, CHORDS[q], (NOTE[bass_note] if bass_note else r)


def tones_in(r, iv, lo, hi):
    pcs = {(r + i) % 12 for i in iv}
    return [n for n in range(lo, hi + 1) if n % 12 in pcs]


# ── 1. 낮 숲 왈츠 ───────────────────────────────────────────────────
def make_day():
    bpm, beats = 92, 3
    beat = 60 / bpm
    bar = beat * beats
    intro = ["F", "Dm", "Bb", "C"]
    A = ["F", "C/E", "Dm", "Bb", "F", "C", "Bb", "C"]
    B = ["Dm", "Am", "Bb", "F", "Gm", "C", "F", "C"]
    form = [("intro", intro), ("A", A), ("B", B), ("A2", A), ("B2", B)]
    bars = sum(len(c) for _, c in form)
    tr = Track(bars * bar, 17)
    melA = [[("A4", 2), ("C5", 1)], [("G4", 2), ("E4", 1)], [("F4", 2), ("A4", 1)], [("D5", 3)],
            [("C5", 2), ("A4", 1)], [("G4", 2), ("C5", 1)], [("Bb4", 2), ("A4", 1)], [("G4", 3)]]
    melA2 = [[("A4", 2), ("C5", 1)], [("G4", 2), ("E4", 1)], [("F4", 2), ("A4", 1)], [("D5", 2), ("C5", 1)],
             [("C5", 2), ("A4", 1)], [("G4", 2), ("C5", 1)], [("Bb4", 2), ("A4", 1)], [("G4", 2), ("A4", 1)]]
    melB = [[("D5", 2), ("C5", 1)], [("A4", 2), ("C5", 1)], [("D5", 1), ("C5", 1), ("Bb4", 1)], [("A4", 3)],
            [("Bb4", 2), ("D5", 1)], [("C5", 2), ("E5", 1)], [("F5", 2), ("C5", 1)], [("D5", 1), ("C5", 2)]]
    i = 0
    for name, prog in form:
        for j, sym in enumerate(prog):
            t0 = i * bar
            r, iv, b = chord(sym)
            low = [n for n in range(m("F2"), m("F3")) if n % 12 == b][0]
            tr.note(bass, t0, low, beat * 2.6, .55)
            mids = tones_in(r, iv, m("A3"), m("F4"))
            if name in ("intro", "A", "A2"):
                # 쿵 · 짝 · 짝: 1박 하프 저음, 2 · 3박 화음 두 음
                tr.note(harp, t0, low + 12, beat, .55, -.15)
                for k, beat_i in enumerate((1, 2)):
                    pair = mids[-2:] if k == 0 else mids[-3:-1]
                    for n_ in pair:
                        tr.note(harp, t0 + beat_i * beat, n_, beat, .32, .25 if k else -.05, .004)
            else:
                # B: 여덟 음 굴림(오르내리는 펼침화음)
                arp = tones_in(r, iv, low, low + 19)[:5]  # 선율(칼림바)보다 한 옥타브 아래에서 굴려요
                seq = arp + arp[-2:0:-1]
                for k in range(6):
                    tr.note(harp, t0 + k * beat / 2, seq[k % len(seq)], beat, .34 if k else .48, -.3 + .12 * k, .005)
            if name != "intro":
                pad_notes = [hz(n) for n in tones_in(r, iv, m("F3"), m("E4"))[:3]]
                tr.add(t0, pad(pad_notes, bar * .96, .9 if name.startswith("B") else .7, tr.rng))
            # 선율
            mel = None
            if name == "A":
                mel = melA[j]
            elif name == "A2":
                mel = melA2[j]
            elif name == "B":
                mel = melB[j]
            elif name == "B2" and j % 2 == 0:
                top = max(tones_in(r, iv, m("C5"), m("A5")))
                mel = [(None, 0), ]
                tr.note(kalimba, t0 + beat, top, beat * 2, .32, .35)
            if mel and mel[0][0]:
                at = 0
                for nm, d in mel:
                    tr.note(kalimba, t0 + at * beat, m(nm), d * beat, .48 if name != "A2" else .42, .2)
                    at += d
            i += 1
    return tr.render(wet=.24, rt60=1.9, lowpass=7000, rms_db=-21.5), bars, bpm


# ── 2. 오후 준비 ────────────────────────────────────────────────────
def make_prep():
    bpm = 70
    beat = 60 / bpm
    bar = beat * 4
    A = [["Fmaj7"], ["Em7"], ["Dm7"], ["Cmaj7"], ["Fmaj7"], ["Em7"], ["Dm7", "G7sus4"], ["Cmaj7"]]
    B = [["Am7"], ["Dm7"], ["G7"], ["Cmaj7"], ["Fmaj7"], ["Bm7b5", "E7"], ["Am7"], ["Dm7", "G7"]]
    form = [("A0", A), ("A", A), ("B", B)]
    bars = sum(len(c) for _, c in form)
    tr = Track(bars * bar, 23)
    melA = [[(0, 1, "E5"), (1, 1, "G5"), (2, 2, "A5")], [(0, 1.5, "G5"), (1.5, .5, "E5"), (2, 2, "D5")],
            [(0, 1, "F5"), (1, 1, "E5"), (2, 1, "D5"), (3, 1, "C5")], [(0, 3, "E5")],
            [(0, 1, "A5"), (1, 1, "C6"), (2, 2, "B5")], [(0, 3, "G5")],
            [(0, 1, "F5"), (1, 1, "E5"), (2, 2, "D5")], [(0, 2, "E5"), (2, 2, "C5")]]
    melB = [[(0, 2, "C6"), (2, 1, "B5"), (3, 1, "A5")], [(0, 3, "F5"), (3, 1, "A5")],
            [(0, 2, "G5"), (2, 1, "F5"), (3, 1, "D5")], [(0, 4, "E5")],
            [(0, 2, "A5"), (2, 1, "G5"), (3, 1, "E5")], [(0, 2, "D5"), (2, 2, "B4")],
            [(0, 3, "C5"), (3, 1, "E5")], [(0, 2, "D5"), (2, 2, "B4")]]
    i = 0
    for name, prog in form:
        for j, syms in enumerate(prog):
            t0 = i * bar
            span = 4 / len(syms)
            for s_i, sym in enumerate(syms):
                ts = t0 + s_i * span * beat
                r, iv, b = chord(sym)
                low = [n for n in range(m("E2"), m("E3")) if n % 12 == b][0]
                tr.note(bass, ts, low, beat * (1.6 if span > 2 else 1.4), .5)
                if span > 2:
                    fifth = low + 7 if low + 7 <= m("D3") else low - 5
                    tr.note(bass, ts + 2 * beat, fifth, beat * 1.4, .38)
                voicing = tones_in(r, iv, m("G3"), m("E4"))[-4:]
                for k, n_ in enumerate(voicing):  # 살짝 굴려 치기
                    tr.note(epiano, ts + k * .018, n_, beat * (span - .6), .42, -.2 + .13 * k, .003)
                if span > 2:
                    for n_ in voicing[1:]:
                        tr.note(epiano, ts + 2.5 * beat, n_, beat * 1.2, .26, .1, .003)
            mel = melA[j] if name == "A" else melB[j] if name == "B" else None
            if mel:
                for at, d, nm in mel:
                    tr.note(musicbox, t0 + at * beat, m(nm) - 12 if m(nm) > m("A5") else m(nm), d * beat, .5, .25)
            elif j % 2 == 1:
                r, iv, _ = chord(syms[0])
                tr.note(musicbox, t0 + 2 * beat, max(tones_in(r, iv, m("C5"), m("G5"))), beat * 2, .3, .3)
            i += 1
    return tr.render(wet=.26, rt60=2.0, lowpass=6500, rms_db=-22.0), bars, bpm


# ── 3. 밤 영업(스윙) ────────────────────────────────────────────────
def make_service():
    bpm = 100
    beat = 60 / bpm
    bar = beat * 4
    sw = 2 / 3  # 스윙: 뒷 8분음은 박의 2/3 지점

    def at(b):  # 박 위치(0.5 단위)를 스윙 시간으로
        whole = np.floor(b)
        frac = b - whole
        return (whole + (sw if abs(frac - .5) < 1e-6 else frac)) * beat

    A = [["Dm7"], ["Em7b5", "A7"], ["Dm7"], ["Gm7", "C7"], ["Fmaj7"], ["Bbmaj7"], ["Em7b5"], ["A7"]]
    B = [["Gm7"], ["C7"], ["Fmaj7"], ["Bbmaj7"], ["Em7b5"], ["A7"], ["Dm7"], ["Em7b5", "A7"]]
    form = [("A0", A), ("A", A), ("B", B), ("A2", A), ("B0", B)]
    bars = sum(len(c) for _, c in form)
    tr = Track(bars * bar, 31)
    melA = [[(.5, .5, "A4"), (1, .5, "D5"), (1.5, 1, "F5"), (2.5, 1.5, "E5")],
            [(0, 1, "D5"), (1, 1, "Bb4"), (2, 1, "C#5"), (3, 1, "E5")],
            [(0, 2.5, "D5"), (3, .5, "F5"), (3.5, .5, "A5")],
            [(0, 1.5, "G5"), (1.5, .5, "F5"), (2, 1, "E5"), (3, 1, "C5")],
            [(0, 1, "F5"), (1, 1, "E5"), (2, 2, "C5")],
            [(.5, .5, "D5"), (1, 1, "F5"), (2, 2, "A5")],
            [(0, 1, "G5"), (1, 1, "E5"), (2, 1, "Bb4"), (3, 1, "D5")],
            [(0, 3, "C#5")]]
    melB = [[(0, 1.5, "D5"), (1.5, .5, "F5"), (2, 1, "G5"), (3, 1, "F5")],
            [(0, 2, "E5"), (2, 1, "C5"), (3, 1, "D5")],
            [(0, 3, "E5"), (3, 1, "F5")],
            [(0, 1, "D5"), (1, 1, "C5"), (2, 2, "F5")],
            [(0, 1.5, "G5"), (1.5, .5, "F5"), (2, 2, "D5")],
            [(0, 1, "C#5"), (1, 1, "E5"), (2, 1, "G5"), (3, 1, "F5")],
            [(0, 3, "D5")],
            [(2, 2, "A4")]]
    # 워킹 베이스용 화음 줄
    seq = []
    for name, prog in form:
        for syms in prog:
            for sym in syms:
                seq.append((sym, 4 // len(syms)))
    bass_line = []
    for k, (sym, n_beats) in enumerate(seq):
        r, iv, b = chord(sym)
        nxt = chord(seq[(k + 1) % len(seq)][0])[0]
        root = [n for n in range(m("G1"), m("G2")) if n % 12 == r][0]
        pool = tones_in(r, iv, root, root + 12)
        line = [root]
        while len(line) < n_beats - 1:
            line.append(pool[min(len(line), len(pool) - 1)] if len(line) % 2 else pool[min(2, len(pool) - 1)])
        # 다음 근음은 지금 음에서 가장 가까운 옥타브로, 반음 위 · 아래에서 다가가요(같은 음 되풀이는 피함).
        target = min((n for n in range(m("G1"), m("G2") + 1) if n % 12 == nxt), key=lambda n: abs(n - line[-1]))
        if n_beats > 1:
            step = 1 if line[-1] > target else -1
            if target + step == line[-1]:
                step = -step
            line.append(target + step)
        bass_line += line[:n_beats]
    i = 0
    beat_i = 0
    for name, prog in form:
        for j, syms in enumerate(prog):
            t0 = i * bar
            # 베이스
            for q in range(4):
                tr.note(bass, t0 + q * beat, bass_line[beat_i + q], beat * .92, .44 if q % 2 == 0 else .37, 0, .004)
            beat_i += 4
            # 브러시: 2 · 4박 툭, 스윙 8분 스침
            for q in range(4):
                tr.add(t0 + q * beat + tr.rng.uniform(-.004, .004), brush("tap" if q % 2 else "tick", .9 if q % 2 else .7, tr.rng), .1)
                tr.add(t0 + at(q + .5), brush("tick", .5, tr.rng), -.1)
            # 일렉 피아노: 찰스턴 리듬(1박 짧게 · 2박 반 길게)
            span = 4 / len(syms)
            for s_i, sym in enumerate(syms):
                r, iv, _ = chord(sym)
                voicing = [n for n in tones_in(r, iv, m("F3"), m("F4")) if n % 12 != r][:4]
                ts = s_i * span
                hits = [(ts, .8, .40), (ts + 1.5, 1.6, .32)] if span > 2 else [(ts + .5 if s_i else ts, 1.2, .36)]
                for b_, d, v in hits:
                    for k, n_ in enumerate(voicing):
                        tr.note(epiano, t0 + at(b_) + k * .012, n_, d * beat, v, -.25 + .15 * k, .003)
            mel = melA[j] if name in ("A", "A2") else melB[j] if name == "B" else None
            if mel:
                for idx, (b_, d, nm) in enumerate(mel):
                    if name == "A2" and idx % 3 == 2:
                        continue
                    tr.note(vibes, t0 + at(b_), m(nm), d * beat, .46 if name != "A2" else .38, .3, .004)
            elif name == "B0" and j % 2 == 0:
                r, iv, _ = chord(syms[0])
                tr.note(vibes, t0, max(tones_in(r, iv, m("A4"), m("F5"))), beat * 2, .28, .3)
            i += 1
    return tr.render(wet=.18, rt60=1.4, lowpass=7500, rms_db=-21.5), bars, bpm


# ── 4. 해가 진 숲 ───────────────────────────────────────────────────
def make_night():
    bpm = 60
    beat = 60 / bpm
    bar = beat * 4
    prog = ["Amadd9", "Amadd9", "Fmaj7", "Fmaj7", "Dm/A", "Dm", "Esus4", "E"] * 2
    bars = len(prog)
    tr = Track(bars * bar, 41)
    figures = [[(0, "A2"), (1.5, "E3"), (3, "C4")], [(.5, "B3"), (2.5, "A3")], [(0, "F2"), (2, "C4"), (3, "E4")], [(1, "A3")],
               [(0, "A2"), (1.5, "F3"), (3, "D4")], [(2, "C4"), (3, "A3")], [(0, "E2"), (1.5, "B3"), (3, "A3")], [(1, "G#3")]]
    for i, sym in enumerate(prog):
        t0 = i * bar
        r, iv, b = chord(sym)
        if i % 2 == 0:  # 두 마디마다 낮은 패드 한 덩어리
            low = [n for n in range(m("E2"), m("E3")) if n % 12 == b][0]
            notes = [low] + [n for n in tones_in(r, iv, low + 7, low + 16)][:2]
            tr.add(t0, pad([hz(n) for n in notes], bar * 2 - .3, 1.0, tr.rng, attack=2.4, release=2.6, bright=.6))
        for b_, nm in figures[i % 8]:
            if i >= 8 and (b_ == 3):  # 둘째 바퀴는 조금 더 비워요
                continue
            tr.note(harp, t0 + b_ * beat, m(nm), beat * 2, .40, -.3 if m(nm) < m("A3") else .3, .02)
        if i in (3, 11):
            tr.note(bell, t0 + 2 * beat, m("E5") if i == 3 else m("C5"), 3, .45, .45)
    return tr.render(wet=.34, rt60=3.0, lowpass=5000, rms_db=-25.0), bars, bpm


AUDIO_META = """fileFormatVersion: 2
guid: {guid}
AudioImporter:
  externalObjects: {{}}
  serializedVersion: 8
  defaultSettings:
    serializedVersion: 2
    loadType: 2
    sampleRateSetting: 0
    sampleRateOverride: 44100
    compressionFormat: 1
    quality: 0.6
    conversionMode: 0
    preloadAudioData: 0
  platformSettingOverrides: {{}}
  forceToMono: 0
  normalize: 0
  loadInBackground: 1
  ambisonic: 0
  3D: 0
  userData:
  assetBundleName:
  assetBundleVariant:
"""


def write(name, audio):
    os.makedirs(OUT, exist_ok=True)
    wav = f"/tmp/bbang_{name}.wav"
    pcm = (np.clip(audio.T, -1, 1) * 32767).astype("<i2")
    import wave
    with wave.open(wav, "wb") as w:
        w.setnchannels(2)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(pcm.tobytes())
    ogg = os.path.join(OUT, name + ".ogg")
    subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", wav, "-c:a", "libvorbis", "-q:a", "5", ogg], check=True)
    meta = ogg + ".meta"
    if not os.path.exists(meta):
        guid = hashlib.md5(("bbang17/music/" + name).encode()).hexdigest()
        with open(meta, "w", encoding="utf-8") as f:
            f.write(AUDIO_META.format(guid=guid))
    return wav, ogg


if __name__ == "__main__":
    for name, fn in (("day", make_day), ("prep", make_prep), ("service", make_service), ("night", make_night)):
        audio, bars, bpm = fn()
        wav, ogg = write(name, audio)
        peak = np.max(np.abs(audio))
        rms = 20 * np.log10(np.sqrt(np.mean(audio ** 2)))
        seam = np.max(np.abs(audio[:, 0] - audio[:, -1]))
        print(f"{name}: {audio.shape[1] / SR:.1f}s {bars}마디 {bpm}bpm  RMS {rms:.1f}dB  최고 {peak:.2f}  이음새 {seam:.4f}  {os.path.getsize(ogg) // 1024}KB")
