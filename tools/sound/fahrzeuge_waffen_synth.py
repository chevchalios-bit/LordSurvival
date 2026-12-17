#!/usr/bin/env python3
"""Eigene Klang-Synthese für Fahrzeuge und Hülsen (Sound-Designer, Master v19 Kap. 11a/11 „Geräusch“, 12 Rückmeldung).

Keine fremden Aufnahmen: alles rechnet numpy aus Formeln (Lizenz: eigen, CC0). Aufruf:
    python3 tools/sound/fahrzeuge_waffen_synth.py <Zielordner_game_assets_sounds>
Schreibt WAV nach /tmp, wandelt per ffmpeg in OGG (mono, 44,1 kHz) und legt sie unter
  <Ziel>/fahrzeuge/*.ogg   und   <Ziel>/waffen/huelse_*.ogg
ab. Schleifen enden auf *_loop.ogg und sind sample-genau nahtlos (zyklische Synthese per FFT).
Je Einzelklang 8 Varianten (KLANGREGELN 5), feste Seeds -> reproduzierbar.
Messbericht (Nahtsprung, Spitzenpegel, RMS) landet in <Ziel>/fahrzeuge/MESSWERTE.txt.
"""
import os, sys, subprocess, tempfile, wave, zlib
import numpy as np

SR = 44100
OUT_DB = -3.0   # Spitzenpegel


# ---------------------------------------------------------------- Grundbausteine
def rfft_filter(x, f_lo=None, f_hi=None, order=2, circular=True):
    """Zyklischer Hoch-/Tiefpass im Frequenzraum (glatte Flanken, ohne Naht)."""
    n = len(x)
    X = np.fft.rfft(x)
    f = np.fft.rfftfreq(n, 1 / SR)
    g = np.ones_like(f)
    if f_hi: g *= 1 / np.sqrt(1 + (f / f_hi) ** (2 * order))
    if f_lo: g *= 1 / np.sqrt(1 + (f_lo / np.maximum(f, 1e-3)) ** (2 * order))
    return np.fft.irfft(X * g, n)


def band(x, lo, hi):
    return rfft_filter(x, lo, hi)


def noise(n, rng, lo=None, hi=None):
    return rfft_filter(rng.standard_normal(n), lo, hi)


def env_decay(n, tau):
    return np.exp(-np.arange(n) / (tau * SR))


def add_wrap(dst, src, pos):
    """Quelle zyklisch in dst einmischen (Schleifen)."""
    n = len(dst); m = len(src); pos %= n
    end = pos + m
    if end <= n:
        dst[pos:end] += src
    else:
        k = n - pos
        dst[pos:] += src[:k]; dst[:m - k] += src[k:]


def add_clip(dst, src, pos):
    pos = int(pos)
    if pos >= len(dst): return
    m = min(len(src), len(dst) - pos)
    if m > 0: dst[pos:pos + m] += src[:m]


def normalize(x, peak_db=OUT_DB, rms_db=None):
    x = x - np.mean(x)
    if rms_db is not None:
        r = np.sqrt(np.mean(x ** 2)) + 1e-12
        x = x * (10 ** (rms_db / 20) / r)
        p = np.max(np.abs(x))
        if p > 10 ** (peak_db / 20): x = x * (10 ** (peak_db / 20) / p)
        return x
    p = np.max(np.abs(x)) + 1e-12
    return x * (10 ** (peak_db / 20) / p)


def fade(x, a=0.004, b=0.012):
    x = x.copy()
    na, nb = int(a * SR), int(b * SR)
    if na: x[:na] *= np.linspace(0, 1, na)
    if nb: x[-nb:] *= np.linspace(1, 0, nb)
    return x


# ---------------------------------------------------------------- Motor (Einzylinder-Viertakt, Enduro)
def firing_pulse(rpm, rng, amp=1.0, dur=0.09):
    """Ein Auspuffschlag: tiefer gedämpfter Körperton + gefilterter Rauschstoß (Verbrennung)."""
    n = int(dur * SR); t = np.arange(n) / SR
    fb = 62 + rpm * 0.011
    tau = 0.030 - 0.020 * min(1.0, rpm / 9000)
    body = np.sin(2 * np.pi * fb * t * (1 - 0.15 * t / dur)) * np.exp(-t / tau)
    body += 0.5 * np.sin(2 * np.pi * fb * 2.02 * t) * np.exp(-t / (tau * 0.6))
    body += 0.25 * np.sin(2 * np.pi * fb * 3.1 * t + 0.7) * np.exp(-t / (tau * 0.4))
    nz = band(rng.standard_normal(n), 120, 500 + rpm * 0.55) * np.exp(-t / (0.012 + 0.004 * (1 - rpm / 9000)))
    return amp * (body + 0.55 * nz)


def engine_loop(rpm, cycles, seed):
    """Nahtlose Schleife bei konstanter Drehzahl: cycles Zündungen (Viertakt: eine Zündung je 2 Umdrehungen)."""
    rng = np.random.default_rng(seed)
    f = rpm / 120.0
    n = int(round(cycles * SR / f))
    out = np.zeros(n)
    jitter = 0.10 * (1500 / max(rpm, 1500)) ** 0.5 + 0.03   # Leerlauf unregelmäßiger
    for i in range(cycles):
        amp = 1 + jitter * rng.standard_normal()
        shift = int(rng.standard_normal() * 0.0006 * SR * (1500 / rpm) ** 0.5)
        add_wrap(out, firing_pulse(rpm, rng, amp), int(i * n / cycles) + shift)
        # Ventilklappern: kleines, helles Ticken, bei Drehzahl stärker
        tk = int(0.0011 * SR); tt = np.arange(tk) / SR
        tick = band(rng.standard_normal(tk), 2200, 7000) * np.exp(-tt / 0.0004) * (0.04 + 0.10 * rpm / 9000)
        add_wrap(out, tick, int((i + 0.35) * n / cycles))
        add_wrap(out, tick * 0.7, int((i + 0.85) * n / cycles))
    # Ansauggeräusch und Auspuffrauschen wachsen mit der Drehzahl, mit der Zündfolge moduliert
    base = rpm / 9000
    fz = np.zeros(n)
    for i in range(cycles): fz[int(i * n / cycles)] = 1
    mod = rfft_filter(fz, None, f * 0.6)
    mod = mod / (mod.max() + 1e-9)
    roar = noise(n, rng, 200, 900 + 2600 * base) * (0.05 + 0.35 * base) * (0.5 + 0.5 * mod)
    out += roar
    # Auspuff-/Gehäuseresonanz: sanfter Tiefpass, höhere Drehzahl heller
    out = rfft_filter(out, 45, 1800 + 3200 * base, order=2)
    return out


def engine_render(rpm_curve, dur, seed, misfire=0.0, starter=False):
    """Nicht zyklisch: Zündfolge aus einer Drehzahlkurve rpm(t). misfire = Anteil ausgelassener Zündungen."""
    rng = np.random.default_rng(seed)
    n = int(dur * SR)
    t = np.arange(n) / SR
    rpm = np.maximum(rpm_curve(t), 0)
    phase = np.cumsum(rpm / 120.0) / SR   # Zündungen
    out = np.zeros(n + int(0.2 * SR))
    ev = np.where(np.diff(np.floor(phase)) > 0)[0]
    for e in ev:
        if rng.random() < misfire: continue
        r = float(rpm[e])
        amp = (0.5 + 0.5 * min(1, r / 2500)) * (1 + 0.12 * rng.standard_normal())
        add_clip(out, firing_pulse(max(r, 600), rng, amp), e)
    out = out[:n]
    base = np.clip(rpm / 9000, 0, 1)
    out += noise(n, rng, 200, 1200) * (0.04 + 0.25 * base) * np.clip(rpm / 600, 0, 1)
    return rfft_filter(out, 45, 3200)


def starter_crank(dur, seed, catch_at=None, rpm_idle=1400):
    """Anlasser: dreht ~280/min durch die Verdichtungshübe, Zahnrad-Surren; mit catch_at fängt der Motor und läuft in den Leerlauf."""
    rng = np.random.default_rng(seed)
    n = int(dur * SR); t = np.arange(n) / SR
    crank_rpm = 260 + 40 * np.sin(2 * np.pi * 2.1 * t)   # Verdichtung bremst, Gleiten beschleunigt
    ph = np.cumsum(crank_rpm / 120.0) / SR
    whine_f = 420 + 0.9 * crank_rpm
    whine = np.sin(2 * np.pi * np.cumsum(whine_f) / SR) * 0.10 + np.sin(2 * np.pi * np.cumsum(whine_f * 2.01) / SR) * 0.05
    whine += band(rng.standard_normal(n), 800, 2500) * 0.02
    dense = band(rng.standard_normal(n), 60, 260) * 0.12
    thump = np.zeros(n)
    for e in np.where(np.diff(np.floor(ph)) > 0)[0]:   # Verdichtungs-Schläge
        tt = np.arange(int(0.07 * SR)) / SR
        add_clip(thump, (np.sin(2 * np.pi * 70 * tt) * np.exp(-tt / 0.02) * (0.9 + 0.2 * rng.random())), e)
    gate = np.ones(n)
    x = whine * gate + dense + thump
    if catch_at is not None:
        c = int(catch_at * SR)
        gate = np.clip(1 - (t - catch_at) / 0.35, 0, 1)   # Anlasser fällt weg, wenn der Motor läuft
        x = (whine + dense + thump) * gate
        def curve(tt):
            u = np.clip((tt - catch_at) / 0.9, 0, 1)
            return np.where(tt < catch_at, 0, 300 + (rpm_idle + 600 * np.exp(-u * 4) - 300) * (1 - np.exp(-u * 6)))
        m = 0.35 * np.exp(-np.clip(t - catch_at, 0, None) / 0.25) * (t >= catch_at)
        eng = engine_render(curve, dur, seed + 1, misfire=0.25)
        # die ersten Zündungen stottern, danach rund
        x = x + eng * (1.0 + 0.0 * m)
    return rfft_filter(x, 40, 9000)


def tank_leer_stottern(dur, seed):
    """Der Tank läuft leer: Drehzahl fällt in Sprüngen, Zündaussetzer häufen sich, dann Stille."""
    def curve(t): return np.maximum(3200 * (1 - (t / dur) ** 0.7) * (1 + 0.12 * np.sin(2 * np.pi * 7 * t)), 0)
    rng = np.random.default_rng(seed)
    x = engine_render(curve, dur, seed, misfire=0.45)
    n = len(x); t = np.arange(n) / SR
    x *= np.clip(1 - (t - dur * 0.6) / (dur * 0.4), 0, 1) ** 0.5   # letzte Zündungen schwach
    return x


def motor_aus(dur, seed):
    """Zündung aus: Drehzahl rollt von Leerlauf auf 0, letzte Zündungen mit Aussetzern, Kompressions-Wippen."""
    def curve(t): return 1400 * np.exp(-t / 0.28) * (1 + 0.1 * np.sin(2 * np.pi * 5 * t))
    x = engine_render(curve, dur, seed, misfire=0.0)
    n = len(x); t = np.arange(n) / SR
    return x * np.clip(1 - t / dur, 0, 1) ** 0.4


def schalten_klack(seed, laenge=0.30):
    """Gangwechsel: Klaue greift (Metall-Klack), Kupplungs-Rutsch-Rauschen, kurze Drehzahllücke."""
    rng = np.random.default_rng(seed)
    n = int(laenge * SR); t = np.arange(n) / SR
    out = np.zeros(n)
    kl = band(rng.standard_normal(n), 900, 4200) * np.exp(-t / 0.006)
    ring = np.sin(2 * np.pi * (1500 + 300 * rng.random()) * t) * np.exp(-t / 0.012) * 0.35
    thump = np.sin(2 * np.pi * (85 + 15 * rng.random()) * t) * np.exp(-t / 0.035) * 0.9
    out += 0.8 * kl + ring + thump
    out += band(rng.standard_normal(n), 300, 1500) * 0.12 * np.exp(-t / 0.08)   # Kupplung
    return out


def staender_klappen(seed, laenge=0.45):
    rng = np.random.default_rng(seed)
    n = int(laenge * SR); t = np.arange(n) / SR
    out = np.zeros(n)
    for k, pos in enumerate([0.0, 0.11 + 0.03 * rng.random()]):
        m = int((laenge - pos) * SR); tt = np.arange(m) / SR
        s = np.sin(2 * np.pi * (320 + 120 * rng.random()) * tt) * np.exp(-tt / 0.03) * (1 - 0.4 * k)
        s += band(rng.standard_normal(m), 1500, 6000) * np.exp(-tt / 0.004) * 0.6
        add_clip(out, s, pos * SR)
    return out


def aufsteigen(seed, laenge=0.8, ab=False):
    """Stoffrascheln (Jacke/Hose) + dumpfer Federungsdruck auf dem Sattel."""
    rng = np.random.default_rng(seed)
    n = int(laenge * SR); t = np.arange(n) / SR
    r = band(rng.standard_normal(n), 700, 5500)
    env = np.abs(rfft_filter(rng.standard_normal(n), None, 9)) * 4
    env = env * np.sin(np.pi * np.clip(t / laenge, 0, 1)) ** 1.2
    out = r * env * 0.35
    tp = int((0.18 if not ab else 0.55) * laenge * SR)
    tt = np.arange(int(0.25 * SR)) / SR
    add_clip(out, np.sin(2 * np.pi * (70 + 20 * rng.random()) * tt) * np.exp(-tt / 0.06) * 0.7, tp)
    return out


# ---------------------------------------------------------------- Reifen und Untergrund (Schleifen, 3 s bei 8 m/s)
def reifen_loop(art, seed, dauer=3.0):
    rng = np.random.default_rng(seed)
    n = int(dauer * SR)
    if art == "asphalt":
        x = noise(n, rng, 180, 3800) + 0.6 * noise(n, rng, 900, 2200)
        x *= 1 + 0.25 * np.sin(2 * np.pi * np.arange(n) / n * 11)   # Fahrbahnstöße
    elif art == "kies":
        x = np.zeros(n)
        k = int(520 * dauer)
        for p in rng.integers(0, n, k):
            m = int(rng.uniform(0.002, 0.006) * SR)
            add_wrap(x, band(rng.standard_normal(m), 1800, 7500) * np.exp(-np.arange(m) / (0.0012 * SR)) * rng.uniform(0.2, 1.0), int(p))
        x += noise(n, rng, 120, 1500) * 0.25
    elif art == "erde":
        x = noise(n, rng, 90, 900) * 0.8
        for p in rng.integers(0, n, int(25 * dauer)):
            tt = np.arange(int(0.05 * SR)) / SR
            add_wrap(x, np.sin(2 * np.pi * rng.uniform(55, 95) * tt) * np.exp(-tt / 0.015) * rng.uniform(0.2, 0.7), int(p))
        x += noise(n, rng, 1500, 4500) * 0.12
    elif art == "schlamm":
        x = noise(n, rng, 60, 700) * 0.6
        am = np.abs(rfft_filter(rng.standard_normal(n), None, 5)) * 6
        x *= 0.5 + am
        for p in rng.integers(0, n, int(40 * dauer)):   # Schmatzen: kurze, fallende Blasenklänge
            tt = np.arange(int(0.06 * SR)) / SR
            f0 = rng.uniform(260, 520)
            add_wrap(x, np.sin(2 * np.pi * np.cumsum(f0 * (0.5 + 0.5 * np.exp(-tt / 0.02))) / SR) * np.exp(-tt / 0.02) * rng.uniform(0.15, 0.5), int(p))
    else:
        raise ValueError(art)
    return x


# ---------------------------------------------------------------- Fahrrad: Kette, Freilauf, Bremse (2 s Schleifen bei 5 m/s)
def kette_loop(seed, dauer=2.0):
    """Kettenglieder laufen über Ritzel (feines Surren ~40 Hz Gliedtakt, leises Klirren, Kurbelrunde ~1,1 Hz)."""
    rng = np.random.default_rng(seed)
    n = int(dauer * SR)
    x = np.zeros(n)
    glieder = 76
    for i in range(glieder):
        m = int(0.004 * SR); tt = np.arange(m) / SR
        c = band(rng.standard_normal(m), 1800, 6500) * np.exp(-tt / 0.0008) * rng.uniform(0.5, 1.0)
        add_wrap(x, c, int(i * n / glieder + rng.normal(0, 0.0008 * SR)))
    x += noise(n, rng, 500, 3000) * 0.05
    kurbel = 1 + 0.35 * np.sin(2 * np.pi * np.arange(n) / n * 2) + 0.15 * np.sin(2 * np.pi * np.arange(n) / n * 4 + 1)
    return x * kurbel


def freilauf_loop(seed, dauer=2.0):
    """Freilaufnabe: Sperrklinken klicken beim Rollen (~40 Klicks/s bei 5 m/s), harte Zahnflanken, kurzer Nabenklang."""
    rng = np.random.default_rng(seed)
    n = int(dauer * SR)
    x = np.zeros(n)
    klicks = 84
    for i in range(klicks):
        m = int(0.012 * SR); tt = np.arange(m) / SR
        s = band(rng.standard_normal(m), 2200, 8500) * np.exp(-tt / 0.0007)
        s += np.sin(2 * np.pi * (1050 + 120 * rng.random()) * tt) * np.exp(-tt / 0.0035) * 0.35
        add_wrap(x, s * rng.uniform(0.6, 1.0), int(i * n / klicks + rng.normal(0, 0.0003 * SR)))
    return x + noise(n, rng, 300, 2500) * 0.03


def bremse_loop(seed, dauer=2.0):
    """Felgen-/Scheibenbremse: reibendes Rauschen + Quietschen (schmal, bei 2–3,5 kHz), zyklisch mit ganzen Perioden."""
    rng = np.random.default_rng(seed)
    n = int(dauer * SR); t = np.arange(n) / SR
    f0 = 2380
    mod = 1 + 0.015 * np.sin(2 * np.pi * 7 * t) + 0.008 * np.sin(2 * np.pi * 3 * t + 1)
    ph = 2 * np.pi * np.cumsum(f0 * mod) / SR
    # Frequenz so wählen, dass das Integral ganzzahlig auf die Länge passt (Naht)
    tot = ph[-1] + 2 * np.pi * f0 * np.mean(mod) / SR
    ph *= (2 * np.pi * round(tot / (2 * np.pi))) / tot
    sq = np.sin(ph) * 0.5 + np.sin(2 * ph) * 0.18 + np.sin(3 * ph) * 0.07
    sq *= 0.55 + 0.45 * np.sin(2 * np.pi * 2 * t / dauer * 1)  # zwei Anschwellungen je Schleife
    rub = noise(n, rng, 700, 4500) * 0.35
    return np.roll(sq + rub, int(0.137 * n))   # Naht an eine ruhige Stelle der Sinusschwingung legen


# ---------------------------------------------------------------- Hülsen
def huelse(art, flaeche, seed):
    """Hülse fällt und springt (1–3 Aufsetzer). art: pistole/gewehr/schrot. flaeche: beton/holz/metall/erde/kies."""
    rng = np.random.default_rng(seed)
    n = int(0.9 * SR)
    out = np.zeros(n)
    # Messinghülse klingt hell und kurz (kleiner Durchmesser), Gewehrhülse länger/tiefer, Schrothülse Kunststoff dumpf
    if art == "pistole": modes, base_tau, gain = [4300, 6700, 9200], 0.050, 1.0
    elif art == "gewehr": modes, base_tau, gain = [2900, 4800, 7300], 0.080, 1.1
    else: modes, base_tau, gain = [900, 1700, 2600], 0.012, 0.8   # schrot: Kunststoffkörper, dumpf
    # Flächenbeiwerte: wie hart (Ring), wie dumpf (Dämpfung des Aufsetzens)
    prof = {"beton": (1.0, 1.0, 0.65), "holz": (0.35, 0.5, 0.55), "metall": (1.15, 1.5, 0.75), "erde": (0.07, 0.1, 0.3), "kies": (0.45, 0.45, 0.5)}
    ring, tau_m, bounce = prof[flaeche]
    t = 0.0
    amp = 1.0
    for k in range(rng.integers(2, 4)):
        m = int(0.4 * SR); tt = np.arange(m) / SR
        s = np.zeros(m)
        for j, fm in enumerate(modes):
            f = fm * (1 + 0.04 * rng.standard_normal())
            s += np.sin(2 * np.pi * f * tt + rng.uniform(0, 6.28)) * np.exp(-tt / (base_tau * tau_m / (1 + j * 0.6))) * (0.6 ** j)
        s *= ring * gain
        # Aufschlag der Fläche: kurzes Breitbandknacken, bei Erde/Holz dumpfer
        lo, hi = (1500, 9000) if flaeche in ("beton", "metall") else (200, 3500) if flaeche == "holz" else (80, 1200) if flaeche == "erde" else (800, 7000)
        s += band(rng.standard_normal(m), lo, hi) * np.exp(-tt / 0.0025) * 0.7
        add_clip(out, s * amp, t * SR)
        t += (0.07 + 0.09 * rng.random()) * (1.5 ** k)
        amp *= bounce * (0.6 + 0.4 * rng.random())
        if t > 0.7: break
    return out


# ---------------------------------------------------------------- Ausgabe
def write_ogg(x, path, tmpdir):
    x = np.clip(x, -1, 1)
    wav = os.path.join(tmpdir, "t.wav")
    with wave.open(wav, "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((x * 32767).astype(np.int16).tobytes())
    os.makedirs(os.path.dirname(path), exist_ok=True)
    subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", wav, "-c:a", "libvorbis", "-q:a", "4", path], check=True)


def seam_report(x):
    """Nahtsprung gegen den größten normalen Schritt (99,9-%-Wert), wie die Ober-QS misst."""
    step = np.abs(np.diff(x))
    seam = abs(x[0] - x[-1])
    return seam, float(np.percentile(step, 99.9)), float(np.sqrt(np.mean(x ** 2)))


def main():
    ziel = sys.argv[1] if len(sys.argv) > 1 else "game/assets/sounds"
    fz = os.path.join(ziel, "fahrzeuge"); wf = os.path.join(ziel, "waffen")
    rep = ["Messwerte der Eigensynthese (Nahtsprung muss unter dem 99,9-%-Normalschritt liegen)", ""]
    with tempfile.TemporaryDirectory() as td:
        # Motorrad: fünf Drehzahlstufen als Schleifen; Zyklenzahl so, dass jede etwa 2 s lang ist
        for rpm in (1400, 2600, 4200, 6200, 8500):
            cyc = max(8, int(round(2.0 * rpm / 120)))
            x = engine_loop(rpm, cyc, seed=rpm)
            x = normalize(x, rms_db=-24 + 1.2 * (rpm / 1000))
            s, st, r = seam_report(x)
            rep.append(f"motorrad_motor_{rpm}_loop: {len(x)/SR:.3f} s, Naht {s:.4f} vs Schritt99,9 {st:.4f}, RMS {20*np.log10(r):.1f} dB {'OK' if s < st else 'NAHT!'}")
            write_ogg(x, os.path.join(fz, f"motorrad_motor_{rpm}_loop.ogg"), td)
        for i in range(8):
            write_ogg(normalize(fade(starter_crank(2.6, 100 + i, catch_at=1.5))), os.path.join(fz, f"motorrad_anlassen_{i+1:02d}.ogg"), td)
            write_ogg(normalize(fade(starter_crank(1.8, 200 + i))), os.path.join(fz, f"motorrad_anlassen_leer_{i+1:02d}.ogg"), td)
            write_ogg(normalize(fade(tank_leer_stottern(1.6, 300 + i))), os.path.join(fz, f"motorrad_stottern_{i+1:02d}.ogg"), td)
            write_ogg(normalize(fade(motor_aus(1.2, 400 + i))), os.path.join(fz, f"motorrad_aus_{i+1:02d}.ogg"), td)
            write_ogg(normalize(fade(schalten_klack(500 + i))), os.path.join(fz, f"motorrad_schalten_{i+1:02d}.ogg"), td)
            write_ogg(normalize(fade(staender_klappen(600 + i))), os.path.join(fz, f"fahrzeug_staender_{i+1:02d}.ogg"), td)
            write_ogg(normalize(fade(aufsteigen(700 + i)), rms_db=-24), os.path.join(fz, f"fahrzeug_aufsteigen_{i+1:02d}.ogg"), td)
            write_ogg(normalize(fade(aufsteigen(800 + i, ab=True)), rms_db=-24), os.path.join(fz, f"fahrzeug_absteigen_{i+1:02d}.ogg"), td)
        for art in ("asphalt", "kies", "erde", "schlamm"):
            x = normalize(reifen_loop(art, seed=zlib.crc32(art.encode()) % 1000 + 7), rms_db=-26)
            s, st, r = seam_report(x)
            rep.append(f"fahrzeug_reifen_{art}_loop: Naht {s:.4f} vs {st:.4f}, RMS {20*np.log10(r):.1f} dB {'OK' if s < st else 'NAHT!'}")
            write_ogg(x, os.path.join(fz, f"fahrzeug_reifen_{art}_loop.ogg"), td)
        for name, f in (("fahrrad_kette_loop", kette_loop), ("fahrrad_freilauf_loop", freilauf_loop), ("fahrzeug_bremse_loop", bremse_loop)):
            x = normalize(f(seed=11), rms_db=-27)
            s, st, r = seam_report(x)
            rep.append(f"{name}: Naht {s:.4f} vs {st:.4f}, RMS {20*np.log10(r):.1f} dB {'OK' if s < st else 'NAHT!'}")
            write_ogg(x, os.path.join(fz, name + ".ogg"), td)
        for art in ("pistole", "gewehr", "schrot"):
            for fl in ("beton", "holz", "metall", "erde", "kies"):
                for i in range(8):
                    x = normalize(fade(huelse(art, fl, 1000 + i * 17 + zlib.crc32((art + fl).encode()) % 500), 0.0005, 0.02), peak_db=-9 if fl == "erde" else -4)
                    write_ogg(x, os.path.join(wf, f"huelse_{art}_{fl}_{i+1:02d}.ogg"), td)
    with open(os.path.join(fz, "MESSWERTE.txt"), "w", encoding="utf-8") as f: f.write("\n".join(rep) + "\n")
    print("\n".join(rep))


if __name__ == "__main__":
    main()
