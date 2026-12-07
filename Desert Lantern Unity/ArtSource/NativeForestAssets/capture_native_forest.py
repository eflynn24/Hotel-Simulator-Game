"""Verify the fresh Forest Motel WebGL development build in Chromium."""
import argparse
import base64
import json
import os
import secrets
import statistics
import tempfile
import socket
import struct
import subprocess
import time
import urllib.request
from pathlib import Path

args = argparse.ArgumentParser(description=__doc__)
args.add_argument("build", type=Path, help="Development player directory, already served via HTTP")
args.add_argument("url", help="URL of the freshly built player")
args.add_argument("output", type=Path, help="Output directory for browser screenshots and measurements")
args.add_argument("--build-id", required=True, help="FOREST_BUILD identifier printed by Unity")
settings = args.parse_args()
build = settings.build.resolve()
output = settings.output.resolve()
output.mkdir(parents=True, exist_ok=True)
index = build / "index.html"
html = index.read_text(encoding="utf-8")
needle = "}).then((unityInstance) => {"
if "window.pineForestUnityInstance" not in html:
    if needle not in html:
        raise RuntimeError("Could not add a review readiness flag to the Unity WebGL page.")
    html = html.replace(needle, needle + "\n                window.pineForestUnityInstance = unityInstance;\n                window.pineForestReady = true;", 1)
    index.write_text(html, encoding="utf-8")

default_chrome = Path.home() / ".cache/ms-playwright/chromium_headless_shell-1255/chrome-headless-shell-linux64/chrome-headless-shell"
chrome = os.environ.get("CHROMIUM_BIN", default_chrome)
with socket.socket() as local:
    local.bind(("127.0.0.1", 0))
    port = local.getsockname()[1]
url = settings.url + "?build=" + settings.build_id
profile = tempfile.TemporaryDirectory(prefix="forest-motel-chromium-")

command = [str(chrome), "--no-sandbox", "--disable-dev-shm-usage",
           "--enable-webgl", "--enable-unsafe-swiftshader", "--use-gl=angle",
           "--use-angle=swiftshader", "--ignore-gpu-blocklist",
           "--remote-debugging-address=127.0.0.1", f"--remote-debugging-port={port}",
           "--remote-allow-origins=*", f"--user-data-dir={profile.name}",
           "--autoplay-policy=no-user-gesture-required", "--window-size=1280,720", "--hide-scrollbars", "about:blank"]
env = os.environ.copy()
local_libs = Path("/tmp/pine-browser-libs/usr/lib/x86_64-linux-gnu")
if local_libs.is_dir():
    env["LD_LIBRARY_PATH"] = str(local_libs) + ":" + env.get("LD_LIBRARY_PATH", "")

chrome_process = subprocess.Popen(command, env=env, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)

def wait_target(timeout=30):
    deadline = time.time() + timeout
    while time.time() < deadline:
        try:
            with urllib.request.urlopen(f"http://127.0.0.1:{port}/json/list", timeout=1) as response:
                targets = json.load(response)
            page = next((target for target in targets if target.get("type") == "page"), None)
            if page:
                return page
        except Exception:
            time.sleep(.25)
    raise TimeoutError("Chromium DevTools page did not start.")

def connect_websocket(ws_url):
    from urllib.parse import urlparse
    parsed = urlparse(ws_url)
    connection = socket.create_connection((parsed.hostname, parsed.port), timeout=5)
    key = base64.b64encode(secrets.token_bytes(16)).decode("ascii")
    request = (f"GET {parsed.path} HTTP/1.1\r\nHost: {parsed.hostname}:{parsed.port}\r\n"
               f"Upgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Key: {key}\r\n"
               "Sec-WebSocket-Version: 13\r\nOrigin: http://localhost\r\n\r\n")
    connection.sendall(request.encode("ascii"))
    response = bytearray()
    while b"\r\n\r\n" not in response:
        response.extend(connection.recv(4096))
    if b" 101 " not in response:
        raise RuntimeError(response.decode("latin1", errors="replace"))
    connection.settimeout(2)
    return connection

def receive_exact(connection, size):
    parts = bytearray()
    while len(parts) < size:
        block = connection.recv(size - len(parts))
        if not block:
            raise ConnectionError("DevTools WebSocket closed.")
        parts.extend(block)
    return bytes(parts)

def send_frame(connection, payload):
    payload = payload.encode("utf-8")
    mask = secrets.token_bytes(4)
    length = len(payload)
    if length < 126:
        header = bytes((0x81, 0x80 | length))
    elif length < 65536:
        header = bytes((0x81, 0x80 | 126)) + struct.pack("!H", length)
    else:
        header = bytes((0x81, 0x80 | 127)) + struct.pack("!Q", length)
    masked = bytes(byte ^ mask[index % 4] for index, byte in enumerate(payload))
    connection.sendall(header + mask + masked)

def receive_message(connection):
    while True:
        first, second = receive_exact(connection, 2)
        opcode = first & 0x0f
        length = second & 0x7f
        if length == 126:
            length = struct.unpack("!H", receive_exact(connection, 2))[0]
        elif length == 127:
            length = struct.unpack("!Q", receive_exact(connection, 8))[0]
        mask = receive_exact(connection, 4) if second & 0x80 else None
        payload = receive_exact(connection, length)
        if mask:
            payload = bytes(byte ^ mask[index % 4] for index, byte in enumerate(payload))
        if opcode == 9:
            connection.sendall(bytes((0x8a, len(payload))) + payload)
            continue
        if opcode == 8:
            raise ConnectionError("DevTools sent a close frame.")
        if opcode == 1:
            return json.loads(payload.decode("utf-8"))

class DevTools:
    def __init__(self, connection):
        self.connection = connection
        self.sequence = 0
        self.events = []

    def call(self, method, params=None, timeout=30):
        self.sequence += 1
        request_id = self.sequence
        send_frame(self.connection, json.dumps({"id": request_id, "method": method,
                                                "params": params or {}}))
        deadline = time.time() + timeout
        while time.time() < deadline:
            try:
                message = receive_message(self.connection)
            except socket.timeout:
                continue
            if message.get("id") == request_id:
                if "error" in message:
                    raise RuntimeError(f"{method}: {message['error']}")
                return message.get("result", {})
            self.events.append(message)
        raise TimeoutError(f"DevTools call timed out: {method}")

    def evaluate(self, expression, timeout=15):
        return self.call("Runtime.evaluate", {"expression": expression,
                           "returnByValue": True, "awaitPromise": True}, timeout)

def console_lines(cdp):
    return [
        " ".join(str(arg.get("value", arg.get("description", ""))) for arg in event["params"]["args"])
        for event in cdp.events if event.get("method") == "Runtime.consoleAPICalled"
    ]

def poll(cdp, check, timeout):
    deadline = time.monotonic() + timeout
    while time.monotonic() < deadline:
        cdp.evaluate("0", timeout=30)
        result = check()
        if result:
            return result
        time.sleep(.25)
    raise TimeoutError(f"Browser verification timed out. Recent output: {console_lines(cdp)[-12:]}")

def value(cdp, expr):
    return cdp.evaluate(expr, timeout=40).get("result", {}).get("value")

def click(cdp, x, y):
    cdp.call("Input.dispatchMouseEvent", {"type": "mouseMoved", "x":x, "y":y})
    for action in ["mousePressed", "mouseReleased"]:
        cdp.call("Input.dispatchMouseEvent", {
            "type":action, "x":x, "y":y, "button":"left", "clickCount":1
        })
        time.sleep(.8)

def capture(cdp, name):
    screenshot = cdp.call("Page.captureScreenshot", {"format":"png", "captureBeyondViewport":False}, timeout=60)
    (output / f"{name}.png").write_bytes(base64.b64decode(screenshot["data"]))

try:
    target = wait_target()
    connection = connect_websocket(target["webSocketDebuggerUrl"])
    cdp = DevTools(connection)
    for domain in ["Page", "Runtime", "Log", "Network"]:
        cdp.call(domain + ".enable")
    cdp.call("Network.setCacheDisabled", {"cacheDisabled": True})
    cdp.call("Network.setBypassServiceWorker", {"bypass": True})
    cdp.call("Page.addScriptToEvaluateOnNewDocument", {"source": """
        window.reviewFrames = [];
        let previousFrame = 0;
        function measure(now) {
            if (previousFrame) reviewFrames.push(now - previousFrame);
            previousFrame = now;
            requestAnimationFrame(measure);
        }
        requestAnimationFrame(measure);
    """})
    cdp.call("Page.navigate", {"url":url})
    poll(cdp, lambda: value(cdp, "window.pineForestReady === true"), 180)
    cdp.call("Page.bringToFront")
    first = poll(cdp, lambda: next((line for line in console_lines(cdp)
                                    if f"FOREST_RUNTIME build={settings.build_id}" in line), ""), 40)
    print(first, flush=True)
    canvas = value(cdp, "document.querySelector('#unity-canvas').getBoundingClientRect().toJSON()")
    if canvas["width"] != 960 or canvas["height"] != 600:
        raise RuntimeError(f"Expected the default review canvas, got {canvas}")
    x, y = canvas["x"], canvas["y"]
    click(cdp, x + 100, y + 46)
    time.sleep(2)
    click(cdp, x + 208, y + 384)
    time.sleep(2)
    capture(cdp, "county-property")
    click(cdp, x + 380, y + 335)
    poll(cdp, lambda: sum(f"FOREST_RUNTIME build={settings.build_id}" in line for line in console_lines(cdp)) >= 2, 40)
    print("Returned to the motel through the county map.", flush=True)
    click(cdp, x + 668, y + 452)
    time.sleep(3)
    begin = value(cdp, "reviewFrames.length")
    time.sleep(10)
    frame_times = value(cdp, f"reviewFrames.slice({begin})")
    if not frame_times:
        raise RuntimeError("Chromium did not advance any frames during sampling.")
    metrics = {
        "url": url, "build_id": settings.build_id, "display": "Chromium WebGL, SwiftShader software rendering",
        "viewport": [1280, 720], "canvas": [960, 600], "sampling_seconds": 10,
        "frame_count": len(frame_times), "median_frame_ms": round(statistics.median(frame_times), 1),
        "median_fps": round(1000 / statistics.median(frame_times), 2),
        "wasm_heap_bytes": value(cdp, "pineForestUnityInstance.Module.HEAP8?.length || 0"),
        "canvas_msaa": value(cdp, "document.querySelector('#unity-canvas').getContext('webgl2')?.getContextAttributes().antialias"),
    }
    print(json.dumps(metrics), flush=True)
    names = ["01-parking-motel", "02-parking-forest", "03-road-approach", "04-woodland",
             "05-imported-tree", "06-forest-floor"]
    metrics["view_frame_ms"] = {}
    for i, name in enumerate(names):
        value(cdp, f"pineForestUnityInstance.SendMessage('Native forest environment - 80m regions','SetReviewView','{i}')")
        poll(cdp, lambda: any(f"FOREST_VIEW {i} " in line for line in console_lines(cdp)), 20)
        time.sleep(1)
        first_frame = value(cdp, "reviewFrames.length")
        time.sleep(3)
        view_frames = value(cdp, f"reviewFrames.slice({first_frame})")
        if view_frames:
            metrics["view_frame_ms"][name] = round(statistics.median(view_frames), 1)
        capture(cdp, name)
        print(name, flush=True)
    audit = [line for line in console_lines(cdp) if "FOREST_AUDIT " in line]
    metrics["audit"] = audit
    metrics["browser_errors"] = [
        event["params"] for event in cdp.events
        if event.get("method") in ["Runtime.exceptionThrown", "Network.loadingFailed"] or
           (event.get("method") == "Runtime.consoleAPICalled" and event["params"]["type"] in ["error", "assert"]) or
           (event.get("method") == "Log.entryAdded" and event["params"]["entry"]["level"] == "error")
    ]
    metrics["build_requests"] = [
        {"url": response["url"], "cache": bool(response.get("fromDiskCache") or response.get("fromServiceWorker")),
         "status":response["status"]}
        for event in cdp.events if event.get("method") == "Network.responseReceived"
        for response in [event["params"]["response"]] if "/Build/" in response["url"]
    ]
    (output / "metrics.json").write_text(json.dumps(metrics, indent=2) + "\n", encoding="utf-8")
    if len(audit) < 2 or any("legacy=0" not in line for line in audit):
        raise RuntimeError(f"Unexpected scene audit: {audit}")
    if len(metrics["build_requests"]) < 4 or any(item["cache"] or item["status"] != 200
                                                  for item in metrics["build_requests"]):
        raise RuntimeError(f"Build files did not load fresh: {metrics['build_requests']}")
finally:
    if "cdp" in locals():
        (output / "browser-events.json").write_text(json.dumps(cdp.events, indent=2) + "\n", encoding="utf-8")
    if "connection" in locals():
        connection.close()
    chrome_process.terminate()
    try:
        chrome_process.wait(timeout=5)
    except subprocess.TimeoutExpired:
        chrome_process.kill()
        chrome_process.wait()
    profile.cleanup()
