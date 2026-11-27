# Run OUTSIDE TouchDesigner:  python fake_shadow_sender.py
# Sends a fake "shadow skyline" to Unity on port 7000 so you can test the
# Unity game WITHOUT the projector, webcam or TouchDesigner.
# The skyline slowly drifts, so you can also see live level changes.
# Stop it (Ctrl+C) before running the real TouchDesigner sender.
import math
import socket
import time

W, H = 64, 36
TARGET = ('127.0.0.1', 7000)
FPS = 30

sock = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
print(f'Sending fake {W}x{H} shadows to {TARGET} at {FPS} fps... (Ctrl+C to stop)')

t0 = time.time()
while True:
    t = time.time() - t0
    grid = bytearray(W * H)
    for x in range(W):
        # "buildings": blocky heights from a few sine waves, plus a slow drift
        col = x // 4
        height = 4 + int(6 + 5 * math.sin(col * 1.7) + 3 * math.sin(col * 0.6 + t * 0.3))
        if 28 <= x < 32:
            height = 0                       # a gap to jump over
        for y in range(H - height, H):       # row 0 = top, so ground fills the bottom rows
            grid[y * W + x] = 1
    # a floating "hand shadow" platform that moves up and down
    py = int(14 + 4 * math.sin(t * 0.8))
    for x in range(38, 48):
        grid[py * W + x] = 1
        grid[(py + 1) * W + x] = 1
    sock.sendto(bytes([W & 0xFF, W >> 8, H & 0xFF, H >> 8]) + bytes(grid), TARGET)
    time.sleep(1 / FPS)
