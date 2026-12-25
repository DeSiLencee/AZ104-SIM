export async function end(p,b){
const l=s=>p.locator(s).first(),a=n=>p.locator('main').getByRole('link',{name:n,exact:true}).first().click(),snap=async n=>{console.log(await l('main').innerText());await p.screenshot({path:'end/'+n+'.png'})},search=async n=>{await p.fill('#search',n);await l('#search-results a').click()}
p.on('dialog',d=>d.accept())
await p.goto(b)
for(let fn of [
async()=>{await l('a[href="/services/subscriptions"]:visible').click();await l('tbody a').click();await snap('subscription')},
async()=>{await search('win51221');await a('Activity log');await snap('activity');await a('Overview');await l('[value=Start]').click();await a('Networking');await a('win51221-nic');await a('Effective security rules');await snap('effective')},
async()=>{await search('vnet-audit-prod');await p.goto(b);await l('[aria-label="Favorite resource vnet-audit-prod"]:visible').click();await l('#favorite-tab').click();await a('vnet-audit-prod');await p.goto(b);await a('vnet-audit-prod');await a('Subnets');await snap('counts')
for(let i of [25,26]){await a('+ Subnet');await p.fill('[name="Input.Name"]','test'+i);await p.fill('[name="Input.Prefix"]','10.10.'+i+'.0/'+i);await l('[value=Subnet]').click();await snap('count'+i)}},
async()=>{await search('data51221');await a('Delete');await p.fill('[name="Input.Confirm"]','data51221');await l('[value=Delete]').click();await snap('protected')},
async()=>{await search('rg-audit-lab');await a('Deployments');await snap('deployments');await search('rg-audit-lab');await a('Delete resource group');await p.fill('#confirmation','rg-audit-lab');await l('.danger').click();await snap('cleanup')}
])try{await fn()}catch(e){console.log(e);await snap('problem'+Date.now());await p.goto(b)}
}
