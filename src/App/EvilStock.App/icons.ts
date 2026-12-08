// Renders the app icons of public/icon.svg into icons/, which the build serves at the root.
// docs/app-icons.md describes the icons.
import { Resvg } from '@resvg/resvg-js';
import { mkdirSync, readFileSync, rmSync, writeFileSync } from 'node:fs';

const logoScale = 'scale(15.4)';
const maskableScale = 'scale(12.6)';

const logo = readFileSync('public/icon.svg', 'utf8');
const manifest = JSON.parse(readFileSync('public/manifest.webmanifest', 'utf8')) as { background_color?: string };
if (!manifest.background_color) throw new Error('manifest.webmanifest has no background_color');

function replaced(svg: string, search: string | RegExp, replacement: string): string {
  const result = svg.replace(search, replacement);
  if (result === svg) throw new Error(`icon.svg has no ${String(search)}`);
  return result;
}

const fullBleed = replaced(logo, / rx="[^"]*"/, '');
const maskable = replaced(fullBleed, logoScale, maskableScale);
const splash = replaced(maskable, 'fill="url(#tile)"', `fill="${manifest.background_color}"`);

const render = (svg: string, size: number) =>
  new Resvg(svg, { fitTo: { mode: 'width', value: size } }).render().asPng();

// An ICO file whose entries are PNG images.
function ico(sizes: number[]): Buffer {
  const images = sizes.map((size) => render(logo, size));
  const header = Buffer.alloc(6 + 16 * images.length);
  header.writeUInt16LE(1, 2);
  header.writeUInt16LE(images.length, 4);
  let offset = header.length;
  images.forEach((image, index) => {
    const entry = 6 + 16 * index;
    // ICO stores 256 as 0.
    const size = (sizes[index] ?? 0) % 256;
    header.writeUInt8(size, entry);
    header.writeUInt8(size, entry + 1);
    header.writeUInt16LE(1, entry + 4);
    header.writeUInt16LE(32, entry + 6);
    header.writeUInt32LE(image.length, entry + 8);
    header.writeUInt32LE(offset, entry + 12);
    offset += image.length;
  });
  return Buffer.concat([header, ...images]);
}

const icons: [string, Buffer][] = [
  ['icon-192.png', render(logo, 192)],
  ['icon-512.png', render(logo, 512)],
  ['apple-touch-icon.png', render(fullBleed, 180)],
  ['icon-maskable-192.png', render(maskable, 192)],
  ['icon-maskable-256.png', render(maskable, 256)],
  ['icon-maskable-333.png', render(maskable, 333)],
  ['icon-maskable-512.png', render(splash, 512)],
  ['favicon.ico', ico([16, 32, 48])],
];

rmSync('icons', { recursive: true, force: true });
mkdirSync('icons');
for (const [file, data] of icons) writeFileSync(`icons/${file}`, data);
