// Run after mixed.mjs in its disposable copy. Never supply a learner host.
export async function verifyGuardrails(page, base) {
  await page.goto(base);
  await page.locator('#portal-menu a[href="/services/resource-groups"]').click();
  await page.locator('main').getByRole('link', { name: 'Create', exact: true }).click();
  const group = page.locator('#group-name');
  await page.selectOption('#subscription', { index: 0 });
  await page.selectOption('#group-region', 'eastus');
  for (const name of ['invalid/name', 'rg-unrelated']) {
    await group.fill(name);
    await page.locator('.wizard-actions [value="Review + create"]').click();
    if (await page.locator('.wizard-actions [value=Create]:enabled').count())
      throw Error('invalid group accepted');
    await page.locator('button[value=Basics]').first().click();
  }
  await group.fill('rg-encoding');
  await page.locator('.wizard-actions [value=Tags]').click();
  await page.getByRole('button', { name: 'Add tag', exact: true }).click();
  await page.fill('[name="Tags[0].Name"]', 'note');
  const sample = '<b>training & analysis</b>';
  await page.fill('[name="Tags[0].Value"]', sample);
  await page.locator('.wizard-actions [value="Review + create"]').click();
  await page.locator('.wizard-actions [value=Create]').click();
  await page.locator('main').getByRole('link', { name: 'Tags', exact: true }).first().click();
  await page.reload();
  if (
    (await page.inputValue('[name="Tags[0].Value"]')) !== sample ||
    (await page.locator('main b').filter({ hasText: 'training & analysis' }).count())
  )
    throw Error('tag encoding');
  await page.locator('main').getByRole('link', { name: 'Activity log', exact: true }).first().click();
  await page
    .locator('summary')
    .filter({ hasText: /Succeeded.*rg-encoding/ })
    .first()
    .waitFor();
  await page.fill('#search', 'rg-encoding');
  await page.locator('#search-results a').first().click();
  await page
    .locator('main')
    .getByRole('link', { name: 'Delete resource group', exact: true })
    .first()
    .click();
  await page.fill('#confirmation', 'rg-encoding');
  await page.locator('.danger').click();
  await page.waitForURL(base + '/services/resource-groups');

  await page.fill('#search', 'Virtual networks');
  await page.locator('#search-results a').first().click();
  await page.locator('main').getByRole('link', {name:'Create',exact:true}).click();
  await page.selectOption('#group',{label:'rg-unrelated'});
  await page.selectOption('#region','eastus');
  for (const name of ['a', 'a'.repeat(65), '_bad', 'bad.', 'bad-', 'a/b', 'a_', 'z'.repeat(64)]) {
    await page.fill('#network-name',name);
    await page.locator('.wizard-actions [value="Review + create"]').click();
    const valid = name === 'a_' || name.length === 64;
    if (await page.locator('.wizard-actions [value=Create]').isEnabled() !== valid)
      throw Error('VNet name boundary failure');
    if (!valid) await page.getByRole('alert').filter({hasText:'2–64'}).waitFor();
    await page.locator('button[value=Basics]').first().click();
  }
}
