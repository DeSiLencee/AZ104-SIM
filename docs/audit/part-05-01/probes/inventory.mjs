import fs from 'node:fs'
export async function inventory(p,b){
await p.goto(b)
const links=async s=>p.locator(s+' a').evaluateAll(a=>a.map(x=>x.pathname))
let home=await links('.home-services'),menu=await links('#portal-menu')
console.log(await p.locator('header').evaluate(x=>[x.offsetHeight,getComputedStyle(x).backgroundColor]),await p.locator('#portal-menu').evaluate(x=>x.offsetWidth))
await p.screenshot({path:'inventory/home.png'})
await p.locator('.home-services a[href="/create"]').first().click()
let market=await links('main')
for(let [,id,n,status] of fs.readFileSync('src/AzureScope.Web/Portal/ServiceCatalog.cs','utf8').matchAll(/Entry\("([^"]+)", "([^"]+)"(.*)/g)){
let u='/services/'+id
await p.goto(b+'/all-services')
await p.fill('#search',n);await p.waitForTimeout(250)
let s=(await links('#search-results')).includes(u)
let a=p.locator('main a[href="'+u+'"]').first()
if(!await a.count()){console.log('absent',id);continue}
let [r]=await Promise.all([p.waitForResponse(r=>r.request().isNavigationRequest()),a.click()])
console.log('|'+[id,n,status.split('Availability.')[1]?.split(')')[0]||'Planned',u,p.url().slice(b.length),menu.includes(u),home.includes(u),s,market.includes(u),r.status(),await p.locator('.availability').count(),await p.locator('[data-resource-list]').count()].join('|')+'|')
}}
