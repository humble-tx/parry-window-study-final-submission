"""Split a data file downloaded from the web build back into the usual session files.
Usage: python tools/split_web_data.py <downloaded.txt> [output_root]
The file is made of blocks introduced by a line '=== name ==='; each block becomes a file
output_root/<session folder name>/<name> (default output_root = data/web)."""
import os, re, sys

src = sys.argv[1]
root = sys.argv[2] if len(sys.argv) > 2 else os.path.join("data", "web")
folder = os.path.splitext(os.path.basename(src))[0]
out = os.path.join(root, folder)
os.makedirs(out, exist_ok=True)
text = open(src, encoding="utf-8-sig").read()
parts = re.split(r"^=== (.+?) ===\n", text, flags=re.M)
n = 0
for name, body in zip(parts[1::2], parts[2::2]):
    with open(os.path.join(out, name), "w", encoding="utf-8-sig", newline="") as f:
        f.write(body.rstrip("\n") + "\n")
    n += 1
print("wrote", n, "files to", out)
