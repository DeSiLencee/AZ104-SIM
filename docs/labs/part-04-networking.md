# AZ-104 practice · Virtual networking

Use the fictional lab subscription and East US unless otherwise specified. These manual exercises create local data only when you perform them. Open **Evaluate traffic** from a networking service. Use TCP source port 50000 unless specified. A result describes policy and topology for hypothetical endpoints.

## 1. Address planning

1. Resource groups → Create. Create **rg-network-lab**.
2. Virtual networks → Create. Select the group and name the VNet **vnet-lab**.
3. Leave unsupported Security controls disabled. Under IP addresses keep **10.0.0.0/16**. Replace default with **snet-web** at **10.0.1.0/24**. Select + Subnet and add **snet-db** at **10.0.2.0/24**.
4. Add a training tag, review and create. Inspect Subnets, the group resource list and Deployments.

Each subnet lies inside the parent and shows 256 total and 251 usable. For web, addresses ending in 0, 1, 2, 3 and 255 are reserved.

## 2. Invalid subnet attempts

From vnet-lab → Subnets → + Subnet try a new name and each of 10.0.1.128/25, 10.1.0.0/24, 10.0.3.0/33 and 10.0.3.0/30. Expect overlap, outside parent, invalid prefix and unsupported size respectively. Cancel and refresh. Only the original two rows should remain.

## 3. Rule precedence

Create **nsg-db** in the same group and region. Under Subnets associate snet-db. Add two inbound rules with source IP Addresses 10.0.1.0/24, source ports *, destination Any, Custom service, destination port 1433 and TCP. Name them **DenyDb** (Deny, 200) and **AllowDb** (Allow, 300). Evaluate 10.0.1.4 → 10.0.2.4 using the corresponding subnets. DenyDb wins. Edit AllowDb to 100 and repeat. AllowDb wins. Leave it at 100.

## 4. Two security boundaries

Create **nsg-web** and attach it from vnet-lab → Subnets → snet-web. On nsg-web create outbound **AllowSql** at 100 for TCP 1433 to 10.0.2.0/24. Add outbound **BlockOther** at 200 for any protocol and wildcard ports to the same destination. Leave source Any. Evaluate web → db. Port 1433 passes both NSGs. TCP 443 fails outbound before the destination policy can grant an end-to-end result. Confirm the two matched rule names.

## 5. Direct peers and overlap

Create **vnet-production** at 10.0.0.0/16 and **vnet-development** at 10.1.0.0/16 with subnets 10.0.0.0/24 and 10.1.0.0/24 respectively. Independent overlap with vnet-lab is intentional. In production → Peerings → Add choose development. Use **to-production** for the remote link and **to-development** for the local link. Keep both access controls enabled. Confirm Connected on both blades and evaluate 10.0.0.4 → 10.1.0.4 TCP 443. Try peering production with vnet-lab. Overlap prevents creation.

## 6. Non-transitive topology

Create **vnet-test** at 10.2.0.0/16 with 10.2.0.0/24. Connect development to test. Verify development 10.1.0.4 → test 10.2.0.4 is allowed. Production 10.0.0.4 → test 10.2.0.4 is unreachable despite the two peerings. Delete one development–test link. Inspect the disconnected partner, delete it and recreate both links.

## 7. Response versus independent reverse flow

On nsg-db add outbound **BlockNewReverse** priority 100, destination 10.0.1.0/24, protocol Any, both ports *. Evaluate connection and response from web 10.0.1.4 port 50000 to db 10.0.2.4 port 1433. The forward attempt matches the earlier allows. Its associated response is allowed. Swap endpoints and ports, then select New connection. The independent reverse attempt matches BlockNewReverse.

## Cleanup

Use a dedicated group. Verify every item on its deletion confirmation before typing the exact group name. For individual cleanup, remove both peering links, dissociate NSGs and delete the test networks and groups. Existing Activity log events remain.
