"""Serve Unity's gzip-compressed WebGL review output with browser headers."""
from http.server import SimpleHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path
import mimetypes

build = Path(__file__).resolve().parents[2] / "Builds/Pine Forest Review/WebGL"

class Handler(SimpleHTTPRequestHandler):
    def __init__(self, *args, **kwargs):
        super().__init__(*args, directory=str(build), **kwargs)

    def guess_type(self, path):
        if path.endswith(".wasm.unityweb"):
            return "application/wasm"
        if path.endswith(".framework.js.unityweb"):
            return "application/javascript"
        return mimetypes.guess_type(path)[0] or "application/octet-stream"

    def end_headers(self):
        if self.path.endswith(".unityweb"):
            self.send_header("Content-Encoding", "gzip")
        super().end_headers()

ThreadingHTTPServer(("127.0.0.1", 8766), Handler).serve_forever()
