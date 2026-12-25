import assert from "node:assert/strict";
import { readFileSync, writeFileSync } from "node:fs";

// The shared identity workflow creates the directory, nested group, custom role and two VMs through the portal.
export async function exerciseEnforcement(h) {
  const {page, base, folder, l, click, fill, link, action, add, iam, search, choose, recover, shot,
    access, text, members, join, editRole, teams, prodVm, devVm} = h;
  const complete = new Set();
  const record = (...ids) => {
    for (const id of ids) complete.add(id);
    writeFileSync(folder + "/steps.json", JSON.stringify([...complete].sort((a,b) => a-b)));
  };
  const go = route => page.goto(new URL(route,base).href);
  const all = "/services/all-resources";
  const select = async name => { await go("/"); await choose(name); };
  const token = () => l('input[name="__RequestVerificationToken"]').first().inputValue();
  const version = () => l('[name="Input.Version"]').first().inputValue();
  const command = async (url, fields, status, code) => {
    const r = await page.request.post(url, {form:{__RequestVerificationToken:await token(), ...fields},maxRedirects:0});
    assert.equal(r.status(),status, (await r.text()).slice(0,500));
    if (code) assert((await r.text()).includes(code),code);
    return r;
  };
  async function captureFailure(response,name) {
    const evidence=await page.context().newPage();
    try {
      await evidence.route(base+"/verification-response", route=>route.fulfill({response}));
      await evidence.goto(base+"/verification-response");
      for(const [width,height] of [[1366,768],[1920,1080],[2560,1440]]){
        await evidence.setViewportSize({width,height});
        assert(await evidence.evaluate(()=>document.documentElement.scrollWidth<=innerWidth));
        await evidence.screenshot({path:folder+"/"+name+"-"+width+".png"});
      }
    } finally { await evidence.close(); }
  }
  const hidden = async (url,name) => {
    const r = await page.request.get(url);
    assert.equal(r.status(),404);
    assert(!(await r.text()).includes(name),name);
    assert(!(await page.content()).includes(name),name);
  };
  const confirm = async verb => {
    page.once("dialog",dialog=>dialog.accept());
    await action(verb);
    await page.waitForLoadState("domcontentloaded");
  };
  async function network(kind,name,group,index) {
    await search(kind === "vnet" ? "Virtual networks" : "Network security groups");
    await link("Create");
    await l("#group").selectOption({label:group});
    await fill("#network-name",name); await l("#region").selectOption("eastus");
    if (kind === "vnet") {
      await action("IP addresses");
      await fill('[name="Spaces"]',"10."+index+".0.0/16");
      await fill('[name="Ranges[0].Prefix"]',"10."+index+".1.0/24");
    }
    await action("Review + create"); await text("Validation passed"); await action("Create"); await text("Essentials");
    return page.url();
  }
  record(1,2,3,4,5,6,7);
  const sibling = await h.topology("RG-Production","VNET-SECOND","VM-PROD-02",65);
  const shared = await network("vnet","VNET-SHARED","RG-Network",66);
  await network("nsg","NSG-PROD","RG-Production");
  await network("nsg","NSG-DEV","RG-Development");
  await iam("RG-Development"); await add("Contributor","iamsarah@");
  await iam("RG-Restricted"); await add("Owner","iammichael@");
  await add("User Access Administrator","iamolivia@");
  const restricted = await l('input[name=arm]').first().inputValue();
  const restrictedId = page.url().split("?")[0].split("/").pop();
  await page.goto(prodVm); await link("Access control (IAM)"); await add("Reader","iamjames@");
  record(8);
  await go(all); await text("VM-PROD-02"); await text("VM-DEV-01"); await shot("operator-inventory"); record(9);
  await select("Emma Taylor"); record(10);
  await go(all); assert.equal(await l("[data-resource-row]").count(),0); record(11);
  assert(!(await page.content()).includes("RG-Production")); record(12);
  await fill("#search","VM-PROD"); assert.equal(await l('#search-results a[href^="/compute/"]').count(),0); record(13);
  await hidden(prodVm,"VM-PROD-01"); await shot("no-access"); record(14);
  await click("[data-panel=settings]"); await click("[value=dark]"); await page.keyboard.press("Escape");
  await shot("no-access-dark"); await click("[data-panel=settings]"); await click("[value=light]"); await page.keyboard.press("Escape");
  await recover(); record(15);
  await select("Daniel Miller"); record(16);
  await go(all); record(17); await text("VM-PROD-01"); await shot("reader-list"); record(18);
  await link("VM-PROD-01"); record(19); await text("Running"); assert(await l('button[value=Restart]').isDisabled()); record(20);
  const before = await version();
  await command(prodVm,{action:"Start","Input.Version":before},403,"AuthorizationFailed"); record(21,22);
  await page.reload(); assert.equal(await version(),before); record(23);
  await command(prodVm,{action:"Delete","Input.Confirm":"VM-PROD-01","Input.Version":before},403,"AuthorizationFailed"); record(24,25);
  const owner = "8e3af657-a8ff-443c-a75c-2fe8c4bcb635";
  const assign = {operation:"assign",arm:restricted,role:owner,assignmentType:"Active",duration:"Permanent",condition:"None",unrestricted:"true"};
  await command(base+"/iam/"+restrictedId,assign,403,"AuthorizationFailed"); record(26,27);
  await link("Access control (IAM)"); await shot("reader-iam");
  const csv = page.waitForEvent("download"); await click("#download-iam");
  const download=await csv;
  assert(download.suggestedFilename().endsWith(".csv"));
  const exported=readFileSync(await download.path(),"utf8");
  assert(exported.includes("James Anderson")); assert(!exported.includes("Sarah Wilson")); record(28);
  await go("/activity-log"); await l(".event").filter({hasText:"AzureScope authorization check"}).first().locator("summary").click(); await text("AuthorizationFailed"); record(29);
  await go("/compute/create/virtual-machines"); await text("OS disk created from the image"); await shot("vm-create-limitation");
  await recover(); record(30);
  await select("James Anderson"); record(31); await page.goto(prodVm); record(32); await text("Essentials"); record(33);
  await hidden(sibling,"VM-PROD-02"); record(34,35); await fill("#search","VM-PROD-02");
  assert.equal(await l('#search-results a[href^="/compute/"]').count(),0); record(36,37);
  await go(all); assert.equal(await l("[data-resource-row]").count(),1);
  assert.equal(await l("[data-pagination]").isVisible(),false);
  const deployments=await page.request.get(prodVm+"?tab=Deployments");
  assert(!/compute-[a-f0-9]{32}/.test(await deployments.text()));
  record(38);
  assert(!(await page.content()).includes("VM-DEV-01")); await shot("resource-reader"); record(39);
  await recover(); record(40);
  await page.goto(prodVm); await confirm("Stop"); await text("Stopped (deallocated)");
  await select("Alex Morgan"); record(41); await h.inside(".account-label","Alex Morgan"); record(42);
  await go(all); await text("VM-PROD-01");
  assert(!(await l("[data-resource-list]").first().innerText()).includes("VM-DEV-01"));
  record(43); await link("VM-PROD-01"); record(44);
  await access("VM-PROD-01",{read:true,"start/action":true,write:false},true); record(45,46);
  await page.goto(prodVm); await shot("helpdesk-commands"); await action("Start"); record(47); await text("Running"); record(48);
  await confirm("Restart"); record(49); await click("[data-panel=notifications]"); await text("Restart succeeded"); await click("#notifications [data-close]"); await shot("authorized-restart"); record(50);
  for (const [verb,ids] of [["Resize",[51,52]],["Delete",[53,54]],["Stop",[55,56]]]) {
    const denied = await command(prodVm,{action:verb,"Input.Version":await version()},403,"AuthorizationFailed");
    if (verb==="Resize") await captureFailure(denied,"denied-resize");
    record(...ids);
  }
  const otherContext = await page.context().browser().newContext();
  const other = await otherContext.newPage(); other.setDefaultTimeout(7000);
  const otherErrors=[];
  other.on("pageerror",e=>otherErrors.push(e.message));
  other.on("request",r=>{if(!r.url().startsWith(base+"/")) otherErrors.push(r.url())});
  try {
    h.setPage(other); await other.goto(base+"/"); await h.inside(".account-label","Training Operator"); record(57);
    await editRole(false,["deallocate/action"]); await shot("role-editor-result"); record(58);
    h.setPage(page); record(59); await page.reload(); assert(await l('[value=Stop]').isEnabled()); record(60);
    await confirm("Stop"); record(61); await text("Stopped (deallocated)"); record(62);
    h.setPage(other); await search("Microsoft Entra ID"); await click('a[href="/entra/overview"]');
    await members(teams[0]); await l('[aria-label="Select Alex Morgan"]').check();
    await action("Remove members"); await click("dialog .primary"); await text("Remove members completed"); record(63);
    h.setPage(page); await go(all); await hidden(prodVm,"VM-PROD-01");
    await go("/");
    await command(prodVm,{action:"Start","Input.Version":before},403,"AuthorizationFailed");
    record(64);
    h.setPage(other); await join(teams[0],"iamalex@"); record(65);
    h.setPage(page); await page.goto(prodVm); await text("Essentials"); record(66); await action("Start"); await text("Running"); record(67);
    await other.goto(base+"/activity-log"); const event = other.locator(".event").filter({hasText:"start/action"}).filter({hasText:"Alex Morgan"});
    assert(await event.count()>0); record(68);
    await hidden(devVm,"VM-DEV-01"); record(69); await recover(); record(70);
    await select("Sarah Wilson"); record(71); await go(all); await link("VM-DEV-01"); record(72);
    await confirm("Stop"); record(73); await text("Stopped (deallocated)"); record(74);
    await command(prodVm,{action:"Restart","Input.Version":before},403,"AuthorizationFailed"); record(75,76);
    await command(base+"/iam/"+restrictedId,assign,403,"AuthorizationFailed"); record(77,78);
    await select("Linda Davis"); record(79); await go(all); await text("VNET-SHARED"); record(80);
    const sg = await network("nsg","NSG-Linda","RG-Network"); record(81);
    await link("Inbound security rules"); await link("+ Add"); await fill('[name="Input.Rule.Name"]',"AllowHttps");
    await fill('[name="Input.Rule.Priority"]',"220"); await fill('[name="Input.Rule.DestinationPorts"]',"443"); await action("Rule"); record(82);
    await page.reload(); await text("AllowHttps"); await shot("network-rule"); record(83);
    await command(prodVm,{action:"Restart","Input.Version":before},403,"AuthorizationFailed"); record(84,85);
    await page.goto(sg); await link("Subnets"); await link("+ Associate");
    await l("#vnet").selectOption(shared.split("/").pop());
    await l('[name="Input.Child"]').selectOption({label:"default"}); await action("Associate"); await text("VNET-SHARED");
    await page.goto(shared); await link("Peerings");
    const versionBefore = await version();
    const remote = await other.request.get(base+"/services/virtual-networks");
    const href = (await remote.text()).match(/href="(\/network\/[a-f0-9-]+)">VNET-DEV</i)?.[1];
    assert(href);
    const linkedFailure = await command(shared,{action:"Peer","Input.Name":"to-dev","Input.RemoteName":"from-shared","Input.Target":href.split("/").pop(),"Input.Version":versionBefore},403,"LinkedAuthorizationFailed"); record(86); await captureFailure(linkedFailure,"linked-denial");
    await page.reload(); assert.equal(await version(),versionBefore); assert(!(await l("main").innerText()).includes("to-dev")); record(87);
    await recover(); record(88);
    await select("Olivia Martin"); record(89); await iam("RG-Restricted");
    await add("Reader","Emma Taylor"); record(90);
    h.setPage(other); await other.goto(base+"/"); await choose("Emma Taylor"); await search("RG-Restricted"); await text("Essentials"); record(91);
    h.setPage(page);
    const row=l("#assignments tbody tr").filter({hasText:"Emma Taylor"});
    await row.locator("input").check(); await click("#remove-iam"); await action("remove"); await text("Removed 1"); record(92);
    assert.equal((await other.request.get(base+"/resource-groups/"+restrictedId)).status(),404); record(93);
    await link("Roles"); await click('tr[data-name="Reader"] summary');
    await l('tr[data-name="Reader"]').getByRole("link",{name:"Clone"}).click();
    await fill("#role-name","Restricted review role"); await click("#role-review");
    await shot("custom-role-review"); await click("#role-submit"); await l('tr[data-name="Restricted review role"]').waitFor();
    await command(base+"/iam/"+prodVm.split("/").pop(),{...assign,arm:"invalid"},403,"AuthorizationFailed"); record(94,95);
    await select("Michael Brown"); record(96); await iam("RG-Restricted"); await link("Roles"); await text("Owner"); record(97);
    await command(base+"/entra/users",{operation:"Delete user"},403,"Training Operator required"); record(98,99);
    assert.equal(await l('tr[data-name="Owner"] [data-delete-role]').count(),0); record(100);
    h.setPage(other); await other.goto(base+"/"); await recover(); await search("Microsoft Entra ID"); await click('a[href="/entra/overview"]');
    await click('#rail a[href="/entra/users"]'); await fill("#query","iammichael@"); await click("tbody tr:visible a");
    await action("Disable account"); await click("dialog .primary"); await l(".toast").waitFor(); record(101);
    h.setPage(page); await go("/"); await h.inside(".account-label","Recovery required"); record(102,103); await shot("disabled-recovery"); await recover(); record(104);
    await page.goto(prodVm); await text("Running"); record(105);
    const stale = await token();
    const tab = await page.context().newPage();
    try {
      h.setPage(tab);
      await tab.goto(base + "/");
      await choose("Daniel Miller");
    } finally {
      h.setPage(page);
      await tab.close();
    }
    await page.goto(prodVm);
    await h.inside(".account-label", "Daniel Miller");
    await command(prodVm,{action:"Stop","Input.Version":await version()},403,"AuthorizationFailed"); record(106,107);
    await command(prodVm,{__RequestVerificationToken:stale,action:"Stop","Input.Version":await version()},400); record(108,109);
    await select("Emma Taylor"); await go(all); assert.equal(await l("[data-resource-row]").count(),0); record(110);
    assert.equal((await page.request.get(prodVm+"?tab=Access%20control%20(IAM)&view=assignments")).status(),404); record(111);
    await select("Daniel Miller"); await go("/activity-log"); await l(".event").filter({hasText:"AzureScope authorization check"}).first().locator("summary").click(); await text("AuthorizationFailed"); record(112);
    assert(await l(".event").filter({hasText:"Alex Morgan"}).filter({hasText:"Succeeded"}).count()>0); await shot("audit"); record(113);
    await h.restart(); record(114); await go("/"); await h.inside(".account-label","Recovery required"); await recover(); record(115);
    await page.goto(prodVm); await text("Running"); record(116); await iam("RG-Production"); await text("SG-Infrastructure"); record(117);
    await link("Roles"); await text("VM Helpdesk Operator"); record(118); await page.goto(sg); await link("Inbound security rules"); await text("AllowHttps"); record(119);
    assert.deepEqual(otherErrors,[]); record(120);
    assert.equal(complete.size,120);
  } finally { h.setPage(page); await otherContext.close(); }
}
