import { readFileSync } from "node:fs";
import assert from "node:assert/strict";
export async function verifyCustom(p, base, folder, restart) {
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
  const teams = ["SG-Helpdesk"],
    aliases = ["iamalex", "iamlinda"];
  try {
    await p.goto(base + "/");
    await click('.home-services a[href="/services/entra"]');
    await click('a[href="/entra/overview"]');
    for (const [i, n] of ["Alex Morgan", "Linda Davis"].entries()) {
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
    const help = "VM Helpdesk Operator",
      prefix = "Microsoft.Compute/virtualMachines/",
      team = teams[0];
    const row = (n) => l('tr[data-name="' + n + '"]'),
      roleId = (n) => row(n).getAttribute("data-key");
    const start = async () => {
      await click(".add-menu summary");
      await link("Add custom role");
    };
    const tab = (n) => l("[data-stage]").nth(n).click();
    async function ops(verbs, exclude = false) {
      await click(exclude ? "#exclude" : "#include");
      await fill("#op-search", "Microsoft.Compute");
      if (verbs.length === 3) await shot("providers");
      await click("#providers button");
      for (const v of verbs)
        await l('#op-list input[value="' + prefix + v + '"]').check();
      if (verbs.length === 3 || exclude)
        await shot(exclude ? "exclude" : "operations");
      await click("#add-ops");
    }
    async function save(capture = false) {
      await click("#role-review");
      await l("#role-submit").waitFor();
      if (capture) await shot("review");
      await click("#role-submit");
      await l("#role-list").waitFor();
    }
    async function show(n) {
      await row(n).locator("[data-detail]").click();
      await l("#role-pane").waitFor();
    }
    async function menu(n, cmd) {
      await row(n).locator("summary").click();
      await row(n).getByText(cmd, { exact: true }).click();
    }
    async function remove(n) {
      await rows.filter({ hasText: n }).locator("input").check();
      await click("#remove-iam");
      await action("remove");
      await text("Removed 1");
    }
    async function check(expected, snap = false) {
      await iam(vm);
      const content = await inspect("iamalex@");
      if (snap) {
        assert(
          content.includes(help) &&
            content.includes(team) &&
            content.includes(prod),
        );
        await shot("access");
      }
      await click("#diagnostic > summary");
      for (const [op, yes] of Object.entries(expected))
        assert.equal(
          await l(".op")
            .filter({ hasText: prefix + op })
            .locator("strong")
            .innerText(),
          yes ? "Granted" : "Not granted",
          op,
        );
      await close();
    }
    await iam();
    await link("Roles");
    assert.equal(await l("#role-list tbody tr").count(), 14);
    await shot("roles");
    await l("#role-type").selectOption("BuiltInRole");
    await shot("builtins");
    await click(".add-menu summary");
    await shot("entry");
    await link("Add custom role");
    await click("[value=scratch]");
    await fill("#role-name", help);
    await fill("#role-desc", "Start and restart VMs");
    await shot("scratch");
    await tab(1);
    await ops(["read", "start/action", "restart/action"]);
    await shot("permissions");
    await tab(2);
    await click("#chosen-scopes button");
    await click("#add-scopes");
    await l("#scope-type").selectOption("Resource groups");
    await l("#available-scopes label")
      .filter({ hasText: prod })
      .locator("input")
      .check();
    await shot("scope-picker");
    await click("#select-scopes");
    assert((await l("#chosen-scopes").innerText()).includes(prod));
    await shot("scopes");
    await tab(3);
    const data = JSON.parse(await l("#raw").inputValue());
    assert.equal(data.properties.permissions[0].actions.length, 3);
    await shot("json");
    await click('[data-json="Edit"]');
    await fill("#raw", "{");
    await click('[data-json="Save"]');
    await text("Invalid portal JSON");
    await shot("invalid");
    await click('[data-json="Cancel edits"]');
    assert.deepEqual(JSON.parse(await l("#raw").inputValue()), data);
    await click('[data-json="Edit"]');
    data.properties.description = "Helpdesk support";
    await fill("#raw", JSON.stringify(data, null, 2));
    await shot("editor");
    await click('[data-json="Save"]');
    await l("#raw[readonly]").waitFor();
    await tab(0);
    assert.equal(await l("#role-desc").inputValue(), "Helpdesk support");
    await save(true);
    const idHelp = await roleId(help);
    await l("#role-type").selectOption("CustomRole");
    assert(await row(help).isVisible());
    await shot("custom");
    await show(help);
    await shot("details");
    await click("#role-pane [data-close-iam]");
    await iam(prod);
    await add(help, team);
    const assignment = await rows.getAttribute("data-id");
    await l("#assignment-role").selectOption(help);
    assert(await rows.isVisible());
    await shot("assignment");
    await check(
      {
        read: true,
        "start/action": true,
        "restart/action": true,
        delete: false,
        write: false,
      },
      true,
    );
    await iam(dev);
    await click(".add-menu summary");
    await click(".add-menu a");
    await fill("#role-search", help);
    assert.equal(await row(help).count(), 0);
    const rejected = await l("#iam-wizard").evaluate(async (form, id) => {
      const data = new FormData(form);
      data.set("operation", "assign");
      data.set("role", id);
      data.set(
        "principals",
        form.querySelector("input[data-name=SG-Helpdesk]").value,
      );
      const res = await fetch(form.action, { method: "POST", body: data });
      return (await res.text()).includes(
        "Choose a role available at this scope",
      );
    }, idHelp);
    assert(rejected);
    await iam(prod);
    await link("Roles");
    await menu(help, "Edit");
    await shot("edit");
    await tab(1);
    await ops(["deallocate/action"]);
    await save();
    assert.equal(await roleId(help), idHelp);
    await link("Role assignments");
    assert.equal(await rows.getAttribute("data-id"), assignment);
    await check({ "deallocate/action": true });
    await iam(prod);
    await link("Roles");
    await show(help);
    const download = p.waitForEvent("download");
    await click("#role-download");
    const file = readFileSync(await (await download).path());
    await click("#role-pane [data-close-iam]");
    await start();
    await click("[value=import]");
    await l("#import-role").setInputFiles({
      name: "help.json",
      mimeType: "application/json",
      buffer: file,
    });
    await p.waitForFunction(
      (n) => document.querySelector("#role-name").value === n,
      help,
    );
    await shot("import");
    await tab(1);
    await click("#include");
    await fill("#op-search", "Microsoft.Storage");
    await click("#providers button");
    await click("[value=data]");
    const blob =
      "Microsoft.Storage/storageAccounts/blobServices/containers/blobs/read";
    await l('#op-list input[value="' + blob + '"]').check();
    await click("#add-ops");
    await tab(3);
    assert.deepEqual(
      JSON.parse(await l("#raw").inputValue()).properties.permissions[0]
        .dataActions,
      [blob],
    );
    await tab(1);
    await l("#chosen-ops tr")
      .filter({ hasText: blob })
      .locator("button")
      .click();
    await tab(3);
    assert.deepEqual(
      JSON.parse(await l("#raw").inputValue()).properties.permissions[0]
        .dataActions,
      [],
    );
    await tab(0);
    await fill("#role-name", "Imported help");
    await save();
    assert.notEqual(await roleId("Imported help"), idHelp);
    const reader = await roleId("Reader");
    await menu("Reader", "Clone");
    await shot("clone");
    await fill("#role-name", "Operations without delete");
    await tab(3);
    await click('[data-json="Edit"]');
    const clone = JSON.parse(await l("#raw").inputValue());
    clone.properties.permissions[0].actions = [prefix + "*"];
    await fill("#raw", JSON.stringify(clone));
    await click('[data-json="Save"]');
    await l("#raw[readonly]").waitFor();
    await tab(1);
    await ops(["delete"], true);
    await save();
    assert.equal(await roleId("Reader"), reader);
    await show("Reader");
    assert((await l("#blocks").innerText()).includes("*/read"));
    await click("#role-pane [data-close-iam]");
    await iam(prod);
    await add("Operations without delete", team);
    await check({ write: true, delete: false });
    await iam(prod);
    await add("Contributor", team);
    await check({ delete: true });
    await iam(prod);
    await remove("Contributor");
    await remove("Operations without delete");
    await link("Roles");
    async function del() {
      await menu(help, "Delete");
      await click("#delete-role button.primary");
    }
    await del();
    await text("There are existing role assignments");
    await shot("dependency");
    await link("Role assignments");
    await remove(help);
    await check({ read: false, "start/action": false });
    await iam(prod);
    await link("Roles");
    await del();
    await text("Custom role deleted");
    assert.equal(await row(help).count(), 0);
    await shot("deleted");
    await iam(prod);
    await add("Reader", "iamlinda@");
    await restart();
    await p.reload();
    assert((await rows.innerText()).includes("Reader"));
    await link("Roles");
    assert.equal(await row("Imported help").count(), 1);
    assert.equal(await roleId("Reader"), reader);
    await click("[data-panel=settings]");
    await click("[value=dark]");
    await p.keyboard.press("Escape");
    await shot("dark");
    await link("Activity log");
    await shot("activity");
    for (const op of ["write", "delete"])
      assert((await l("main").innerText()).includes("roleDefinitions/" + op));
    for (const n of [net, vm]) {
      await search(n);
      await text("Essentials");
    }
    await search("Microsoft Entra ID");
    await click('a[href="/entra/overview"]');
    await members(team);
    await text("Alex Morgan");
  } catch (e) {
    console.log(p.url(), (await l("body").innerText()).slice(-950));
    throw e;
  }
}
