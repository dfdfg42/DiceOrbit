#!/usr/bin/env node
/* 탑 도입 연출(피그마 1012:82 ~ 1018:398)과 노드 선택 화면(1069:15)의 스프라이트를 굽는다.

     node Tools/make_tower_intro_sprites.mjs <피그마에서 내려받은 폴더> [크롬 실행 파일]

   출력: Assets/Resources/UI/TowerIntro/*.png, Assets/Resources/UI/NodeMap/*.png (+ 없으면 .meta)

   움직이지 않는 층은 겹치기 모드(plus-lighter·overlay·multiply)까지 포함해 크롬으로 한 장에 합친다.
   uGUI에는 그런 겹치기가 없고, 프로젝트가 Linear 색 공간이라 반투명을 겹치면 디자인과 색이 달라진다. */
import { execFile } from "node:child_process";
import { randomUUID } from "node:crypto";
import fs from "node:fs";
import os from "node:os";
import path from "node:path";
import { fileURLToPath } from "node:url";
import { promisify } from "node:util";

const run = promisify(execFile);
const root = path.dirname(path.dirname(fileURLToPath(import.meta.url)));
const res = path.join(root, "Assets", "Resources", "UI");
const template = fs.readFileSync(path.join(res, "CharacterSelect", "bottle_pink.png.meta"), "utf8").replace(/\r\n/g, "\n");
const src = process.argv[2];
const chrome = process.argv[3] ?? "C:/Program Files/Google/Chrome/Application/chrome.exe";
if (!src) throw new Error("피그마에서 내려받은 폴더를 넘겨 주세요");

const url = (n) => "file:///" + path.resolve(src, n).replaceAll("\\", "/");
const box = (x, y, w, h, css = "", inner = "") => `<div style="left:${x}px;top:${y}px;width:${w}px;height:${h}px;${css}">${inner}</div>`;
const pic = (n, x, y, w, h, css = "") => box(x, y, w, h, "", `<img src="${url(n)}" style="left:0;top:0;width:100%;height:100%;${css}">`);
const crop = (n, x, y, w, h, l, t, iw, ih) => box(x, y, w, h, "overflow:hidden", `<img src="${url(n)}" style="left:${l}%;top:${t}%;width:${iw}%;height:${ih}%">`);
const grad = (...stops) => `background:linear-gradient(180deg,${stops.join(",")});`;
const pinkGlow = (y) => box(0, y, 1920, 463, "mix-blend-mode:plus-lighter;background:linear-gradient(180.366deg,rgba(0,0,0,.8) 1.2908%,rgba(230,128,255,.8) 129.95%)");
const baseScene = (sky, tower, stars) => box(0, 0, 1920, 1080, sky) + stars
  + crop("base_cloud.png", 0, 448, 1920, 632, 0, -70.89, 100, 170.89) + pic(tower, 0, 0, 1920, 1080) + pinkGlow(617);
const starC = pic("star_c.svg", 76, 36, 1758.388, 380);

/* 카메라가 훑어 내려오는 긴 탑: 도착 화면(base_dawn) 위로 이어지는 꼭대기까지의 탑.
   탑 그림에는 하늘이 함께 칠해져 있어, 가장자리에서 번져 들어가며 윤곽선 바깥을 지운다(별은 남는다).
   배치는 도착 화면의 처마·문·리본과 겹치게 맞춘 값이고, 처마 바로 위에서 흐려져 도착 화면에 섞인다. */
const TALL_TOP = 2340, TALL_HEIGHT = 2496;
const keyedTower = `<canvas id="tower" width="1920" height="3305" style="position:absolute;left:0;top:4.11%;width:100%;height:86.22%"></canvas><script>
  const img = new Image();
  img.onload = () => {
    const W = 1920, H = 3305, g = document.getElementById("tower").getContext("2d");
    g.drawImage(img, 0, 0, W, H);
    const data = g.getImageData(0, 0, W, H), d = data.data, seen = new Uint8Array(W * H), stack = [];
    const push = (p) => { if (!seen[p]) { seen[p] = 1; stack.push(p); } };
    for (let x = 0; x < W; x++) push(x);
    for (let y = 0; y < 2600; y++) { push(y * W); push(y * W + W - 1); }
    for (const [x, y] of SKY_POCKETS) push(y * W + x);
    while (stack.length) {
      const p = stack.pop(), x = p % W, y = (p - x) / W, i = p * 4;
      for (const q of [x > 0 ? p - 1 : -1, x < W - 1 ? p + 1 : -1, y > 0 ? p - W : -1, y < H - 1 ? p + W : -1]) {
        if (q < 0 || seen[q]) continue;
        const j = q * 4;
        if (Math.abs(d[i] - d[j]) + Math.abs(d[i + 1] - d[j + 1]) + Math.abs(d[i + 2] - d[j + 2]) <= 9) push(q);
      }
    }
    // 하늘과 맞닿은 윤곽선 테두리에는 하늘색이 섞여 있다 — 선 색으로 바꾸고 섞인 만큼만 비친다
    for (let p = 0; p < W * H; p++) if (seen[p]) d[p * 4 + 3] = 0;
    const LINE = [160, 14, 112];
    for (let pass = 0; pass < 4; pass++) {
      const edge = [];
      for (let y = 1; y < H - 1; y++) for (let x = 1; x < W - 1; x++) {
        const p = y * W + x;
        if (!seen[p] && (seen[p - 1] || seen[p + 1] || seen[p - W] || seen[p + W])) edge.push(p);
      }
      for (const p of edge) {
        const i = p * 4;
        seen[p] = 1;
        if (d[i] > 245 && d[i + 1] > 240 && d[i + 2] > 240) continue;       // 별
        const cover = Math.max(0, Math.min(1, (235 - d[i + 1]) / (235 - LINE[1])));
        if (cover > 0.95) continue;
        d[i] = LINE[0]; d[i + 1] = LINE[1]; d[i + 2] = LINE[2]; d[i + 3] = 255 * cover;
      }
    }
    g.putImageData(data, 0, 0);
  };
  const SKY_POCKETS = [];
  img.src = "${url("map_tower.png")}";
</script>`;

const BAKED = {
  "TowerIntro/tall_tower": [1920, TALL_HEIGHT, box(0, 0, 1920, TALL_HEIGHT, `overflow:hidden;-webkit-mask-image:linear-gradient(#000 ${TALL_TOP + 80}px,transparent ${TALL_TOP + 145}px)`,
    box(0, 0, 1920, 3305, `transform-origin:0 0;transform:matrix(1,0,0,.891,-32,${TALL_TOP - 2089})`,
      box(-81.48 + (2086.926 - 1993.026) / 2, -478.41 + (4278.445 - 4235.075) / 2, 1993.026, 4235.075, "transform:rotate(-1.28deg)", keyedTower)))],
  "TowerIntro/tall_sky": [8, 1024, box(0, 0, 8, 1024, grad("#a58fe6", "#cbadf3"))],
  "TowerIntro/sky_dawn": [8, 1080, box(0, -40, 8, 1080, grad("#cbadf3 14.769%", "#febbd9 49.154%", "#ffe0a2 66.207%")) + box(0, 1039, 8, 41, "background:#ffe0a2")],
  "TowerIntro/sky_glow": [8, 1080, box(0, -40, 8, 1080, grad("#ddc3ff 14.769%", "#ffcde3 49.154%", "#ffebc3 66.207%")) + box(0, 1039, 8, 41, "background:#ffebc3")],
  "TowerIntro/light": [8, 512, box(0, 0, 8, 512, "background:linear-gradient(0deg,#fff 32.131%,rgba(255,255,255,0) 97.1%)")],
  "TowerIntro/streak": [8, 512, box(0, 0, 8, 256, "background:linear-gradient(0deg,#fff 32.131%,rgba(255,255,255,0) 97.1%)")
    + box(0, 256, 8, 256, "background:linear-gradient(180deg,#fff 32.131%,rgba(255,255,255,0) 97.1%)")],
  "TowerIntro/stars_far": [1660, 380, pic("star_a.svg", 0, 0, 1659, 380)],
  "TowerIntro/base_dawn": [1920, 1080, baseScene(grad("#cbadf3 14.769%", "#febbd9 39.37%", "#ffe0a2 51.95%"), "base_tower.png", starC)],
  "TowerIntro/base_day": [1920, 1080, baseScene(grad("#ade8f3 14.769%", "#fdf7d9 39.37%", "#ffffff 51.95%"), "base_tower2.png", pic("star_a.svg", 156, 140, 1659, 380) + starC)],
  "TowerIntro/platform": [1216, 304, crop("platform.png", 0, 0, 1215, 302, -28.07, -257.62, 158.02, 357.62)],
  // 그림자 여백 10
  "TowerIntro/characters": [1148, 496, pic("characters.png", 10, 10, 1127, 475, "filter:drop-shadow(3px 4px 1.5px #00000059)")],
  "TowerIntro/prompt": [768, 216, box(10, 10, 747, 194, "border-radius:25px;filter:drop-shadow(4px 4px 2px rgba(0,0,0,.51))",
    box(-7, -7, 761, 208, "border-radius:32px;background:#fff") + box(0, 0, 747, 194, "border-radius:25px;background:#fff8f3;border:10px solid #000"))],
  "TowerIntro/arrow": [152, 120, pic("arrow.svg", 0, 0, 150.767, 119.386)],
  "NodeMap/background": [1920, 3304, box(0, 0, 1920, 3305, "isolation:isolate;overflow:hidden",
    box(0, 0, 1920, 3305, grad("#cbadf3 14.769%", "#febbd9 39.37%", "#ffe0a2 51.95%", "#fff7e6 72.917%"))
    + pic("star_c.svg", 76, 2261, 1758.388, 380) + crop("base_cloud.png", 0, 2673, 1920, 632, 0, -70.89, 100, 170.89)
    + pic("base_tower.png", 4, 2400, 1920, 1080)
    + box(-81.48 + (2086.926 - 1993.026) / 2, -478.41 + (4278.445 - 4235.075) / 2, 1993.026, 4235.075, "transform:rotate(-1.28deg);overflow:hidden",
      `<img src="${url("map_tower.png")}" style="left:0;top:4.11%;width:100%;height:86.22%">`)
    + pinkGlow(2842) + pic("base_front.png", 0, 2245, 1920, 1080)
    + box(0, 0, 1920, 3305, "background:#0000007a;mix-blend-mode:overlay") + box(0, 0, 1920, 3305, "background:#00000066;mix-blend-mode:multiply"))],
  "NodeMap/dot": [48, 48, box(2, 2, 44, 44, "border-radius:50%;background:#fff")],
};
const COPIED = {
  TowerIntro: ["far_back", "far_mid", "glow_back", "glow_mid", "cloud_white", "cloud_near", "tower_shadow", "tower_color", "tower_big", "tower_white", "base_front"],
  NodeMap: ["node_battle", "node_boss", "node_event", "node_rest", "node_shop"],
};

function meta(file, height) {
  if (fs.existsSync(file + ".meta")) return;
  let text = template.replace(/^guid: .*/m, "guid: " + randomUUID().replaceAll("-", "")).replace(/spriteBorder: .*/, "spriteBorder: {x: 0, y: 0, z: 0, w: 0}");
  if (height > 2048) text = text.replace(/maxTextureSize: \d+/g, "maxTextureSize: 4096");
  fs.writeFileSync(file + ".meta", text);
}

const work = fs.mkdtempSync(path.join(os.tmpdir(), "tower-sprites-"));
for (const dir of Object.keys(COPIED)) {
  fs.mkdirSync(path.join(res, dir), { recursive: true });
  for (const n of COPIED[dir]) { const f = path.join(res, dir, n + ".png"); fs.copyFileSync(path.join(src, n + ".png"), f); meta(f, 0); }
}
async function bake([name, [w, h, body]], i) {
  const page = path.join(work, `${i}.html`), file = path.join(res, name + ".png");
  fs.writeFileSync(page, `<!doctype html><meta charset="utf-8"><style>html,body{margin:0;overflow:hidden}div,img{position:absolute;box-sizing:border-box;display:block;max-width:none}</style>`
    + `<div style="left:0;top:0;width:${w}px;height:${h}px;overflow:hidden">${body}</div>`);
  await run(chrome, ["--headless=new", "--disable-gpu", "--allow-file-access-from-files", "--hide-scrollbars", "--force-device-scale-factor=1",
    "--default-background-color=00000000", "--virtual-time-budget=6000", "--user-data-dir=" + path.join(work, "p" + i),
    `--window-size=${w},${h}`, "--screenshot=" + file, "file:///" + page.replaceAll("\\", "/")], { timeout: 60000 });
  const png = fs.readFileSync(file), got = [png.readUInt32BE(16), png.readUInt32BE(20)];
  if (got[0] !== w || got[1] !== h) throw new Error(`${name}: ${got} ≠ ${w},${h}`);
  meta(file, h);
}
const queue = Object.entries(BAKED).map((job, i) => () => bake(job, i));
await Promise.all([1, 2, 3, 4].map(async () => { while (queue.length) await queue.shift()(); }));
console.log(`${Object.keys(BAKED).length}장 굽고 ${Object.values(COPIED).flat().length}장 복사 → ${res}`);
