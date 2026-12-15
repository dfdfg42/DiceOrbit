#!/usr/bin/env python3
"""캐릭터 선택 화면(피그마 character_select_screen, node 970:133)의 스프라이트를 정리해 넣는다.

  python3 Tools/make_character_select_sprites.py <피그마에서 내려받은 폴더> [미리보기.png]

입력 폴더: 원본 이미지 png(cloud_bg, char, cushion, cloud_front, bottle_*, line_*, cloud_*)와
  svg/ 아래 피그마 노드 SVG(rainbow, hand, desk, sparkles, stars, title, talk, z1, z2, light, light1, light2).
  SVG는 rsvg-convert로 래스터화한다 (피그마의 PNG 내보내기는 배경이 불투명이라 쓰지 않는다).
출력: Assets/Resources/UI/CharacterSelect/*.png (+ 없으면 .meta 생성)

원본을 그대로 복사하되 다음만 손본다.
  - title_chip / talk_bubble: 글자는 게임에서 TMP로 쓰므로 글자 자리를 바탕색으로 덮는다.
  - stars_left / stars_right: 한 장인 모서리 별 묶음을 좌우로 자른다 (2048 텍스처 한도).
  - bottle_shadow: 피그마의 multiply 타원 3개. uGUI에는 multiply가 없어, 고정 배경 위에 곱한 결과를 구워 넣는다.
  - line_warrior_*: 피그마에 전사 실루엣이 없어 기존 전사 스프라이트의 외곽으로 같은 모양(단색 + 흰 테두리)을 만든다.
    전사는 다른 선택지가 쓰지 않는 병 색을 쓰므로 색마다 한 장씩.
"""
import io
import os
import re
import subprocess
import sys
from PIL import Image, ImageChops, ImageDraw, ImageFilter
import make_settings_panel_sprites as base

base.OUT = os.path.join(base.ROOT, "Assets", "Resources", "UI", "CharacterSelect")
WARRIOR_SOURCE = os.path.join(base.ROOT, "Assets", "Sprites", "캐릭터 선택화면", "전사.png")

# 병 색 묶음: 이름 → (피그마 원본 접미사, 실루엣 채움색)
SETS = {"pink": ("alch", (190, 112, 183)), "purple": ("mage", (163, 107, 183)), "blue": ("rogue", (118, 116, 184))}
LINES = {"alch": "line_alchemist", "mage": "line_mage", "rogue": "line_rogue"}


def save(name, img):
    base.save(name, img.convert("RGBA"), (0, 0, 0, 0))


def svg(src, name, zoom):
    """svg/<name>.svg를 zoom배로 래스터화."""
    with open(os.path.join(src, "svg", name + ".svg"), encoding="utf-8") as f:
        text = f.read()
    # 묶음을 내보낸 SVG는 맨 앞에 피그마 캔버스색(#1E1E1E) 바탕 사각형이 깔려 있다 — 뺀다
    text = re.sub(r'<rect width="[\d.]+" height="[\d.]+" fill="#1E1E1E"/>', "", text, count=1)
    png = subprocess.run(["rsvg-convert", "-z", str(zoom)], input=text.encode("utf-8"), check=True, capture_output=True).stdout
    return Image.open(io.BytesIO(png)).convert("RGBA")


def cover(img, box, at):
    """box 영역을 at 위치의 픽셀 색으로 덮는다 (글자 지우기)."""
    out = img.convert("RGBA")
    ImageDraw.Draw(out).rectangle(box, fill=out.getpixel(at))
    return out


def backdrop(src):
    """병 아래에 깔리는 고정 배경을 1920x1080으로 합성한다 (그림자 굽기·미리보기용)."""
    canvas = Image.new("RGBA", (1920, 1080), (0xDA, 0xCD, 0xFC, 255))

    def put(img, x, y, size=None):
        img = img.convert("RGBA")
        if size:
            img = img.resize(size, Image.LANCZOS)
        layer = Image.new("RGBA", canvas.size, (0, 0, 0, 0))
        layer.paste(img, (round(x), round(y)))          # 화면 밖으로 나가는 그림도 받는다
        canvas.alpha_composite(layer)

    raw = lambda n: Image.open(os.path.join(src, n + ".png"))
    put(svg(src, "rainbow", 1), 134.44, -126)
    put(raw("cloud_bg"), 0, 0)
    put(raw("char"), 145, 0, (1749, 984))
    put(raw("cushion"), 25, 3, (1749, 984))
    put(svg(src, "hand", 1), 574.3, 396.52)
    put(svg(src, "desk", 1), 109, 714)
    put(raw("cloud_front"), 0, 0)
    return canvas


def bottle_shadow(back):
    """(352,855) 1196x126 안의 타원 3개(#EDCEE7)를 배경에 multiply한 결과."""
    w, h, ss = 1196, 126, 4
    region = back.crop((352, 855, 352 + w, 855 + h)).convert("RGB")
    tint = Image.new("RGB", (w, h), (0xED, 0xCE, 0xE7))
    mask = Image.new("L", (w * ss, h * ss), 0)
    draw = ImageDraw.Draw(mask)
    for cx in (197, 598, 999):
        draw.ellipse([(cx - 197) * ss, 0, (cx + 197) * ss - 1, h * ss - 1], fill=255)
    out = ImageChops.multiply(region, tint).convert("RGBA")
    out.putalpha(mask.resize((w, h), Image.LANCZOS))
    return out


def warrior_line(color):
    """전사 스프라이트의 외곽 → 단색 실루엣 + 흰 테두리. 2배 해상도, 씬에서는 286 x 약 236."""
    src = Image.open(WARRIOR_SOURCE).convert("RGBA")
    src = src.crop(src.getbbox())
    edge = 10                                   # 흰 테두리 5 (2배)
    width = 286 * 2 - edge * 2
    body = src.resize((width, round(src.height * width / src.width)), Image.LANCZOS).getchannel("A")
    body = body.point(lambda a: 255 if a > 40 else 0).filter(ImageFilter.GaussianBlur(1.2))
    size = (body.width + edge * 2, body.height + edge * 2)
    fill = Image.new("L", size, 0)
    fill.paste(body, (edge, edge))
    outline = fill.filter(ImageFilter.MaxFilter(edge * 2 + 1)).filter(ImageFilter.GaussianBlur(1.2))
    out = Image.new("RGBA", size, (255, 255, 255, 0))
    out.putalpha(outline)
    out.paste(Image.new("RGBA", size, color + (255,)), (0, 0), fill)
    return out


def main():
    src = sys.argv[1]
    raw = lambda n: Image.open(os.path.join(src, n + ".png"))

    for name in ("cloud_bg", "char", "cushion", "cloud_front"):
        save(name, raw(name))
    for name in ("rainbow", "desk", "sparkles"):            # 큰 그림은 1배 (2048 텍스처 한도)
        save(name, svg(src, name, 1))
    save("hand", svg(src, "hand", 2))
    for out, name in (("z_small", "z1"), ("z_big", "z2"), ("light_left", "light"), ("light_top", "light1"), ("light_right", "light2")):
        save(out, svg(src, name, 2))

    stars = svg(src, "stars", 2)                # 2배, 원점 (44,857)
    save("stars_left", stars.crop((0, 0, 442, 408)))
    save("stars_right", stars.crop((3326, 0, 3682, 408)))

    save("title_chip", cover(svg(src, "title", 2), (310, 74, 720, 176), (300, 120)))     # "캐릭터 선택"
    save("talk_bubble", cover(svg(src, "talk", 2), (90, 56, 720, 252), (60, 60)))        # 말풍선 두 줄

    back = backdrop(src)
    save("bottle_shadow", bottle_shadow(back))

    for color, (suffix, fill) in SETS.items():
        save("bottle_" + color, raw("bottle_" + suffix))
        save("cloud_" + color, raw("cloud_" + suffix))
        save(LINES[suffix], raw("line_" + suffix))
        save("line_warrior_" + color, warrior_line(fill))

    if len(sys.argv) > 2:
        back.save(sys.argv[2])


if __name__ == "__main__":
    main()
