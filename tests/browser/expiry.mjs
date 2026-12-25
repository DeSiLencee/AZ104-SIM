import assert from 'node:assert/strict';

export async function verifyExpiry(page, base, folder, restart) {
  const secondary = await page.context().browser().newContext();
  const other = await secondary.newPage();
  const longName = 'Alex Morgan Long Training Directory Account Preview';
  const alias = 'long-training-directory-account-name-preview-for-layout';
  const account = () => page.locator('[data-panel=account]').click();
  const operator = () => page.locator('.account-label').getByText('Training Operator').first().waitFor();
  const state = name => page.locator('.account-label').getByText(name).first().waitFor();
  const sleep = seconds => new Promise(resolve => setTimeout(resolve, seconds * 1000));
  try {
    await page.goto(base + '/');
    await page.locator('.home-services a[href="/services/entra"]').click();
    await page.locator('a[href="/entra/overview"]').click();
    await page.locator('#rail a[href="/entra/users"]').click();
    await page.locator('.tools summary').first().click();
    await page.locator('.tools a[href="/entra/users/create"]').click();
    await page.locator('#Input_LocalName').fill(alias);
    await page.locator('#Input_DisplayName').fill(longName);
    await page.locator('footer .primary').click();
    await page.locator('footer [value=commit]').click();
    await page.getByText('User created successfully').first().waitFor();
    await page.locator('header a[href="/"]').click();
    await account();
    await page.locator('#account').getByRole('link', {name: 'Switch simulated identity'}).click();
    await page.locator('#identity-search').fill(alias);
    await page.locator('.training-search button').click();
    await page.locator('.training-users a').press('Enter');
    const stale = await page.locator('.training-picker input[name=__RequestVerificationToken]').inputValue();
    const user = await page.locator('.training-picker input[name=user]').inputValue();
    const parallel = await page.evaluate(async ({stale,user}) => {
      const response = () => fetch('/training-identity', {method:'POST', redirect:'manual',
        headers:{'x-training-test':'expected-rejection'},
        body:new URLSearchParams({__RequestVerificationToken:stale, operation:'select',user,returnTo:'/'})});
      return (await Promise.all([response(),response()])).map(result=>result.status).sort();
    }, {stale,user});
    assert.deepEqual(parallel,[0,400]);
    await page.goto(base+'/');
    await state(longName);
    for (const [width,height,theme] of [[1366,768,'light'],[1920,1080,'dark'],[2560,1440,'light']]) {
      await page.setViewportSize({width,height});
      await page.reload();
      await page.locator('[data-panel=settings]').click();
      await page.locator('[value='+theme+']').click();
      await page.keyboard.press('Escape');
      await account();
      await page.locator('#account').getByText(alias,{exact:false}).first().waitFor();
      assert(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth));
      assert(await page.locator('#account').evaluate(panel=>panel.getBoundingClientRect().right<=innerWidth));
      await page.screenshot({path:folder+'/account-'+width+'.png'});
      await page.locator('#account [data-close]').click();
    }
    await page.goto(base+'/resource-groups/create');
    const expiring = await page.locator('main input[name=__RequestVerificationToken]').first().inputValue();
    await other.goto(base+'/');
    await sleep(4.5);
    await other.reload();
    await sleep(4.5);
    await other.reload();
    assert.match(await other.locator('.account-label').innerText(),/Training Operator/);
    await page.reload();
    await state('Recovery required');
    await account();
    await page.screenshot({path:folder+'/expired.png'});
    const old = await page.evaluate(async (token) => (await fetch('/resource-groups/create',{
      method:'POST', headers:{'x-training-test':'expected-rejection'},
      body:new URLSearchParams({__RequestVerificationToken:token,action:'Create'})})).status,expiring);
    assert.equal(old,400);
    await page.locator('#account [value=recover]').click();
    await operator();
    await restart();
    await page.reload();
    await state('Recovery required');
    await account();
    await page.locator('#account [value=recover]').click();
    await operator();
  } finally { await secondary.close(); }
}
