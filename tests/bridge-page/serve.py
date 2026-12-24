import http.server
import os
import sys

FOLDER = os.path.dirname(os.path.abspath(__file__))
LOG = sys.argv[1]
COMMAND = LOG + ".command"


class Handler(http.server.SimpleHTTPRequestHandler):
    def __init__(self, *args, **kwargs):
        super().__init__(*args, directory=FOLDER, **kwargs)

    def do_GET(self):
        if self.path != "/command":
            super().do_GET()
            return
        body = b""
        if os.path.exists(COMMAND):
            with open(COMMAND, "rb") as file:
                body = file.read()
        self.reply(body)

    def do_POST(self):
        body = self.rfile.read(int(self.headers.get("Content-Length", 0)))
        with open(LOG, "a", encoding="utf-8") as file:
            file.write(body.decode("utf-8", "replace") + "\n")
        self.reply(b"")

    def reply(self, body):
        self.send_response(200)
        self.send_header("Cache-Control", "no-store")
        self.send_header("Content-Length", str(len(body)))
        self.end_headers()
        self.wfile.write(body)

    def log_message(self, *args):
        pass


http.server.ThreadingHTTPServer(("127.0.0.1", 8130), Handler).serve_forever()
