// Supply a fresh Playwright page and a disposable server. This creates and deletes test resources.
export async function verifyMixed(page, base, folder, restart) {
  const errors = [];
  page.setDefaultTimeout(4000);
  page.on('pageerror', (e) => errors.push(e.message));
  page.on('console', (m) => {
    if (m.type() === 'error') errors.push(m.text());
  });
  page.on('request', (r) => {
    if (!r.url().startsWith(base + '/')) errors.push(r.url());
  });
  page.on('response', (r) => {
    if (r.status() >= 400) errors.push(r.status() + ' ' + r.url());
  });
  const go = (u) => page.goto(base + u),
    loc = (s) => page.locator(s),
    fill = (s, v) => loc(s).fill(v);
  const click = (s) => loc(s).first().click(),
    action = (v) => click('button[value="' + v + '"]');
  const link = (name) => page.locator('main').getByRole('link', { name, exact: true }).first().click();
  const choose = (s, v) => loc(s).selectOption(v),
    field = (n) => '[name="' + n + '"]';
  const check = async (text) => {
    if (!(await loc('main').innerText()).includes(text)) throw Error(text + ' missing at ' + page.url());
  };
  const snap = async (n) => {
    if (await page.evaluate(() => document.documentElement.scrollWidth > innerWidth))
      errors.push('overflow ' + n);
    if (folder) await page.screenshot({ path: folder + '/' + n + '.png' });
  };

  page.on('dialog', (d) => d.accept());
  const group = 'rg-audit-lab',
    menu = async (id) => {
      if (!(await loc('#portal-menu').isVisible())) await click('[aria-label="Portal menu"]');
      await click('#portal-menu a[href="/services/' + id + '"]');
    },
    search = async (name) => {
      await fill('#search', name);
      await click('#search-results a');
    };
  await go('/');
  await menu('resource-groups');
  await link('Create');
  await fill('#group-name', 'rg-unrelated');
  await choose('#group-region', 'eastus');
  await click('.wizard-actions [value="Review + create"]');
  await action('Create');
  await click('.breadcrumbs a');
  await menu('resource-groups');
  await link('Create');
  await fill('#group-name', group);
  await choose('#group-region', 'eastus');
  await click('.wizard-actions [value="Review + create"]');
  await action('Create');

  if (!(await loc('#portal-menu').isVisible())) await click('[aria-label="Portal menu"]');
  await click('#portal-menu a[href="/"]');
  async function create(type, name, index) {
    if (type === 'vnet') await menu('virtual-networks');
    else await search('Network security groups');
    await snap(type + '-list');
    await link('Create');
    await choose('#group', { label: group });
    await fill('#network-name', name);
    await choose('#region', 'eastus');
    await snap(type + '-basics');
    if (type === 'vnet') {
      await action('Security');
      await snap('security');
      await action('IP addresses');
      await fill(field('Spaces'), '10.' + index + '.0.0/16');

      await fill(field('Ranges[0].Name'), index === 10 ? 'snet-web' : 'snet-dev');
      await fill(field('Ranges[0].Prefix'), '10.' + index + '.1.0/24');
      await snap('ip-addresses');
    }
    await action('Tags');
    await fill(field('Tags[0].Name'), 'lab');
    await fill(field('Tags[0].Value'), 'training');
    await snap('tags');
    await action('Review + create');
    await check('Validation passed');
    await snap('review');
    await action('Create');
    await check('Essentials');
    await snap(type + '-overview');
    return page.url();
  }

  const v = await create('vnet', 'vnet-audit-prod', 10);
  await link('Activity log');
  await check('Succeeded');
  await snap('activity');
  await link('Subnets');
  await link('+ Subnet');

  await fill(field('Input.Name'), 'snet-db');
  await fill(field('Input.Prefix'), '10.10.2.0/24');
  await action('Subnet');
  await check('251');
  await create('nsg', 'nsg-audit-web');
  await link('Activity log');
  await check('Succeeded');
  await link('Inbound security rules');
  await check('AllowVnetInBound');
  await page.waitForLoadState('domcontentloaded');
  await click('#toggle-default');
  if (await loc('[data-rule]:visible').count()) throw Error('default visibility');
  await click('#toggle-default');
  if (await loc('tbody a').count()) throw Error('editable defaults');
  await link('+ Add');
  await fill(field('Input.Rule.Name'), 'AllowHttps');
  await fill(field('Input.Rule.Priority'), '200');
  await fill(field('Input.Rule.DestinationPorts'), '443');
  await click('[value="TCP"]');
  await click('[value="Allow"]');
  await snap('rule-editor');
  await action('Rule');
  await check('AllowHttps');
  await link('AllowHttps');
  await fill(field('Input.Rule.Priority'), '210');
  await action('Rule');
  await check('210');
  await choose('[data-rule-field=port]', '443');
  if ((await loc('[data-rule]:visible').count()) !== 1) throw Error('port filter');
  await choose('[data-rule-field=port]', 'All');
  await snap('inbound');
  await link('Outbound security rules');
  await check('AllowInternetOutBound');
  await snap('outbound');
  await link('Subnets');
  await link('+ Associate');
  await choose('#vnet', v.split('/').pop());
  const chooseSubnet = async (s, name) =>
    choose(
      s,
      await loc(s + ' option')
        .filter({ hasText: name })
        .first()
        .getAttribute('value'),
    );
  await chooseSubnet(field('Input.Child'), 'snet-web');
  await snap('associate');
  await action('Associate');
  await check('snet-web');

  const remote = await create('vnet', 'vnet-audit-dev', 20);
  await search('vnet-audit-prod');
  await link('Peerings');
  await link('+ Add');
  for (const flag of ['Forward','RemoteForward']) {
    if (await loc(field('Input.' + flag)).isChecked()) throw Error('Unexpected forwarding default ' + flag);
  }
  await fill(field('Input.Name'), 'to-dev');
  await fill(field('Input.RemoteName'), 'to-web');
  await choose(field('Input.Target'), remote.split('/').pop());
  await snap('peering-editor');
  await action('Peer');
  await check('Connected');
  await snap('peerings');

  await link('Activity log');
  await check('virtualNetworkPeerings/write');
  await snap('peering-history');
  await menu('virtual-networks');
  await click('a[href="/traffic"]');
  for (const [side, name, ip] of [
    ['Source', 'snet-web', '10.10.1.4'],
    ['Destination', 'snet-db', '10.10.2.5'],
  ]) {
    await choose('#' + side, v.split('/').pop());
    await chooseSubnet('#' + side + 'Subnet', name);
    await fill('#' + side + 'IP', ip);
  }
  await choose('#Packet_Protocol', 'UDP');
  await fill('#DestinationPort', '443');
  await click('[name=response][value=false]');
  await check('Allowed');
  await choose('#Packet_Protocol', 'TCP');
  await fill('#DestinationPort', '443');
  await click('[name=response][value=true]');
  await check('Response · Allowed');
  await snap('traffic-allowed');

  const vnet = v.split('/').pop(),
    key = '51221',
    vmName = 'win51221';
  async function deploy(type, name, prepare) {
    await search(type === 'disks' ? 'Disks' : 'Virtual machines');
    await link('Create');
    await choose('#Input_Group', { label: group });
    await fill('#Input_Name', name);
    if (prepare) await prepare();
    await action('Review + create');
    await check('Validation passed');
    if (name === vmName) await snap('review');
    await action('Create');
    await check('Essentials');
    return page.url();
  }
  async function subnet() {
    await choose('#vnet', vnet);

    await chooseSubnet('#Input_Subnet', 'snet-web');
  }
  await deploy('virtual-machines', vmName, async () => {
    await click('[name=Inbound][value=Selected]');
    await choose('#Input_Port', '3389');
    await loc('#Input_Port').scrollIntoViewIfNeeded();
    await snap('vm-basics');
    await action('Disks');
    await snap('vm-disks');
    await action('Networking');
    await subnet();
    await loc('#Input_NewPublic').check();
    await snap('vm-networking');
    await action('Tags');
    await fill('[name="Tags[0].Name"]', 'lab');
    await fill('[name="Tags[0].Value"]', 'compute');
  });
  await snap('overview');
  await action('Restart');
  await check('Running');
  await action('Shutdown');
  await check('Stopped');
  await action('Start');
  await action('Stop');
  await check('Stopped (deallocated)');
  await link('Size');
  await snap('size');
  await click('[value="Standard_D8s_v5"]');
  await action('Resize');
  await link('Overview');
  await check('Standard_D8s_v5');
  const disk = await deploy('disks', 'data' + key, () => snap('disk-create'));
  await link('Activity log');
  await check('Succeeded');
  await search(vmName);
  await link('Disks');
  await choose('[name="Input.Data"]', 'Existing');
  await choose('[name="Input.Target"]', disk.split('/').pop());
  await action('AttachDisk');
  await check('data' + key);
  await snap('attached');

  await search(vmName);
  await action('Start');
  await check('Running');
  await link('Properties');
  await check('Resource ID');
  await link('Networking');
  await link(vmName + '-nic');
  await link('Effective security rules');
  await check('AllowHttps');
  await check('Allow-TCP-3389');
  await snap('effective');
  await search(vmName + '-nsg');
  await link('Network interfaces');
  await link(vmName + '-nic');
  await check('10.10.1.4');
  await menu('all-resources');
  await check(vmName);
  await snap('all');
  await link('vnet-audit-prod');
  await check('Essentials');

  await search(group);
  await link('vnet-audit-prod');
  await check('Essentials');
  await click('.breadcrumbs a');
  await click('[aria-label="Favorite resource vnet-audit-prod"]:visible');
  await click('#favorite-tab');
  await link('vnet-audit-prod');
  await check('Essentials');
  await click('.breadcrumbs a');
  await link('vnet-audit-prod');
  await check('Essentials');
  await search(vmName);
  await link('Activity log');
  await check('Succeeded');
  await search(group);
  await link('Deployments');
  await check('Succeeded');
  await restart();
  await go('/');
  await search(vmName);
  await check('Running');
  await check('Standard_D8s_v5');
  await link('Disks');
  await check('data51221');
  await snap('persisted');
  await search(group);
  await link('Delete resource group');
  await check('vnet-audit-prod');
  await check('vnet-audit-dev');
  await snap('confirm');
  await fill('#confirmation', group);
  await click('.danger');
  await page.waitForURL(base + '/services/resource-groups');
  await check('rg-unrelated');
  if ((await loc('main').innerText()).includes(group)) throw Error('group retained');
  await snap('deleted');
  if (errors.length) throw Error(errors.join('\n'));
}
