"""Test für tools/register.py. Aufruf: python3 -m unittest discover -s tests/tools -p "test_register.py" -v (im Repo-Wurzelordner)."""
import importlib.util
import tempfile
import unittest
from pathlib import Path

WURZEL = Path(__file__).resolve().parents[2]
spec = importlib.util.spec_from_file_location("register", WURZEL / "tools" / "register.py")
register = importlib.util.module_from_spec(spec)
spec.loader.exec_module(register)


def projekt(dateien):
    tmp = tempfile.TemporaryDirectory()
    for rel, inhalt in dateien.items():
        p = Path(tmp.name) / rel
        p.parent.mkdir(parents=True, exist_ok=True)
        p.write_text(inhalt, encoding="utf-8")
    return tmp


class RegisterTest(unittest.TestCase):
    def test_ueberschrift_und_zeile(self):
        with projekt({"docs/A.md": "# Titel\n\ntext\n## Kaminregel\nx\n"}) as t:
            out = register.bauen(Path(t))
        self.assertIn("**Kaminregel** → `docs/A.md:4`", out)

    def test_listenkopf_und_fett_und_gross(self):
        inhalt = "---\nname: x\ndescription: Kurzbeschreibung\n---\n1. Wandstärke: Holz dünn\n- **Einbaulage** mittig\nFENSTER/TÜREN eigene Blöcke\n"
        with projekt({"docs/wissen/r.md": inhalt}) as t:
            out = register.bauen(Path(t))
        self.assertIn("**Wandstärke** → `docs/wissen/r.md:5`", out)
        self.assertIn("**Einbaulage** → `docs/wissen/r.md:6`", out)
        self.assertIn("**FENSTER** → `docs/wissen/r.md:7`", out)
        self.assertIn("| `docs/wissen/r.md` | 7 | Kurzbeschreibung |", out)

    def test_master_kapitel(self):
        zeilen = ["x"] * 85 + ["04d Blockbaukasten und Gebäude", "text"]
        with projekt({"docs/LordSurvival_Master_v19.txt": "\n".join(zeilen)}) as t:
            out = register.bauen(Path(t))
        self.assertIn("`docs/LordSurvival_Master_v19.txt:86`", out)

    def test_cs_typen_und_archiv_ignoriert(self):
        with projekt({
            "game/src/World/Kiste.cs": "namespace A;\npublic sealed class Kistenwerk\n{\n}\n",
            "docs/archiv/alt.md": "# Geheimwort\n",
        }) as t:
            out = register.bauen(Path(t))
        self.assertIn("**Kistenwerk** → `game/src/World/Kiste.cs:2`", out)
        self.assertNotIn("Geheimwort", out)

    def test_deterministisch_und_check(self):
        with projekt({"docs/A.md": "# A\n## Zwei\n"}) as t:
            w = Path(t)
            self.assertEqual(register.bauen(w), register.bauen(w))
            self.assertEqual(register.main(["--wurzel", str(w), "--check"]), 1)
            self.assertEqual(register.main(["--wurzel", str(w)]), 0)
            self.assertEqual(register.main(["--wurzel", str(w), "--check"]), 0)

    def test_echtes_repo_register_aktuell(self):
        self.assertEqual(register.main(["--check"]), 0)


if __name__ == "__main__":
    unittest.main()
