export async function cleanup(p,b){
const click=s=>p.locator(s).first().click(),link=n=>p.locator('main').getByRole('link',{name:n,exact:true}).first().click(),search=async n=>{await p.fill('#search',n);await click('#search-results a')}
await p.goto(b)
for(let [net,peer] of [['prod','to-dev'],['dev','to-web']]){
await search('vnet-audit-'+net);await link('Peerings');await click('td a[href*="DeletePeer"]');await p.fill('[name="Input.Confirm"]',peer);await click('[value=DeletePeer]')}
await search('rg-audit-lab');await link('Delete resource group');await p.fill('#confirmation','rg-audit-lab');await click('.danger');console.log(await p.locator('main').innerText());await p.screenshot({path:'cleanup/result.png'})
if(!p.url().endsWith('/services/resource-groups'))throw Error('retained')
}
