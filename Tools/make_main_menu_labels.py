#!/usr/bin/env python3
"""메인 화면 메뉴 버튼의 라벨 이미지와 눌림 스프라이트를 다시 굽는다.

  python3 Tools/make_main_menu_labels.py [--weight Bold|Light]

- 라벨 4종(label_*.png): Assets/Fonts/MaplestoryFont_TTF 폰트로 2배 해상도, 투명 배경.
  모든 라벨이 같은 높이(줄 상자)라 씬에서 같은 y에 두면 기준선이 맞는다.
- button_pill_pressed.png: button_pill.png의 테두리/안쪽을 어두운 색으로 다시 칠한다 (모양·안티에일리어싱 유지).
출력 크기가 바뀌면 MainMenu 씬의 Label sizeDelta(= 픽셀 크기 / 2)도 맞춰야 한다 — 실행 결과에 찍힌다.
"""
import argparse
import os
from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "Assets", "Sprites", "메인화면", "main_screen")
FONT_DIR = os.path.join(ROOT, "Assets", "Fonts", "MaplestoryFont_TTF")

SCALE = 2                    # 스프라이트 해상도 배율 (씬 좌표 1 = 2px)
FONT_PX = 44 * SCALE         # 씬 기준 44px (피그마 원본 라벨 크기)
INK = (137, 40, 75)          # 라벨 글자색 (피그마 원본과 동일)
PAD = 2 * SCALE              # 필터링 번짐 방지용 투명 여백

LABELS = {
    "label_start": "Start game",
    "label_continue": "Continue",
    "label_settings": "Settings",
    "label_quit": "Quit",
}

# 눌림 색: 기본 테두리(171,46,95)·흰 안쪽보다 확실히 어둡게
BORDER_NORMAL = (171, 46, 95)
PRESSED_BORDER = (104, 24, 56)
PRESSED_FILL = (201, 122, 155)
BORDER_MID = 22              # button_pill.png에서 테두리 띠의 중심선까지 거리(px)


def make_labels(weight):
    font = ImageFont.truetype(os.path.join(FONT_DIR, f"Maplestory {weight}.ttf"), FONT_PX)
    ascent, descent = font.getmetrics()
    height = ascent + descent + PAD * 2
    cap_top = font.getbbox("C")[1]
    # 대문자 높이의 가운데가 이미지 중심에서 얼마나 아래에 있는지 (씬 단위) — Label y에 더하면 대문자가 버튼 중심에 온다
    print(f"cap center offset: {((cap_top + ascent) / 2 + PAD - height / 2) / SCALE:g}")
    for name, text in LABELS.items():
        left, _, right, _ = font.getbbox(text)
        width = right - left + PAD * 2
        mask = Image.new("L", (width, height), 0)
        ImageDraw.Draw(mask).text((PAD - left, PAD), text, font=font, fill=255)
        img = Image.new("RGBA", (width, height), INK + (0,))   # 투명 영역도 글자색 — 가장자리에 흰 테가 안 생긴다
        img.putalpha(mask)
        img.save(os.path.join(OUT, name + ".png"))
        print(f"{name}.png {width}x{height} -> sizeDelta {width / SCALE:g} x {height / SCALE:g}")


def make_pressed():
    src = Image.open(os.path.join(OUT, "button_pill.png")).convert("RGBA")
    w, h = src.size
    radius = h / 2
    px = src.load()
    out = Image.new("RGBA", src.size)
    po = out.load()
    span = 255 - BORDER_NORMAL[1]
    for y in range(h):
        for x in range(w):
            r, g, b, a = px[x, y]
            t = min(1.0, max(0.0, (255 - g) / span))          # 테두리 색 비율 (초록 채널 기준)
            # 알약 바깥선까지의 거리 → 테두리 중심선 안쪽이면 '안쪽 채움', 바깥이면 흰 띠
            cx = min(max(x + 0.5, radius), w - radius)
            dist_edge = radius - ((x + 0.5 - cx) ** 2 + (y + 0.5 - radius) ** 2) ** 0.5
            base = PRESSED_FILL if dist_edge > BORDER_MID else (255, 255, 255)
            po[x, y] = tuple(round(base[i] * (1 - t) + PRESSED_BORDER[i] * t) for i in range(3)) + (a,)
    out.save(os.path.join(OUT, "button_pill_pressed.png"))
    print("button_pill_pressed.png", out.size)


if __name__ == "__main__":
    ap = argparse.ArgumentParser()
    ap.add_argument("--weight", default="Light", choices=["Bold", "Light"])
    args = ap.parse_args()
    make_labels(args.weight)
    make_pressed()
