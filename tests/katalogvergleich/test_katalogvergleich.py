import json
import os
import sys
import tempfile
import unittest

sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "..", "werkzeuge"))
import katalogvergleich as k  # noqa: E402


def ordner(wurzel, name, aufgaben):
    pfad = os.path.join(wurzel, name)
    os.makedirs(pfad)
    for datei, inhalt in (("Lektionen.json", {"lessons": []}), ("FreieAufgaben.json", {"levels": [{"exercises": aufgaben}]})):
        with open(os.path.join(pfad, datei), "w", encoding="utf-8") as f:
            json.dump(inhalt, f)
    return f"{name}={pfad}"


def aufgabe(id, titel, text, ausgabe):
    return {"id": id, "title": titel, "task": text, "tests": [{"input": [], "expected": ausgabe}]}


class Vergleich(unittest.TestCase):
    def lauf(self, links, rechts):
        with tempfile.TemporaryDirectory() as w:
            args = [ordner(w, "A", [links]), ordner(w, "B", [rechts]), "--hoechstens", "0"]
            return k.main(args)

    def test_uebersetzte_aufgabe_faellt_auf(self):
        self.assertEqual(1, self.lauf(aufgabe("1", "Kasse", "Rechne die Summe.", "Summe: 42 Euro"),
                                      aufgabe("2", "Anders", "Etwas ganz anderes hier.", "Summe: 42 Euro")))

    def test_eigenstaendige_aufgaben_bleiben_still(self):
        self.assertEqual(0, self.lauf(aufgabe("1", "Kasse", "Rechne die Summe der Einkäufe.", "Summe: 42 Euro"),
                                      aufgabe("2", "Logdatei", "Zähle Fehlermeldungen je Server.", "web01: 3 Fehler")))

    def test_kurze_gleiche_ausgabe_ist_kein_treffer(self):
        self.assertEqual(0, self.lauf(aufgabe("1", "Alpha", "Zähle die Äpfel im Korb.", "5"),
                                      aufgabe("2", "Beta", "Bestimme die Portnummer langsam.", "5")))


if __name__ == "__main__":
    unittest.main()
