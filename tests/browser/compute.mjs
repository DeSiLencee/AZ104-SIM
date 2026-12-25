// A disposable simulator and clean browser context are required. The workflow deletes its own group.
export async function verifyCompute(page,base,folder){
    const errors=[];
    page.setDefaultTimeout(4500);
    page.on('pageerror',e=>errors.push(e.message));
    page.on('console',m=>{if(m.type()==='error')errors.push(m.text())});
    page.on('request',r=>{if(!r.url().startsWith(base+'/'))errors.push(r.url())});
    page.on('response',r=>{if(r.status()>=400)errors.push(r.status()+' '+r.url())});
    page.on('dialog',dialog=>dialog.accept());
    const loc=s=>page.locator(s),go=path=>page.goto(base+path),click=s=>loc(s).first().click();
    const action=v=>click('button[value="'+v+'"]'),link=name=>loc('main').getByRole('link',{name,exact:true}).first().click();
    const choose=(s,v)=>loc(s).selectOption(v),fill=(s,v)=>loc(s).fill(v);
    const option=async (s,text)=>choose(s,await loc(s+' option').filter({hasText:text}).first().getAttribute('value'));
    const check=async text=>{if(!(await loc('main').innerText()).includes(text))throw Error(text+' missing at '+page.url())};
    const snap=async name=>{
        if(await page.evaluate(()=>document.documentElement.scrollWidth>innerWidth))errors.push('overflow '+name);
        if(folder)await page.screenshot({path:folder+'/'+name+'.png'});
    };
    const key=Date.now().toString().slice(-5),group='rg-compute-'+key,vmName='win'+key,linux='lin'+key;
    await go('/resource-groups/create');await fill('#group-name',group);await choose('#group-region','eastus');
    await click('.wizard-actions [value="Review + create"]');await action('Create');
    const groupUrl=page.url();
    await go('/network/create/vnet');await choose('#group',{label:group});await fill('#network-name','net'+key);
    await choose('#region','eastus');await action('Review + create');await action('Create');await check('Essentials');
    const vnet=page.url().split('/').pop();
    async function create(type,name,prepare){
        await go('/services/'+type);await link('Create');await choose('#Input_Group',{label:group});await fill('#Input_Name',name);
        if(prepare)await prepare();
        await action('Review + create');await check('Validation passed');
        if(name===vmName)await snap('review');
        await action('Create');await check('Essentials');return page.url();
    }
    async function subnet(){
        await choose('#vnet',vnet);
        await choose('#Input_Subnet',await loc('#Input_Subnet option:checked').evaluate(o=>o.parentElement.querySelector('option[data-owner]:not([hidden])').value));
    }
    const set=await create('availability-sets','set'+key,()=>snap('set-create'));
    const vm=await create('virtual-machines',vmName,async()=>{
        await choose('#Input_Availability','Set');await choose('#Input_Set',set.split('/').pop());
        await choose('#Input_Location','westus2');
        if(await loc('#Input_Set').inputValue() || !await loc('#Input_Availability option[value=Zone]').isDisabled())
            throw Error('Incompatible placement selectable');
        await choose('#Input_Location','eastus');
        await choose('#Input_Set',set.split('/').pop());
        await click('[name=Inbound][value=Selected]');
        await choose('#Input_Port','3389');await snap('vm-basics');await action('Disks');await snap('vm-disks');
        await action('Networking');await subnet();await snap('vm-networking');
        await action('Tags');await fill('[name="Tags[0].Name"]','lab');await fill('[name="Tags[0].Value"]','compute');
    });
    await snap('overview');await action('Restart');await check('Running');await action('Shutdown');await check('Stopped');await action('Start');
    await action('Stop');await check('Stopped (deallocated)');await link('Size');await snap('size');
    await click('[value="Standard_D8s_v5"]');await action('Resize');await link('Overview');await check('Standard_D8s_v5');
    const disk=await create('disks','data'+key,()=>snap('disk-create'));
    await page.goto(vm);await link('Disks');await choose('[name="Input.Data"]','Existing');
    await choose('[name="Input.Target"]',disk.split('/').pop());await action('AttachDisk');await check('data'+key);await snap('attached');
    await page.goto(disk);await link('Delete');await fill('[name="Input.Confirm"]','data'+key);await action('Delete');await check('in use');
    await link('Size + performance');await fill('#Input_GiB','256');await action('Expand');await check('256');await snap('expansion');
    await page.goto(vm);await link('Disks');await action('DetachDisk');
    const nic=await create('network-interfaces','adapter'+key,async()=>{await subnet();await snap('nic-create')});
    await link('IP configurations');await choose('#Input_Static','true');await fill('#Input_Address','10.0.0.9');await action('Ip');
    await snap('ip-config');await link('Overview');await check('10.0.0.9');
    await link('Network security group');await option('#Input_Nsg',vmName+'-nsg');await action('Security');await snap('nic-security');
    await choose('#Input_Nsg','');await action('Security');await page.reload();
    if(await loc('#Input_Nsg').inputValue())throw Error('NSG still attached');
    await option('#Input_Nsg',vmName+'-nsg');await action('Security');
    const ip=await create('public-ip-addresses','ip'+key,()=>snap('public-create'));
    await link('Configuration');await choose('[name="Input.Target"]',nic.split('/').pop());await action('Associate');await check('adapter'+key);
    await action('Disassociate');await page.reload();
    if(await loc('[value=Disassociate]').count())throw Error('IP still associated');
    await choose('[name="Input.Target"]',nic.split('/').pop());await action('Associate');await check('adapter'+key);
    await link('Overview');await snap('public-ip');
    await page.goto(vm);await link('Networking');await choose('[name="Input.Target"]',nic.split('/').pop());
    await action('AttachNic');await check('Secondary');await snap('networking');await action('DetachNic');await link('Overview');await action('Start');
    await link('Networking');await link(vmName+'-nic');await link('Effective security rules');await check('Allow-TCP-3389');await snap('effective');
    const other=await create('virtual-machines',linux,async()=>{
        await choose('#Input_Availability','Zone');await choose('#Input_Zone','1');
        await choose('#Input_Image',{index:3});await choose('#Input_Authentication','SSH public key');
        await action('Networking');await subnet();await loc('#Input_NewPublic').check();
    });
    if(await loc('dt').filter({hasText:'Availability zone'}).locator('xpath=following-sibling::dd[1]').first().innerText()!=='1')throw Error('Zone lost');
    await go('/traffic');await option('#SourceNic',vmName+' /');await option('#DestinationNic',linux+' /');
    await click('[name=response][value=true]');await check('Response · Allowed');await snap('traffic');
    await go('/');await check(linux);await click('[aria-label="Favorite resource '+linux+'"]');await click('#favorite-tab');await check(linux);
    await fill('#search',linux);await loc('#search-results a[href^="/compute/"]').first().click();await check('Essentials');
    await page.goto(groupUrl);await check(vmName);await check('data'+key);await snap('group');
    await go('/services/virtual-machines');await check(vmName);await snap('vm-list');
    for (const [width,height] of [[1140,522],[1366,768],[1759,832],[1920,1080],[2560,1440]]){
        await page.setViewportSize({width,height});await page.goto(vm);await snap('vm-'+width);
    }
    await page.setViewportSize({width:1366,height:768});await page.goto(other);
    await click('[data-panel=settings]');await click('[value=dark]');await page.keyboard.press('Escape');await snap('dark');
    await click('[data-panel=settings]');await click('[value=light]');await page.keyboard.press('Escape');
    await link('Delete');await fill('[name="Input.Confirm"]',linux);await snap('delete');await action('Delete');
    await go('/services/network-interfaces');await check(linux+'-nic');
    await page.goto(groupUrl);await link('Delete resource group');await fill('#confirmation',group);await click('.danger');
    if(!page.url().endsWith('/services/resource-groups'))throw Error('group cascade failed');
    if(errors.length)throw Error(errors.join('\n'));
}
