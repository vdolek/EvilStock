// Checks the ADRs of the repository and every mention of them:
//   - a mentioned number (a prefix the ADR files use, a hyphen, four digits) exists,
//   - a relative link of a Markdown file to docs/adr/ resolves,
//   - an own number is used once, across valid and superseded ADRs,
//   - README.md of docs/adr/ and of docs/adr/shared/ links every ADR beside it,
//   - no number in the old form, ADR and four digits, and no file named by one remains.
//
//   node .github/scripts/check-adr-references.mjs
//
// Runs from any folder of the repository. Reads the files git knows or would add. Exit 1 is a finding.
import { execFileSync } from 'node:child_process';
import { existsSync, lstatSync, readFileSync, realpathSync } from 'node:fs';
import { join, posix } from 'node:path';
import { fileURLToPath } from 'node:url';

const OLD_FORM = /\bADR[- \u00a0]\d{4}\b/g;
const ADR_FILE = /^docs\/adr\/(shared\/)?(superseded\/)?([A-Z]{2,4}-\d{4})-[^/]+\.md$/;
const IN_ADR = /^docs\/adr\/(shared\/)?(superseded\/)?[^/]+\.md$/;
const LINK = /\]\(\s*<?([^)\s>]+)|^\s*\[[^\]]+\]:\s*<?([^\s>]+)/gm;

// Links of a Markdown file as paths from the repository root; code is an example, not a link.
function linksOf(path, text) {
  const prose = text.replace(/^ *(```|~~~)[\s\S]*?^ *\1/gm, '').replace(/`[^`\n]*`/g, '');
  return [...prose.matchAll(LINK)]
    .map((match) => match[1] ?? match[2])
    .filter((link) => !/^([a-z][a-z0-9+.-]*:|#)/i.test(link))
    .map((link) => ({ link, file: link.split(/[#?]/)[0] }))
    .filter(({ file }) => file)
    .map(({ link, file }) => ({
      link,
      target: file.startsWith('/') ? posix.normalize(file.slice(1)) : posix.join(posix.dirname(path), file),
    }));
}

export function check(root) {
  const listed = execFileSync('git', ['ls-files', '-z', '--cached', '--others', '--exclude-standard'], {
    cwd: root, encoding: 'utf8', maxBuffer: 1 << 26,
  });
  const paths = [...new Set(listed.split('\0'))]
    .filter((path) => path && lstatSync(join(root, path), { throwIfNoEntry: false })?.isFile())
    .sort();
  const findings = [];
  const numbers = new Map();
  const adrs = [];
  for (const path of paths) {
    const adr = ADR_FILE.exec(path);
    if (adr) {
      const [, shared = '', , number] = adr;
      if ((shared !== '') !== number.startsWith('SHR-')) findings.push(`${path}: is in the wrong folder`);
      adrs.push(path);
      if (numbers.has(number)) findings.push(`${path}: ${number} is also ${numbers.get(number)}`);
      else numbers.set(number, path);
    } else if (IN_ADR.test(path) && !['README.md', '0000-sablona.md'].includes(posix.basename(path))) {
      findings.push(`${path}: is not named PREFIX-NNNN-slug.md`);
    }
  }

  const prefixes = new Set(['SHR', ...[...numbers.keys()].map((number) => number.split('-')[0])]);
  const mention = new RegExp(`\\b(?:${[...prefixes].join('|')})-\\d{4}\\b`, 'g');
  // The files of these folders are content for other repositories, so their links resolve there.
  const sharedBase = existsSync(join(root, 'manifest.json')) && existsSync(join(root, 'base'));
  for (const path of paths) {
    const content = readFileSync(join(root, path));
    if (content.includes(0)) continue;
    const text = content.toString('utf8');
    text.split('\n').forEach((line, index) => {
      for (const [number] of line.matchAll(mention)) {
        if (!numbers.has(number)) findings.push(`${path}:${index + 1}: ${number} does not exist`);
      }
      for (const [old] of line.matchAll(OLD_FORM)) findings.push(`${path}:${index + 1}: ${old} is the old form`);
    });
    if (!path.endsWith('.md') || (sharedBase && /^(base|templates)\//.test(path))) continue;
    for (const { link, target } of linksOf(path, text)) {
      if (/(^|\/)docs\/adr(\/|$)/.test(target) && !existsSync(join(root, target))) {
        findings.push(`${path}: link ${link} does not resolve`);
      }
    }
  }

  for (const folder of ['docs/adr', 'docs/adr/shared']) {
    const files = adrs.filter((path) => path.startsWith(`${folder}/`)
      && path.startsWith('docs/adr/shared/') === (folder === 'docs/adr/shared'));
    if (files.length === 0) continue;
    const index = `${folder}/README.md`;
    const linked = new Set(existsSync(join(root, index))
      ? linksOf(index, readFileSync(join(root, index), 'utf8')).map(({ target }) => target)
      : []);
    files.filter((path) => !linked.has(path)).forEach((path) => findings.push(`${index}: does not list ${path}`));
  }
  return findings;
}

if (process.argv[1] && realpathSync(process.argv[1]) === fileURLToPath(import.meta.url)) {
  const findings = check(execFileSync('git', ['rev-parse', '--show-toplevel'], { encoding: 'utf8' }).trim());
  findings.forEach((finding) => console.log(finding));
  console.log(`ADR references: ${findings.length} findings`);
  process.exitCode = findings.length ? 1 : 0;
}
