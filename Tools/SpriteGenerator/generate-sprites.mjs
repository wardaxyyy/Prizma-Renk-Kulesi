// PRİZMA: Renk Kulesi - piksel sprite üretici
// Oyundaki tüm görseller bu betikle koddan üretilir; dışarıdan hazır asset kullanılmaz.
// Renk değiştiren nesneler (oyuncu, platform, damla, boya topu) beyaz/gri tonlarda çizilir,
// oyunda SpriteRenderer.color ile boyanır.
//
// Kullanım (proje kökünden):  node Tools/SpriteGenerator/generate-sprites.mjs
// Çıktı: Assets/Art/Sprites/*.png  (16 piksel = 1 Unity birimi)

import { deflateSync } from "node:zlib";
import { writeFileSync, mkdirSync } from "node:fs";
import { join, dirname } from "node:path";
import { fileURLToPath } from "node:url";

const root = join(dirname(fileURLToPath(import.meta.url)), "..", "..");
const outDir = join(root, "Assets", "Art", "Sprites");
mkdirSync(outDir, { recursive: true });

// ---------- Minimal PNG kodlayıcı (RGBA, 8 bit) ----------
const crcTable = new Uint32Array(256).map((_, n) => {
  let c = n;
  for (let k = 0; k < 8; k++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1;
  return c >>> 0;
});
function crc32(buf) {
  let c = 0xffffffff;
  for (const b of buf) c = crcTable[(c ^ b) & 0xff] ^ (c >>> 8);
  return (c ^ 0xffffffff) >>> 0;
}
function chunk(type, data) {
  const len = Buffer.alloc(4);
  len.writeUInt32BE(data.length);
  const td = Buffer.concat([Buffer.from(type, "ascii"), data]);
  const crc = Buffer.alloc(4);
  crc.writeUInt32BE(crc32(td));
  return Buffer.concat([len, td, crc]);
}
function encodePng(w, h, pixels) {
  const ihdr = Buffer.alloc(13);
  ihdr.writeUInt32BE(w, 0);
  ihdr.writeUInt32BE(h, 4);
  ihdr[8] = 8; // bit derinliği
  ihdr[9] = 6; // RGBA
  const raw = Buffer.alloc((w * 4 + 1) * h);
  for (let y = 0; y < h; y++) {
    raw[y * (w * 4 + 1)] = 0; // filtre yok
    for (let x = 0; x < w; x++) {
      const p = pixels[y * w + x];
      raw.set(p, y * (w * 4 + 1) + 1 + x * 4);
    }
  }
  return Buffer.concat([
    Buffer.from([0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a]),
    chunk("IHDR", ihdr),
    chunk("IDAT", deflateSync(raw)),
    chunk("IEND", Buffer.alloc(0)),
  ]);
}

// ---------- Çizim yardımcıları ----------
const T = [0, 0, 0, 0];
const rgb = (r, g, b, a = 255) => [r, g, b, a];

function canvas(w, h) {
  return { w, h, px: Array.from({ length: w * h }, () => T) };
}
function set(c, x, y, color) {
  if (x >= 0 && y >= 0 && x < c.w && y < c.h) c.px[y * c.w + x] = color;
}
function get(c, x, y) {
  return x >= 0 && y >= 0 && x < c.w && y < c.h ? c.px[y * c.w + x] : T;
}
// Opak piksellerin çevresine dış hat çizer.
function outline(c, color) {
  const copy = c.px.slice();
  for (let y = 0; y < c.h; y++)
    for (let x = 0; x < c.w; x++) {
      if (copy[y * c.w + x][3] !== 0) continue;
      const n = [[1, 0], [-1, 0], [0, 1], [0, -1]].some(([dx, dy]) => {
        const nx = x + dx, ny = y + dy;
        return nx >= 0 && ny >= 0 && nx < c.w && ny < c.h && copy[ny * c.w + nx][3] !== 0;
      });
      if (n) set(c, x, y, color);
    }
}
function fromMap(rows, palette) {
  const c = canvas(rows[0].length, rows.length);
  rows.forEach((row, y) => {
    if (row.length !== c.w) throw new Error(`Satır uzunluğu hatalı (${y}): ${row}`);
    [...row].forEach((ch, x) => set(c, x, y, palette[ch] ?? T));
  });
  return c;
}
function save(name, c) {
  writeFileSync(join(outDir, `${name}.png`), encodePng(c.w, c.h, c.px));
  console.log(`  ${name}.png  ${c.w}x${c.h}`);
}

const WHITE = rgb(255, 255, 255);
const SHADE = rgb(208, 208, 220);
const EDGE = rgb(110, 110, 125);
const DARK = rgb(24, 22, 36);

// ---------- Oyuncu: "Prizmacık" (beyaz, oyunda boyanır; gözler sağa bakar) ----------
save(
  "player",
  fromMap(
    [
      "................",
      "......####......",
      "....##wwww##....",
      "...#wwwwwwww#...",
      "..#wwwwwwwwww#..",
      "..#wwwwwwwwww#..",
      ".#wwwwwwKwwKww#.",
      ".#wwwwwwKwwKww#.",
      ".#wwwwwwwwwwww#.",
      ".#wwwwwwwwwwss#.",
      ".#wwwwwwwwwsss#.",
      "..#wwwwwwwssss#.",
      "..#sssssssssss#.",
      "...#ss#...#ss#..",
      "...####...####..",
      "................",
    ],
    { "#": EDGE, w: WHITE, s: SHADE, K: DARK }
  )
);

// ---------- Platform 48x8 (3 x 0.5 birim) ----------
{
  const c = canvas(48, 8);
  for (let y = 0; y < 8; y++)
    for (let x = 0; x < 48; x++) {
      const corner = (x === 0 || x === 47) && (y === 0 || y === 7);
      if (corner) continue;
      let col = WHITE;
      if (y === 0) col = rgb(255, 255, 255);
      else if (y >= 6) col = EDGE;
      else if (y === 5) col = SHADE;
      else if ((x + y * 3) % 9 === 0) col = SHADE; // hafif doku
      if (x === 0 || x === 47) col = EDGE;
      set(c, x, y, col);
    }
  save("platform", c);
}

// ---------- Zıplama pedi 48x8 (sabit sarı, oklu) ----------
{
  const c = canvas(48, 8);
  const Y1 = rgb(255, 214, 92), Y2 = rgb(232, 158, 50), BR = rgb(120, 70, 30);
  for (let y = 0; y < 8; y++)
    for (let x = 0; x < 48; x++) {
      if ((x === 0 || x === 47) && (y === 0 || y === 7)) continue;
      let col = y >= 6 ? BR : Y1;
      const m = x % 8; // ok desenleri (^)
      if (y >= 1 && y <= 4 && (Math.abs(m - 3.5) + 0.5 === 4 - y || Math.abs(m - 3.5) - 0.5 === 4 - y)) col = Y2;
      if (x === 0 || x === 47) col = BR;
      set(c, x, y, col);
    }
  save("bounce_pad", c);
}

// ---------- Boya damlaları 12x12: daire, kare, üçgen ----------
function shape(name, inside) {
  const c = canvas(12, 12);
  for (let y = 1; y < 11; y++)
    for (let x = 1; x < 11; x++) if (inside(x + 0.5, y + 0.5)) set(c, x, y, WHITE);
  // sağ-alt gölge, sol-üst parlama
  for (let y = 0; y < 12; y++)
    for (let x = 0; x < 12; x++)
      if (get(c, x, y)[3] && (!get(c, x + 1, y)[3] || !get(c, x, y + 1)[3])) set(c, x, y, SHADE);
  outline(c, EDGE);
  const hl = [...Array(144).keys()].find((i) => c.px[i] === WHITE);
  if (hl !== undefined) set(c, (hl % 12) + 1, Math.floor(hl / 12) + 1, rgb(255, 255, 255, 255));
  save(name, c);
}
shape("drop_circle", (x, y) => (x - 6) ** 2 + (y - 6) ** 2 <= 4.6 ** 2);
shape("drop_square", (x, y) => x > 2 && x < 10 && y > 2 && y < 10);
shape("drop_triangle", (x, y) => y > 1.5 && y < 10 && Math.abs(x - 6) <= (y - 1.5) * 0.55);

// ---------- Boya topu 8x8 ----------
{
  const c = canvas(8, 8);
  for (let y = 0; y < 8; y++)
    for (let x = 0; x < 8; x++) if ((x - 3.5) ** 2 + (y - 3.5) ** 2 <= 3.2 ** 2) set(c, x, y, WHITE);
  set(c, 2, 2, rgb(255, 255, 255));
  for (let y = 0; y < 8; y++) for (let x = 0; x < 8; x++) if (get(c, x, y)[3] && (x - 3.5) + (y - 3.5) > 2.5) set(c, x, y, SHADE);
  save("paint_orb", c);
}

// ---------- Testere 16x16 (dişli daire) ----------
{
  const c = canvas(16, 16);
  const M1 = rgb(196, 200, 214), M2 = rgb(140, 144, 160), HUB = rgb(60, 56, 80);
  for (let y = 0; y < 16; y++)
    for (let x = 0; x < 16; x++) {
      const dx = x + 0.5 - 8, dy = y + 0.5 - 8;
      const d = Math.hypot(dx, dy);
      const a = Math.atan2(dy, dx);
      const tooth = ((a / (Math.PI * 2)) * 8 + 8) % 1; // 8 diş
      const r = 5 + 2.6 * (1 - tooth);
      if (d <= r) set(c, x, y, d < 4.2 ? M1 : M2);
      if (d <= 1.8) set(c, x, y, HUB);
    }
  outline(c, DARK);
  save("saw", c);
}

// ---------- Zaman kristali 10x14 ----------
{
  const c = canvas(10, 14);
  const C1 = rgb(150, 245, 255), C2 = rgb(70, 200, 235), C3 = rgb(30, 130, 190);
  for (let y = 0; y < 14; y++)
    for (let x = 0; x < 10; x++) {
      const dx = Math.abs(x + 0.5 - 5), dy = Math.abs(y + 0.5 - 7);
      if (dx / 4.5 + dy / 6.5 <= 1) set(c, x, y, x < 5 ? (y < 7 ? C1 : C2) : y < 7 ? C2 : C3);
    }
  outline(c, rgb(20, 60, 100));
  set(c, 3, 4, WHITE);
  save("time_crystal", c);
}

// ---------- Kontrol noktası bayrağı 16x16 (bayrak beyaz, oyunda boyanır) ----------
save(
  "checkpoint",
  fromMap(
    [
      "................",
      "...##...........",
      "...#ewwwwww.....",
      "...#ewwwwwwww...",
      "...#ewwwwwwwwww.",
      "...#ewwwwwwww...",
      "...#ewwwwww.....",
      "...#e...........",
      "...#e...........",
      "...#e...........",
      "...#e...........",
      "...#e...........",
      "...#e...........",
      "..####..........",
      ".######.........",
      "................",
    ],
    { "#": EDGE, e: SHADE, w: WHITE }
  )
);

// ---------- Hedef prizma 16x16 (gökkuşağı) ----------
{
  const c = canvas(16, 16);
  const bands = [rgb(240, 80, 92), rgb(255, 160, 70), rgb(255, 225, 90), rgb(90, 220, 120), rgb(85, 150, 250), rgb(165, 110, 240)];
  for (let y = 1; y < 15; y++)
    for (let x = 0; x < 16; x++) {
      const half = (y - 1) * 0.55;
      if (Math.abs(x + 0.5 - 8) <= half) set(c, x, y, bands[Math.min(5, Math.floor(((x + y) / 30) * 6))]);
    }
  outline(c, WHITE);
  save("prism_goal", c);
}

// ---------- Zemin karosu 16x16 (taş tuğla) ----------
{
  const c = canvas(16, 16);
  const B1 = rgb(66, 58, 96), B2 = rgb(52, 45, 78), MORTAR = rgb(34, 28, 52), TOP = rgb(96, 86, 136);
  for (let y = 0; y < 16; y++)
    for (let x = 0; x < 16; x++) {
      const row = Math.floor(y / 4);
      const off = row % 2 ? 4 : 0;
      let col = (Math.floor((x + off) / 8) + row) % 2 ? B1 : B2;
      if (y % 4 === 3 || (x + off) % 8 === 7) col = MORTAR;
      if (y === 0) col = TOP;
      set(c, x, y, col);
    }
  save("ground_tile", c);
}

// ---------- Yıldız 2x2 (arka plan) ----------
{
  const c = canvas(2, 2);
  c.px = [WHITE, WHITE, WHITE, WHITE];
  save("star", c);
}

console.log("Tamam ->", outDir);
