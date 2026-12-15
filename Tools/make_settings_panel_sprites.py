#!/usr/bin/env python3
"""설정 패널(피그마 setting 프레임)의 상자 스프라이트를 굽는다.

  python3 Tools/make_settings_panel_sprites.py

출력: Assets/Resources/UI/SettingsPanel/*.png (+ 없으면 .meta 생성 — 9슬라이스 테두리 포함)
모두 2배 해상도라 씬에서는 Image.pixelsPerUnitMultiplier = 2 로 쓴다 (SettingsPanelBuilder 참고).
주사위 손잡이·닫기 X·드롭다운 화살표(dice_*.png, icon_close.png, arrow_down.png)는 피그마에서 내려받은
원본이라 여기서 만들지 않는다.
"""
import os
import uuid
from PIL import Image, ImageDraw

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "Assets", "Resources", "UI", "SettingsPanel")
SCALE = 2      # 스프라이트 해상도 배율
SS = 4         # 안티에일리어싱용 슈퍼샘플


def hex_rgb(h):
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4)) + (255,)


def box(name, size, layers, border):
    """layers: 바깥→안쪽 순서의 (색, 두께). 마지막은 (채움색, None). radius는 가장 바깥 모서리 반지름.
    border: 9슬라이스 테두리 (L, B, R, T) — 씬 단위."""
    (w, h), radius = size[:2], size[2]
    k = SCALE * SS
    img = Image.new("RGBA", (w * k, h * k), (0, 0, 0, 0))
    draw = ImageDraw.Draw(img)
    inset = 0
    for color, thickness in layers:
        r = max(radius - inset, 0)
        draw.rounded_rectangle([inset * k, inset * k, (w - inset) * k - 1, (h - inset) * k - 1], radius=r * k, fill=hex_rgb(color))
        if thickness is None:
            break
        inset += thickness
    img = img.resize((w * SCALE, h * SCALE), Image.LANCZOS)
    save(name, img, border)


def check(name, size, color):
    k = SCALE * SS
    img = Image.new("RGBA", (size * k, size * k), (0, 0, 0, 0))
    draw = ImageDraw.Draw(img)
    pts = [(14, 28), (24, 39), (42, 17)]
    width = 7
    draw.line([(x * k, y * k) for x, y in pts], fill=hex_rgb(color), width=width * k, joint="curve")
    for x, y in pts:   # 둥근 끝
        draw.ellipse([(x - width / 2) * k, (y - width / 2) * k, (x + width / 2) * k, (y + width / 2) * k], fill=hex_rgb(color))
    save(name, img.resize((size * SCALE, size * SCALE), Image.LANCZOS), (0, 0, 0, 0))


META = """fileFormatVersion: 2
guid: {guid}
TextureImporter:
  internalIDToNameTable: []
  externalObjects: {{}}
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: 0
    sRGBTexture: 1
    linearTexture: 0
    fadeOut: 0
    borderMipMap: 0
    mipMapsPreserveCoverage: 0
    alphaTestReferenceValue: 0.5
    mipMapFadeDistanceStart: 1
    mipMapFadeDistanceEnd: 3
  bumpmap:
    convertToNormalMap: 0
    externalNormalMap: 0
    heightScale: 0.25
    normalMapFilter: 0
    flipGreenChannel: 0
  isReadable: 0
  streamingMipmaps: 0
  streamingMipmapsPriority: 0
  vTOnly: 0
  ignoreMipmapLimit: 0
  grayScaleToAlpha: 0
  generateCubemap: 6
  cubemapConvolution: 0
  seamlessCubemap: 0
  textureFormat: 1
  maxTextureSize: 2048
  textureSettings:
    serializedVersion: 2
    filterMode: 1
    aniso: 1
    mipBias: 0
    wrapU: 1
    wrapV: 1
    wrapW: 0
  nPOTScale: 0
  lightmap: 0
  compressionQuality: 50
  spriteMode: 1
  spriteExtrude: 1
  spriteMeshType: 0
  alignment: 0
  spritePivot: {{x: 0.5, y: 0.5}}
  spritePixelsToUnits: 100
  spriteBorder: {{x: {l}, y: {b}, z: {r}, w: {t}}}
  spriteGenerateFallbackPhysicsShape: 1
  alphaUsage: 1
  alphaIsTransparency: 1
  spriteTessellationDetail: -1
  textureType: 8
  textureShape: 1
  singleChannelComponent: 0
  flipbookRows: 1
  flipbookColumns: 1
  maxTextureSizeSet: 0
  compressionQualitySet: 0
  textureFormatSet: 0
  ignorePngGamma: 0
  applyGammaDecoding: 0
  swizzle: 50462976
  cookieLightType: 0
  platformSettings:
  - serializedVersion: 4
    buildTarget: DefaultTexturePlatform
    maxTextureSize: 2048
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 0
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
  spriteSheet:
    serializedVersion: 2
    sprites: []
    outline: []
    customData: 
    physicsShape: []
    bones: []
    spriteID: 5e97eb03825dee720800000000000000
    internalID: 0
    vertices: []
    indices: 
    edges: []
    weights: []
    secondaryTextures: []
    spriteCustomMetadata:
      entries: []
    nameFileIdTable: {{}}
  mipmapLimitGroupName: 
  pSDRemoveMatte: 0
  userData: 
  assetBundleName: 
  assetBundleVariant: 
"""


def write_meta(path, border=(0, 0, 0, 0)):
    """없을 때만 만든다 — GUID가 바뀌면 안 되므로 기존 .meta는 건드리지 않는다."""
    meta = path + ".meta"
    if os.path.exists(meta):
        return
    l, b, r, t = (v * SCALE for v in border)
    with open(meta, "w", newline="\n") as f:
        f.write(META.format(guid=uuid.uuid4().hex, l=l, b=b, r=r, t=t))


def save(name, img, border):
    os.makedirs(OUT, exist_ok=True)
    path = os.path.join(OUT, name + ".png")
    img.save(path)
    write_meta(path, border)
    print(name, img.size, "border", border)


def main():
    # 창: 흰 바깥 띠 10 + 검은 테두리 10 + 크림 채움 (피그마 908:17/908:18, 모서리 25 → 바깥 띠 포함 35)
    box("window", (100, 100, 35), [("ffffff", 10), ("000000", 10), ("fff8ee", None)], (45, 45, 45, 45))
    # 닫기 상자 125 + 흰 바깥 띠 9 (970:310/970:312) — 고정 크기라 슬라이스 없음
    box("close_box", (143, 143, 20), [("ffffff", 9), ("000000", 10), ("e6c4f9", None)], (0, 0, 0, 0))
    box("section_graphic", (48, 48, 15), [("bd6dac", 4), ("fae3f5", None)], (18, 18, 18, 18))
    box("section_audio", (48, 48, 15), [("b16dbd", 4), ("f9e3fa", None)], (18, 18, 18, 18))
    box("tag_graphic", (36, 36, 10), [("85397b", 4), ("f9c4f2", None)], (14, 14, 14, 14))
    box("tag_audio", (36, 36, 10), [("833985", 4), ("e9c4f9", None)], (14, 14, 14, 14))
    box("field", (32, 32, 9), [("440e4f", 4), ("fff8ee", None)], (12, 12, 12, 12))
    # 슬라이더: 높이 26 알약 — 좌우만 슬라이스
    box("slider_track", (32, 26, 13), [("4f0e39", 4), ("fff8ee", None)], (13, 0, 13, 0))
    box("slider_fill_bgm", (32, 26, 13), [("4f0e39", 4), ("ff9adb", None)], (13, 0, 13, 0))
    box("slider_fill_sfx", (32, 26, 13), [("4f0e39", 4), ("d79aff", None)], (13, 0, 13, 0))
    # 하단 버튼: 높이 96 알약, 테두리 7
    box("button_save", (104, 96, 48), [("6d0044", 7), ("ffceec", None)], (48, 0, 48, 0))
    box("button_exit", (104, 96, 48), [("6d0044", 7), ("d1ceff", None)], (48, 0, 48, 0))
    check("check", 55, "440e4f")


if __name__ == "__main__":
    main()
