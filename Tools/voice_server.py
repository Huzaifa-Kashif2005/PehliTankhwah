# Serves Tools/voice_recorder.html on http://127.0.0.1:8765 and keeps a copy of every take in
# SourceArt/VoiceTakes (outside Unity), so the takes can be reviewed and copied into
# Assets/Audio/Resources/Voice later.   Run: python Tools/voice_server.py
import http.server, os, re, json
HERE = os.path.dirname(os.path.abspath(__file__))
TAKES = os.path.join(HERE, "..", "SourceArt", "VoiceTakes")
os.makedirs(TAKES, exist_ok=True)

class H(http.server.SimpleHTTPRequestHandler):
    def __init__(self, *a, **k): super().__init__(*a, directory=HERE, **k)
    def do_PUT(self):
        name = os.path.basename(self.path)
        if not re.fullmatch(r"VO_[A-Za-z]+_\d+\.wav", name):
            self.send_error(400); return
        data = self.rfile.read(int(self.headers["Content-Length"]))
        with open(os.path.join(TAKES, name), "wb") as f: f.write(data)
        self.send_response(200); self.end_headers(); self.wfile.write(b"ok")
    def do_GET(self):
        if self.path == "/takes":
            body = json.dumps(sorted(f for f in os.listdir(TAKES) if f.endswith(".wav"))).encode()
            self.send_response(200); self.send_header("Content-Type", "application/json"); self.end_headers(); self.wfile.write(body)
        elif self.path.startswith(("/raw/", "/processed/")):
            folder = TAKES if self.path.startswith("/raw/") else os.path.join(HERE, "..", "SourceArt", "VoiceProcessed")
            p = os.path.join(folder, *[x for x in self.path.split("/")[2:] if x not in ("..", "")])
            if not os.path.isfile(p): self.send_error(404); return
            data = open(p, "rb").read()
            self.send_response(200); self.send_header("Content-Type", "audio/wav"); self.send_header("Content-Length", str(len(data)))
            self.send_header("Cache-Control", "no-store"); self.end_headers(); self.wfile.write(data)
        else: super().do_GET()

http.server.ThreadingHTTPServer(("127.0.0.1", 8765), H).serve_forever()
