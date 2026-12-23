#!/usr/bin/env node
/* 캐릭터 상세 화면(피그마 984:28 / 987:456 / 987:616 / 987:776)의 스프라이트를 굽는다.

     node Tools/make_character_detail_sprites.mjs <피그마에서 내려받은 폴더> [크롬 실행 파일]

   입력 폴더: face_* / passive_* / active_* / full_* (alch, warr, mage, rogue), heart, icon_dice, icon_hit, sparkle .png,
     bullet.svg, btn.svg(Select 버튼 묶음 986:330의 SVG 내보내기).
   출력: Assets/Resources/UI/CharacterDetail/*.png (+ 없으면 .meta 생성 — 9슬라이스 테두리 포함)

   아이콘은 원본 그대로 복사하고 다음만 새로 굽는다 (그리기는 헤드리스 크롬의 캔버스가 맡는다).
     - art_*: 전신 그림 + 그림자(8,3 흐림 12, 검정 70%). 사방 30px 여백을 더한 960x1260.
     - select_*: 버튼. 글자 외곽선은 런타임 TMP 머티리얼로는 빌드에서 빠질 수 있어 글자째 굽는다. 2배.
     - box_* / pill_* / field: 테두리 상자. 2배라 씬에서 pixelsPerUnitMultiplier = 2 로 쓴다. */
import { execFileSync } from "node:child_process";
import { randomUUID } from "node:crypto";
import fs from "node:fs";
import os from "node:os";
import path from "node:path";
import { fileURLToPath } from "node:url";

const root = path.dirname(path.dirname(fileURLToPath(import.meta.url)));
const out = path.join(root, "Assets", "Resources", "UI", "CharacterDetail");
const metaTemplate = path.join(root, "Assets", "Resources", "UI", "CharacterSelect", "bottle_pink.png.meta");
const src = process.argv[2];
const chrome = process.argv[3] ?? "C:/Program Files/Google/Chrome/Application/chrome.exe";
if (!src) throw new Error("피그마에서 내려받은 폴더를 넘겨 주세요");

const CHARS = ["alch", "warr", "mage", "rogue"];
const ART_MARGIN = 30, ART_WIDTH_ON_SCREEN = { alch: 598, warr: 597, mage: 648, rogue: 655 };
const BUTTONS = { mage: ["#DCA7F3", "#5D1D72"], alch: ["#F3A7C8", "#721D56"], warr: ["#F3A7A7", "#721D1D"], rogue: ["#A7E7F3", "#1D4972"] };
// 이름: [채움, 테두리색, 테두리 두께, 반지름, 폭, 높이]
const BOXES = {
  box_icon: ["#FFFFFF", "#A862B2", 5, 10, 165, 164],
  box_mage: ["#FCEAFF", "#A862B2", 5, 10, 165, 164],
  box_alch: ["#FFEAF1", "#B26285", 5, 10, 165, 164],
  box_warr: ["#FFEAEA", "#B26262", 5, 10, 165, 164],
  box_rogue: ["#EAF7FF", "#6291B2", 5, 10, 165, 164],
  field: ["#FCEAFF", "#8D62B2", 4, 8, 40, 65],
  pill_mage: ["#FBEAFF", "#8D62B2", 4, 27.5, 62, 55],
  pill_alch: ["#FFEAFC", "#B262A4", 4, 27.5, 62, 55],
  pill_warr: ["#FFEAEA", "#B26262", 4, 27.5, 62, 55],
  pill_rogue: ["#EAFAFF", "#6287B2", 4, 27.5, 62, 55],
  pill_passive_alch: ["#FBEAFF", "#B262A4", 4, 27.5, 62, 55],
};

const svgUri = (text) => "data:image/svg+xml;base64," + Buffer.from(text).toString("base64");
const jobs = [];

for (const [name, [fill, stroke, t, r, w, h]] of Object.entries(BOXES))
  jobs.push({ name, w: w * 2, h: h * 2, border: r > 20 ? 56 : 24, uri: svgUri(
    `<svg xmlns="http://www.w3.org/2000/svg" width="${w * 2}" height="${h * 2}" viewBox="0 0 ${w} ${h}">` +
    `<rect x="${t / 2}" y="${t / 2}" width="${w - t}" height="${h - t}" rx="${r - t / 2}" fill="${fill}" stroke="${stroke}" stroke-width="${t}"/></svg>`) });

const button = fs.readFileSync(path.join(src, "btn.svg"), "utf8")
  .replace(/<rect width="524" height="132" fill="#1E1E1E"\/>/, "")   // 피그마 캔버스 바탕
  .replace(/<path id="Start game"[^>]*\/>/, "")                      // 아래에 가려진 옛 글자
  .replace('width="524" height="132"', 'width="1048" height="264"');
for (const [who, [fill, line]] of Object.entries(BUTTONS))
  jobs.push({ name: "select_" + who, w: 1048, h: 264, border: 0,
    uri: svgUri(button.replaceAll("#DCA7F3", fill).replaceAll("#5D1D72", line)) });

const bullet = fs.readFileSync(path.join(src, "bullet.svg"), "utf8").replace('width="27" height="27"', 'width="54" height="54"');
jobs.push({ name: "bullet", w: 54, h: 54, border: 0, uri: svgUri(bullet) });

for (const who of CHARS) {
  const k = 900 / ART_WIDTH_ON_SCREEN[who];
  jobs.push({ name: "art_" + who, w: 900 + ART_MARGIN * 2, h: 1200 + ART_MARGIN * 2, border: 0, at: ART_MARGIN,
    shadow: [8 * k, 3 * k, 12 * k],
    uri: "data:image/png;base64," + fs.readFileSync(path.join(src, `full_${who}.png`)).toString("base64") });
}

// 크롬 한 번으로 전부 그린다: 결과 PNG를 base64로 DOM에 써 두고 --dump-dom으로 받는다
const work = fs.mkdtempSync(path.join(os.tmpdir(), "detail-sprites-"));
const page = path.join(work, "bake.html");
fs.writeFileSync(page, `<!doctype html><meta charset="utf-8"><body><script>
const jobs = ${JSON.stringify(jobs)};
(async () => {
  for (const j of jobs) {
    const img = new Image(); img.src = j.uri; await img.decode();
    const c = document.createElement("canvas"); c.width = j.w; c.height = j.h;
    const g = c.getContext("2d");
    if (j.shadow) { [g.shadowOffsetX, g.shadowOffsetY, g.shadowBlur] = j.shadow; g.shadowColor = "#000000b3"; }
    if (j.at) g.drawImage(img, j.at, j.at); else g.drawImage(img, 0, 0, j.w, j.h);
    const p = document.createElement("pre"); p.textContent = "@@" + j.name + "=" + c.toDataURL("image/png").split(",")[1] + "@@";
    document.body.append(p);
  }
  document.body.append("ALLDONE");
})();
</script>`);
const dom = execFileSync(chrome, ["--headless=new", "--disable-gpu", "--virtual-time-budget=20000", "--user-data-dir=" + path.join(work, "profile"),
  "--dump-dom", "file:///" + page.replaceAll("\\", "/")], { maxBuffer: 1 << 28, timeout: 60000, stdio: ["ignore", "pipe", "ignore"] }).toString();
const baked = Object.fromEntries([...dom.matchAll(/@@(\w+)=([A-Za-z0-9+/=]+)@@/g)].map((m) => [m[1], Buffer.from(m[2], "base64")]));

function save(name, data, border = 0) {
  if (!data?.length) throw new Error("굽지 못함: " + name);
  fs.writeFileSync(path.join(out, name + ".png"), data);
  const meta = path.join(out, name + ".png.meta");
  if (fs.existsSync(meta)) return;
  fs.writeFileSync(meta, fs.readFileSync(metaTemplate, "utf8").replace(/\r\n/g, "\n")
    .replace(/^guid: .*/m, "guid: " + randomUUID().replaceAll("-", ""))
    .replace(/spriteBorder: .*/, `spriteBorder: {x: ${border}, y: ${border === 56 ? 0 : border}, z: ${border}, w: ${border === 56 ? 0 : border}}`));
}

fs.mkdirSync(out, { recursive: true });
for (const j of jobs) save(j.name, baked[j.name], j.border);
for (const name of ["heart", "icon_dice", "icon_hit", "sparkle", ...CHARS.flatMap((c) => ["face_" + c, "passive_" + c, "active_" + c])])
  save(name, fs.readFileSync(path.join(src, name + ".png")));
console.log(`${fs.readdirSync(out).filter((f) => f.endsWith(".png")).length}장 → ${out}`);
