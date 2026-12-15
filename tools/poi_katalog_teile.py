#!/usr/bin/env python3
"""Aktualisiert in docs/poi_katalog.json nur deko.teile (dm:<id>) aus dem Godot-Lauf (--poi-katalog), ohne Plaene/Formen anzufassen
(der Worktree hat docs/poi_plaene nicht). Aufruf: python tools/poi_katalog_teile.py   (benoetigt Godot, Projekt in game/)"""
import json, subprocess, tempfile, os, sys
GODOT = r"I:\LordSurvival\tools\godot\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe"
root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
tmp = os.path.join(tempfile.mkdtemp(), "gen.json")
subprocess.run([GODOT, "--headless", "--path", os.path.join(root, "game"), "--", "--poi-katalog", tmp], check=True, capture_output=True)
p = os.path.join(root, "docs", "poi_katalog.json"); raw = open(p, "rb").read(); crlf = b"\r\n" in raw
old = json.loads(raw.decode("utf-8")); new = json.load(open(tmp, encoding="utf-8"))
old["deko"]["teile"] = new["deko"]["teile"]
s = json.dumps(old, ensure_ascii=False, indent=2)
open(p, "wb").write((s.replace("\n", "\r\n") if crlf else s).encode("utf-8"))
print(len(old["deko"]["teile"]), "Teile")
