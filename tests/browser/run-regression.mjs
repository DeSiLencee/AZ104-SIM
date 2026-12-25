// Optional developer tooling. Run from the repository root with playwright-core,
// Chrome and sqlite3 available. Never start a host against the working tree.
import { chromium } from 'playwright-core';
import { spawn, execFileSync } from 'node:child_process';
import { once } from 'node:events';
import { cpSync, mkdtempSync, mkdirSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join, basename } from 'node:path';
import assert from 'node:assert/strict';

const root = mkdtempSync(join(tmpdir(), 'azurescope-regression-'));
console.log('Disposable evidence directory', root);
cpSync('AzureScope.sln', join(root, 'AzureScope.sln'));
cpSync('src', join(root, 'src'), {
  recursive: true,
  filter: (file) => !['bin', 'obj', 'data'].includes(basename(file)),
});
execFileSync('dotnet', ['build', 'src/AzureScope.Web'], { cwd: root, stdio: 'inherit' });
const web = join(root, 'src', 'AzureScope.Web');
const db = join(root, 'data', 'azurescope.db');
const sql = (query) => execFileSync('sqlite3', ['-readonly', db, query], { encoding: 'utf8' }).trim();
const port = process.argv.includes('--enforcement') ? 56214 : process.argv.includes('--identity') ? 56213 : 56212;
const base = 'http://127.0.0.1:' + port;
let host;
async function start() {
  host = spawn('dotnet', ['bin/Debug/net10.0/AzureScope.Web.dll', '--urls', base], {
    cwd: web,
    env: {
      ...process.env,
      ...(process.argv.includes('--expiry') ? { ASPNETCORE_ENVIRONMENT: 'IdentityVerification',
        IdentityVerificationIdleSeconds: '8' } : {}),
      Logging__LogLevel__Default: 'Information',
      'Logging__LogLevel__Microsoft.Hosting.Lifetime': 'Information',
    },
  });
  host.stderr.pipe(process.stderr);
  await new Promise((resolve, reject) => {
    const timer = setTimeout(() => reject(Error('No verified audit listener')), 30000);
    let recent = '';
    host.once('error', reject);
    host.once('exit', () => {
      clearTimeout(timer);
      reject(Error('Host exited before binding'));
    });
    host.stdout.on('data', (chunk) => {
      recent = (recent + chunk).slice(-4096);
      if (
        recent.includes('Now listening on: ' + base + '\n') ||
        recent.includes('Now listening on: ' + base + '\r\n')
      ) {
        clearTimeout(timer);
        resolve();
      }
    });
  });
}
async function stop() {
  if (!host?.pid || host.exitCode !== null || host.signalCode !== null) return;
  const exit = once(host, 'exit');
  host.kill();
  await exit;
}
function integrity() {
  assert.equal(sql('PRAGMA integrity_check'), 'ok');
  assert.equal(sql('PRAGMA foreign_key_check'), '');
}
async function recoverOperators() {
  for (const context of browser.contexts()) {
    for (const page of context.pages()) {
      if (!page.url().startsWith(base + '/')) continue;
      const returnTo = page.url().slice(base.length);
      await page.goto(base + '/training-identity?returnTo=' + encodeURIComponent(returnTo));
      await page.locator('main button[value=recover]').click();
      await page.waitForURL(base + returnTo);
    }
  }
}
async function restart() {
  const query =
    'SELECT Name,Power,PrivateIp,Address,ParentId FROM ComputeResources ORDER BY Name; SELECT Name FROM Peerings ORDER BY Name; SELECT Name,Prefix FROM Subnets ORDER BY Name';
  const saved = sql(query);
  for (const item of [
    'win51221|Running',
    'win51221-OS',
    'win51221-nic',
    '10.10.1.4',
    '192.0.2.',
    'data51221',
    'to-dev',
    'to-web',
    'snet-dev',
    'snet-db',
    'snet-web',
  ])
    assert.ok(saved.includes(item), item);
  assert.equal(
    sql(
      "SELECT count(*) FROM ComputeResources child JOIN ComputeResources vm ON child.ParentId=vm.Id WHERE vm.Name='win51221' AND child.Name IN ('win51221-OS','win51221-nic','data51221')",
    ),
    '3',
  );
  integrity();
  await stop();
  await start();
  assert.equal(sql(query), saved);
  await recoverOperators();
  integrity();
  console.log('PASS restart, peerings, addressing and VM dependencies');
}
function checkCleanup() {
  assert.equal(sql('SELECT Name FROM ResourceGroups'), 'rg-unrelated');
  for (const table of [
    'Networks',
    'NetworkSpaces',
    'SecurityRules',
    'Subnets',
    'ComputeResources',
    'Peerings',
    'GroupTags',
  ]) {
    assert.equal(sql('SELECT count(*) FROM ' + table), '0', table);
  }
  integrity();
}
const browser = await chromium.launch({ channel: 'chrome' });
try {
  await start();
  for (const name of process.argv.includes('--enforcement') ? ['enforcement'] : process.argv.includes('--expiry') ? ['expiry'] : process.argv.includes('--identity') ? ['identity'] : process.argv.includes('--custom') ? ['custom'] : process.argv.includes('--rbac') ? ['rbac'] : [
    'mixed',
    'guardrails',
    'service-navigation',
    'portal-smoke',
    'shell-controls',
    'networking',
    'compute',
    'iam',
  ]) await run(name);
  async function run(name) {
    const context = await browser.newContext({ viewport: { width: 1366, height: 768 } });
    const page = await context.newPage();
    const folder = join(root, name);
    mkdirSync(folder);
    page.setDefaultTimeout(5000);
    const errors = [];
    let expectedResponses=0;
    page.on('pageerror', (e) => errors.push(e.stack ?? e.message));
    page.on('console', (m) => {
      if (m.type() === 'error') errors.push(m.text());
    });
    page.on('response', (r) => {
      if (r.status() < 400) return;
      if (['identity','expiry'].includes(name) && r.request().headers()['x-training-test']==='expected-rejection') expectedResponses++;
      else errors.push('HTTP ' + r.status());
    });
    page.on('request', (r) => {
      if (!r.url().startsWith(base + '/')) errors.push('off-origin request');
    });
    if (['service-navigation', 'portal-smoke', 'shell-controls'].includes(name))
      await page.route('**/*', (route) => route.continue());
    const [verify] = Object.values(await import('./' + (name === 'enforcement' ? 'identity' : name) + '.mjs'));
    // Exercise directory persistence while the mixed topology still exists.
    await verify(page, base, folder, name === 'mixed' ? async () => { await run('entra'); await run('groups'); } : ['identity','expiry','enforcement'].includes(name) ? async () => { integrity(); await stop(); await start(); integrity(); } : ['iam','rbac','custom'].includes(name) ? async () => {
      const query='SELECT * FROM RoleAssignments ORDER BY Id';
      const saved=sql(query);
      const definitions=sql("SELECT * FROM CustomRoles ORDER BY Id");
      if(name==='rbac') assert.equal(sql('SELECT count(*) FROM RoleAssignments'),'3');
      integrity();
      await stop();
      await start();
      assert.equal(sql(query),saved);
      assert.equal(sql("SELECT * FROM CustomRoles ORDER BY Id"),definitions);
      await recoverOperators();
      integrity();
    } : restart, name === 'enforcement');
    if(['identity','expiry'].includes(name)) {
      assert.equal(expectedResponses,name==='identity'?3:2);
      const statusErrors=errors.filter(x=>x.startsWith('Failed to load resource:'));
      assert.ok(statusErrors.length<=expectedResponses);
      assert.deepEqual(errors.filter(x=>!statusErrors.includes(x)),[]);
    } else assert.deepEqual(errors, []);
    await context.close();
    if(['iam','rbac','custom','identity','expiry','enforcement'].includes(name)) integrity(); else if (!['entra','groups'].includes(name)) checkCleanup();
    console.log('PASS', name);
  }
  if (!process.argv.includes('--enforcement') && !process.argv.includes('--expiry') && !process.argv.includes('--identity') && !process.argv.includes('--custom') && !process.argv.includes('--rbac')) console.log('PASS unrelated group preserved, pre-IAM cleanup verified, integrity ok, no FK violations');
} finally {
  await stop();
  await browser.close();
}
