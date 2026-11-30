r"""Makes the zip to upload to itch.io (HTML5 game): the newest web build plus config.js (your receiving-script address).
Run:  python tools\package_web_for_itch.py       Output: D:\game\ParryWeb_itch.zip
Entries are written with forward slashes (a zip made by PowerShell's Compress-Archive has backslashes, which itch.io cannot find).
Needs tools/web_config.js (copy of web_config.example.js with your address)."""
import os, re, sys, zipfile

root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
out = sys.argv[1] if len(sys.argv) > 1 else r"D:\game\ParryWeb_itch.zip"
builds = os.path.join(root, "Builds")
cands = [d for d in os.listdir(builds) if re.fullmatch(r"ParryWeb_v\d+", d) and os.path.exists(os.path.join(builds, d, "index.html"))]
if not cands:
    sys.exit("No finished web build found in " + builds)
newest = max(cands, key=lambda d: int(d.split("_v")[1]))  # the highest version: v200 (= v20.0) and up are the study builds
folder = os.path.join(builds, newest)
cfg = os.path.join(root, "tools", "web_config.js")
if not os.path.exists(cfg):
    sys.exit("tools/web_config.js is missing")
if not re.search(r'RESEARCH_UPLOAD_URL\s*=\s*"https://', open(cfg, encoding="utf-8-sig").read()):
    sys.exit("tools/web_config.js has no https address yet")
tmp = out + ".tmp"
names = []
with zipfile.ZipFile(tmp, "w", zipfile.ZIP_DEFLATED) as z:
    for dp, dn, fn in os.walk(folder):
        for f in sorted(fn):
            full = os.path.join(dp, f)
            rel = os.path.relpath(full, folder).replace(os.sep, "/")
            if rel == "config.js":
                continue
            z.write(full, rel); names.append(rel)
    # the page on itch.io is the study page: config.js also switches the study mode on
    z.writestr("config.js", open(cfg, encoding="utf-8-sig").read().rstrip() + chr(10) + "window.RESEARCH_STUDY = true;" + chr(10)); names.append("config.js")
# check the raw bytes: no backslash may appear in any entry name
raw = open(tmp, "rb").read()
if any(b"\\" in n.encode() for n in names) or b"Build\\" in raw:
    os.remove(tmp); sys.exit("backslash found in the zip entries")
os.replace(tmp, out)
print("Wrote", out, "from", newest, "-", len(names), "files; index.html and config.js are at the top level; no backslashes in the entry names")
