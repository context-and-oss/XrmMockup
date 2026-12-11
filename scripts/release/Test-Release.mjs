import { test } from 'node:test';
import assert from 'node:assert/strict';
import { mkdtempSync, rmSync, writeFileSync, readFileSync, existsSync, mkdirSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { spawnSync } from 'node:child_process';
import { config, routeTag, readTag, prepare, verify, helpPlan } from './release.mjs';
const repository = fileURLToPath(new URL('../../', import.meta.url));
const workflow = readFileSync(join(repository, '.github/workflows/release.yml'), 'utf8');
function git(...args) {
  const result = spawnSync('git', args, { encoding: 'utf8' });
  assert.equal(result.status, 0, result.stderr);
  return result.stdout.trim();
}
function fixture(run) {
  const directory = mkdtempSync(join(tmpdir(), 'xrmmockup-release-'));
  const old = process.cwd();
  const output = process.env.GITHUB_OUTPUT;
  const releaseTag = process.env.RELEASE_TAG;
  delete process.env.GITHUB_OUTPUT;
  delete process.env.RELEASE_TAG;
  try {
    process.chdir(directory);
    git('init', '--object-format=sha1', '-b', 'master');
    git('config', 'user.name', 'Offline release test');
    git('config', 'user.email', 'test@example.invalid');
    git('config', 'tag.gpgSign', 'false');
    git('config', 'commit.gpgSign', 'false');
    writeFileSync('source.txt', 'reviewed source\n');
    git('add', '.'); git('commit', '-m', 'Commit message must never become release notes');
    run(git('rev-parse', 'HEAD'));
  } finally {
    process.chdir(old);
    if (output === undefined) delete process.env.GITHUB_OUTPUT; else process.env.GITHUB_OUTPUT = output;
    if (releaseTag === undefined) delete process.env.RELEASE_TAG; else process.env.RELEASE_TAG = releaseTag;
    rmSync(directory, { recursive: true, force: true });
  }
}
function annotated(tag, notes) {
  writeFileSync('annotation.md', notes);
  git('tag', '--annotate', '--cleanup=verbatim', '--file', 'annotation.md', tag);
}
test('distinct prefixes route all stable and prerelease streams and reject invalid versions', () => {
  const prefixes = Object.values(config.products).map(product => product.tagPrefix);
  for (const prefix of prefixes) for (const other of prefixes) if (prefix !== other) assert.ok(!prefix.startsWith(other));
  for (const product of Object.keys(config.products)) {
    assert.equal(routeTag(`${product}-v2.3.4`).product, product);
    assert.equal(routeTag(`${product}-v2.3.4-rc.1`).prerelease, true);
    assert.equal(routeTag(`${product}-v2.3.4`).prerelease, false);
    for (const version of ['', '1.2', '01.2.3', '1.2.3+build', '1.2.3-01', '1.2.3-rc..1', '1.2.3\n'])
      assert.throws(() => routeTag(`${product}-v${version}`));
  }
  assert.throws(() => routeTag('v1.2.3'));
  assert.throws(() => routeTag('other-v1.2.3'));
});
test('every stream builds the tagged commit and uses literal annotation notes for package props', () => fixture(sha => {
  const notes = '# Maintainer release notes\n\nUnicode: æ 日本語\n\n$(touch NEVER_EXECUTED) `echo unsafe` $$ $& <xml> & "quotes"\n';
  for (const product of Object.keys(config.products)) {
    const tag = `${product}-v2.3.4-rc.1`;
    annotated(tag, notes);
    const release = prepare(tag, sha);
    assert.equal(release.sourceSha, sha);
    assert.equal(release.product, product);
    assert.equal(readFileSync('.release/notes.md', 'utf8'), notes);
    const props = readFileSync('.release/version.props', 'utf8');
    assert.match(props, new RegExp(`<${config.products[product].versionProperty}>2.3.4-rc.1</`));
    assert.ok(props.includes(config.products[product].notesProperty));
    assert.ok(!props.includes('Commit message'));
    verify();
  }
  assert.ok(!existsSync('NEVER_EXECUTED'));
}));
test('lightweight tags, whitespace annotations, wrong event commits and wrong checkouts fail', () => fixture(sha => {
  git('tag', 'core-v2.0.0');
  assert.throws(() => prepare('core-v2.0.0', sha), /lightweight/);
  for (const [tag, notes] of [['metadata-v2.0.0', ''], ['permissions-v2.0.0', ' \t\n\n']]) {
    annotated(tag, notes);
    assert.throws(() => prepare(tag, sha), /blank/);
  }
  annotated('core-v3.0.0', 'Valid annotation\n');
  writeFileSync('source.txt', 'later source\n'); git('add', 'source.txt'); git('commit', '-m', 'later commit');
  const later = git('rev-parse', 'HEAD');
  assert.throws(() => readTag('core-v3.0.0', later), /push event/);
  assert.throws(() => prepare('core-v3.0.0', sha), /Checkout/);
}));
test('revalidation rejects changed notes, artifacts and a replaced tag object at the same commit', () => fixture(sha => {
  annotated('core-v2.0.0', 'Original notes\n'); prepare('core-v2.0.0', sha);
  writeFileSync('.release/notes.md', 'Substitute notes\n');
  assert.throws(() => verify(), /Saved notes/);
  prepare('core-v2.0.0', sha);
  process.env.RELEASE_TAG = 'metadata-v2.0.0';
  assert.throws(() => verify(), /Artifact tag/); delete process.env.RELEASE_TAG;
  git('tag', '-d', 'core-v2.0.0'); annotated('core-v2.0.0', 'Different notes\n');
  assert.throws(() => verify(), /changed since the build/);
}));
test('tag signatures are not prose and publisher HEAD may differ from the saved source', () => fixture(sha => {
  const signature = '-----BEGIN PGP SIGNATURE-----\nfake detached signature\n-----END PGP SIGNATURE-----\n';
  annotated('core-v2.0.0', 'Release prose\n\n' + signature);
  prepare('core-v2.0.0', sha);
  assert.equal(readFileSync('.release/notes.md', 'utf8'), 'Release prose\n');
  writeFileSync('source.txt', 'default branch moved\n'); git('add', 'source.txt'); git('commit', '-m', 'later default branch');
  verify();
  annotated('metadata-v2.0.0', ' \n' + signature);
  assert.throws(() => prepare('metadata-v2.0.0', git('rev-parse', 'HEAD')), /blank/);
}));
test('root-only help plans use actual CLI registrations and package command names', () => fixture(sha => {
  for (const product of ['metadata', 'permissions']) {
    const settings = config.products[product];
    mkdirSync(join(settings.project, '..'), { recursive: true });
    writeFileSync(settings.project, readFileSync(join(repository, settings.project)));
    writeFileSync(settings.cliSource, readFileSync(join(repository, settings.cliSource)));
    const tag = `${product}-v2.0.0`; annotated(tag, 'Help test\n'); prepare(tag, sha);
    const plan = helpPlan();
    assert.deepEqual(JSON.parse(readFileSync(plan.path, 'utf8')), [[plan.command, '--help']]);
    assert.equal(plan.command, product === 'metadata' ? 'xrmmockup-metadata' : 'xrmmockup-permissions');
    writeFileSync(settings.cliSource, 'var root = new RootCommand("root"); root.Subcommands.Add(new Command("nested"));');
    assert.throws(() => helpPlan(), /registrations changed/);
  }
  annotated('core-v2.0.0', 'Library\n'); prepare('core-v2.0.0', sha); assert.equal(helpPlan(), undefined);
}));
test('workflow retains build/test/pack, one feed push and one published release with least privilege', () => {
  assert.match(workflow, /if: github\.event\.created && !github\.event\.deleted/);
  assert.ok(!workflow.includes('workflow_dispatch'));
  for (const product of Object.keys(config.products)) assert.ok(workflow.includes(`'${product}-v*'`));
  for (const command of ['dotnet build', 'dotnet test', 'dotnet pack', 'nuget/login@v1']) assert.ok(workflow.includes(command));
  assert.equal(workflow.match(/dotnet nuget push/g).length, 1);
  assert.equal(workflow.match(/'release', 'create'/g).length, 1);
  assert.ok(workflow.indexOf('Capture packaged CLI help') < workflow.indexOf('Push package and symbols together'));
  assert.ok(workflow.indexOf('Revalidate annotation') < workflow.indexOf('Log in to NuGet'));
  assert.match(workflow, /'--notes-file', '\.release\/notes\.md'/);
  for (const banned of ['--draft', '--generate-notes', 'update-changelogs', 'actions: write', 'pull-requests: read', 'ci/latest', 'context-and-sandbox/FlightControl']) assert.ok(!workflow.includes(banned), banned);
  assert.equal(workflow.match(/contents: write/g).length, 1);
  assert.ok(workflow.indexOf('contents: write') > workflow.indexOf('  publish:'));
  assert.match(workflow, /--proto '=https'/);
  assert.match(workflow, /880778bed65ad96e0494a01b0eb2f95cf59050e8c51573d8e6c62ee05ce463d5/);
});
