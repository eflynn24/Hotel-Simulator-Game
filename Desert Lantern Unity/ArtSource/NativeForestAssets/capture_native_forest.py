"""Run the standalone WebGL review build and save a real browser capture."""
import base64
import json
import os
import secrets
import shutil
import socket
import struct
import subprocess
import time
import urllib.request
from pathlib import Path

project = Path(__file__).resolve().parents[2]
build = project / "Builds/ForestMotel/WebGL"
output = project / "Builds/ForestMotel/Unity"
reports = project / "ArtSource/NativeForestAssets"
output.mkdir(parents=True, exist_ok=True)
reports.mkdir(parents=True, exist_ok=True)
index = build / "index.html"
html = index.read_text(encoding="utf-8")
needle = "}).then((unityInstance) => {"
if "window.pineForestUnityInstance" not in html:
    if needle not in html:
        raise RuntimeError("Could not add a review readiness flag to the Unity WebGL page.")
    html = html.replace(needle, needle + "\n                window.pineForestUnityInstance = unityInstance;\n                window.pineForestReady = true;", 1)
    index.write_text(html, encoding="utf-8")

chrome = Path.home() / ".cache/ms-playwright/chromium_headless_shell-1255/chrome-headless-shell-linux64/chrome-headless-shell"
port = 9222
url = "http://127.0.0.1:8767/"
profile = Path("/tmp/forest-motel-chrome-profile")
if profile.exists():
    shutil.rmtree(profile)
browser_log = reports / "chrome-webgl-runtime.log"
metrics_path = output / "forest_motel_webgl_metrics.json"
screenshot_path = output / "forest_motel_webgl.png"

command = [str(chrome), "--no-sandbox", "--disable-dev-shm-usage",
           "--enable-webgl", "--enable-unsafe-swiftshader", "--use-gl=angle",
           "--use-angle=swiftshader", "--ignore-gpu-blocklist",
           "--remote-debugging-address=127.0.0.1", f"--remote-debugging-port={port}",
           "--remote-allow-origins=*", f"--user-data-dir={profile}",
           "--window-size=1280,720", "--hide-scrollbars", "about:blank"]
env = os.environ.copy()
local_libs = Path("/tmp/pine-browser-libs/usr/lib/x86_64-linux-gnu")
if local_libs.is_dir():
    env["LD_LIBRARY_PATH"] = str(local_libs) + ":" + env.get("LD_LIBRARY_PATH", "")

chrome_process = subprocess.Popen(command, env=env, stdout=subprocess.PIPE,
                                  stderr=subprocess.STDOUT, text=True)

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

try:
    target = wait_target()
    connection = connect_websocket(target["webSocketDebuggerUrl"])
    cdp = DevTools(connection)
    cdp.call("Page.enable")
    cdp.call("Runtime.enable")
    cdp.call("Log.enable")
    cdp.call("Page.addScriptToEvaluateOnNewDocument", {"source": """
      window.__pineFrameMarks = [];
      let count = 0, last = performance.now();
      function mark(now) {
        count++;
        if (now - last >= 1000) {
          window.__pineFrameMarks.push(count * 1000 / (now - last));
          if (window.__pineFrameMarks.length > 10) window.__pineFrameMarks.shift();
          count = 0; last = now;
        }
        requestAnimationFrame(mark);
      }
      requestAnimationFrame(mark);
    """})
    cdp.call("Page.navigate", {"url": url})
    deadline = time.time() + 900
    ready = False
    while time.time() < deadline:
        result = cdp.evaluate("window.pineForestReady === true")
        if result.get("result", {}).get("value") is True:
            ready = True
            break
        time.sleep(1)
    if not ready:
        raise TimeoutError("Unity WebGL did not reach its ready state within 15 minutes.")

    cdp.call("Page.bringToFront")
    cdp.evaluate("window.focus()")
    time.sleep(2)
    page_state = cdp.evaluate("({visibility:document.visibilityState,hidden:document.hidden,focused:document.hasFocus()})")
    image = cdp.call("Page.captureScreenshot", {"format": "png",
                               "captureBeyondViewport": False}, timeout=60)
    screenshot_path.write_bytes(base64.b64decode(image["data"]))
    samples = []
    for _ in range(6):
        time.sleep(1)
        sample = cdp.evaluate("window.__pineFrameMarks.slice(-1)[0] || 0")
        samples.append(sample.get("result", {}).get("value", 0))
    memory = cdp.evaluate("({heap: performance.memory?.usedJSHeapSize || 0, "
        "unityHeap: window.pineForestUnityInstance?.Module?.HEAP8?.length || 0})")
    metric = {"url": url, "screenshot": str(screenshot_path),
              "frameRateSamples": samples,
              "medianFrameRate": sorted(samples)[len(samples) // 2],
              "browserHeapBytes": memory.get("result", {}).get("value", {}).get("heap", 0),
              "unityHeapBytes": memory.get("result", {}).get("value", {}).get("unityHeap", 0),
              "pageState": page_state.get("result", {}).get("value", {}),
              "events": cdp.events}
    metrics_path.write_text(json.dumps(metric, indent=2), encoding="utf-8")
    browser_log.write_text("\n".join(json.dumps(event) for event in cdp.events), encoding="utf-8")
    cdp.call("Input.dispatchMouseEvent", {"type": "mouseMoved", "x": 260, "y": 85})
    cdp.call("Input.dispatchMouseEvent", {"type": "mousePressed", "x": 260, "y": 85,
                                         "button": "left", "clickCount": 1})
    cdp.call("Input.dispatchMouseEvent", {"type": "mouseReleased", "x": 260, "y": 85,
                                         "button": "left", "clickCount": 1})
    time.sleep(4)
    map_image = cdp.call("Page.captureScreenshot", {"format": "png",
                         "captureBeyondViewport": False}, timeout=60)
    (output / "county_map_webgl.png").write_bytes(base64.b64decode(map_image["data"]))
    print(json.dumps({"screenshot": metric["screenshot"],
                      "frameRateSamples": samples,
                      "medianFrameRate": metric["medianFrameRate"],
                      "pageState": metric["pageState"],
                      "browserHeapBytes": metric["browserHeapBytes"],
                      "unityHeapBytes": metric["unityHeapBytes"]}, indent=2))
finally:
    if 'connection' in locals():
        connection.close()
    chrome_process.terminate()
    try:
        chrome_process.wait(timeout=5)
    except Exception:
        chrome_process.kill()
