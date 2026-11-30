"""Serves the newest finished web build (Builds/ParryWeb_v*) on a free port and opens it in the browser.
A new port every time, so the browser never mixes files of an older page with a newer one, and an old server cannot answer.
Copies tools/web_config.js next to the page as config.js when it exists. Close the window (or press Ctrl+C) to stop."""
import functools, http.server, os, re, shutil, sys, webbrowser

root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
builds = os.path.join(root, "Builds")
cands = [d for d in os.listdir(builds) if re.fullmatch(r"ParryWeb_v\d+", d) and os.path.exists(os.path.join(builds, d, "index.html"))]
if not cands:
    print("No finished web build found in", builds); input("Press Enter to close"); sys.exit(1)
newest = max(cands, key=lambda d: os.path.getmtime(os.path.join(builds, d, "index.html")))  # the most recently built one (v20.x and v10.x builds mix)
folder = os.path.join(builds, newest)
cfg = os.path.join(root, "tools", "web_config.js")
if os.path.exists(cfg):
    shutil.copyfile(cfg, os.path.join(folder, "config.js"))
    print("config.js copied (automatic saving is on)")
else:
    print("no tools/web_config.js: automatic saving is off (D downloads the data)")

class Quiet(http.server.SimpleHTTPRequestHandler):
    def log_message(self, *a):
        pass
    def end_headers(self):
        self.send_header("Cache-Control", "no-store")
        super().end_headers()

class Server(http.server.ThreadingHTTPServer):
    allow_reuse_address = False
    daemon_threads = True

httpd = Server(("127.0.0.1", 0), functools.partial(Quiet, directory=folder))
port = httpd.server_address[1]
url = "http://127.0.0.1:%d/index.html" % port
print("Serving", newest, "from", folder)
print("Address:", url)
print("Keep this window open while you play; close it to stop. (Add ?h=720 to the address for a lighter, softer picture.)")
if "--no-browser" not in sys.argv:
    webbrowser.open(url)
try:
    httpd.serve_forever()
except KeyboardInterrupt:
    pass
