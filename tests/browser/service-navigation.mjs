// Use a fresh browser context. Only changes browser-local favorites.
export async function verifyServiceNavigation(page, base = 'http://localhost:5100') {
    const ready = () => page.waitForLoadState('load');
    const menu = page.locator('#portal-menu');
    const link = (scope, name) => scope.getByRole('link', { name, exact: true });
    async function navigate(name) {
        await ready();
        if (!await menu.isVisible())
            await page.getByRole('button', { name: 'Portal menu', exact: true }).click();
        await link(menu, name).click();
        await ready();
    }
    await page.goto(base);
    for (const name of ['Resource groups', 'All resources', 'Subscriptions', 'Virtual networks', 'Network security groups', 'Virtual machines',
        'Disks', 'Network interfaces', 'Public IP addresses', 'Availability sets']) {
        const id = name.toLowerCase().replaceAll(' ', '-');
        const row = page.locator(`[data-service-row="${id}"]`);
        const readOnly = ['subscriptions', 'all-resources'].includes(id);
        const create = id === 'resource-groups' ? '/resource-groups/create' : id === 'virtual-networks' ? '/network/create/vnet' :
            id === 'network-security-groups' ? '/network/create/nsg' : '/compute/create/' + id;
        async function checkList() {
            await page.waitForURL(base + '/services/' + id);
            await ready();
            if (await page.locator('.availability').count()) throw Error(name + ' placeholder');
            await page.locator('[data-resource-list]').waitFor();
            if (readOnly) return;
            await page.locator(`[data-resource-list] a[href="${create}"]`).waitFor();
        }
        await navigate('All services');
        const star = row.getByRole('button');
        if (await star.getAttribute('aria-pressed') !== 'true') await star.click();
        await link(row, name).click();
        await checkList();
        await navigate(id === 'virtual-networks' ? 'Virtual network' : name);
        await checkList();
        await page.getByRole('searchbox', { name: 'Search resources, services, and docs' }).fill(name);
        await link(page.locator('#search-results'), name).click();
        await checkList();
        await navigate('Home');
        const home = page.locator('.home-services');
        if (['virtual-networks', 'virtual-machines'].includes(id)) {
            await link(home, id === 'virtual-networks' ? 'Virtual network' : name).click();
            await checkList();
            await navigate('Home');
        }
        if (readOnly) continue;
        await link(home, 'Create a resource').click();
        await link(row, name).click();
        await checkList();
        await navigate('Create a resource');
        await link(row, 'Create').click();
        await page.waitForURL(base + create);
        await page.locator('form.wizard').waitFor();
    }
}
