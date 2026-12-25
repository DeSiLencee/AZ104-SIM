import { readFileSync } from "node:fs";
import assert from "node:assert/strict";
export async function verifyRbac(p, base, folder, restart) {
  const l = (s) => p.locator(s),
    click = (s) => l(s).first().click(),
    fill = (s, v) => l(s).fill(v),
    action = (v) => click('button[value="' + v + '"]'),
    link = (name) =>
      l("main").getByRole("link", { name, exact: true }).first().click(),
    search = async (n) => {
      await fill("#search", n);
      await click("#search-results a");
    },
    text = (t) => p.getByText(t).first().waitFor();
  const shot = async (n) => {
    for (const [width, height] of [
      [1920, 1080],
      [2560, 1440],
      [1366, 768],
    ]) {
      await p.setViewportSize({ width, height });
      assert(
        await p.evaluate(
          () => document.documentElement.scrollWidth <= innerWidth,
        ),
        n,
      );
      if (width === 1366 && (n === "restart" || n === "diagnostic"))
        await l(".op[open]").evaluate((el) =>
          el.scrollIntoView({ block: "center" }),
        );
      if (width === 1366)
        await p.screenshot({ path: folder + "/" + n + ".png" });
    }
  };
  const teams = [
      "SG-Developers",
      "SG-Infrastructure",
      "SG-Auditors",
      "SG-Dynamic-IT",
    ],
    aliases = ["iamalex", "iamlinda", "iamdaniel"];
  try {
    await p.goto(base + "/");
    await click('.home-services a[href="/services/entra"]');
    await click('a[href="/entra/overview"]');
    for (const [i, n] of [
      "Alex Morgan",
      "Linda Davis",
      "Daniel Miller",
    ].entries()) {
      await click('#rail a[href="/entra/users"]');
      await click(".tools summary");
      await click('.tools a[href="/entra/users/create"]');
      await fill("#Input_LocalName", aliases[i]);
      await fill("#Input_DisplayName", n);
      await click("footer .primary");
      await click("footer [value=commit]");
      await text("User created successfully");
    }
    const groups = () => click('#rail a[href="/entra/groups"]');
    for (const n of teams) {
      await groups();
      await click('a[href="/entra/groups/create"]');
      await fill("#Input_Name", n);
      if (n === teams[3]) {
        await l("#Input_Membership").selectOption({ label: "Dynamic User" });
        await fill(".expression input", "IT");
        await click("#generate");
      }
      await action("Create");
      await text("Basic information");
    }
    async function members(n) {
      await groups();
      await fill("#query", n);
      await l("tbody a").filter({ hasText: n }).first().click();
      await click('.subnav a[href$="/members"]');
    }
    async function join(n, q) {
      await members(n);
      await click(".picker summary");
      await l(".choices label").filter({ hasText: q }).locator("input").check();
      await click(".pick-panel .primary");
      await text("Add members completed");
    }
    await join(teams[0], "iamalex@");
    await join(teams[1], teams[0]);
    await join(teams[2], "iamlinda@");
    const users = () => click('#rail a[href="/entra/users"]');
    async function edit(value) {
      await users();
      await fill("#query", "iamdaniel@");
      await click("tbody tr:visible a");
      await click('a[href$="/edit"]');
      await fill("#Input_Profile_Department", value);
      await click("footer .primary");
      await text("User properties saved");
      await members(teams[3]);
      assert.equal(
        await l("tbody a").filter({ hasText: "Daniel Miller" }).count(),
        value === "IT" ? 1 : 0,
      );
    }
    await edit("IT");
    await click('header a[href="/"]');
    const sub = async () => {
      await search("Subscriptions");
      await link("AzureScope Lab Subscription");
    };
    await sub();
    const prod = "RG-Production",
      dev = "RG-Development",
      net = "iamnet63",
      vm = "VM-Production";
    for (const n of [prod, dev]) {
      await search("Resource groups");
      await link("Create");
      await fill("#group-name", n);
      await l("#group-region").selectOption("eastus");
      await click('.wizard-actions [value="Review + create"]');
      await action("Create");
    }
    await search("Virtual networks");
    await link("Create");
    await l("#group").selectOption({ label: prod });
    await fill("#network-name", net);
    await l("#region").selectOption("eastus");
    await action("IP addresses");
    await fill("[name=Spaces]", "10.63.0.0/16");
    await fill('[name="Ranges[0].Name"]', "default");
    await fill('[name="Ranges[0].Prefix"]', "10.63.0.0/24");
    await action("Review + create");
    await action("Create");
    const id = p.url().split("/").pop();
    await search("Virtual machines");
    await link("Create");
    await l("#Input_Group").selectOption({ label: prod });
    await fill("#Input_Name", vm);
    await action("Networking");
    await l("#vnet").selectOption(id);
    await l("#Input_Subnet").selectOption(
      await l("#Input_Subnet option")
        .filter({ hasText: "default" })
        .first()
        .getAttribute("value"),
    );
    await action("Review + create");
    await action("Create");
    await text("Essentials");
    await search("Virtual networks");
    await link("Create");
    await l("#group").selectOption({ label: dev });
    await fill("#network-name", "devnet63");
    await l("#region").selectOption("eastus");
    await action("IP addresses");
    await fill("[name=Spaces]", "10.64.0.0/16");
    await fill('[name="Ranges[0].Name"]', "default");
    await fill('[name="Ranges[0].Prefix"]', "10.64.0.0/24");
    await action("Review + create");
    await action("Create");
    const iam = async (n) => {
      if (n) await search(n);
      else await sub();
      await link("Access control (IAM)");
      await l("#assignments").waitFor({ state: "attached" });
    };
    const rows = l("#assignments tbody tr[data-origin=direct]");
    async function add(role, name, duplicate = false) {
      const owner = role === "Owner";
      await click(".add-menu summary");
      await click(".add-menu a");
      if (owner || role === "Contributor")
        await click("[data-family=privileged]");
      await fill("#role-search", role);
      await click('tr[data-name="' + role + '"] input');
      if (owner) await shot("role");
      await click("#next-step");
      await click("#pick-members");
      await fill("#member-search", name);
      await l("#picker label")
        .filter({ hasText: name })
        .locator("input")
        .check();
      if (owner) await shot("picker");
      await click("#accept");
      if (owner) await shot("members");
      await click("#next-step");
      if (owner) {
        await click("#unrestricted");
        await shot("conditions");
        await click("#next-step");
        await shot("review");
      }
      await action("assign");
      await text(
        duplicate
          ? "The role assignment already exists"
          : "Added 1 role assignment",
      );
      assert.equal(
        await rows.filter({ hasText: name }).filter({ hasText: role }).count(),
        1,
      );
    }
    await iam();
    await add("Reader", teams[2]);
    await shot("subscription");
    await iam(prod);
    await add("Contributor", teams[1]);
    await add("Reader", teams[3]);
    await shot("production");
    await iam(vm);
    await add("Reader", "iamalex@");
    await iam(vm);
    await link("Role assignments");
    const all = l("#assignments tr[data-origin]"),
      inherited = l("#assignments tr[data-origin=inherited]");
    assert.equal(await rows.count(), 1);
    assert.equal(await inherited.count(), 3);
    assert.equal(await inherited.filter({ hasText: prod }).count(), 2);
    assert.equal(
      await inherited
        .filter({ hasText: "AzureScope Lab Subscription" })
        .count(),
      1,
    );
    await shot("vm");
    await l("#scope-filter").selectOption("inherited");
    await click("#assignment-search");
    assert(await l("#select-page").isDisabled());
    assert.equal(
      await l("tr[data-origin=inherited] input:disabled").count(),
      3,
    );
    await shot("restrictions");
    await l("#scope-filter").selectOption("direct");
    await shot("filter");
    await l("#scope-filter").selectOption("");
    await click("[data-panel=settings]");
    await click("[value=dark]");
    await p.keyboard.press("Escape");
    await shot("dark");
    await click("[data-panel=settings]");
    await click("[value=light]");
    await p.keyboard.press("Escape");
    const close = () => click("#access-pane [data-close-iam]");
    const result = l("#access-result");
    async function inspect(q, first = false) {
      await link("Check access");
      if (first) await shot("check");
      await click("#open-access");
      await fill("#find-person", q);
      if (first) await shot("picker");
      await click(".access-choice:visible");
      await result.waitFor();
      return result
        .locator("tbody")
        .count()
        .then(async (n) => (n ? result.locator("tbody").innerText() : ""));
    }
    async function write(grant) {
      await click("#diagnostic > summary");
      const op = l(".op").filter({
        hasText: "Microsoft.Compute/virtualMachines/write",
      });
      assert.equal(
        await op.locator("strong").innerText(),
        grant ? "Granted" : "Not granted",
      );
      await op.locator("summary").click();
      await op.evaluate((el) => el.scrollIntoView({ block: "center" }));
    }
    let alex = await inspect("iamalex@", true);
    assert(
      alex.includes("Reader") &&
        alex.includes("This resource") &&
        alex.includes(teams[1]) &&
        alex.includes("Contributor"),
    );
    await shot("alex");
    await write(true);
    await l(".op[open]").evaluate((el) =>
      el.scrollIntoView({ block: "center" }),
    );
    await shot("diagnostic");
    await close();
    assert((await inspect(teams[0])).includes(teams[1]));
    await shot("group");
    await close();
    assert((await inspect("iamlinda@")).includes(teams[2]));
    await close();
    assert((await inspect("iamdaniel@")).includes(teams[3]));
    await shot("dynamic");
    await close();
    const entra = async () => {
      await search("Microsoft Entra ID");
      await click('a[href="/entra/overview"]');
    };
    const home = () => click('header a[href="/"]');
    await entra();
    await edit("Finance");
    await home();
    await iam(vm);
    assert.equal(await inspect("iamdaniel@"), "");
    await shot("empty");
    await close();
    await entra();
    await members(teams[0]);
    await l('[aria-label="Select Alex Morgan"]').check();
    await action("Remove members");
    await click("dialog .primary");
    await text("Remove members completed");
    await home();
    await iam(vm);
    alex = await inspect("iamalex@");
    assert(alex.includes("Reader") && !alex.includes("Contributor"));
    await write(false);
    await close();
    await entra();
    await join(teams[0], "iamalex@");
    await home();
    await iam(vm);
    assert((await inspect("iamalex@")).includes("Contributor"));
    await close();
    await iam("devnet63");
    assert.equal(await all.count(), 1);
    assert.equal(await all.filter({ hasText: teams[2] }).count(), 1);
    await shot("development");
    await iam(vm);
    await inherited
      .filter({ hasText: "Contributor" })
      .locator("a")
      .last()
      .click();
    await shot("source");
    await rows.filter({ hasText: "Contributor" }).locator("input").check();
    await click("#remove-iam");
    await action("remove");
    await text("Removed 1");
    await iam(vm);
    assert(!(await inspect("iamalex@")).includes("Contributor"));
    await write(false);
    await restart();
    await p.reload();
    await result.waitFor();
    assert((await result.innerText()).includes("Reader"));
    await write(false);
    assert((await l("#diagnostic").innerText()).includes(teams[1]));
    await shot("restart");
    await close();
    for (const n of [vm, net]) {
      await search(n);
      await text("Essentials");
    }
    await iam(prod);
    await link("Activity log");
    assert((await l("main").innerText()).includes("roleAssignments/delete"));
    await entra();
    await users();
    await l('[aria-label="Select Alex Morgan"]').check();
    await click('[value="Delete user"]');
    await click("dialog .primary");
    await l(".toast").waitFor();
    await home();
    await iam(vm);
    await text("Identity not found");
    await shot("unresolved");
    // Bounded additional coverage after the 60-step persistence assertions.
    const initial = await all.evaluateAll((rs) => rs.map((r) => r.dataset.id));
    const rejected = await l("#assignments").evaluate(async (form) => {
      const data = new FormData(form);
      data.set("operation", "remove");
      for (const selector of ["direct", "inherited"])
        data.append(
          "selected",
          form.querySelector("[data-origin=" + selector + "] input").value,
        );
      const response = await fetch(form.action, { method: "POST", body: data });
      return (await response.text()).includes("Stale or unrelated assignment");
    });
    assert(rejected);
    await p.reload();
    assert.deepEqual(
      await all.evaluateAll((rs) => rs.map((r) => r.dataset.id)),
      initial,
    );
    for (const role of [
      "Monitoring Reader",
      "Monitoring Contributor",
      "Network Contributor",
      "Storage Account Contributor",
      "Backup Reader",
    ]) {
      await click(".add-menu summary");
      await click(".add-menu a");
      await fill("#role-search", role);
      await click('tr[data-name="' + role + '"] input');
      await click("#next-step");
      await click("#pick-members");
      for (const name of teams)
        await l("#picker label")
          .filter({ hasText: name })
          .locator("input")
          .check();
      await click("#accept");
      await fill("#description", "=test");
      await click("#next-step");
      await action("assign");
      await text("Added 4 role assignment");
    }
    const pageRows = l("#assignments tr[data-origin]:visible");
    assert.equal(await pageRows.count(), 20);
    await click("#next");
    assert.equal(await pageRows.count(), 3);
    assert.equal(
      new Set(await all.evaluateAll((rs) => rs.map((r) => r.dataset.id))).size,
      23,
    );
    await l("#group-by").selectOption("Role");
    await l("#scope-filter").selectOption("inherited");
    assert.equal(await pageRows.count(), 2);
    await l("#scope-filter").selectOption("");
    const download = p.waitForEvent("download");
    await click("#download-iam");
    const csv = readFileSync(await (await download).path(), "utf8");
    assert(
      csv.includes("'=test") &&
        csv.includes("/resourceGroups/RG-Production") &&
        csv.includes("SG-Auditors"),
    );
    console.log(
      "PASS mixed removal, pagination, grouping and CSV",
      await all.count(),
    );
  } catch (e) {
    console.log(p.url(), (await l("body").innerText()).slice(-850));
    throw e;
  }
}
