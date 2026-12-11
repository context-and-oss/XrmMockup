// Offline release preparation. Tag annotations are data, never shell input.
import { spawnSync } from 'node:child_process';
import { readFileSync, writeFileSync, mkdirSync, appendFileSync } from 'node:fs';
import { resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

export const config = JSON.parse(readFileSync(new URL('./config.json', import.meta.url), 'utf8'));
const number = '(0|[1-9][0-9]*)';
const identifier = '(0|[1-9][0-9]*|[0-9]*[A-Za-z-][0-9A-Za-z-]*)';
const versionPattern = new RegExp(`^${number}\\.${number}\\.${number}(-${identifier}(\\.${identifier})*)?$`);
function git(...args) {
  const result = spawnSync('git', args, { encoding: 'utf8', shell: false, maxBuffer: 8 * 1024 * 1024 });
  if (result.error || result.status !== 0) throw new Error(`git ${args[0]} failed: ${result.stderr ?? result.error}`);
  return result.stdout;
}
export function routeTag(tag) {
  const matches = Object.entries(config.products).filter(([, product]) => tag.startsWith(product.tagPrefix));
  if (matches.length !== 1) throw new Error('Unknown or ambiguous release stream');
  const [product, settings] = matches[0];
  const version = tag.slice(settings.tagPrefix.length);
  if (!versionPattern.test(version)) throw new Error('Expected a FlightControl semantic version without build metadata');
  return { product, version, tag, prerelease: version.includes('-') };
}
export function readTag(tag, expectedSha, requireHead = true) {
  const release = routeTag(tag);
  const ref = `refs/tags/${tag}`;
  if (git('cat-file', '-t', ref).trim() !== 'tag') throw new Error('Expected an annotated release tag, not a lightweight tag');
  release.tagObjectSha = git('rev-parse', '--verify', ref).trim();
  release.sourceSha = git('rev-parse', '--verify', `${ref}^{commit}`).trim();
  if (!expectedSha || release.sourceSha !== git('rev-parse', '--verify', `${expectedSha}^{commit}`).trim())
    throw new Error('Tag differs from the push event or saved build commit');
  if (requireHead && release.sourceSha !== git('rev-parse', 'HEAD').trim()) throw new Error('Checkout differs from the tagged commit');
  const object = git('cat-file', 'tag', ref);
  const separator = object.indexOf('\n\n');
  if (separator < 0) throw new Error('Tag object has no annotation');
  // Detached tag signatures are not release prose. Strip only a terminal signature.
  const notes = object.slice(separator + 2).replace(/\n?-----BEGIN (PGP SIGNATURE|SSH SIGNATURE)-----[\s\S]*?-----END \1-----\s*$/, '');
  if (!notes.trim()) throw new Error('Annotated tag has blank release notes');
  return { release, notes };
}
function xml(text) {
  return text.replace(/[&<>"']/g, char => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&apos;' })[char]);
}
export function prepare(tag, expectedSha) {
  const { release, notes } = readTag(tag, expectedSha);
  mkdirSync('.release/packages', { recursive: true });
  writeFileSync('.release/notes.md', notes);
  writeFileSync('.release/release.json', JSON.stringify(release, null, 2) + '\n');
  const product = config.products[release.product];
  const notesPath = xml(resolve('.release/notes.md'));
  writeFileSync('.release/version.props', `<Project><PropertyGroup><${product.versionProperty}>${release.version}</${product.versionProperty}><${product.notesProperty}>${notesPath}</${product.notesProperty}></PropertyGroup></Project>\n`);
  if (process.env.GITHUB_OUTPUT) appendFileSync(process.env.GITHUB_OUTPUT, `tag=${tag}\nproduct=${release.product}\nversion=${release.version}\nproject=${product.project}\n`);
  return release;
}
export function verify() {
  const saved = JSON.parse(readFileSync('.release/release.json', 'utf8'));
  if (process.env.RELEASE_TAG && saved.tag !== process.env.RELEASE_TAG) throw new Error('Artifact tag differs from selected release');
  const { release, notes } = readTag(saved.tag, saved.sourceSha, false);
  for (const key of ['product', 'version', 'prerelease', 'tagObjectSha', 'sourceSha']) {
    if (saved[key] !== release[key]) throw new Error(`Tag or artifact changed since the build: ${key}`);
  }
  if (readFileSync('.release/notes.md', 'utf8') !== notes) throw new Error('Saved notes differ from the tag annotation');
  return release;
}
export function helpPlan() {
  const release = JSON.parse(readFileSync('.release/release.json', 'utf8'));
  const product = config.products[release.product];
  if (!product.cliSource) return;
  // Both current CLIs register only a RootCommand. Fail closed if that changes:
  // a future command-tree adapter must enumerate the new public registrations.
  const source = readFileSync(product.cliSource, 'utf8');
  if (!/new RootCommand\(/.test(source) || /new\s+(?:[\w.]+\.)?Command\s*\(|\.Subcommands\b|\.AddCommand\s*\(/.test(source))
    throw new Error('CLI registrations changed; extend the help-plan adapter to enumerate subcommands');
  const project = readFileSync(product.project, 'utf8');
  const command = /<ToolCommandName>([\w-]+)<\/ToolCommandName>/.exec(project)?.[1];
  if (!command) throw new Error('Missing registered ToolCommandName');
  const path = resolve('.release/help-plan.json');
  writeFileSync(path, JSON.stringify([[command, '--help']]) + '\n');
  if (process.env.GITHUB_OUTPUT) appendFileSync(process.env.GITHUB_OUTPUT, `command=${command}\nplan=${path}\n`);
  return { command, path };
}
if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  try {
    const [operation, tag, expectedSha] = process.argv.slice(2);
    if (operation === 'prepare') prepare(tag, expectedSha);
    else if (operation === 'verify') verify();
    else if (operation === 'help-plan') helpPlan();
    else throw new Error('Usage: node release.mjs prepare <tag> <event-sha> | verify | help-plan');
  } catch (error) { console.error(error.message); process.exitCode = 1; }
}
