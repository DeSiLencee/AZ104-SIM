using AzureScope.Core.Management;
using System.Text.Json;
using AzureScope.Core.Compute;
using AzureScope.Core.Networking;
using AzureScope.Infrastructure;
using AzureScope.Simulation.Compute;
using AzureScope.Simulation.Networking;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AzureScope.Web.Pages;

public sealed partial class NetworkWatcherModel
{
    public record Check(string Destination,int Port,string Result);
    public record Endpoint(string Service,string Ip,string Status);
    public IEnumerable<PracticeRow> Zones => Rows.Where(r => r.Kind is "PublicZone" or "PrivateZone");
    public IEnumerable<StorageAccount> Accounts => Assets.OfType<StorageAccount>();
    public IEnumerable<PracticeRow> Children(Guid id) => Rows.Where(r => r.Owner == id);
    private PracticeRow Zone(Guid? id) => Zones.SingleOrDefault(z => z.Id == id) ?? throw Invalid();

    public async Task<IActionResult> OnPostDnsAsync(string operation,Guid? network,Guid? item,Guid? asset,
        string? label,string? value,string? type,int ttl = 300,int frontend = 80,int backend = 80,int probePort = 80,int nat = 0,string? integration = null,bool linkNetwork = false,int? tcp = null)
    {
        if (!inventory.Operator) return ForbidPractice();
        await using var transaction = await db.Database.BeginTransactionAsync();
        await Load();
        try
        {
            if (!ModelState.IsValid) throw new NetworkError("Check the form fields.");
            var row = new PracticeRow { Id = Guid.NewGuid(), Kind = operation, Name = label?.Trim() ?? "" };
            switch (operation)
            {
                case "PrivateZone":
                case "PublicZone":
                    row.NetworkId = Networks.SingleOrDefault(n => n.Id == network)?.Id ?? throw Invalid();
                    row.Name = ZoneRecords.Domain(row.Name);
                    if (!row.Name.Contains('.') || Of(operation).Any(z => z.Name == row.Name))
                        throw new NetworkError("Choose a unique multi-label zone for this exercise.");
                    break;
                case "Link":
                    var zone = Find(item,"PrivateZone");
                    row.NetworkId = Networks.SingleOrDefault(n => n.Id == network)?.Id ?? throw Invalid();
                    row.Owner = zone.Id;
                    row.Name = row.NetworkId.ToString();
                    if (value == "register")
                    {
                        if (Of("Link").Any(l => l.NetworkId == network && l.Settings == "register"))
                            throw new NetworkError("Only one registration zone per virtual network.");
                        row.Settings = "register";
                    }
                    break;
                case "Record":
                    var parent = Zone(item);
                    row.Owner = parent.Id;
                    row.NetworkId = parent.NetworkId;
                    var host = row.Name == "@" ? "@" : ZoneRecords.Domain(row.Name);
                    var record = ZoneRecords.Validate(host,type ?? "",value ?? "",ttl,
                        Children(parent.Id).Where(c => c.Kind == "Record" && c.Name.Split('/')[0] == host)
                            .Select(c => c.Read<ZoneRecord>().Type));
                    row.Name = host + "/" + record.Type;
                    row.Settings = JsonSerializer.Serialize(record);
                    break;
                case "Probe":
                    row = Frontends.SingleOrDefault(f => f.Id == item) ?? throw Invalid();
                    if (probePort is < 1 or > 65535) throw Invalid();
                    row.Settings = JsonSerializer.Serialize(row.Read<Front>() with { ProbePort = probePort });
                    break;
                case "Policies":
                    var segmentId = Subnets.SingleOrDefault(s => s.Id == network)?.Id ?? throw Invalid();
                    if (value is not ("Disabled" or "Enabled" or "NetworkSecurityGroupEnabled" or "RouteTableEnabled")) throw Invalid();
                    row = Of("EndpointPolicies").SingleOrDefault(r => r.SubnetId == segmentId) ?? new PracticeRow {
                        Id = Guid.NewGuid(), Kind = "EndpointPolicies", NetworkId = Parent(segmentId).Id,
                        Name = segmentId.ToString(), SubnetId = segmentId
                    };
                    if (value == "Disabled" && !Rows.Contains(row)) return Redirect("/network-watcher#private-endpoints");
                    row.Settings = value;
                    break;
                case "Attach":
                    row = Find(item,"Endpoint");
                    if (string.IsNullOrEmpty(integration)) throw Invalid();
                    break;
                case "Edit":
                    row = Find(item,"Record");
                    if (row.SourceGroup.HasValue) throw new NetworkError("Detach the private DNS zone group first.");
                    row.Settings = JsonSerializer.Serialize(ZoneRecords.Validate(row.Name.Split('/')[0],
                        row.Read<ZoneRecord>().Type,value ?? "",ttl,Array.Empty<string>()));
                    break;
                case "InternalFront":
                case "PublicFront":
                    NetworkResource.Validate(row.Name);
                    var frontNet = Networks.SingleOrDefault(n => n.Id == network) ?? throw Invalid();
                    row.NetworkId = frontNet.Id;
                    if (new[] { frontend,backend,probePort }.Any(p => p is < 1 or > 65535) ||
                        type is not ("None" or "Client IP" or "Client IP and protocol")) throw Invalid();
                    if (operation == "PublicFront")
                    {
                        var pip = Free.SingleOrDefault(p => p.Id == asset && p.Location == frontNet.Location &&
                            p.Group.SubscriptionId == frontNet.Group.SubscriptionId) ?? throw Invalid();
                        row.Asset = pip.Id;
                        value = pip.Address;
                    }
                    else
                    {
                        var segment = frontNet.Subnets.SingleOrDefault(s => s.Id == item &&
                            s.Name is not ("AzureBastionSubnet" or "GatewaySubnet" or "AzureFirewallSubnet")) ?? throw Invalid();
                        if (!new Cidr(segment.Prefix).Available(Cidr.Ip(value)) || Occupied(item,value))
                            throw new NetworkError("Choose a free private frontend address.");
                        row.SubnetId = item;
                    }
                    row.Settings = JsonSerializer.Serialize(new Front(value!,frontend,backend,probePort,type));
                    break;
                case "Backend":
                    var front = Frontends.SingleOrDefault(f => f.Id == item) ?? throw Invalid();
                    var member = Interface(asset);
                    if (Assets.OfType<VmScaleSet>().Any(set => set.Id == Assets.OfType<VirtualMachine>().SingleOrDefault(vm => vm.Id == member.ParentId)?.ParentId))
                        throw new NetworkError("Choose the backend pool on the scale set.");
                    if (Parent(member.SubnetId).Id != front.NetworkId || member.ParentId == null ||
                        Children(front.Id).Any(m => m.Asset == asset || nat != 0 && m.Settings == nat.ToString()) ||
                        nat is < 0 or > 65535 || nat == front.Read<Front>().FrontPort ||
                        value is not ("Healthy" or "Unhealthy"))
                        throw new NetworkError("Check VM membership, health and NAT port conflicts.");
                    row.NetworkId = front.NetworkId;
                    row.Owner = front.Id;
                    row.Name = value + "/" + member.Id;
                    row.Asset = member.Id;
                    row.Settings = nat.ToString();
                    break;
                case "Health":
                    row = Find(item,"Backend");
                    row.Name = (row.Name.StartsWith("Healthy/") ? "Unhealthy/" : "Healthy/") + row.Asset;
                    break;
                case "Balance":
                    CheckPool(Frontends.SingleOrDefault(f => f.Id == item) ?? throw Invalid(),
                        asset.HasValue ? Interface(asset) : null,frontend);
                    return Page();
                case "Endpoint":
                    var subnet = Subnets.SingleOrDefault(s => s.Id == network) ?? throw Invalid();
                    var vnet = Parent(subnet.Id);
                    var account = Accounts.SingleOrDefault(a => a.Id == asset) ?? throw Invalid();
                    NetworkResource.Validate(row.Name);
                    ZoneRecords.StorageHost(account.Name,type ?? "");
                    var ip = Cidr.Ip(value);
                    if (subnet.Name is "GatewaySubnet" or "AzureBastionSubnet" or "AzureFirewallSubnet" ||
                        !new Cidr(subnet.Prefix).Available(ip) ||
                        Occupied(network,value))
                        throw new NetworkError("Choose an unused address in a regular subnet.");
                    row.NetworkId = vnet.Id;
                    row.SubnetId = subnet.Id;
                    row.Asset = account.Id;
                    row.Settings = JsonSerializer.Serialize(new Endpoint(type!,value!,"Pending"));
                    break;
                case "Approved":
                case "Rejected":
                    row = Find(item,"Endpoint");
                    var endpoint = row.Read<Endpoint>();
                    if (endpoint.Status != "Pending") throw Invalid();
                    row.Settings = JsonSerializer.Serialize(endpoint with { Status = operation });
                    break;
                case "Detach":
                    row = Find(item,"Endpoint");
                    break;
                case "Monitor":
                    var origin = Interface(asset);
                    row.NetworkId = Parent(origin.SubnetId).Id;
                    row.Asset = origin.Id;
                    NetworkResource.Validate(row.Name);
                    if (frontend is < 1 or > 65535) throw Invalid();
                    row.Settings = JsonSerializer.Serialize(new Check(ZoneRecords.Domain(value ?? ""),frontend,"Never run"));
                    break;
                case "Run":
                    row = Find(item,"Monitor");
                    RunMonitor(row);
                    break;
                case "Resolve":
                    Troubleshoot(Interface(asset),ZoneRecords.Domain(value ?? ""),tcp,type ?? "A");
                    return Page();
                case "Remove":
                    row = Rows.SingleOrDefault(r => r.Id == item && r.Kind is
                        ("Monitor" or "InternalFront" or "PublicFront" or "Backend" or "PrivateZone" or "PublicZone" or "Link" or "Record" or "Endpoint")) ?? throw Invalid();
                    break;
                default: throw Invalid();
            }
            await RequireEnabled(row.NetworkId);
            if (row.Owner.HasValue) await RequireEnabled(Rows.Single(parentRow => parentRow.Id == row.Owner).NetworkId);
            if (row.Asset.HasValue)
            {
                var resource = Assets.SingleOrDefault(a => a.Id == row.Asset) ?? throw Invalid();
                if (!await db.Subscriptions.AnyAsync(s => s.Id == resource.Group.SubscriptionId && s.State == SubscriptionState.Enabled))
                    throw Invalid();
            }
            if (row.Kind == "Record" && row.SourceGroup.HasValue)
                throw new NetworkError("Detach the private DNS zone group first.");
            if (row.Kind == "Endpoint" && operation is ("Remove" or "Detach"))
                await Detach(row);
            if (operation != "Detach")
                await NetworkPracticeStore.Save(db,row,operation == "Remove" || operation == "Policies" && value == "Disabled");
            if (operation is ("Endpoint" or "Attach") && !string.IsNullOrEmpty(integration))
                await Attach(row,integration,linkNetwork);
            if (!inventory.Operator) return ForbidPractice();
            await transaction.CommitAsync();
            return Redirect("/network-watcher#dns-zones");
        }
        catch (NetworkError ex) { Error = ex.Message; }
        catch (Microsoft.Data.Sqlite.SqliteException) { Error = "Check duplicate names and remove dependent records or links first."; }
        return Page();
    }

    private bool Occupied(Guid? subnet,string? ip) =>
        Interfaces.Any(n => n.SubnetId == subnet && n.PrivateIp == ip) ||
        Of("Endpoint").Any(e => e.SubnetId == subnet && e.Read<Endpoint>().Ip == ip) ||
        Of("InternalFront").Any(e => e.SubnetId == subnet && e.Read<Front>().Ip == ip);

    internal void RunMonitor(PracticeRow row)
    {
        Output.Clear();
        var check = row.Read<Check>();
        try
        {
            var source = Interface(row.Asset);
            if (Parent(source.SubnetId).Id != row.NetworkId) throw Invalid();
            Troubleshoot(source,check.Destination,check.Port);
        }
        catch (NetworkError failure) { Output.Add(failure.Message); }
        row.Settings = JsonSerializer.Serialize(check with { Result = DateTime.UtcNow.ToString("u") + " · " + string.Join(" · ",Output) });
    }

    internal void Troubleshoot(Nic source,string host,int? requested,string query = "A")
    {
        if (!Running(source)) throw new NetworkError("Source VM is missing or stopped.");
        var vnet = Parent(source.SubnetId);
        if (requested is < 1 or > 65535 || query is not ("A" or "AAAA" or "CNAME")) throw Invalid();
        var visited = new HashSet<string>();
        while (visited.Add(host))
        {
            var front = Frontends.SingleOrDefault(f => f.NetworkId == vnet.Id && f.Read<Front>().Ip == host);
            if (front != null)
            {
                CheckPool(front,source,requested ?? front.Read<Front>().FrontPort);
                return;
            }
            var nic = Interfaces.FirstOrDefault(n => n.PrivateIp == host && Parent(n.SubnetId).Id == vnet.Id);
            if (nic != null)
            {
                Diagnose("connect",source.Id,nic.Id,null,null,"TCP",50000,requested ?? 443,null);
                return;
            }
            var link = Of("Link").Where(l => l.NetworkId == vnet.Id && Covers(Zone(l.Owner).Name,host))
                .OrderByDescending(l => Zone(l.Owner).Name.Length).FirstOrDefault();
            var selected = link != null ? Zone(link.Owner) : Of("PublicZone").Where(z => Covers(z.Name,host))
                .OrderByDescending(z => z.Name.Length).FirstOrDefault();
            if (selected == null)
            {
                ResolveStorage(source,host,requested,query);
                return;
            }
            var name = host == selected.Name ? "@" : host[..^(selected.Name.Length + 1)];
            var entries = Children(selected.Id).Where(r => r.Kind == "Record" && r.Name.Split('/')[0] == name)
                .Select(r => r.Read<ZoneRecord>()).ToList();
            var answer = entries.FirstOrDefault(r => r.Type == query || r.Type == "CNAME");
            Output.Add($"{selected.Kind} · {host}");
            if (answer == null)
            {
                if (query == "A" && link?.Settings == "register")
                {
                    var vmNic = Interfaces.FirstOrDefault(n => n.Primary && Parent(n.SubnetId).Id == vnet.Id &&
                        Assets.OfType<VirtualMachine>().Any(v => v.Id == n.ParentId && v.Power == "Running" &&
                            v.Name.Equals(name,StringComparison.OrdinalIgnoreCase)));
                    if (vmNic != null) { Output.Add("VM registration · " + vmNic.PrivateIp); return; }
                }
                Output.Add(entries.Count == 0 ? "DNS failure · name missing (NXDOMAIN)." : $"DNS failure · no {query} data.");
                return;
            }
            Output.Add(answer.Type + " · " + answer.Value);
            if (answer.Type == "CNAME" && query != "CNAME") { host = answer.Value; continue; }
            if (requested.HasValue && answer.Type == "A")
            {
                if (Frontends.Any(f => f.NetworkId == vnet.Id && f.Read<Front>().Ip == answer.Value) ||
                    Interfaces.Any(n => n.PrivateIp == answer.Value && Parent(n.SubnetId).Id == vnet.Id))
                {
                    host = answer.Value;
                    continue;
                }
                Output.Add("DNS only · no simulated TCP target for this address.");
            }
            return;
        }
        Output.Add("DNS failure · CNAME loop.");
    }

    private static bool Covers(string suffix,string host) => host == suffix || host.EndsWith("." + suffix,StringComparison.Ordinal);

    private void ResolveStorage(Nic source,string host,int? requested,string query)
    {
        var vnet = Parent(source.SubnetId);
        var subnet = Segment(source);
        var account = Accounts.SingleOrDefault(a => host == ZoneRecords.StorageHost(a.Name,"blob") ||
            host == ZoneRecords.StorageHost(a.Name,"file")) ?? throw new NetworkError("DNS failure · no matching simulated zone or Storage host.");
        var service = host.Split('.')[1];
        if (query != "A")
        {
            Output.Add(query == "CNAME" && Of("Endpoint").Any(e => e.Asset == account.Id && e.Read<Endpoint>().Service == service)
                ? $"Public CNAME · {account.Name}.privatelink.{service}.core.windows.net" : $"DNS failure · no simulated {query} data.");
            return;
        }
        if (requested.HasValue && requested != (service == "blob" ? 443 : 445))
            throw new NetworkError("Unsupported Storage port. Use Blob TCP 443 or File TCP 445.");
        var zoneName = $"privatelink.{service}.core.windows.net";
        var zone = Of("PrivateZone").SingleOrDefault(z => z.Name == zoneName);
        Output.Add("Simulated DNS · " + host);
        if (zone == null || !Children(zone.Id).Any(l => l.Kind == "Link" && l.NetworkId == vnet.Id))
        {
            Output.Add(zone == null ? "Missing private zone · public resolution." : "Missing virtual network link · public resolution.");
            var compatible = StorageNetworkPolicy.Compatible(account.Location,vnet.Location,subnet.StorageEndpoint);
            var allowed = account.Settings.PublicAccess == "Enabled" && (account.Settings.Firewall.DefaultAction == "Allow" ||
                compatible && account.NetworkRules.Any(r => r.SubnetId == subnet.Id));
            Output.Add($"Storage public network · {(allowed ? "Allowed" : "Denied")} · {subnet.StorageEndpoint ?? "No service endpoint"}");
            return;
        }
        var address = Children(zone.Id).SingleOrDefault(r => r.Name == account.Name + "/A")?.Read<ZoneRecord>().Value;
        if (address == null) { Output.Add("DNS failure · missing A record."); return; }
        Output.Add("Private A · " + address);

        var candidates = Of("Endpoint").Where(e => e.Asset == account.Id && e.Read<Endpoint>().Service == service &&
            e.Read<Endpoint>().Ip == address).ToList();
        if (candidates.Count == 0) { Output.Add("DNS failure · incorrect IP or missing private endpoint."); return; }
        var peers = NetworkExam.Peers(vnet,Networks).Select(n => n.Id).ToHashSet();
        var reachable = candidates.Where(e => e.NetworkId == vnet.Id || peers.Contains(e.NetworkId)).ToList();
        if (reachable.Count != 1) { Output.Add("Unreachable · check direct peering and mutual access or overlapping addresses."); return; }
        var target = reachable.Single();
        var endpoint = target.Read<Endpoint>();
        Output.Add("Private endpoint · " + endpoint.Status);
        if (endpoint.Status != "Approved") return;
        if (target.SubnetId == null) throw Invalid();
        var destination = Subnets.Single(s => s.Id == target.SubnetId);
        var policies = Of("EndpointPolicies").SingleOrDefault(r => r.SubnetId == destination.Id)?.Settings ?? "Disabled";
        var route = NetworkExam.PrivateRoute(Effective(source.SubnetId),address,Parent(destination.Id),
            policies is "Enabled" or "RouteTableEnabled");
        Output.Add($"Endpoint subnet policies · {policies} · {route.Prefix} → {route.Hop}");
        if (route.Hop is not ("InterfaceEndpoint" or "Virtual network"))
        {
            Output.Add(route.Hop == "None" ? "Blocked by discard route." : "Indirect route · forwarding unsupported.");
            return;
        }
        var port = service == "blob" ? 443 : 445;
        var flow = new Flow(source.SubnetId,source.PrivateIp,destination.Id,address,"TCP",50000,port);
        if (!Inspect(flow,source.NsgId,"Outbound",true) || !Inspect(flow,subnet.NsgId,"Outbound",true,"Source subnet")) return;
        if (policies is "Enabled" or "NetworkSecurityGroupEnabled" &&
            !Inspect(flow,destination.NsgId,"Inbound",true,"Endpoint subnet")) return;
        Output.Add($"Simulated private path allowed · TCP {port} · data authorization separate.");
    }

    // For Record rows the existing group FK points to the managing endpoint. Owner remains the zone.
    public PracticeRow? ManagedRecord(Guid endpointId) => Of("Record").SingleOrDefault(r => r.SourceGroup == endpointId);

    private async Task RequireEnabled(Guid networkId)
    {
        var subscription = Networks.Single(n => n.Id == networkId).Group.SubscriptionId;
        if (!await db.Subscriptions.AnyAsync(s => s.Id == subscription && s.State == SubscriptionState.Enabled))
            throw new NetworkError("Choose an enabled subscription.");
    }

    private async Task Attach(PracticeRow endpoint,string integration,bool linkNetwork)
    {
        var config = endpoint.Read<Endpoint>();
        var suffix = $"privatelink.{config.Service}.core.windows.net";
        var zone = Of("PrivateZone").SingleOrDefault(z => z.Name == suffix);
        if (integration == "new" && zone == null)
        {
            zone = new PracticeRow { Id = Guid.NewGuid(), Kind = "PrivateZone", Name = suffix, NetworkId = endpoint.NetworkId };
            await NetworkPracticeStore.Save(db,zone,false);
        }
        else if (zone == null || integration != zone.Id.ToString())
            throw new NetworkError("Choose the matching private zone for " + suffix + ".");
        await RequireEnabled(zone.NetworkId);
        var account = Accounts.Single(a => a.Id == endpoint.Asset);
        var managed = CreateManagedRecord(endpoint,zone,account.Name);
        await NetworkPracticeStore.Save(db,managed,false);
        if (linkNetwork && !Children(zone.Id).Any(l => l.Kind == "Link" && l.NetworkId == endpoint.NetworkId))
            await NetworkPracticeStore.Save(db,new PracticeRow { Id = Guid.NewGuid(), Kind = "Link", Owner = zone.Id,
                Name = endpoint.NetworkId.ToString(), NetworkId = endpoint.NetworkId },false);
    }

    internal PracticeRow CreateManagedRecord(PracticeRow endpoint,PracticeRow zone,string account)
    {
        var config = endpoint.Read<Endpoint>();
        if (zone.Kind != "PrivateZone" || zone.Name != $"privatelink.{config.Service}.core.windows.net") throw Invalid();
        if (ManagedRecord(endpoint.Id) != null || Children(zone.Id).Any(c => c.Name == account + "/A" || c.Name == account + "/CNAME"))
            throw new NetworkError("Zone group or record conflict. Preserve the existing set or detach its owner first.");
        var record = ZoneRecords.Validate(account,"A",config.Ip,300,[]);
        return new PracticeRow { Id = Guid.NewGuid(), Kind = "Record", NetworkId = zone.NetworkId,
            Owner = zone.Id, SourceGroup = endpoint.Id, Name = account + "/A", Settings = JsonSerializer.Serialize(record) };
    }

    private async Task Detach(PracticeRow endpoint)
    {
        var managed = ManagedRecord(endpoint.Id);
        if (managed == null) return;
        await RequireEnabled(managed.NetworkId);
        await NetworkPracticeStore.Save(db,managed,true);
    }
}
