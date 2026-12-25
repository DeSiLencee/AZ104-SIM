import assert from "node:assert/strict";
export async function verifyIam(p, base, folder, restart) {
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
      if (width === 1366)
        await p.screenshot({ path: folder + "/" + n + ".png" });
    }
  };
  const teams = ["SG-Azure-Admins", "SG-Developers", "SG-Auditors"],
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
      await action("Create");
      await text("Basic information");
    }
    async function members(n) {
      await groups();
      await fill("#query", n);
      await l("tbody a").filter({ hasText: n }).first().click();
      await click('.subnav a[href$="/members"]');
    }
    for (const [i, n] of teams.entries()) {
      await members(n);
      await click(".picker summary");
      await l(".choices label")
        .filter({ hasText: aliases[i] + "@" })
        .locator("input")
        .check();
      await click(".pick-panel .primary");
      await text("Add members completed");
    }
    await click('header a[href="/"]');
    const sub = async () => {
      await search("Subscriptions");
      await link("AzureScope Lab Subscription");
    };
    await sub();
    const prod = "RG-Production",
      dev = "RG-Development",
      net = "iamnet63",
      vm = "iamvm63";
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
    await iam();
    await shot("subscription");
    await link("Roles");
    await shot("roles");
    await fill("#role-search", "Owner");
    await click("tr[data-name=Owner] [data-detail]");
    await shot("details");
    await fill("#operation-search", "*");
    await shot("permissions");
    await click("[data-definition=json]");
    assert.match(await l("#json").innerText(), /8e3af657/i);
    await shot("json");
    await click("#role-pane [data-close-iam]");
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
    await add("Owner", teams[0]);
    await shot("success");
    await iam(prod);
    await add("Contributor", teams[1]);
    await add("Reader", teams[2]);
    assert.equal(await rows.count(), 2);
    await shot("group");
    await iam(dev);
    await add("Reader", teams[1]);
    await shot("assignments");
    await iam(vm);
    await add("Virtual Machine Contributor", "iamlinda@");
    await shot("vm");
    await iam(net);
    await add("Network Contributor", "iamalex@");
    await shot("network");
    await add("Network Contributor", "iamalex@", true);
    await shot("duplicate");
    const person = await rows.getAttribute("data-person");
    await iam(dev);
    await text(teams[1]);
    await iam(prod);
    assert.equal(await rows.count(), 2);
    await rows.filter({ hasText: teams[2] }).locator("input").check();
    await click("#remove-iam");
    await shot("remove");
    await action("remove");
    await text("Removed 1");
    assert.equal(await rows.count(), 1);
    await text(teams[1]);
    await iam(net);
    await click("#assignments tbody tr[data-origin=direct] a");
    await click('a[href$="/edit"]');
    await fill("#Input_DisplayName", "Alex Morgan IAM");
    await click("footer .primary");
    await click('header a[href="/"]');
    await iam(net);
    await text("Alex Morgan IAM");
    assert.equal(await rows.getAttribute("data-person"), person);
    await iam(prod);
    await link("Activity log");
    await shot("activity");
    const events = await l("main").innerText();
    for (const operation of ["write","delete"])
      assert(events.includes("Microsoft.Authorization/roleAssignments/"+operation));
    assert.match(
      await l("main").innerText(),
      /role assignment|roleAssignments/i,
    );
    await restart();
    await p.reload();
    await iam(net);
    assert.equal(await rows.getAttribute("data-person"), person);
    await click("#assignments tbody tr[data-origin=direct] a");
    for (const [i, n] of teams.entries()) {
      await members(n);
      assert.match(
        await l("tbody").first().innerText(),
        new RegExp([person,"Linda Davis","Daniel Miller"][i]),
      );
    }
    await click('header a[href="/"]');
    for (const n of [net, vm]) {
      await search(n);
      await text("Essentials");
      await link("Access control (IAM)");
      assert.equal(await rows.count(), 1);
    }
  } catch (e) {
    console.log(p.url(), (await l("body").innerText()).slice(-900));
    throw e;
  }
}
