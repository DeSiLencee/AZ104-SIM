import { exerciseEnforcement } from "./enforcement.mjs";
import assert from "node:assert/strict";
export async function verifyIdentity(page, base, folder, restart, enforcement = false) {
  let p = page;
  const l = (s) => p.locator(s),
    click = (s) => l(s).first().click(),
    fill = (s, v) => l(s).fill(v),
    action = (v) => click('button[value="' + v + '"]'),
    link = (name) =>
      l("main").getByRole("link", { name, exact: true }).first().click(),
    search = async (n) => {
      if (await l("#access-pane[open]").count())
        await click("#access-pane [data-close-iam]");
      await fill("#search", n);
      await click("#search-results a");
    },
    text = (t) => p.getByText(t).first().waitFor();
  const inside = async (selector, word) =>
    l(selector).getByText(word, { exact: false }).first().waitFor();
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
      if (enforcement && process.argv.includes("--integration")) {
        const sizes = {
          "operator-inventory": 1366, "no-access-dark": 1920, "reader-iam": 2560,
          "helpdesk-commands": 1366, "access": 1920, "disabled-recovery": 1366
        };
        if (sizes[n] === width)
          await p.screenshot({path: folder + "/" + n + "-" + width + ".png"});
      } else if (enforcement) await p.screenshot({path: folder + "/" + n + "-" + width + ".png"});
      else if (width === 1366)
        await p.screenshot({ path: folder + "/" + n + ".png" });
    }
  };
  const teams = ["SG-Helpdesk", "SG-Infrastructure", "SG-Auditors"],
    aliases = [
      "iamalex",
      "iamlinda",
      "iamdaniel",
      "iamdisabled",
      "iamdisposable", "iamsarah", "iammichael", "iamemma", "iamjames", "iamolivia",
    ];
  try {
    await p.goto(base + "/");
    await click("[data-panel=account]");
    await inside("#account", "Training Operator");
    await shot("operator");
    await click("#account [data-close]");
    await click('.home-services a[href="/services/entra"]');
    await click('a[href="/entra/overview"]');
    const names = [
      "Alex Morgan",
      "Linda Davis",
      "Daniel Miller",
      "Disabled Training",
      "Disposable Student", "Sarah Wilson", "Michael Brown", "Emma Taylor", "James Anderson", "Olivia Martin",
    ];
    async function createUser(i) {
      const n = names[i];
      await click('#rail a[href="/entra/users"]');
      await click(".tools summary");
      await click('.tools a[href="/entra/users/create"]');
      await fill("#Input_LocalName", aliases[i]);
      await fill("#Input_DisplayName", n);
      if (i === 3) await l("#Input_Enabled").uncheck();
      await click("footer .primary");
      await click("footer [value=commit]");
      await text("User created successfully");
    }
    for (let i = 0; i < (enforcement ? names.length : 4); i++) await createUser(i);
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
    await join(teams[1], teams[0]);
    await join(teams[2], "iamdaniel@");
    await click('header a[href="/"]');
    const sub = async () => {
      await search("Subscriptions");
      await link("AzureScope Lab Subscription");
    };
    await sub();
    const prod = "RG-Production",
      dev = "RG-Development",
      net = enforcement ? "VNET-PROD" : "iamnet63",
      vm = enforcement ? "VM-PROD-01" : "VM-Production";
    for (const n of (enforcement ? [prod,dev,"RG-Network","RG-Restricted"] : [prod,dev])) {
      await search("Resource groups");
      await link("Create");
      await fill("#group-name", n);
      await l("#group-region").selectOption("eastus");
      await click('.wizard-actions [value="Review + create"]');
      await action("Create");
    }
    async function topology(group, vnet, machine, octet) {
      await search("Virtual networks");
      await link("Create");
      await l("#group").selectOption({ label: group });
      await fill("#network-name", vnet);
      await l("#region").selectOption("eastus");
      await action("IP addresses");
      await fill("[name=Spaces]", "10." + octet + ".0.0/16");
      await fill('[name="Ranges[0].Name"]', "default");
      await fill('[name="Ranges[0].Prefix"]', "10." + octet + ".0.0/24");
      await action("Review + create");
      await action("Create");
      const id = p.url().split("/").pop();
      await search("Virtual machines");
      await link("Create");
      await l("#Input_Group").selectOption({ label: group });
      await fill("#Input_Name", machine);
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
      return p.url();
    }
    const prodVm = await topology(prod, net, vm, 63),
      devVm = await topology(dev, enforcement ? "VNET-DEV" : "dev-network", enforcement ? "VM-DEV-01" : "VM-Development", 64);
    const iam = async (n) => {
      if (n) await search(n);
      else await sub();
      await link("Access control (IAM)");
      await l(".iam-tabs").first().waitFor({ state: "attached" });
    };
    const rows = l("#assignments tbody tr[data-origin=direct]");
    async function add(role, name, duplicate = false) {
      const owner = ["Owner","User Access Administrator","Role Based Access Control Administrator"].includes(role);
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
    const help = "VM Helpdesk Operator",
      prefix = "Microsoft.Compute/virtualMachines/";
    const home = () => click('header a[href="/"]');
    const entra = async () => {
      await search("Microsoft Entra ID");
      await click('a[href="/entra/overview"]');
    };
    async function editRole(create, verbs) {
      await iam(prod);
      await link("Roles");
      if (create) {
        await click(".add-menu summary");
        await link("Add custom role");
        await fill("#role-name", help);
        await fill("#role-desc", "Local helpdesk training");
      } else {
        await click('tr[data-name="' + help + '"] summary');
        await link("Edit");
      }
      await l("[data-stage]").nth(1).click();
      await click("#include");
      await fill("#op-search", "Microsoft.Compute");
      await click("#providers button");
      for (const verb of verbs)
        await l('#op-list input[value="' + prefix + verb + '"]').check();
      await click("#add-ops");
      await click("#role-review");
      await click("#role-submit");
      await l("#role-list").waitFor();
    }
    await editRole(true, ["read", "instanceView/read", "start/action", "restart/action"]);
    await iam(prod);
    await add(help, teams[1]);
    await iam();
    await add("Reader", teams[2]);
    await iam(enforcement ? "RG-Network" : prod);
    await add("Network Contributor", "iamlinda@");
    await p.goto(prodVm);
    const data = await l("form.compute")
      .first()
      .evaluate((form) => ({
        url: location.pathname + "?tab=Overview",
        token: form.querySelector("input[name=__RequestVerificationToken]")
          .value,
        version: form.querySelector('[name="Input.Version"]')?.value ?? "",
      }));
    const oldOverview = await l("main").innerText();
    async function denied(url, values, status) {
      const actual = await p.evaluate(
        async ({ url, values }) =>
          (
            await fetch(url, {
              method: "POST",
              headers: { "x-training-test": "expected-rejection" },
              body: new URLSearchParams(values),
            })
          ).status,
        { url, values },
      );
      assert.equal(actual, status);
    }
    async function account() {
      if (await l("#access-pane[open]").count())
        await click("#access-pane [data-close-iam]");
      await click("[data-panel=account]");
    }
    async function picker() {
      await account();
      await l("#account")
        .getByRole("link", { name: "Switch simulated identity" })
        .click();
    }
    async function choose(name, capture = false) {
      await picker();
      if (capture) await shot("picker");
      await fill("#identity-search", name);
      await click(".training-search button");
      if (capture) await shot("search");
      await l(".training-users a").first().press("Enter");
      if (capture) await shot("confirm");
      await click("button[value=select]");
      await l(".account-label").filter({ hasText: name }).waitFor();
    }
    async function recover() {
      if (await l(".training-picker").count())
        await click(".training-picker button[value=recover]");
      else {
        await account();
        await click("#account button[value=recover]");
      }
      await l(".account-label")
        .filter({ hasText: "Training Operator" })
        .waitFor();
    }
    async function access(
      resource,
      expected,
      capture = false,
      provider = prefix,
    ) {
      await iam(resource);
      await link("Check access");
      await link("View my access");
      const result = l("#access-result");
      await result.waitFor();
      if (capture) {
        const body = await result.innerText();
        for (const name of [help, prod, teams[1]])
          assert(body.includes(name), name);
        await shot("access");
      }
      await click("#diagnostic > summary");
      for (const [verb, yes] of Object.entries(expected))
        assert.equal(
          await l(".op")
            .filter({ hasText: provider + verb })
            .locator("strong")
            .innerText(),
          yes ? "Granted" : "Not granted",
          verb,
        );
      if (capture) {
        await shot("membership");
        await click(".op summary");
        await shot("diagnostics");
        await link("Analyze an operation and its dependencies");
        await l("#operation").selectOption(prefix + "start/action");
        await click("form button.primary");
        await inside("#authorization-result", "Granted");
        await shot("analysis");
      } else await click("#access-pane [data-close-iam]");
    }
    async function concealed(route, name) {
      const response = await p.request.get(route);
      assert.equal(response.status(), 404);
      assert(!(await response.text()).includes(name));
      await p.goto(base + "/services/all-resources");
      assert.equal(await l('a[href="'+new URL(route).pathname+'"]').count(),0);
      const data=JSON.parse(await l("#portal-catalog").textContent());
      assert(!data.resources.some(r=>r.Route===new URL(route).pathname));
    }
    if (enforcement) {
      return await exerciseEnforcement({page, base, folder, restart, l, click, fill, link, action, add,
        iam, search, choose, recover, shot, access, text, inside, members, join, editRole, teams, prodVm, devVm,
        topology, setPage: next => { p = next; }});
    }
    await choose("Alex Morgan", true);
    await shot("active");
    await click("[data-panel=settings]");
    await click("[value=dark]");
    await p.keyboard.press("Escape");
    await account();
    await shot("dark");
    await click("#account [data-close]");
    await click("[data-panel=settings]");
    await click("[value=light]");
    await p.keyboard.press("Escape");
    await p.reload();
    await inside(".account-label", "Alex Morgan");
    await home();
    await shot("home");
    await search("Microsoft Entra ID");
    await text("Directory administration requires Training Operator");
    await shot("entra");
    await home();
    await access(
      vm,
      {
        read: true,
        "start/action": true,
        "restart/action": true,
        delete: false,
        write: false,
      },
      true,
    );
    await concealed(devVm, "VM-Development");
    await p.goto(prodVm);
    await account();
    await inside("#account", "Azure RBAC");
    await shot("preview");
    await click("#account [data-close]");
    const previewToken = await l(
      "form.compute [name=__RequestVerificationToken]",
    )
      .first()
      .inputValue();
    await denied(
      data.url,
      {
        __RequestVerificationToken: previewToken,
        tab: "Overview",
        action: "Stop",
        "Input.Version": data.version,
      },
      403,
    );
    await p.reload();
    assert.match(await l("main").innerText(), /Running/);
    assert.match(oldOverview, /Running/);
    assert(await l('[value="Stop"]').isDisabled());
    const secondContext = await p
        .context()
        .browser()
        .newContext({ viewport: { width: 1366, height: 768 } }),
      b = await secondContext.newPage();
    b.setDefaultTimeout(5000);
    const bErrors = [];
    b.on("pageerror", (e) => bErrors.push(e.message));
    b.on("request", (r) => {
      if (!r.url().startsWith(base + "/")) bErrors.push(r.url());
    });
    b.on("response", (r) => {
      if (r.status() >= 400) bErrors.push(r.status());
    });
    b.on("console", (m) => {
      if (m.type() === "error") bErrors.push(m.text());
    });
    try {
      p = b;
      await p.goto(base + "/");
      await inside(".account-label", "Training Operator");
      await choose("Daniel Miller");
      await access("VM-Development", { read: true, write: false });
      p = page;
      await p.reload();
      await inside(".account-label", "Alex Morgan");
      const sibling = await page.context().newPage();
      await sibling.goto(base + "/");
      assert.match(
        await sibling.locator(".account-label").innerText(),
        /Alex Morgan/,
      );
      await sibling.close();
      p = b;
      await recover();
      await editRole(false, ["deallocate/action"]);
      p = page;
      await access(vm, { "deallocate/action": true });
      p = b;
      await entra();
      await members(teams[0]);
      await l('[aria-label="Select Alex Morgan"]').check();
      await action("Remove members");
      await click("dialog .primary");
      await text("Remove members completed");
      p = page;
      await concealed(prodVm, vm);
      p = b;
      await join(teams[0], "iamalex@");
      p = page;
      await p.reload();
      await access(vm, { read: true, "deallocate/action": true });
      p = b;
      async function user(alias) {
        if (!p.url().includes("/entra/")) await entra();
        await click('#rail a[href="/entra/users"]');
        await fill("#query", alias + "@");
        await click("tbody tr:visible a");
        return p.url().split("/").pop();
      }
      const original = await user("iamalex");
      await click('a[href$="/edit"]');
      await fill("#Input_DisplayName", "Alex Morgan Updated");
      await fill("#Input_LocalName", "alexupdated");
      await click("footer .primary");
      await text("User properties saved");
      assert(p.url().endsWith(original));
      p = page;
      await p.reload();
      await inside(".account-label", "Alex Morgan Updated");
      await account();
      await inside("#account", "alexupdated@");
      await click("#account [data-close]");
      async function userAction(command) {
        await click('[value="' + command + '"]');
        await click("dialog .primary");
        await l(".toast").waitFor();
      }
      p = b;
      await user("alexupdated");
      await userAction("Disable account");
      p = page;
      await p.reload();
      await inside(".account-label", "Recovery required");
      await account();
      await inside("#account", "This user is disabled");
      await shot("invalidated");
      await click("#account [data-close]");
      await recover();
      p = b;
      await user("alexupdated");
      await userAction("Enable account");
      p = page;
      await choose("Alex Morgan Updated");
      await recover();
      await picker();
      await fill("#identity-search", "Disabled Training");
      await click(".training-search button");
      await inside(".training-users", "Disabled");
      assert.equal(await l(".training-users a").count(), 0);
      await shot("disabled");
      await l(".training-picker")
        .getByRole("link", { name: "Close", exact: true })
        .click();
      await choose("Linda Davis");
      await access(
        net,
        { read: true, write: true },
        "",
        "Microsoft.Network/virtualNetworks/",
      );
      await concealed(prodVm, vm);
      assert.equal((await p.request.get(base + "/entra/users")).status(), 403);
      await p.goto(base + "/training-identity");
      const directoryForm = l(".training-picker form[method=post]").first();
      const directoryToken = await directoryForm
        .locator("[name=__RequestVerificationToken]")
        .inputValue();
      await denied(
        base + "/entra/users",
        {
          operation: "Delete user",
          __RequestVerificationToken: directoryToken,
        },
        403,
      );
      await home();
      await recover();
      await entra();
      await createUser(4);
      const disposable = p.url().split("/").pop();
      await home();
      await choose("Disposable Student");
      p = b;
      await user("iamdisposable");
      assert(p.url().endsWith(disposable));
      await userAction("Delete user");
      p = page;
      await p.reload();
      await account();
      await inside("#account", "This user was deleted");
      await shot("deleted");
      await click("#account [data-close]");
      await recover();
      await p.goto(prodVm);
      await text("Essentials");
      await home();
      await choose("Linda Davis");
      await p.context().addCookies([
        {
          name: "AzureScope.Training",
          value: "invalid",
          url: base,
          httpOnly: true,
          sameSite: "Strict",
        },
      ]);
      await p.reload();
      await inside(".account-label", "Recovery required");
      await account();
      await shot("recovery");
      await click("#account [data-close]");
      await recover();
      await denied(
        data.url,
        {
          __RequestVerificationToken: data.token,
          tab: "Overview",
          action: "Stop",
          "Input.Version": data.version,
        },
        400,
      );
      await choose("Linda Davis");
      await restart();
      await p.reload();
      await inside(".account-label", "Recovery required");
      await recover();
      await p.goto(devVm);
      await text("Essentials");
      await search(net);
      await text("Essentials");
      await iam(prod);
      assert((await rows.allTextContents()).some((row) => row.includes(help)));
      await link("Roles");
      assert.equal(await l('tr[data-name="' + help + '"]').count(), 1);
      await link("Activity log");
      await inside(".event", "roleDefinitions/write");
      await entra();
      await members(teams[0]);
      await text("Alex Morgan Updated");
      assert.deepEqual(bErrors, []);
    } finally {
      await secondContext.close();
    }
  } catch (e) {
    console.log(p.url(), (await p.locator("body").innerText()).slice(-850));
    throw e;
  }
}
