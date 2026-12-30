using System.Text.Json;
using AzureScope.Core.Compute;
using AzureScope.Core.Management;
using AzureScope.Core.Networking;
using AzureScope.Infrastructure;
using AzureScope.Simulation.Networking;
using AzureScope.Web.Portal;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace AzureScope.Web.Pages;

public sealed partial class NetworkWatcherModel(AppDbContext db,PortalInventory inventory) : PageModel
{
    public List<NetworkResource> All { get; private set; } = [];
    public List<ComputeResource> Assets { get; private set; } = [];
    public List<PracticeRow> Rows { get; private set; } = [];
    public List<string> Output { get; } = [];
    public List<EffectiveRoute> Routes { get; private set; } = [];
    public List<string> Rules { get; } = [];
    public string? Error { get; private set; }
    public IEnumerable<Nic> Interfaces => Assets.OfType<Nic>();
    public IEnumerable<NetworkResource> Networks => All.Where(v => v.IsVnet);
    public IEnumerable<Subnet> Subnets => Networks.SelectMany(n => n.Subnets);
    public IEnumerable<PracticeRow> Of(string kind) => Rows.Where(r => r.Kind == kind);
    public IEnumerable<PublicIp> Free => Assets.OfType<PublicIp>().Where(p => !Interfaces.Any(i => i.PublicId == p.Id)
        && !Rows.Any(b => b.Kind is ("PublicFront" or "Bastion") && b.Asset == p.Id));
    public string Label(Guid? id) => Rows.FirstOrDefault(r => r.Id == id)?.Name ?? Assets.FirstOrDefault(a => a.Id == id)?.Name ??
        Subnets.FirstOrDefault(s => s.Id == id)?.Name ?? All.FirstOrDefault(n => n.Id == id)?.Name ?? "—";
    private static NetworkError Invalid() => new("Choose compatible resources in the same virtual network and region.");
    private NetworkResource Parent(Guid subnet) => Networks.SingleOrDefault(v => v.Subnets.Any(s => s.Id == subnet)) ?? throw Invalid();
    private Nic Interface(Guid? id) => Interfaces.SingleOrDefault(n => n.Id == id) ?? throw Invalid();
    private PracticeRow Find(Guid? id,string kind) => Of(kind).SingleOrDefault(r => r.Id == id) ?? throw Invalid();

    private async Task Load()
    {
        All = await inventory.Networks();
        Assets = await inventory.Compute();
        Rows = await NetworkPracticeStore.Read(db);
        foreach (var extra in Of("Rule"))
        {
            var policy = All.Single(n => n.Id == extra.PolicyId);
            var rule = extra.Read<SecurityRule>();
            if (extra.SourceGroup.HasValue) rule.Source = "asg:" + extra.SourceGroup;
            if (extra.TargetGroup.HasValue) rule.Destination = "asg:" + extra.TargetGroup;
            policy.Rules.Add(rule);
        }
    }

    public async Task<IActionResult> OnGetAsync()
    {
        if (!inventory.Operator) return ForbidPractice();
        await Load();
        return Page();
    }
    private static StatusCodeResult ForbidPractice() => new(403);

    public async Task<IActionResult> OnPostAsync(string action,Guid? network,Guid? owner,Guid? item,Guid? asset,
        Guid? subnet,Guid? policy,Guid? sourceGroup,Guid? targetGroup,string? label,string? prefix,string? hop,
        string? address,string? direction,string? protocol,int priority,int port,int localPort,string? decision,
        string? sku,bool propagate,Guid? target,string? remote)
    {
        if (!inventory.Operator) return ForbidPractice();
        await using var writer = await db.Database.BeginTransactionAsync();
        await Load();
        try
        {
            if (!ModelState.IsValid) throw new NetworkError("Check the selected resources and numeric fields.");
            if (action is "inspect" or "flow" or "next" or "connect" or "bastion")
            {
                Diagnose(action,asset,target,remote,direction,protocol,localPort,port,owner);
                return Page();
            }
            var previous = item.HasValue ? Rows.SingleOrDefault(r => r.Id == item) ?? throw Invalid() : null;
            var parent = owner.HasValue ? Rows.SingleOrDefault(r => r.Id == owner) ?? throw Invalid() : null;
            var vnet = Networks.SingleOrDefault(v => v.Id == (previous?.NetworkId ?? parent?.NetworkId ?? network)) ?? throw Invalid();
            if (!await db.Subscriptions.AnyAsync(s => s.Id == vnet.Group.SubscriptionId && s.State == SubscriptionState.Enabled))
                throw new NetworkError("Choose an enabled subscription.");
            if (previous?.Kind is "EndpointPolicies" or "Endpoint" or "PublicFront" or "InternalFront" or "Backend" or "Link" or "Record" or "PublicZone" or "PrivateZone" or "Monitor")
                throw new NetworkError("Use the resource removal command.");
            if (action == "delete" && previous != null)
                await NetworkPracticeStore.Save(db,previous,true);
            else
            {
                if (previous != null && (previous.Kind != action || previous.Owner != owner || action is not ("ASG" or "Table" or "Route")))
                    throw Invalid();
                var row = new PracticeRow { Id=previous?.Id ?? Guid.NewGuid(),NetworkId=vnet.Id,Kind=action,
                    Owner=owner,Name=label ?? "",Settings="" };
                var segment = vnet.Subnets.SingleOrDefault(s => s.Id == subnet);
                switch (action)
                {
                    case "ASG" or "Table" when parent == null:
                        NetworkResource.Validate(label);
                        row.Settings = action == "Table" ? (propagate ? "Propagation enabled" : "Propagation disabled") : "Application security group";
                        break;
                    case "Member" when parent?.Kind == "ASG":
                        var nic = Interface(asset);
                        if (Parent(nic.SubnetId) != vnet || nic.Location != vnet.Location ||
                            nic.Group.SubscriptionId != vnet.Group.SubscriptionId) throw Invalid();
                        if (Of("Member").Count(m => m.Asset == nic.Id) >= 20)
                            throw new NetworkError("The IP configuration already has 20 application security groups.");
                        row.Asset = nic.Id;
                        row.Name = nic.Name;
                        row.Settings = "ipconfig1";
                        break;
                    case "Association" when parent?.Kind == "Table" && segment != null && segment.Name != "AzureBastionSubnet":
                        row.SubnetId = segment.Id;
                        row.Name = segment.Name;
                        break;
                    case "Route" when parent?.Kind == "Table":
                        var route = NetworkExam.User(row.Name,prefix ?? "",hop ?? "",address);
                        if (Of("Route").Any(r => r.Owner == owner && r.Id != row.Id && r.Read<EffectiveRoute>().Prefix == prefix))
                            throw new NetworkError("This prefix already has a route.");
                        row.Settings = JsonSerializer.Serialize(route);
                        break;
                    case "Rule" when parent == null:
                        var nsg = All.SingleOrDefault(n => !n.IsVnet && n.Id == policy && n.Location == vnet.Location &&
                            n.Group.SubscriptionId == vnet.Group.SubscriptionId) ?? throw Invalid();
                        if (sourceGroup == null && targetGroup == null ||
                            sourceGroup.HasValue && Find(sourceGroup,"ASG").NetworkId != vnet.Id ||
                            targetGroup.HasValue && Find(targetGroup,"ASG").NetworkId != vnet.Id) throw Invalid();
                        var rule = new SecurityRule { Name=row.Name,Direction=direction ?? "",Priority=priority,
                            Action=decision ?? "",Protocol=protocol ?? "",DestinationPorts=port.ToString() };
                        if (port is < 1 or > 65535 || protocol is not ("TCP" or "UDP"))
                            throw new NetworkError("Use TCP or UDP and a destination port between 1 and 65535.");
                        Policy.Validate(rule);
                        if (nsg.Rules.Any(r => r.Direction == direction && r.Priority == priority || r.Name.Equals(label,StringComparison.OrdinalIgnoreCase)))
                            throw new NetworkError("Choose a unique rule name and priority for this direction.");
                        row.PolicyId = policy;
                        row.SourceGroup = sourceGroup;
                        row.TargetGroup = targetGroup;
                        row.Settings = JsonSerializer.Serialize(rule);
                        break;
                    case "Bastion" when parent == null && segment != null:
                        NetworkResource.Validate(label);
                        NetworkExam.Bastion(sku ?? "",segment,Free.Any(p => p.Id == asset && p.Location == vnet.Location &&
                            p.Group.SubscriptionId == vnet.Group.SubscriptionId));
                        if (Interfaces.Any(n => n.SubnetId == segment.Id) || segment.NsgId != null)
                            throw new NetworkError("Use a dedicated empty subnet. This deployment exercise supports a Bastion subnet without an NSG.");
                        row.SubnetId = segment.Id;
                        row.Asset = asset;
                        row.Settings = sku!;
                        break;
                    default: throw Invalid();
                }
                await NetworkPracticeStore.Save(db,row,false);
            }
            if (!inventory.Operator) return ForbidPractice();
            await writer.CommitAsync();
            return RedirectToPage();
        }
        catch (NetworkError error) { Error = error.Message; }
        catch (Microsoft.Data.Sqlite.SqliteException) { Error = "Check duplicate names and dependencies. Detach associated resources before deletion."; }
        return Page();
    }

    private List<EffectiveRoute> Effective(Guid subnet)
    {
        var table = Of("Association").SingleOrDefault(a => a.SubnetId == subnet)?.Owner;
        return NetworkExam.Routes(Parent(subnet),All,Of("Route").Where(r => r.Owner == table).Select(r => r.Read<EffectiveRoute>())).ToList();
    }

    private void Diagnose(string action,Guid? asset,Guid? target,string? remote,string? direction,string? protocol,int localPort,int port,Guid? owner)
    {
        var nic = Interface(asset);
        Output.Add("Local interface · " + nic.Name + " · " + nic.PrivateIp);
        var segment = Subnets.Single(s => s.Id == nic.SubnetId);
        Routes = Effective(segment.Id);
        foreach (var (layer,id) in new[]{("Network interface",nic.NsgId),("Subnet",segment.NsgId)})
        {
            Rules.Add(layer + " · " + Label(id));
            if (id.HasValue)
                foreach (var rule in All.Single(n => n.Id == id).Rules.OrderBy(r => r.Direction).ThenBy(r => r.Priority))
                    Rules.Add($"{rule.Direction} {rule.Priority} {rule.Name} {rule.Protocol} {Display(rule.Source)}:{rule.SourcePorts} → {Display(rule.Destination)}:{rule.DestinationPorts} {rule.Action}");
        }
        if (action == "inspect")
        {
            Output.Add("Effective rules and routes for " + nic.Name + " · " + nic.PrivateIp);
            return;
        }
        if (action == "next")
        {
            var selectedRoute = NetworkExam.Select(Routes,remote ?? "");
            Output.Add($"Selected route · {selectedRoute.Name ?? "System"} · {selectedRoute.Source} · {selectedRoute.Prefix} → {selectedRoute.Hop} {selectedRoute.Address}");
            return;
        }
        if (action == "flow")
        {
            _ = Cidr.Ip(remote);
            if (direction is not ("Inbound" or "Outbound")) throw Invalid();
            if (!Assets.OfType<VirtualMachine>().Any(vm => vm.Id == nic.ParentId && vm.Power == "Running"))
                throw new NetworkError("IP flow verify requires an attached NIC on a running VM.");
            var outbound = direction == "Outbound";
            var probe = outbound ? new Flow(segment.Id,nic.PrivateIp,Guid.Empty,remote!,protocol ?? "",localPort,port)
                : new Flow(Guid.Empty,remote!,segment.Id,nic.PrivateIp,protocol ?? "",port,localPort);
            var connected = Routes.Any(r => r.Source=="Default" && (r.Hop is "Virtual network" or "VNet peering") &&
                new Cidr(r.Prefix).Contains(new Cidr(remote+"/32")));
            var layers = outbound ? new[]{nic.NsgId,segment.NsgId} : new[]{segment.NsgId,nic.NsgId};
            var remoteHost = new Cidr(remote+"/32");
            if (!connected && Routes.Any(r => r.Hop == "None" && new Cidr(r.Prefix).Prefix > 0 && new Cidr(r.Prefix).Contains(remoteHost)))
                throw new NetworkError("Use a connected private endpoint or representative public IP for this flow exercise.");
            for (var index=0; index<layers.Length; index++)
                if (!Inspect(probe,layers[index],direction,connected,(index==0)==outbound ? "NIC" : "Subnet")) return;
            Output.Add("Allowed by applicable security rules only.");
            return;
        }
        var destination = action == "connect" ? Interface(target) : nic;
        var origin = action == "connect" ? nic : null;
        var sourceSubnet = origin?.SubnetId ?? Find(owner,"Bastion").SubnetId!.Value;
        var source = Subnets.Single(s => s.Id == sourceSubnet);
        var dest = Subnets.Single(s => s.Id == destination.SubnetId);
        if (!Assets.OfType<VirtualMachine>().Any(v => v.Id == destination.ParentId && v.Power == "Running") ||
            origin != null && !Assets.OfType<VirtualMachine>().Any(v => v.Id == origin.ParentId && v.Power == "Running"))
            throw new NetworkError("Attach interfaces and start both applicable VMs.");
        if (origin == null)
        {
            NetworkExam.Bastion(Find(owner,"Bastion").Settings,source,true);
            if (source.NsgId != null) throw new NetworkError("Review Bastion subnet NSG prerequisites. This example requires an unrestricted host subnet.");
            if (port is not (22 or 3389)) throw new NetworkError("Select TCP 22 for SSH or 3389 for RDP.");
            protocol = "TCP";
        }
        if (origin != null && origin.Id == destination.Id)
            throw new NetworkError("Choose two different endpoints.");
        var sourceIp = origin?.PrivateIp ?? Cidr.Format(new Cidr(source.Prefix).First+4);
        var selected = NetworkExam.Select(Effective(source.Id),destination.PrivateIp);
        Output.Add($"{sourceIp} → {destination.PrivateIp} · {selected}");
        if (selected.Hop is not ("Virtual network" or "VNet peering"))
        {
            Output.Add(selected.Hop == "None" ? "Blocked by discard route." : "Indirect path requires an unmodeled next hop. Check the route.");
            return;
        }
        var packet = new Flow(source.Id,sourceIp,dest.Id,destination.PrivateIp,protocol ?? "",localPort,port);
        var path = Policy.Evaluate(All,packet);
        if (path.Layers == null) { Output.Add(path.Topology); return; }
        var reply = NetworkExam.Select(Effective(dest.Id),sourceIp);
        if (reply.Hop is not ("Virtual network" or "VNet peering"))
        {
            Output.Add("Check the return route · " + reply);
            return;
        }
        if (Inspect(packet,origin?.NsgId,"Outbound",true) && Inspect(packet,source.NsgId,"Outbound",true,"Source subnet")
            && Inspect(packet,dest.NsgId,"Inbound",true,"Destination subnet") && Inspect(packet,destination.NsgId,"Inbound",true))
            Output.Add("Allowed · simulated new connection. Stateful reply needs no reverse allow. Guest firewall, listener and authentication are outside the model.");
    }

    private string Display(string selector) => selector.StartsWith("asg:") ? Label(Guid.Parse(selector[4..])) : selector;
    private bool Inspect(Flow packet,Guid? id,string direction,bool connected,string layer = "NIC")
    {
        bool Member(string selector,bool source)
        {
            var group = Find(Guid.Parse(selector[4..]),"ASG");
            if (!connected && (source ? packet.SourceSubnet : packet.DestinationSubnet) == Guid.Empty) return false;
            return Interfaces.Any(n => n.PrivateIp == (source ? packet.Source : packet.Destination) &&
                Parent(n.SubnetId).Id == group.NetworkId && Of("Member").Any(m => m.Owner == group.Id && m.Asset == n.Id));
        }
        var result = Policy.Inspect(All,packet,id,direction,Member,connected);
        Output.Add($"{direction} · {layer} · {result.Nsg} {result.Rule} {result.Priority} · {result.Result} · {result.Explanation}");
        return result.Result == Outcome.Allowed;
    }
}
