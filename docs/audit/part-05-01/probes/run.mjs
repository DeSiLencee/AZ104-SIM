import {chromium} from 'playwright-core'
import fs from 'node:fs'
const b=await chromium.launch({channel:'chrome'}),base='http://127.0.0.1:56121'
for(const f of process.argv.slice(2)){
const p=await b.newPage({viewport:{width:1366,height:768}})
p.setDefaultTimeout(3000)
p.on('framenavigated',fr=>console.log(f,fr.url()))
p.on('requestfailed',r=>console.log('failed',r.url()))
p.on("request",r=>{if(!r.url().startsWith(base+"/"))console.log("external",r.url())});p.on("pageerror",console.log)
fs.mkdirSync(f,{recursive:true})
try{await Object.values(await import('./tests/browser/'+f+'.mjs'))[0](p,base,f);console.log('PASS',f)}
catch(e){console.log(e);await p.screenshot({path:f+'/failure.png'});console.log((await p.locator('main').innerText()).slice(0,400))}
await p.close()
}
await b.close()
