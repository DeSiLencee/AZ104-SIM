# Combined Chrome journey
Use probes as evidence only. The temporary runner imported the probes under tests/browser inside an isolated solution copy. Scripts mutate a disposable instance. Browser navigations appear in journey then finalrun. Screenshots grouped by run.

Steps|Observed outcome
---|---
1–5|Home → Resource groups → rg-audit-lab → Home → sidebar VNet list. Initial harness toggled an already visible menu shut. Retried with visibility guard before any writes.
6–8|vnet-audit-prod 10.10.0.0/16, snet-web 10.10.1.0/24 and snet-db 10.10.2.0/24
9–12|Search NSGs, create, allow TCP 443, priority changed 200 to 210, associate web. Step 10 partial because reused script supplied nsg-db instead of nsg-audit-web. See lab/inbound and end/effective.
13–15|vnet-audit-dev 10.20.0.0/16, snet-dev 10.20.1.0/24, to-dev and to-web Connected
16–17|Sidebar → Virtual networks → AzureScope simulator · Evaluate traffic → /traffic. Web .4 to db .5 TCP 443 response Allowed. Separate networking suite demonstrated Denied. No packets.
18–23|Search Virtual machines → Create Windows win51221 on production web subnet. VM, primary NIC, OS disk, new NSG and simulated public address persisted. See details and before.
24–26|Restart, guest shutdown, start, deallocate, resize D8s_v5, attach data51221. Effective rules initially required running VM (lab/effective). After restart and Start, end/effective shows AllowHttps and Allow-TCP-3389 from separate layers.
27–29|All resources row, group drilldown and VNet activity. VM activity and successful deployments inspected after restart.
30–32|Restart only audit host, matching SQL projections, VM action history and blocked attached disk deletion
33|BROKEN with live peerings. See AS-01. Explicit link deletion then successful group cleanup.

Dedicated networking and compute suites supplemented the combined run with negative validation, deletion, Linux, VM endpoint exchanges and secondary resources. They used direct URLs for some transitions. They do not independently establish portal reachability.
