export async function verifyShell(page, base) {
    await page.goto(base);
    const menu = page.locator('#portal-menu');
    await menu.locator('[href="/dashboard"]').click();
    await page.getByText('No dashboard tiles').waitFor();
    await page.locator('.breadcrumbs a[href="/"]').click();
    await page.waitForURL(base + '/');
    await page.locator('[data-panel=help]').click();
    await page.locator('#help a[href^="https://learn.microsoft.com/"]').waitFor();
    await page.keyboard.press('Escape');
    for (const docked of [false, true]) {
        await page.locator('[data-panel=settings]').click();
        await page.locator('#remember-menu').setChecked(docked);
        await page.reload();
        if (await menu.isVisible() !== docked) throw Error('Menu preference lost');
        if (!docked) {
            await page.locator('[data-panel=portal-menu]').click();
            await menu.waitFor();
            await page.keyboard.press('Escape');
        }
    }
}
