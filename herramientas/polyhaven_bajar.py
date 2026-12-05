# uso: python polyhaven_bajar.py <carpeta destino> <id> [<id> ...]
# Baja modelos CC0 de Poly Haven en FBX 2k con sus texturas (una carpeta por modelo).
import json, os, sys, urllib.request

dst = sys.argv[1]
for aid in sys.argv[2:]:
    with urllib.request.urlopen(f"https://api.polyhaven.com/files/{aid}") as r:
        files = json.load(r)
    res = files.get("fbx", {})
    q = "2k" if "2k" in res else next(iter(res), None)
    if q is None:
        print("sin fbx:", aid); continue
    entry = res[q]["fbx"]
    out = os.path.join(dst, aid)
    os.makedirs(out, exist_ok=True)
    jobs = [(entry["url"], os.path.join(out, os.path.basename(entry["url"])))]
    for rel, info in entry.get("include", {}).items():
        jobs.append((info["url"], os.path.join(out, rel)))
    for url, path in jobs:
        os.makedirs(os.path.dirname(path), exist_ok=True)
        if not os.path.exists(path):
            urllib.request.urlretrieve(url, path)
    print(f"ok {aid} ({q}, {len(jobs)} archivos)", flush=True)
