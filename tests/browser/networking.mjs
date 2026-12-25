// Supply a fresh Playwright page and a disposable server. This creates and deletes test resources.
export async function verifyNetworking(page,base,folder) {
    const errors=[];
    page.setDefaultTimeout(4000);
    page.on('pageerror',e=>errors.push(e.message));
    page.on('console',m=>{if(m.type()==='error')errors.push(m.text())});
    page.on('request',r=>{if(!r.url().startsWith(base+'/'))errors.push(r.url())});
    page.on('response',r=>{if(r.status()>=400) errors.push(r.status()+' '+r.url())});
    const go=u=>page.goto(base+u), loc=s=>page.locator(s), fill=(s,v)=>loc(s).fill(v);
    const click=s=>loc(s).first().click(), action=v=>click('button[value="'+v+'"]');
    const link=name=>page.locator('main').getByRole('link',{name,exact:true}).first().click();
    const choose=(s,v)=>loc(s).selectOption(v),field=n=>'[name="'+n+'"]';
    const check=async text=>{if(!(await loc('main').innerText()).includes(text))throw Error(text+' missing at '+page.url())};
    const snap=async n=>{
        if(await page.evaluate(()=>document.documentElement.scrollWidth>innerWidth))errors.push('overflow '+n);
        if(folder)await page.screenshot({path:folder+'/'+n+'.png'});
    };
    const key=Date.now().toString().slice(-6),group='rg-network-'+key;
    await go('/resource-groups/create');
    await fill('#group-name',group);await choose('#group-region','eastus');
    await click('.wizard-actions [value="Review + create"]');await action('Create');
    const groupUrl=page.url();
    async function create(type,name,index){
        await go('/services/'+(type==='vnet'?'virtual-networks':'network-security-groups'));
        await snap(type+'-list');await link('Create');
        await choose('#group',{label:group});await fill('#network-name',name);await choose('#region','eastus');
        await snap(type+'-basics');
        if(type==='vnet'){
            await action('Security');await snap('security');await action('IP addresses');
            await fill(field('Spaces'),'10.'+index+'.0.0/16');
            await fill(field('Ranges[0].Prefix'),'10.'+index+'.0.0/24');
            await snap('ip-addresses');
        }
        await action('Tags');await fill(field('Tags[0].Name'),'lab');await fill(field('Tags[0].Value'),'training');
        await snap('tags');await action('Review + create');await check('Validation passed');await snap('review');
        await action('Create');await check('Essentials');await snap(type+'-overview');
        return page.url();
    }
    const v=await create('vnet','vnet-web',0);
    await link('Properties');await check('Resource ID');await snap('properties');
    await link('Tags');await fill(field('Tags[0].Value'),'updated');await action('Tags');await snap('edit-tags');
    await link('Activity log');await check('Succeeded');await snap('activity');
    await link('Address space');await fill(field('Input.Prefix'),'10.0.0.0/16, 10.9.0.0/16');await action('Spaces');await snap('address-space');
    await fill(field('Input.Prefix'),'10.0.0.0/16');await action('Spaces');await page.reload();
    if(await loc(field('Input.Prefix')).inputValue()!=='10.0.0.0/16')throw Error('space retained');
    await link('Subnets');await link('+ Subnet');
    await fill(field('Input.Name'),'db');await fill(field('Input.Prefix'),'10.0.0.0/25');await action('Subnet');
    await check('overlapping');await snap('invalid-subnet');
    await fill(field('Input.Prefix'),'10.0.1.0/24');await action('Subnet');await check('251');await snap('subnets');
    await link('db');await fill(field('Input.Prefix'),'10.0.1.0/25');await action('Subnet');
    await page.reload();await check('10.0.1.0/25');await check('123');
    await loc('tr').filter({hasText:'10.0.1.0/25'}).getByText('Delete').click();
    await fill(field('Input.Confirm'),'db');await action('DeleteSubnet');await page.reload();
    if((await loc('main').innerText()).includes('10.0.1.0/25'))throw Error('subnet retained');
    await link('+ Subnet');await fill(field('Input.Name'),'db');
    await fill(field('Input.Prefix'),'10.0.1.0/24');await action('Subnet');await check('251');
    const sg=await create('nsg','nsg-db');
    await link('Inbound security rules');await check('AllowVnetInBound');
    await click('#toggle-default');
    if(await loc('[data-rule]:visible').count())throw Error('default visibility');
    await click('#toggle-default');
    if(await loc('tbody a').count())throw Error('editable defaults');
    await link('+ Add');await fill(field('Input.Rule.Name'),'DenySql');
    await fill(field('Input.Rule.Priority'),'200');await fill(field('Input.Rule.DestinationPorts'),'1433');
    await click('[value="TCP"]');await click('[value="Deny"]');await snap('rule-editor');await action('Rule');await check('DenySql');
    await link('DenySql');await fill(field('Input.Rule.Priority'),'210');await action('Rule');await check('210');await snap('inbound');
    await link('Outbound security rules');await check('AllowInternetOutBound');await snap('outbound');
    await link('Subnets');await link('+ Associate');await choose('#vnet',v.split('/').pop());
    const chooseSubnet=async(s,name)=>choose(s,await loc(s+' option').filter({hasText:name}).first().getAttribute('value'));
    await chooseSubnet(field('Input.Child'),'db');await snap('associate');await action('Associate');await check('db');
    await link('Delete');await fill(field('Input.Confirm'),'nsg-db');await action('Delete');await check('Dissociate');
    await go('/traffic');
    for(const [side,name,ip] of [['Source','default','10.0.0.4'],['Destination','db','10.0.1.5']]){
        await choose('#'+side,v.split('/').pop());await chooseSubnet('#'+side+'Subnet',name);await fill('#'+side+'IP',ip);
    }
    await fill('#DestinationPort','1433');await click('[name=response][value=false]');await check('Denied');await snap('traffic-denied');
    await fill('#DestinationPort','443');await click('[name=response][value=true]');await check('Response · Allowed');await snap('traffic-allowed');
    const remote=await create('vnet','vnet-development',1);
    const overlap=await create('vnet','vnet-overlap',0);
    await page.goto(v);await link('Peerings');await link('+ Add');
    await fill(field('Input.Name'),'to-dev');await fill(field('Input.RemoteName'),'to-web');
    await choose(field('Input.Target'),overlap.split('/').pop());await action('Peer');await check('cannot overlap');await snap('overlap');
    await choose(field('Input.Target'),remote.split('/').pop());await snap('peering-editor');await action('Peer');await check('Connected');await snap('peerings');
    await link('to-dev');await snap('edit-link');await action('Peer');
    await go('/services/all-resources');await check('nsg-db');await snap('all-resources');
    await page.goto(groupUrl);await check('vnet-web');await check('nsg-db');await snap('group');
    await link('Deployments');await check('Succeeded');await snap('deployments');
    await go('/');await check('vnet-web');await click('[aria-label="Favorite resource vnet-web"]');await click('#favorite-tab');await check('vnet-web');
    await fill('#search','nsg-db');await loc('#search-results a[href^="/network/"]').first().click();await check('Essentials');
    await click('[data-panel=settings]');await click('[value=dark]');await page.keyboard.press('Escape');await snap('dark');
    await click('[data-panel=settings]');await click('[value=light]');await page.keyboard.press('Escape');
    for(const [width,height] of [[1140,522],[1366,768],[1759,832],[1920,1080],[2560,1440]]){
        await page.setViewportSize({width,height});
        await page.goto(sg+'?tab=Inbound%20security%20rules');await snap('rules-'+width);
        await page.goto(v+'?tab=Subnets');await snap('subnets-'+width);
    }
    for(const [url,name] of [[v,'to-dev'],[remote,'to-web']]){
        await page.goto(url);await link('Peerings');await click('td a[href*="DeletePeer"]');
        await fill(field('Input.Confirm'),name);await action('DeletePeer');
    }
    await page.goto(sg);await link('Network interfaces');await snap('interfaces');
    await link('Inbound security rules');await click('td a[href*="DeleteRule"]');await fill(field('Input.Confirm'),'DenySql');await action('DeleteRule');
    await link('Subnets');await link('Dissociate');await action('Dissociate');
    for(const [url,name] of [[v,'vnet-web'],[sg,'nsg-db'],[remote,'vnet-development']]){
        await page.goto(url);await link('Delete');await fill(field('Input.Confirm'),name);await action('Delete');await check('Filter');
    }
    await page.goto(groupUrl);await link('Delete resource group');await check('vnet-overlap');await fill('#confirmation',group);await snap('group-confirm');await click('.danger');
    if(!page.url().endsWith('/services/resource-groups'))throw Error('group cascade failed');
    if(errors.length)throw Error(errors.join('\n'));
}
