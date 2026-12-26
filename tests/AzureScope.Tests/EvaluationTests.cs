using System.Text.Json;
using AzureScope.Core.Identity;
using AzureScope.Core.Management;
using AzureScope.Infrastructure;
using AzureScope.Simulation.Compute;
using AzureScope.Simulation.Iam;
using AzureScope.Simulation.Management;
using AzureScope.Simulation.Networking;
using Microsoft.EntityFrameworkCore;
using Xunit;
using Outcome=AzureScope.Simulation.Iam.Outcome;
using Roles=AzureScope.Simulation.Iam.Catalog;

namespace AzureScope.Tests;

public sealed partial class GroupTests
{
    const string Vm="Microsoft.Compute/virtualMachines/", Network="Microsoft.Network/virtualNetworks/",
        Auth="Microsoft.Authorization/roleAssignments/", Rg="Microsoft.Resources/subscriptions/resourceGroups/",
        Blob="Microsoft.Storage/storageAccounts/blobServices/containers/blobs/";
    static RoleDefinition Definition(string name)=>Roles.Roles.Single(r=>r.Name==name);
    Task AddRole(AssignmentScope s,string name,Guid id)=>Iam.Assign(s.Id,s.ArmId,Definition(name).Id,[id],null,true);
    async Task<AssignmentScope> NewGroup(AssignmentScope sub,string name)
    {
        var result=await new ResourceGroups(new ManagementStore(db)).Create(new(sub.Id,name,"eastus",[]));
        return await Iam.Scope(result.GroupId!.Value);
    }
    async Task<AssignmentScope> NewNet(AssignmentScope g,string name)
    {
        var networks=new Networks(new NetworkStore(db),new ManagementStore(db),new ComputeStore(db));
        var v=await networks.Create(new(true,g.Subscription.Id,g.Id,name,"eastus","10.0.0.0/16",[new("web","10.0.1.0/24")],[]));
        return await Iam.Scope(v.Id);
    }

    [Fact]
    public async Task ScopeAndPermissionMatrix()
    {
        var sub=await SubscriptionScope();
        var prod=await NewGroup(sub,"RG-Production");
        var dev=await NewGroup(sub,"RG-Development");
        var net=await NewNet(prod,"vnet");
        var v=(await new NetworkStore(db).Load()).Single();
        var compute=new ComputeService(new ComputeStore(db),new NetworkStore(db),new ManagementStore(db));
        var vm=await Iam.Scope((await compute.Create("virtual-machines",new(){Subscription=sub.Id,Group=prod.Id,Name="VM01",Subnet=v.Subnets[0].Id})).Id);
        var nic=await Iam.Scope((await new ComputeStore(db).Load()).OfType<AzureScope.Core.Compute.Nic>().Single().Id);
        async Task<Guid> Actor(int index)
        {
            var input=Person();
            input.LocalName="actor"+index;
            return (await users.Save(input)).Id;
        }
        async Task Verify(Guid id,AssignmentScope scope,string op,Outcome result)
            =>Assert.Equal(result,(await Iam.Evaluate(scope.Id,id,op)).Result);
        var reader=await Actor(1);
        await Grant(sub,reader);
        await Verify(reader,vm,Vm+"read",Outcome.Granted);
        await Verify(reader,net,Network+"read",Outcome.Granted);
        foreach(var verb in new[]{"write","delete"}) await Verify(reader,vm,Vm+verb,Outcome.NotGranted);
        var contributor=await Actor(2);
        await AddRole(prod,"Contributor",contributor);
        foreach(var verb in new[]{"write","delete"})
        {
            await Verify(contributor,vm,Vm+verb,Outcome.Granted);
            await Verify(contributor,vm,Auth+verb,Outcome.NotGranted);
        }
        await Verify(contributor,dev,Rg+"read",Outcome.NotGranted);
        var owner=await Actor(3);
        await AddRole(sub,"Owner",owner);
        await Verify(owner,vm,Vm+"start/action",Outcome.Granted);
        await Verify(owner,vm,Auth+"write",Outcome.Granted);
        var both=await Actor(4);
        await AddRole(sub,"Contributor",both);
        await Grant(vm,both);
        await Verify(both,vm,Vm+"write",Outcome.Granted);
        await AddRole(vm,"Contributor",reader);
        await Verify(reader,vm,Vm+"write",Outcome.Granted);
        await Verify(reader,net,Network+"write",Outcome.NotGranted);
        var machine=await Actor(7);
        await AddRole(vm,"Virtual Machine Contributor",machine);
        await Verify(machine,vm,Vm+"deallocate/action",Outcome.Granted);
        await Verify(machine,nic,"Microsoft.Network/networkInterfaces/write",Outcome.NotGranted);
        await Verify(machine,net,Network+"read",Outcome.NotGranted);
        await Verify(machine,prod,Rg+"read",Outcome.NotGranted);
        var network=await Actor(8);
        await AddRole(net,"Network Contributor",network);
        await Verify(network,net,Network+"write",Outcome.Granted);
        await Verify(network,vm,Vm+"read",Outcome.NotGranted);
        var admin=await Actor(9);
        await Grant(sub,admin);
        await AddRole(prod,"User Access Administrator",admin);
        await Verify(admin,vm,Auth+"write",Outcome.Granted);
        await Verify(admin,vm,Vm+"write",Outcome.NotGranted);
        await AddRole(prod,"User Access Administrator",contributor);
        var combined=await Iam.Evaluate(vm.Id,contributor,Auth+"write");
        Assert.Equal(Outcome.Granted,combined.Result);
        Assert.Contains(combined.Evidence,e=>e.Matches.Any(m=>m.Exclude!=null));
        await Verify(owner,vm,Vm+"unknown",Outcome.Indeterminate);
        await Verify(owner,vm,Network+"write",Outcome.InvalidRequest);
        await Verify(owner,vm,"*",Outcome.InvalidRequest);
        Assert.Equal(Outcome.Indeterminate,(await Iam.Evaluate(vm.Id,owner,Vm+"read",true)).Result);
        var mixed=(await Iam.Check(vm.Id,both)).Assignments.ToDictionary(a=>a.Row.Id,a=>a.Row.Version);
        await Assert.ThrowsAsync<IamError>(()=>Iam.Remove(vm.Id,vm.ArmId,mixed));
        Assert.Equal(2,(await Iam.Check(vm.Id,both)).Assignments.Count);
    }

    [Fact]
    public async Task StorageServiceEndpointJoinIsSubnetManagementOnly()
    {
        const string type = "Microsoft.Network/virtualNetworks/subnets";
        const string join = type + "/joinViaServiceEndpoint/action";
        var operation = Assert.Single(Permissions.Operations, o =>
            string.Equals(o.Id, join, StringComparison.OrdinalIgnoreCase));
        Assert.Equal(join, operation.Id);
        Assert.Equal("Microsoft.Network", operation.Provider);
        Assert.Equal(type, operation.Target);
        Assert.False(operation.Data);

        var subscription = await SubscriptionScope();
        var group = await NewGroup(subscription, "rg-endpoint-scope");
        var network = await NewNet(group, "endpointnet");
        Assert.False(operation.AppliesTo(subscription));
        Assert.False(operation.AppliesTo(group));
        Assert.False(operation.AppliesTo(network));
        Assert.True(operation.AppliesTo(network with { Kind = "Analysis", Type = type }));

        var permissions = Definition("Storage Account Contributor").Definition.GetProperty("permissions");
        var grant = Assert.Single(Permissions.Inspect(permissions, operation));
        Assert.Equal(join, grant.Include);
        Assert.True(grant.Grants);
        foreach (var sibling in new[] { "/join/action", "/write", "/delete" })
            Assert.DoesNotContain(Permissions.Inspect(permissions,
                Permissions.Operations.Single(o => o.Id == type + sibling)), match => match.Grants);

        using var blocks = JsonDocument.Parse("""
        [{"actions":["Microsoft.Network/*"],"notActions":["*/joinViaServiceEndpoint/action"],"dataActions":["*"],"notDataActions":[]},
         {"actions":[],"notActions":[],"dataActions":["*"],"notDataActions":[]},
         {"actions":["Microsoft.Network/virtualNetworks/subnets/joinViaServiceEndpoint/action"],"notActions":[],"dataActions":[],"notDataActions":[]}]
        """);
        var matches = Permissions.Inspect(blocks.RootElement, operation);
        Assert.Equal("*/joinViaServiceEndpoint/action", matches[0].Exclude);
        Assert.False(matches[0].Grants);
        Assert.False(matches[1].Grants);
        Assert.True(matches[2].Grants);

        // A validation-only expression must not become independently evaluable.
        Assert.DoesNotContain(Permissions.Operations, o =>
            o.Id.Equals(type + "/joinLoadBalancer/action", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void OperationFixturesPreservePlaneAndBlockBoundaries()
    {
        Assert.Equal(120, Permissions.Operations.Count);
        Assert.Equal(120, Permissions.Operations.Select(o => o.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.Equal(29, Permissions.Operations.Count(o => o.Provider == "Microsoft.Network" && !o.Data));
        Assert.Equal(14, Permissions.Operations.Count(o => o.Data));
        static bool Allows(string role,string id)=>Permissions.Inspect(Definition(role).Definition.GetProperty("permissions"),
            Permissions.Operations.Single(o=>o.Id==id)).Any(m=>m.Grants);
        Assert.True(Allows("Owner","Microsoft.Insights/Metrics/Read"));
        Assert.False(Allows("Owner","Microsoft.Insights/Metrics/Write"));
        foreach(var role in new[]{"Owner","Storage Account Contributor"})
        {
            Assert.False(Allows(role,Blob+"read"));
            Assert.True(Allows(role,"Microsoft.Storage/storageAccounts/blobServices/write"));
            Assert.True(Allows(role,"Microsoft.Storage/storageAccounts/write"));
            Assert.True(Allows(role,"Microsoft.Storage/storageAccounts/failover/action"));
        }
        Assert.True(Allows("Storage Blob Data Reader",Blob+"read"));
        Assert.False(Allows("Storage Blob Data Reader",Blob+"write"));
        foreach(var verb in new[]{"read","write","delete"}) Assert.True(Allows("Storage Blob Data Contributor",Blob+verb));
        Assert.False(Allows("Storage Blob Data Contributor","Microsoft.Storage/storageAccounts/write"));
        using var fixture=JsonDocument.Parse("""
        [{"actions":["*"],"notActions":["*/write"],"dataActions":["*"],"notDataActions":["*/read"]},
         {"actions":["Microsoft.Compute/*"],"notActions":[],"dataActions":["*/read"],"notDataActions":[]}]
        """);
        foreach(var id in new[]{Vm+"write",Blob+"read"})
        {
            var matches=Permissions.Inspect(fixture.RootElement,Permissions.Operations.Single(o=>o.Id==id));
            Assert.False(matches[0].Grants);
            Assert.True(matches[1].Grants);
        }
        foreach(var (pattern,yes,no) in new[]{
            ("*",Vm+"write","bad//input"),("*/read",Vm+"READ",Vm+"readMore"),
            ("Microsoft.Compute/*",Vm+"start/action",Network+"read"),(Vm+"*",Vm+"write","Microsoft.Compute/disks/write"),
            ("Microsoft.Network/*",Network+"read",Vm+"read"),("Microsoft.Authorization/*/read",Auth+"read",Auth+"write"),
            (Blob+"read",Blob+"read",Blob+"readMore")})
        {
            Assert.True(Permissions.Matches(pattern,yes));
            Assert.False(Permissions.Matches(pattern,no));
        }
    }

    [Fact]
    public async Task TransitivePathsAndIndependentAssignments()
    {
        var sub=await SubscriptionScope();
        var rg=await NewGroup(sub,"scope");
        var u=await users.Save(Person());
        var a=await Create(new(){Name="First",Members=[u.Id]});
        var b=await Create(new(){Name="Second",Members=[u.Id]});
        var mid=await Create(new(){Name="Middle",Members=[a.Id,b.Id]});
        var top=await Create(new(){Name="Top",Members=[mid.Id]});
        var own=await Create(new(){Name="Owned",Owners=[u.Id]});
        await Grant(sub,a.Id,b.Id,own.Id);
        await AddRole(sub,"Contributor",top.Id);
        await Grant(rg,u.Id);
        var access=await Iam.Check(rg.Id,u.Id);
        Assert.Equal(4,access.Assignments.Count);
        Assert.Equal(5,access.Edges.Count);
        Assert.DoesNotContain(access.Assignments,x=>x.Row.PrincipalId==own.Id);
        Assert.Single(access.Assignments,x=>x.Row.PrincipalId==top.Id);
        await Change(a,"Remove members",u.Id);
        access=await Iam.Check(rg.Id,u.Id);
        Assert.Equal(3,access.Assignments.Count);
        Assert.Equal(Outcome.Granted,access.Evaluate(Rg+"write").Result);
        var source=access.Assignments.Single(x=>x.Row.PrincipalId==top.Id).Row;
        await Iam.Remove(sub.Id,sub.ArmId,new Dictionary<Guid,Guid>{{source.Id,source.Version}});
        Assert.Equal(Outcome.NotGranted,(await Iam.Evaluate(rg.Id,u.Id,Rg+"write")).Result);
        Assert.Single(await Iam.Direct(rg));
        await using var fresh=Open();
        var directory=new DirectoryStore(fresh);
        var store=new GroupStore(fresh);
        var restarted=new IamService(new ManagementStore(fresh),new NetworkStore(fresh),new ComputeStore(fresh),directory,
            store,new AzureScope.Simulation.Identity.GroupService(directory,store,clock),new AssignmentStore(fresh),clock);
        Assert.Equal(Outcome.NotGranted,(await restarted.Evaluate(rg.Id,u.Id,Rg+"write")).Result);
        Assert.Equal(Outcome.Granted,(await restarted.Evaluate(rg.Id,u.Id,Rg+"read")).Result);
    }

    [Fact]
    public async Task DynamicAndIdentityRecalculation()
    {
        var s=await SubscriptionScope();
        var u=await users.Save(Person());
        var g=await Create(new(){Name="IT",Membership="Dynamic User",Rule="user.department -eq \"IT\""});
        await Grant(s,g.Id);
        async Task Check(Outcome expected)=>Assert.Equal(expected,(await Iam.Evaluate(s.Id,u.Id,Auth+"read")).Result);
        await Check(Outcome.Granted);
        await users.Save(Person("Sales"),id:u.Id,version:u.Version);
        await Check(Outcome.NotGranted);
        await groups.Change(g.Id,await Revision(),"Rule",[],new(){Rule="user.accountEnabled -eq true"});
        await Check(Outcome.Granted);
        await Life(g,"Delete group");
        await Check(Outcome.NotGranted);
        await Life(g,"Restore group");
        await Check(Outcome.Granted);
        await Change(g,"Pause");
        await Apply(u,"Disable account");
        await Check(Outcome.Granted);
        await Apply(u,"Delete user");
        await Check(Outcome.InvalidRequest);
        await Apply(u,"Restore user");
        await Change(g,"Resume");
        if(u.Enabled) await Apply(u,"Disable account");
        await Check(Outcome.NotGranted);
        await Grant(s,u.Id);
        var entitlement=await Iam.Evaluate(s.Id,u.Id,Auth+"read");
        Assert.Equal(PrincipalState.Disabled,entitlement.State);
        Assert.Equal(Outcome.Granted,entitlement.Result);
        await Apply(u,"Delete user");
        await Check(Outcome.InvalidRequest);
        Assert.Contains(await Iam.Discover(s.Id),a=>a.Row.PrincipalId==u.Id);
        await Apply(u,"Restore user");
        await Check(Outcome.Granted);
        await Apply(u,"Delete user");
        await Apply(u,"Permanently delete");
        await Life(g,"Delete group");
        var replacement=await users.Save(Person());
        Assert.Equal(Outcome.NotGranted,(await Iam.Evaluate(s.Id,replacement.Id,Auth+"read")).Result);
        Assert.DoesNotContain((await Iam.Check(s.Id,replacement.Id)).Assignments,a=>a.Row.PrincipalId==u.Id);
    }

    [Fact]
    public async Task ExactScopesAndRecreation()
    {
        var sub=await SubscriptionScope();
        var a=await NewGroup(sub,"RG-Prod");
        var b=await NewGroup(sub,"RG-Production");
        var v=await NewNet(a,"VM01");
        var other=await NewNet(b,"VM01");
        var similar=await NewNet(a,"VM010");
        var u=await users.Save(Person());
        await Grant(sub,u.Id);
        await AddRole(v,"Contributor",u.Id);
        var store=new ManagementStore(db);
        await store.EnsureTrainingSubscription(true);
        var second=await Iam.Scope((await store.Subscriptions()).Single(x=>x.Id!=sub.Id).Id);
        var foreign=await NewNet(await NewGroup(second,"RG-Prod"),"VM01");
        Assert.Empty((await Iam.Check(foreign.Id,u.Id)).Assignments);
        foreach(var scope in new[]{other,similar}) Assert.Single((await Iam.Check(scope.Id,u.Id)).Assignments);
        await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM Networks WHERE Id={v.Id}");
        Assert.Equal(Outcome.InvalidRequest,(await Iam.Evaluate(v.Id,u.Id,Network+"write")).Result);
        var again=await NewNet(a,"VM01");
        var inherited=Assert.Single(await Iam.Discover(again.Id));
        Assert.True(inherited.Inherited);
        Assert.Equal(sub.Id,inherited.Source.Id);
    }

    [Fact]
    public async Task BoundedDirectoryKeepsResultsStableAndRejectsForeignObjects()
    {
        var sub=await SubscriptionScope();
        var rg=await NewGroup(sub,"bounded");
        var v=await NewNet(rg,"test");
        var external=new TrainingTenant{Name="Other"};
        db.Add(external);
        db.Add(new TenantProfile{Id=external.Id});
        var foreign=new DirectoryUser{TenantId=external.Id,DisplayName="Alex",Nickname="other",Upn="other@example.com"};
        db.Add(foreign);
        await db.SaveChangesAsync();
        await Assert.ThrowsAsync<IamError>(()=>Grant(sub,foreign.Id));
        Assert.Equal(Outcome.InvalidRequest,(await Iam.Evaluate(v.Id,foreign.Id,Network+"read")).Result);
        var u=await users.Save(Person());
        var child=await Create(new(){Name="Child",Members=[u.Id]});
        var ids=new List<Guid>();
        for(int i=0;i<24;i++) ids.Add((await Create(new(){Name="Group"+i,Members=[child.Id]})).Id);
        await Grant(sub,ids.ToArray());
        var original=await Iam.Check(v.Id,u.Id);
        var order=original.Assignments.Select(x=>x.Row.Id).ToArray();
        Assert.Equal(24,order.Distinct().Count());
        Assert.Equal(25,original.Edges.Count);
        var renamed=Person();
        renamed.DisplayName="Updated";
        renamed.LocalName="updated";
        await users.Save(renamed,id:u.Id,version:u.Version);
        for(int i=0;i<3;i++)
        {
            var current=await Iam.Check(v.Id,u.Id);
            Assert.Equal(order,current.Assignments.Select(x=>x.Row.Id));
            Assert.Equal(Outcome.Granted,current.Evaluate(Network+"read").Result);
            Assert.Equal(Outcome.NotGranted,current.Evaluate(Network+"write").Result);
        }
        await Change(child,"Remove members",u.Id);
        Assert.Empty((await Iam.Check(v.Id,u.Id)).Assignments);
    }
}
