# Normal routes and readiness
Prefix all paths with http://127.0.0.1:56121 for actual observations. Standard application uses http://localhost:5100. See browser.txt, journey and finalrun in order. The two latter files contain exact resource IDs.

Entry|Destination|Interaction
---|---|---
Sidebar Virtual network|/services/virtual-networks|Create opened
Home Virtual network|/services/virtual-networks|list and Create link
All services|/services/virtual-networks|list and Create link
Search|/services/virtual-networks|list and Create link
Create a resource|/services/virtual-networks|product title, separate Create action /network/create/vnet
Group row|/network/e6d98753-f0d5-431f-b0dc-aa114fed49fd|Overview
All resources row|/network/e6d98753-f0d5-431f-b0dc-aa114fed49fd|Overview
Recent|/network/e6d98753-f0d5-431f-b0dc-aa114fed49fd|Overview
Favorite resource|/network/e6d98753-f0d5-431f-b0dc-aa114fed49fd|Overview

Service favorites use sidebar lists. No planned message. Service.cshtml:6–10 renders it only for a non-Available catalog entry. Current ServiceCatalog.cs marks both network services Available. No missing DI or migration detected on this build.

Service under /services/|Observed readiness
---|---
subscriptions|Home → list → /subscriptions/{id}, read-only
resource-groups|Create and /resource-groups/{id} usable, mixed deletion broken
all-resources|cross-service list, VNet row drilldown
virtual-networks|create, subnets, peering, /network/{id}
network-security-groups|search → list → /network/create/nsg → /network/{id}, rule and association. All services, favorite menu and marketplace exercised. No default Home shortcut. Individual NSG Recent and Favorite drilldowns unverified
virtual-machines|wizard and /compute/{id} lifecycle
disks|create, attach, expand, deletion guard
network-interfaces|create, IP change, security, attachment
public-ip-addresses|create and associate
availability-sets|create and assign VM

All five compute products have /compute/create/{service-id} and /compute/{id}. service-navigation.mjs checked seven network/compute products via All services, starred menu, search, applicable Home links and marketplace. See SERVICE-REGISTRATION-AUDIT for all 43 services. Disabled security features, single-choice SKU/IPv4 and wizard boundaries are intentional. Planned and unsupported pages are outside current service scope. No confirmed orphan service, fake success or dead link in exercised paths. Exhaustive handler, aliases and static value review incomplete.
