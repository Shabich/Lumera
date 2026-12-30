"""Vérifie qu'une archive publiée contient la bibliothèque Epic et les clés. N'affiche aucune valeur."""
import json
import sys
import zipfile

archive, keys = sys.argv[1], json.load(open(sys.argv[2], encoding="utf-8"))
with zipfile.ZipFile(archive) as z:
    names = z.namelist()
    libraries = [n for n in names if "EOSSDK" in n.rsplit("/", 1)[-1]]
    programs = [z.read(n) for n in names if n.endswith("Lumera.Eos.dll")]
if not libraries:
    sys.exit(f"ERREUR : bibliothèque Epic absente de {archive}")
if not programs or not all(str(v).encode() in p for p in programs for v in keys.values()):
    sys.exit(f"ERREUR : clés Epic absentes de {archive}")
print(f"Epic présent dans {archive} ({len(libraries)} bibliothèque(s), {len(programs)} programme(s))")
