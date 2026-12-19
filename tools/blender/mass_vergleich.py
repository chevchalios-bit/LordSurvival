"""Maßvergleich Eigenbau gegen Referenz (Fab-Modell, Foto mit bekannten Maßen) per Höhenschnitt in Blender.
Tabelle: Höhe | Breite eigen | Breite Referenz | Differenz; „<--“ ab 1 cm Abweichung. Dazu Gesamtmaße.
Idee: Ansatz aus arthur-pedro/blender-object-bundle (MIT, measure.py), hier neu und verkürzt geschrieben.
Aufruf in Blender: import mass_vergleich as M; M.vergleich("Eigen", "Referenz", [0.2, 0.5, 1.0])"""
import bpy


def _weltpunkte(name):
    o = bpy.data.objects[name]
    return o, [o.matrix_world @ v.co for v in o.data.vertices]


def masse(name):
    """(Breite x, Tiefe y, Höhe z, tiefstes z) in Metern."""
    _, vs = _weltpunkte(name)
    return tuple(round(max(c) - min(c), 3) for c in zip(*vs)) + (round(min(v.z for v in vs), 3),)


def schnitt(name, hoehen):
    """Je Höhe z: (z, Breite x, Tiefe y). Höhen ohne Schnitt fehlen."""
    o, vs = _weltpunkte(name)
    aus = []
    for z in hoehen:
        pts = []
        for e in o.data.edges:
            a, b = vs[e.vertices[0]], vs[e.vertices[1]]
            if (a.z - z) * (b.z - z) < 0:
                pts.append(a.lerp(b, (z - a.z) / (b.z - a.z)))
        if pts:
            xs, ys = [p.x for p in pts], [p.y for p in pts]
            aus.append((round(z, 3), round(max(xs) - min(xs), 3), round(max(ys) - min(ys), 3)))
    return aus


def vergleich(eigen, referenz, hoehen, toleranz=0.01, ausgabe=print):
    """Gibt die Tabelle aus und liefert die Liste der Höhen mit Abweichung > toleranz zurück."""
    a = {r[0]: r for r in schnitt(eigen, hoehen)}
    b = {r[0]: r for r in schnitt(referenz, hoehen)}
    ausgabe(f"Maße eigen {masse(eigen)} | Referenz {masse(referenz)}")
    ausgabe("     z |  eigen   Ref. |   Diff")
    schlecht = []
    for z in (round(h, 3) for h in hoehen):
        wa, wb = a.get(z, (0, 0))[1], b.get(z, (0, 0))[1]
        if abs(wa - wb) > toleranz:
            schlecht.append(z)
        ausgabe(f"{z:6.3f} | {wa:6.3f} {wb:6.3f} | {wa - wb:+6.3f}{'  <--' if abs(wa - wb) > toleranz else ''}")
    return schlecht
