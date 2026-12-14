"""
A stand-in for TikFinity's local WebSocket (ws://localhost:21213/), for testing the game's TikFinity Event Source
without a real TikTok LIVE. Standard library only.

It sends messages in the shape TikFinity forwards (TikTok-Live-Connector events): {"event": ..., "data": {...}}.

Usage:
    python tools/fake-tikfinity.py                 # interactive: type commands, see "help"
    python tools/fake-tikfinity.py --script demo   # sends a short scripted demo, then stays interactive
    python tools/fake-tikfinity.py --port 21213

Commands (interactive):
    join N        N new viewers type "katıl"
    chat TEXT     a viewer types TEXT
    gift COINS    a single (non-streak) gift worth COINS
    streak N      one viewer sends a rose streak of N (1 coin each), the last message marked ended
    raw JSON      send JSON exactly as typed
    drop          close every connection (the game should show DISCONNECTED, then reconnect)
    quit
"""

import argparse
import base64
import hashlib
import json
import socket
import struct
import threading
import time

GUID = "258EAFA5-E914-47DA-95CA-C5AB0DC85B11"
NAMES = ["Ayşe", "Mehmet", "Zeynep", "Emre", "Şule", "İlker", "Öykü", "Çağla", "Ümit", "Ilgın"]

clients = []
clients_lock = threading.Lock()
next_viewer = [0]


def handshake(conn):
    request = b""
    while b"\r\n\r\n" not in request:
        chunk = conn.recv(4096)
        if not chunk:
            raise ConnectionError("closed during handshake")
        request += chunk
    headers = {}
    for line in request.decode("latin-1").split("\r\n")[1:]:
        if ":" in line:
            name, value = line.split(":", 1)
            headers[name.strip().lower()] = value.strip()
    key = headers["sec-websocket-key"]
    accept = base64.b64encode(hashlib.sha1((key + GUID).encode()).digest()).decode()
    conn.sendall(
        "HTTP/1.1 101 Switching Protocols\r\nUpgrade: websocket\r\nConnection: Upgrade\r\n"
        f"Sec-WebSocket-Accept: {accept}\r\n\r\n".encode()
    )


def frame(text):
    payload = text.encode("utf-8")
    header = bytearray([0x81])  # FIN + text frame
    if len(payload) < 126:
        header.append(len(payload))
    elif len(payload) < 65536:
        header.append(126)
        header += struct.pack(">H", len(payload))
    else:
        header.append(127)
        header += struct.pack(">Q", len(payload))
    return bytes(header) + payload


def serve(port):
    server = socket.socket(socket.AF_INET, socket.SOCK_STREAM)
    server.setsockopt(socket.SOL_SOCKET, socket.SO_REUSEADDR, 1)
    server.bind(("127.0.0.1", port))
    server.listen()
    print(f"[fake-tikfinity] listening on ws://localhost:{port}/")
    while True:
        conn, address = server.accept()
        try:
            handshake(conn)
        except (OSError, KeyError, ConnectionError) as error:
            print(f"[fake-tikfinity] handshake failed: {error}")
            conn.close()
            continue
        with clients_lock:
            clients.append(conn)
        print(f"[fake-tikfinity] game connected from {address[0]}:{address[1]}")


def broadcast(message):
    text = json.dumps(message, ensure_ascii=False)
    with clients_lock:
        for conn in list(clients):
            try:
                conn.sendall(frame(text))
            except OSError:
                clients.remove(conn)
    return text


def drop_all():
    with clients_lock:
        for conn in clients:
            try:
                conn.sendall(bytes([0x88, 0]))  # Close frame
                conn.close()
            except OSError:
                pass
        clients.clear()


def new_viewer():
    next_viewer[0] += 1
    n = next_viewer[0]
    name = NAMES[n % len(NAMES)]
    # Real TikTok ids have 19 digits: more than a double holds exactly, which the game must survive.
    return {"userId": str(7000000000000000000 + n), "uniqueId": f"fake_{n}", "nickname": f"{name} {n}"}


def chat(viewer, text):
    return broadcast({"event": "chat", "data": dict(viewer, comment=text)})


def gift(viewer, coins, count, ended, streakable, gift_id="5655", name="Rose"):
    data = dict(viewer, giftId=gift_id, giftName=name, diamondCount=coins, repeatCount=count,
                repeatEnd=ended, giftType=1 if streakable else 2)
    return broadcast({"event": "gift", "data": data})


def run(command):
    parts = command.strip().split(" ", 1)
    verb = parts[0].lower()
    arg = parts[1] if len(parts) > 1 else ""
    if verb == "join":
        for _ in range(int(arg or 1)):
            chat(new_viewer(), "katıl")
    elif verb == "chat":
        chat(new_viewer(), arg or "merhaba")
    elif verb == "gift":
        gift(new_viewer(), int(arg or 100), 1, True, streakable=False, gift_id="crown", name="Crown")
    elif verb == "streak":
        viewer, total = new_viewer(), int(arg or 15)
        for i in range(1, total + 1):
            gift(viewer, 1, i, i == total, streakable=True)
            time.sleep(0.15)
    elif verb == "raw":
        broadcast(json.loads(arg))
    elif verb == "drop":
        drop_all()
        print("[fake-tikfinity] dropped every connection")
    elif verb == "help":
        print(__doc__)
    elif verb:
        print("unknown command; type help")
    with clients_lock:
        connected = len(clients)
    if verb and verb not in ("help", "drop"):
        print(f"[fake-tikfinity] sent to {connected} connection(s)")


def main():
    parser = argparse.ArgumentParser(description="Fake TikFinity WebSocket for testing Marble Rush.")
    parser.add_argument("--port", type=int, default=21213)
    parser.add_argument("--script", choices=["demo"], help="send a scripted demo once a game connects")
    parser.add_argument("--exit-after-script", action="store_true", help="quit after the script (for automated checks)")
    args = parser.parse_args()

    threading.Thread(target=serve, args=(args.port,), daemon=True).start()

    if args.script == "demo":
        while True:
            with clients_lock:
                if clients:
                    break
            time.sleep(0.1)
        for command in ["join 3", "chat merhaba", "streak 12", "gift 100", "raw {\"event\":\"like\",\"data\":{}}"]:
            print(f"> {command}")
            run(command)
        if args.exit_after_script:
            time.sleep(0.5)
            return

    print("type help for commands")
    while True:
        try:
            command = input("> ")
        except EOFError:
            return
        if command.strip().lower() in ("quit", "exit"):
            return
        run(command)


if __name__ == "__main__":
    main()
