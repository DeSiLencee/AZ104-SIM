import assert from "node:assert/strict";
import { readFileSync } from "node:fs";

export async function verifyEntra(p, base, folder, restart) {
  const el = (s) => p.locator(s);
  const click = (s) => el(s).first().click();
  const shot = async (name) => {
    for (const width of [1920, 2560, 1366]) {
      await p.setViewportSize({
        width,
        height: width === 1366 ? 768 : (width * 9) / 16,
      });
      assert(
        await p.evaluate(
          () => document.documentElement.scrollWidth <= innerWidth,
        ),
        name + " overflow " + width,
      );
      if (width === 1366 || ["users", "properties", "audit"].includes(name))
        await p.screenshot({
          path:
            folder + "/" + name + (width === 1366 ? "" : "-" + width) + ".png",
        });
    }
  };
  const users = () => click('#rail a[href="/entra/users"]');
  const deleted = () => click('#rail a[href="/entra/users/deleted"]');
  const openUser = (name) => p.getByRole("link", { name, exact: true }).click();
  const guid = async (label) => {
    const value = await el("dt")
      .filter({ hasText: label })
      .locator("xpath=following-sibling::dd[1]/button")
      .getAttribute("data-copy");
    assert.match(value, /^[a-f0-9-]{36}$/i);
    return value;
  };
  const create = async (alias, name, manager) => {
    await users();
    await click(".tools summary");
    await click('.tools a[href="/entra/users/create"]');
    await el("#Input_LocalName").fill(alias);
    await el("#Input_DisplayName").fill(name);
    if (manager) {
      await click('footer [value="1"]');
      await el("#manager-search").fill("Alex");
      await el("#Input_ManagerId").selectOption(manager);
    }
    await click("footer .primary");
    await click("footer [value=commit]");
    await check("User created successfully");
    return guid("Object ID");
  };
  const check = async (text) => {
    await p.getByText(text, { exact: false }).first().waitFor();
  };
  const confirm = async (op) => {
    await click('[value="' + op + '"]');
    await shot(op.replaceAll(" ", "-"));
    await click("dialog .primary");
    await el(".toast").waitFor();
  };
  await p.goto(base + "/");
  await click('.home-services a[href="/services/entra"]');
  await click("#search");
  await el('#search-results a[href="/services/entra"]').waitFor();
  await el("#search").fill("azure active directory");
  await click('#search-results a[href="/services/entra"]');
  await p.waitForLoadState("load");
  await shot("azure");
  await click('a[href="/entra/overview"]');
  await shot("overview");
  const tenant = await guid("Tenant ID");
  await click(".tabs a:last-child");
  await el("[name=name]").fill("Contoso Training");
  await shot("tenant-edit");
  await click("main .primary");
  await check("Tenant properties saved");
  await click(".brand");
  await shot("home");
  await click("#menu");
  await p.reload();
  assert(await el("#rail").isHidden());
  await click("#menu");
  await click('main a[href="/entra/users"]');
  await check("No users found");
  await click(".tools summary");
  await click('.tools a[href="/entra/users/create"]');
  await shot("basics");
  await click("footer .primary");
  await el(".validation-summary-errors").waitFor();
  await el("#Input_LocalName").fill("alex");
  await el("#Input_DisplayName").fill("Alex Morgan");
  await click('footer [value="1"]');
  await el("#Input_Profile_Department").fill("IT");
  await el("#Input_Profile_JobTitle").fill("System Administrator");
  await el("#Input_Profile_UsageLocation").selectOption("US");
  await shot("properties");
  await click('footer [value="2"]');
  await shot("assignments");
  await click("footer .primary");
  await el("footer [value=commit]").waitFor();
  await shot("review");
  await click("footer .primary");
  await check("User created successfully");
  await users();
  await openUser("Alex Morgan");
  await check("System Administrator");
  await check("United States");
  const alex = await guid("Object ID");
  const user = p.url();
  await shot("detail");
  await click('a[href$="/edit"]');
  await shot("edit");
  await el("#Input_Profile_Department").fill('=Test,"CSV"');
  await el("#Input_Profile_JobTitle").fill("Cloud Administrator");
  await el("#Input_LocalName").fill("renamed");
  await click("footer .primary");
  await check("renamed@");
  assert.equal(p.url(), user);
  assert.equal(await guid("Object ID"), alex);
  await check("Cloud Administrator");
  const second = await create("blair", "Blair Taylor", alex);
  await click(".tabs a:last-child");
  await check("Alex Morgan ·");
  await click('dd a[href="' + new URL(user).pathname + '"]');
  await confirm("Disable account");
  await users();
  await click("#filters >> .. >> summary");
  await el("#filters label")
    .filter({ hasText: "Account status" })
    .locator("select")
    .selectOption("Disabled");
  await check("1 user found");
  await click("#filters >> .. >> summary");
  await openUser("Alex Morgan");

  await confirm("Enable account");
  await confirm("Reset password");
  await click(".tabs a:last-child");
  await check("Last simulated reset");
  await shot("profile");
  await click('#rail a[href="/entra/users"]');
  await click(".tools summary");
  await click('a[href="/entra/users/invite"]');
  await el("#Input_ExternalEmail").fill("consultant@example.com");
  await el("#SendMessage").check();
  await el("#Message").fill("Preview only");
  await shot("invite");
  await click('footer [value="1"]');
  await el("#Input_ManagerId").selectOption(second);
  await click("footer .primary");
  await click("footer [value=commit]");
  await check("Pending acceptance");
  await check("Guest");
  assert(await el('[value="Reset password"]').isDisabled());
  await confirm("Simulate redemption");
  await check("Accepted");
  await click('#rail a[href="/entra/users"]');
  await shot("users");
  await click("#columns >> .. >> summary");
  await el("#columns label")
    .filter({ hasText: "Object ID" })
    .locator("input")
    .uncheck();
  await p.reload();
  assert(await el("thead th").filter({ hasText: "Object ID" }).isHidden());
  await click("thead th:nth-child(2) button");
  assert.equal(
    await el("tbody tr").first().locator("a").innerText(),
    "consultant@example.com",
  );
  await el("#query").fill("renamed");
  await click("#filters >> .. >> summary");
  await el("#filters label")
    .filter({ hasText: "User type" })
    .locator("select")
    .selectOption("Member");
  await check("1 user found");
  const downloading = p.waitForEvent("download");
  await click("#csv");
  const csv = readFileSync(await (await downloading).path(), "utf8");
  assert(csv.includes(`"'=Test,""CSV"""`) && !csv.includes("consultant"));
  await click("#clear");
  const disposable = await create("temporary", "Temporary Example");
  await users();
  await el('[aria-label="Select Alex Morgan"]').check();
  await el('[aria-label="Select Temporary Example"]').check();
  await confirm("Delete user");
  assert.equal(await el("tbody tr").count(), 2);
  assert.equal(await el("tbody").getByText("Alex Morgan").count(), 0);
  await deleted();
  await shot("deleted");
  await el("#all").check();
  await confirm("Restore user");
  await users();
  await openUser("Alex Morgan");
  assert.equal(await guid("Object ID"), alex);
  await click('.subnav a[href^="/entra/audit/"]');
  await el("tbody").getByText("Restore user", {exact:true}).first().waitFor();
  assert(
    (await el("tbody tr").allInnerTexts()).every((row) => row.includes(alex)),
  );
  await users();
  await openUser("Temporary Example");
  await confirm("Delete user");
  await deleted();
  await el("#all").check();
  await confirm("Permanently delete");
  await check("No users found");
  await click('#rail a[href="/entra/audit"]');
  for (const activity of [
    "Create user",
    "Update user",
    "Change UPN",
    "Enable account",
    "Disable account",
    "Reset password",
    "Invite external user",
    "Delete user",
    "Restore user",
    "Permanently delete",
    "Assign manager",
    "Remove manager",
    "Update tenant properties",
  ])
    await el("tbody").getByText(activity, { exact: true }).first().waitFor();
  assert((await el("tbody").innerText()).includes(disposable));
  await shot("audit");
  await el("select[name=Activity]").selectOption({ label: "Change UPN" });
  await click("form.tools button");
  assert.equal(await el("tbody tr").count(), 1);
  await click("form.tools a");
  await check("Directory actions");
  await restart();
  await click('#rail a[href="/entra/overview"]');
  assert.equal(await guid("Tenant ID"), tenant);
  await users();
  await openUser("Alex Morgan");
  assert.equal(await guid("Object ID"), alex);
  await check("Enabled");
  await check("Cloud Administrator");
  await users();
  await openUser("consultant@example.com");
  await click(".tabs a:last-child");
  await check("Blair Taylor ·");
  await click('dd a[href="/entra/users/' + second + '"]');
  assert.equal(await guid("Object ID"), second);
  await click('header a[href="/"]');
  for (const [resource, expected] of [
    ["vnet-audit-prod", "Essentials"],
    ["win51221", "Running"],
  ]) {
    await el("#search").fill(resource);
    await click("#search-results a");
    await check(expected);
  }
  console.log("PASS 43 steps", tenant, alex, second);
  // Fill a second page through the real form endpoint in this disposable context.
  await p.goto(base + "/entra/users/create");
  const token = await el('[name="__RequestVerificationToken"]').inputValue();
  for (let n = 0; n < 18; ++n) {
    const response = await p.request.post(base + "/entra/users/create", {
      maxRedirects: 0,
      form: {
        __RequestVerificationToken: token,
        action: "commit",
        "Input.LocalName": "test" + n,
        "Input.DisplayName": "Paging example " + n,
        "Input.Domain": "azurescopelab.onmicrosoft.com",
      },
    });
    assert.equal(response.status(), 302);
  }
  await p.goto(base + "/entra/users");
  await check("21 users found");
  await el("#all").check();
  await click("#next");
  await check("20 selected");
  assert.equal(await el("tbody tr:visible").count(), 1);
  await el("#all").check();
  await check("21 selected");
  await click("#prev");
  assert(await el("#all").isChecked());
  await el("#query").fill("consultant");
  await check("1 user found · 1 selected");
}
