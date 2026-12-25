import assert from "node:assert/strict";
export async function verifyGroups(p, base, folder, restart) {
  const el = (s) => p.locator(s),
    click = (s) => el(s).first().click(),
    fill = (s, v) => el(s).fill(v);
  const text = async (t) => {
    await el("main").getByText(t, { exact: false }).first().waitFor();
  };
  const shot = async (name) => {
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
        name,
      );
      if (width === 1366 || (name === "rules" && width === 1920))
        await p.screenshot({
          path: folder + "/" + name + "-" + width + ".png",
        });
    }
  };
  const groups = () => click('#rail a[href="/entra/groups"]');
  const sub = (key) => click('.subnav a[href$="/' + key + '"]');
  const users = () => click('#rail a[href="/entra/users"]');

  const open = async (name) => {
    await groups();
    await el("#query").fill(name);
    await el("tbody a").filter({ hasText: name }).first().click();
  };
  const sg = "SG-IT-Admins",
    parent = "SG-Infrastructure",
    dyn = "SG-Dynamic-IT",
    team = "M365-Project-Team";
  const create = async (name, type = "Security", dynamic = false) => {
    await groups();
    await click('a[href="/entra/groups/create"]');
    await el("#Input_Type").selectOption({ label: type });
    await fill("#Input_Name", name);
    if (type === "Microsoft 365") await fill("#Input_Nickname", "project-team");
    if (dynamic) {
      await el("#Input_Membership").selectOption({ label: "Dynamic User" });
      await fill(".expression input", "IT");
      await click("#generate");
      assert.equal(
        await el("#Input_Rule").inputValue(),
        '(user.department -eq "IT")',
      );
    } else if (name === sg) await shot("create");
    await click("button[value=Create]");
    await text("Basic information");
  };
  const add = async (key, ...names) => {
    await sub(key);
    await click(".picker summary");
    for (const n of names)
      await el(".choices label")
        .filter({ hasText: n })
        .locator("input")
        .check();
    if (names.includes("alex62@")) await shot("picker");
    if (key === "owners") await shot("owner-picker");
    await click(".pick-panel .primary");
    if (!names.includes(parent)) await text("Add " + key + " completed");
  };
  const names = async (...wanted) =>
    assert.deepEqual(
      (await el("tbody a").allTextContents()).sort(),
      wanted.sort(),
    );
  const people = [
    ["Alex Morgan", "IT", "alex62"],
    ["Linda Davis", "HR", "linda62"],
    ["Daniel Miller", "IT", "daniel62"],
  ];
  const edit = async (alias, department) => {
    await users();
    await fill("#query", alias + "@");
    await click("tbody tr:visible a");
    await click('a[href$="/edit"]');
    await fill("#Input_Profile_Department", department);
    await click("footer .primary");
    await text("User properties saved");
  };
  const confirm = async (op) => {
    await click('button[value="' + op + '"]');
    await click("dialog .primary");
    await text(op + " completed");
  };
  await p.goto(base + "/");
  await click('.home-services a[href="/services/entra"]');
  await click('a[href="/entra/overview"]');
  await groups();
  await text("No groups found");
  for (const [name, department, alias] of people) {
    await users();
    await click(".tools summary");
    await click('.tools a[href="/entra/users/create"]');
    await fill("#Input_LocalName", alias);
    await fill("#Input_DisplayName", name);
    await click('footer [value="1"]');
    await fill("#Input_Profile_Department", department);
    await click("footer .primary");
    await click("footer [value=commit]");
    await text("User created successfully");
  }
  await create(sg);
  await add("members", "alex62@", "daniel62@");
  await names("Alex Morgan", "Daniel Miller");
  await shot("members");
  await add("owners", "linda62@");
  await names("Linda Davis");
  await shot("owners");
  await create(parent);
  await add("members", sg);
  await names(sg);
  await click('a[href="?all=true"]');
  await names(sg, "Alex Morgan", "Daniel Miller");
  await open(sg);
  await add("members", parent);
  await text("Circular group");
  await create(team, "Microsoft 365");
  await sub("members");
  await click(".picker summary");
  assert.equal(await el(".choices [data-security]").count(), 0);
  await create(dyn, "Security", true);
  await shot("overview");
  await sub("properties");
  await shot("properties");
  await sub("members");
  await names("Alex Morgan", "Daniel Miller");
  await edit("linda62", "IT");
  await open(dyn);
  await sub("members");
  await names("Alex Morgan", "Daniel Miller", "Linda Davis");
  await edit("daniel62", "Finance");
  await open(dyn);
  await sub("members");
  await names("Alex Morgan", "Linda Davis");
  await sub("dynamic-membership");
  const rule = '(user.department -eq "IT") -and (user.accountEnabled -eq true)';
  assert.equal(await el(".expression input").inputValue(), "IT");
  await click("#expression-add");
  const extra = el(".expression").last();
  await extra
    .locator("[aria-label=Property]")
    .selectOption({ label: "accountEnabled" });
  await extra.locator("input").fill("true");
  p.once("dialog", (d) => d.accept());
  await click("#generate");
  assert.equal(await el("#Input_Rule").inputValue(), rule);
  await shot("rules");
  await click("[data-mode=validate]");
  await click("#validate summary");
  await el(".choices label")
    .filter({ hasText: "linda62@" })
    .locator("input")
    .check();
  await click("[data-done]");
  await click("button[value=Validate]");
  await text("In group");
  assert(await el("#validate").isVisible());
  await shot("validation");
  await click("button[value=Rule]");
  await text("Rule completed");
  await users();
  await fill("#query", "alex62@");
  await click("tbody tr:visible a");
  await confirm("Disable account");
  await open(dyn);
  await sub("members");
  await names("Linda Davis");
  assert.equal(await el('.picker,button[value="Remove members"]').count(), 0);
  await open(sg);
  await sub("members");
  await names("Alex Morgan", "Daniel Miller");
  await open(dyn);
  await sub("dynamic-membership");
  await fill("#Input_Rule", "user.invalid -eq true");
  await click("button[value=Validate]");
  await text("Invalid membership rule");
  await users();
  await fill("#query", "alex62@");
  await click("tbody tr:visible a");
  await sub("groups");
  await names(sg, parent);
  await shot("user-groups");
  await groups();
  await shot("all");
  const download = p.waitForEvent("download");
  await click("#csv");
  assert.equal((await download).suggestedFilename(), "groups.csv");
  await click("#filters >> .. >> summary");
  await el("#filters label")
    .filter({ hasText: "Membership type" })
    .locator("select")
    .selectOption("Dynamic User");
  assert.equal(await el("tbody tr:visible").count(), 1);
  await click("#clear");
  await el('[aria-label="Select ' + sg + '"]').check();
  await el('[aria-label="Select ' + team + '"]').check();
  await confirm("Delete group");
  await sub("deleted");
  await shot("deleted");
  await el("#all").check();
  await confirm("Restore group");
  await open(sg);
  await click('.subnav a[href^="/entra/audit/"]');
  await el("tbody").getByText("Restore group").waitFor();
  await shot("audit");
  await restart();
  await groups();
  await names(sg, parent, dyn, team);
  await open(sg);
  await sub("owners");
  await names("Linda Davis");
  await sub("members");
  await names("Alex Morgan", "Daniel Miller");
  await open(parent);
  await sub("members");
  await names(sg);
  await open(dyn);
  assert.equal(
    await el('dd a[href$="/dynamic-membership"]').textContent(),
    rule,
  );
  await sub("members");
  await names("Linda Davis");
  // A second path must neither duplicate Alex nor disappear with the first.
  const expanded = async (...expected) => {
    await open(parent);
    await sub("members");
    await click('a[href="?all=true"]');
    await names(...expected);
  };
  await open(parent);
  await add("members", "alex62@");
  await expanded(sg, "Alex Morgan", "Daniel Miller");
  await groups();
  await el('[aria-label="Select ' + sg + '"]').check();
  await confirm("Delete group");
  await expanded("Alex Morgan");
  await groups();
  await sub("deleted");
  await el("#all").check();
  await confirm("Restore group");
  await expanded(sg, "Alex Morgan", "Daniel Miller");
  await sub("members");
  await el('[aria-label="Select Alex Morgan"]').check();
  await confirm("Remove members");
  await expanded(sg, "Alex Morgan", "Daniel Miller");
  await open(sg);
  const original = p.url();
  await sub("properties");
  await el("#Input_Membership").selectOption({ label: "Dynamic User" });
  await el(".expression [aria-label=Operator]").selectOption({ label: "-in" });
  await fill(".expression input", '["IT","HR"]');
  await click("#generate");
  assert.equal(
    await el("#Input_Rule").inputValue(),
    '(user.department -in ["IT","HR"])',
  );
  await click("button[value=Validate]");
  await text("Valid rule");
  await shot("conversion");
  await click("footer .primary");
  await shot("confirmation");
  await click("dialog [data-cancel]");
  await confirm("Change membership type");
  assert.equal(p.url(), original);
  await expanded(sg, "Alex Morgan", "Linda Davis");
  await edit("linda62", "Operations");
  await expanded(sg, "Alex Morgan");
  await open(sg);
  await sub("owners");
  await names("Linda Davis");
  await sub("properties");
  await el("#Input_Membership").selectOption({ label: "Assigned" });
  await confirm("Change membership type");
  assert.equal(p.url(), original);
  await edit("linda62", "IT");
  await restart();
  await expanded(sg, "Alex Morgan");
  await open(sg);
  await sub("owners");
  await names("Linda Davis");
  console.log("PASS membership integrity and conversion after restart");
  await click('header a[href="/"]');
  for (const [name, expected] of [
    ["vnet-audit-prod", "Essentials"],
    ["win51221", "Running"],
  ]) {
    await fill("#search", name);
    await click("#search-results a");
    await text(expected);
  }
  console.log("PASS 36 group steps");
}
