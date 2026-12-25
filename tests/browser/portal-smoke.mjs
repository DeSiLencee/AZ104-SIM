// Pass a Playwright page from a disposable browser context.
export async function verifyPortal(page, base = 'http://localhost:5100') {
    const errors = [], requests = [];
    page.on('pageerror', e => errors.push(e.message));
    page.on('console', m => { if (m.type() === 'error') errors.push(m.text()); });
    page.on('request', r => { if (!r.url().startsWith(base + '/')) requests.push(r.url()); });
    page.on('response', r => { if (r.status() >= 400) errors.push(r.status() + ' ' + r.url()); });
    const check = (value, label) => { if (!value) throw new Error(label); };
    await page.goto(base + '/');
    await page.evaluate(() => {
        for (const key of ['favorites', 'menu', 'theme']) localStorage.removeItem('azurescope.' + key);
        localStorage.setItem('azurescope.menu', 'false');
    });
    await page.reload();
    await page.getByRole('button', { name: 'Portal menu', exact: true }).click();
    await page.locator('#portal-menu').getByRole('link', {name:'All services',exact:true}).click();
    await page.waitForLoadState("load");
    const favorite = page.getByRole('button', {name:'Favorite Virtual machines', exact:true});
    if (await favorite.getAttribute('aria-pressed') === 'true') await favorite.click();
    await favorite.click();
    check(await favorite.getAttribute('aria-pressed') === 'true', 'favorite toggle');
    await page.reload();
    check(await favorite.getAttribute('aria-pressed') === 'true', 'favorite persistence');
    await page.getByRole('button', {name:'Portal menu', exact:true}).click();
    check(await page.locator('#favorites').getByText('Virtual machines').isVisible(), 'favorite navigation');
    await page.keyboard.press('Escape');
    await favorite.click();
    await page.getByRole('button', {name:'Notifications', exact:true}).click();
    await page.getByRole('button', {name:/Dismiss Virtual machines/}).click();
    check(await page.getByText('No notifications.').isVisible(), 'notification dismissal');
    await page.keyboard.press('Escape');
    await page.getByRole('button', {name:'Settings', exact:true}).click();
    await page.getByLabel('Dark', {exact:true}).check();
    await page.reload();
    check(await page.locator('html').getAttribute('data-theme') === 'dark', 'theme persistence');
    const search = page.getByRole('searchbox', {name:'Search resources, services, and docs'});
    for (const [term, name] of [['VM','Virtual machines'],['Virtual machines','Virtual machines'],['vNeT','Virtual networks'],['NSG','Network security groups'],['Storage','Storage accounts'],['Entra','Microsoft Entra ID'],['Resource groups','Resource groups'],['Monitor','Monitor']]) {
      await search.fill(term);
      check(await page.locator('#search-results').getByRole('link', {name,exact:true}).isVisible(), 'search ' + term);
    }
    await search.fill('nonexistent-xyz');
    check(await page.getByText('No matching services or documentation.').isVisible(), 'empty search');
    await search.fill('VM');
    await search.press('ArrowDown');
    await page.keyboard.press('Enter');
    await page.getByRole('heading', {name:'Virtual machines',exact:true}).waitFor();
    await page.getByRole('button', {name:'Cloud Shell',exact:true}).click();
    check(await page.getByText(/No commands are accepted/).isVisible(), 'shell safety');
    await page.keyboard.press('Escape');
    check(!(await page.locator('#shell').isVisible()), 'shell close');
    check(errors.length === 0 && requests.length === 0, JSON.stringify({ errors, requests }));
    return { errors, requests, url:page.url() };
}
