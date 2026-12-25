using AzureScope.Core.Management;
using AzureScope.Core.Identity;
using AzureScope.Infrastructure;
using AzureScope.Simulation.Iam;
using AzureScope.Simulation.Compute;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Xunit;

namespace AzureScope.Tests;

public sealed partial class GroupTests
{
    static PortalRole Draft(AssignmentScope s,string name,params string[] actions)=>
        new(new RoleProperties(name,"Training",[s.ArmId],[new(actions,[],[],[])]));
    Task<CustomRole> Save(AssignmentScope s,PortalRole draft,CustomRole? old=null)=>
        Iam.SaveRole(s.Id,draft.Export(),old?.Id,old?.Version);
    Task Drop(AssignmentScope s,CustomRole r)=>Iam.SaveRole(s.Id,"",r.Id,r.Version,true);
    Task AssignCustom(AssignmentScope s,CustomRole r,params Guid[] ids)=>Iam.Assign(s.Id,s.ArmId,r.Id,ids,null,false);
    static bool Allows(CustomRole r,string operation)=>Permissions.Inspect(PortalRole.Resolve(r).Definition.GetProperty("permissions"),
        Permissions.Operations.Single(o=>o.Id==operation)).Any(x=>x.Grants);

    [Fact]
    public async Task CloneRoundTripAndImmutableIdentifiers()
    {
        var s=await SubscriptionScope();
        foreach(var source in Catalog.Roles)
        {
            var draft=PortalRole.From(source,s.ArmId);
            draft.Validate([s.ArmId]);
        }
        var reader=Definition("Reader");
        var sourceJson=reader.Definition.GetRawText();
        var copy=PortalRole.From(reader,s.ArmId).Properties;
        var first=await Save(s,new PortalRole(copy with{RoleName="Independent reader"}));
        var clone=PortalRole.From(PortalRole.Resolve(first),s.ArmId);
        Assert.Equal(first.Json,clone.Export());
        var imported=PortalRole.Parse(clone.Export());
        var second=await Save(s,new PortalRole(imported.Properties with{RoleName="Second"}));
        Assert.NotEqual(first.Id,second.Id);
        Assert.NotEqual(reader.Id,first.Id);
        Assert.Empty(await Iam.Direct(s));
        Assert.Equal("*/read",Assert.Single(PortalRole.Parse(second.Json).Properties.Permissions[0].Actions));
        await Assert.ThrowsAsync<IamError>(()=>Iam.SaveRole(s.Id,second.Json,Reader,second.Version));
        await Assert.ThrowsAsync<IamError>(()=>Iam.SaveRole(s.Id,"",Reader,second.Version,true));
        Assert.Equal(sourceJson,reader.Definition.GetRawText());
        foreach(var name in new[]{""," "," bad","a\nb",new string('x',513),"SECOND","reader"})
            await Assert.ThrowsAsync<IamError>(()=>Save(s,Draft(s,name,Vm+"read")));
        var changed=await Save(s,Draft(s,"Renamed",Network+"read"),first);
        Assert.Equal(first.Id,changed.Id);
        Assert.True(Allows(second,Vm+"read"));
        Assert.False(Allows(changed,Vm+"read"));
        await Assert.ThrowsAsync<IamError>(()=>Save(s,Draft(s,"Stale","*"),first));
        await Assert.ThrowsAsync<IamError>(()=>Drop(s,first));
        Assert.Equal(3,await db.ManagementEvents.CountAsync(e=>e.Operation==IamService.DefinitionWrite));
    }

    [Fact]
    public async Task StrictPortalSchemaAndBoundedExpressions()
    {
        var s=await SubscriptionScope();
        var valid=Draft(s,"Train",Vm+"read").Export();
        foreach(var bad in new[]{"{","null","{}",new string('[',20)+new string(']',20),new string('x',262145),
            valid.Replace("\"roleName\":","\"roleName\":\"another\",\"roleName\":"),
            valid.Replace("\"Train\"","42"),valid.Replace("\"Train\"","null"),
            valid.Replace("\"properties\":","\"id\":\"test\",\"properties\":"),
            valid.Replace("\"description\":","\"roleType\":\"BuiltInRole\",\"description\":"),
            valid.Replace("\"actions\":","\"condition\":\"allow\",\"actions\":"),
            valid.Replace("\"notActions\":[]","\"notActions\":null"),
            valid.Replace("\"permissions\":[","\"permissions\":[null,"),
            valid.Replace("\"actions\":[","\"actions\":[null,")})
            await Assert.ThrowsAsync<IamError>(()=>Iam.SaveRole(s.Id,bad));
        foreach(var value in new[]{"",Vm+"fake/action",Vm+"**","*/*",Vm+"../read",Blob+"read"})
            await Assert.ThrowsAsync<IamError>(()=>Save(s,Draft(s,"Wrong",value)));
        var tooMany=Draft(s,"Oversize",Enumerable.Repeat("*",2049).ToArray());
        await Assert.ThrowsAsync<IamError>(()=>Save(s,tooMany));
        var extra=await Save(s,Draft(s,"Preserved",Vm+"redeploy/action"));
        Assert.Contains("redeploy/action",extra.Json);
        var user=await users.Save(Person());
        await AssignCustom(s,extra,user.Id);
        Assert.Equal(Outcome.Indeterminate,(await Iam.Evaluate(s.Id,user.Id,Vm+"redeploy/action")).Result);
        Assert.Equal(Outcome.NotGranted,(await Iam.Evaluate(s.Id,user.Id,Auth+"write")).Result);
    }

    [Fact]
    public async Task CustomManagementDataAndRuleFixtures()
    {
        var s=await SubscriptionScope();
        var network=await Save(s,Draft(s,"Network Read Only","Microsoft.Network/virtualNetworks/read","Microsoft.Network/networkInterfaces/read"));
        Assert.True(Allows(network,Network+"read"));
        Assert.False(Allows(network,Network+"write"));
        Assert.False(Allows(network,Network+"delete"));
        const string nsg="Microsoft.Network/networkSecurityGroups/";
        var rules=await Save(s,Draft(s,"NSG Rule Operator",nsg+"read",nsg+"securityRules/write",nsg+"securityRules/read"));
        Assert.True(Allows(rules,nsg+"securityRules/write"));
        Assert.False(Allows(rules,Network+"write"));
        var p=Draft(s,"Storage Blob Data Role").Properties with {Permissions=[
            new([],[],[Blob+"*"],[Blob+"delete"]),new([],[],[Blob+"read"],[])]};
        var blob=await Save(s,new PortalRole(p));
        Assert.True(Allows(blob,Blob+"read"));
        Assert.True(Allows(blob,Blob+"write"));
        Assert.False(Allows(blob,Blob+"delete"));
        Assert.False(Allows(blob,"Microsoft.Storage/storageAccounts/write"));
        Assert.Equal(2,PortalRole.Parse(blob.Json).Properties.Permissions.Length);
        Assert.Equal(blob.Json,PortalRole.From(PortalRole.Resolve(blob),s.ArmId).Export());
    }

    [Fact]
    public async Task ScopedHelpdeskReevaluatesGroupAssignmentsAndProtectsDependencies()
    {
        var s=await SubscriptionScope();
        var prod=await NewGroup(s,"RG-Production");
        var dev=await NewGroup(s,"RG-Prod");
        var vnet=await NewNet(prod,"network");
        var store=new NetworkStore(db);
        var subnet=(await store.Load()).Single().Subnets[0].Id;
        var vm=await new ComputeService(new ComputeStore(db),store,new ManagementStore(db)).Create("virtual-machines",
            new(){Name="VM-Production",Subscription=s.Id,Group=prod.Id,Subnet=subnet});
        var user=await users.Save(Person());
        var group=await Create(new(){Name="Helpdesk",Members=[user.Id]});
        var top=await Create(new(){Name="Support",Members=[group.Id]});
        var dynamicGroup=await Create(new(){Name="IT",Membership="Dynamic User",Rule="user.department -eq \"IT\""});
        var draft=Draft(prod,"VM Helpdesk Operator",Vm+"read",Vm+"start/action",Vm+"restart/action");
        var role=await Save(s,draft);
        Assert.True(PortalRole.Resolve(role).Visible(s));
        Assert.False(PortalRole.Resolve(role).Available(s.ArmId));
        await Assert.ThrowsAsync<IamError>(()=>AssignCustom(dev,role,user.Id));
        await Assert.ThrowsAsync<IamError>(()=>AssignCustom(s,role,user.Id));
        await AssignCustom(prod,role,top.Id,dynamicGroup.Id);
        var evidence=await Iam.Check(vm.Id,user.Id);
        Assert.Equal(2,evidence.Assignments.Count);
        Assert.All(evidence.Assignments,x=>Assert.True(x.Inherited));
        foreach(var op in new[]{"read","start/action","restart/action"})Assert.Equal(Outcome.Granted,evidence.Evaluate(Vm+op).Result);
        foreach(var op in new[]{"write","delete","deallocate/action"})Assert.Equal(Outcome.NotGranted,evidence.Evaluate(Vm+op).Result);
        var changed=await Save(prod,Draft(prod,"Updated",Vm+"deallocate/action"),role);
        var after=await Iam.Check(vm.Id,user.Id);
        Assert.Equal(evidence.Assignments.Select(a=>a.Row.Id),after.Assignments.Select(a=>a.Row.Id));
        Assert.Equal(Outcome.Granted,after.Evaluate(Vm+"deallocate/action").Result);
        Assert.Equal(Outcome.NotGranted,after.Evaluate(Vm+"read").Result);
        await Assert.ThrowsAsync<IamError>(()=>Save(s,Draft(dev,"Narrowed","*"),changed));
        await Assert.ThrowsAsync<IamError>(()=>Drop(s,changed));
        var restricted=await Save(s,new PortalRole(draft.Properties with{RoleName="VM Operations Without Delete",
            Permissions=[new([Vm+"*"],[Vm+"delete"],[],[])]}));
        var machine=await Iam.Scope(vm.Id);
        await AssignCustom(machine,restricted,user.Id);
        Assert.Equal(Outcome.Granted,(await Iam.Evaluate(vm.Id,user.Id,Vm+"write")).Result);
        Assert.Equal(Outcome.NotGranted,(await Iam.Evaluate(vm.Id,user.Id,Vm+"delete")).Result);
        var allow=await Save(prod,Draft(prod,"Independent",Vm+"delete"));
        await AssignCustom(prod,allow,user.Id);
        Assert.Equal(Outcome.Granted,(await Iam.Evaluate(vm.Id,user.Id,Vm+"delete")).Result);
        await AddRole(s,"Contributor",user.Id);
        Assert.Equal(2,(await Iam.Evaluate(vm.Id,user.Id,Vm+"delete")).Evidence.Count(e=>e.Matches.Any(m=>m.Grants)));
    }

    [Fact]
    public async Task ScopeValidationDeletionAndAtomicHistory()
    {
        var s=await SubscriptionScope();
        var a=await NewGroup(s,"A");
        var b=await NewGroup(s,"B");
        var person=await users.Save(Person());
        var draft=Draft(a,"Multi","*/read").Properties;
        foreach(var sid in new[]{"/",a.ArmId+"/",a.ArmId.ToUpperInvariant(),"/subscriptions/"+Guid.NewGuid(),a.ArmId+"2","*"})
            await Assert.ThrowsAsync<IamError>(()=>Save(s,new PortalRole(draft with{AssignableScopes=[a.ArmId,sid]})));
        var role=await Save(s,new PortalRole(draft with{AssignableScopes=[a.ArmId,b.ArmId]}));
        await AssignCustom(b,role,person.Id);
        Assert.Equal(Outcome.Granted,(await Iam.Evaluate(b.Id,person.Id,Rg+"read")).Result);
        await Apply(person,"Delete user");
        await Assert.ThrowsAsync<IamError>(()=>Drop(s,role));
        var row=Assert.Single(await Iam.Direct(b));
        await Iam.Remove(b.Id,b.ArmId,new Dictionary<Guid,Guid>{{row.Id,row.Version}});
        await Drop(s,role);
        Assert.DoesNotContain(await Iam.Definitions(),x=>x.Id==role.Id);
        var replacement=await Save(s,new PortalRole(draft));
        Assert.NotEqual(role.Id,replacement.Id);
        Assert.Equal(role.ArmId,(await db.ManagementEvents.SingleAsync(x=>x.Operation==IamService.DefinitionDelete)).ResourceId);
        await db.Database.ExecuteSqlRawAsync("CREATE TRIGGER prevent_event BEFORE INSERT ON ManagementEvents BEGIN SELECT RAISE(ABORT,'test'); END");
        await Assert.ThrowsAsync<IamError>(()=>Save(s,Draft(s,"Rollback","*")));
        Assert.Single(await db.Set<CustomRole>().ToListAsync());
    }

    [Fact]
    public async Task RoleMigrationPreservesPriorGrantsAndTenantBoundary()
    {
        var s=await SubscriptionScope();
        var user=await users.Save(Person());
        await Grant(s,user.Id);
        await db.GetService<IMigrator>().MigrateAsync("20261223000100_RoleAssignments");
        DatabaseInitializer.Initialize(db);
        Assert.Equal(Reader,Assert.Single(await Iam.Direct(s)).RoleId);
        var definition=await Save(s,Draft(s,"New","*"));
        await AssignCustom(s,definition,user.Id);
        var other=new TrainingTenant{Name="Different"};
        db.Add(other);
        db.Add(new TenantProfile{Id=other.Id});
        var foreign=new CustomRole{TenantId=other.Id,SubscriptionId=s.Id,NameKey="FOREIGN",Json=definition.Json};
        db.Add(foreign);
        await db.SaveChangesAsync();
        await Assert.ThrowsAsync<IamError>(()=>AssignCustom(s,foreign,user.Id));
        await Assert.ThrowsAsync<IamError>(()=>Drop(s,foreign));
        await using var fresh=Open();
        DatabaseInitializer.Initialize(fresh);
        var roles=await new AssignmentStore(fresh).Definitions(s.Subscription.TenantId);
        Assert.Equal(definition.Id,Assert.Single(roles).Id);
        Assert.Equal(2,await fresh.Set<RoleAssignment>().CountAsync());
    }

    [Fact]
    public void ProviderOperationCoverage()
    {
        var verified=Permissions.Operations.Select(x=>x.Id).ToHashSet();
        Assert.Equal("Microsoft.Compute/virtualMachines/write",ApplicationOperations.Primary("Compute","Resize"));
        Assert.Equal(Vm+"deallocate/action",ApplicationOperations.Primary("Compute","Stop"));
        Assert.Equal(Vm+"powerOff/action",ApplicationOperations.Primary("Compute","Shutdown"));
        Assert.Null(ApplicationOperations.Primary("Compute","Unknown"));
        foreach(var (page,actions) in new[]{("Network","Rule Subnet Peer Associate DeleteRule DeleteSubnet DeletePeer"),
            ("CustomRoles","save delete"),("Iam","assign remove"),("Compute","Start Stop Restart Resize AttachDisk Shutdown"),
            ("CreateCompute","disks network-interfaces public-ip-addresses virtual-machines availability-sets")})
            foreach(var action in actions.Split(' ')) Assert.Contains(ApplicationOperations.Primary(page,action)!,verified);
        string[] prior=[
            "Microsoft.Authorization/roleAssignments/read",
            "Microsoft.Authorization/roleAssignments/write",
            "Microsoft.Authorization/roleAssignments/delete",
            "Microsoft.RecoveryServices/Vaults/write",
            "Microsoft.RecoveryServices/Vaults/read",
            "Microsoft.RecoveryServices/Vaults/delete",
            "Microsoft.Resources/subscriptions/read",
            "Microsoft.Resources/subscriptions/resourceGroups/read",
            "Microsoft.Resources/subscriptions/resourceGroups/write",
            "Microsoft.Resources/subscriptions/resourceGroups/delete",
            "Microsoft.Compute/availabilitySets/read",
            "Microsoft.Compute/availabilitySets/write",
            "Microsoft.Compute/availabilitySets/delete",
            "Microsoft.Compute/disks/read",
            "Microsoft.Compute/disks/write",
            "Microsoft.Compute/disks/delete",
            "Microsoft.Compute/virtualMachines/read",
            "Microsoft.Compute/virtualMachines/write",
            "Microsoft.Compute/virtualMachines/delete",
            "Microsoft.Compute/virtualMachines/start/action",
            "Microsoft.Compute/virtualMachines/powerOff/action",
            "Microsoft.Compute/virtualMachines/restart/action",
            "Microsoft.Compute/virtualMachines/deallocate/action",
            "Microsoft.Network/networkInterfaces/read",
            "Microsoft.Network/networkInterfaces/write",
            "Microsoft.Network/networkInterfaces/delete",
            "Microsoft.Network/networkSecurityGroups/read",
            "Microsoft.Network/networkSecurityGroups/write",
            "Microsoft.Network/networkSecurityGroups/delete",
            "Microsoft.Network/publicIPAddresses/read",
            "Microsoft.Network/publicIPAddresses/write",
            "Microsoft.Network/publicIPAddresses/delete",
            "Microsoft.Network/virtualNetworks/read",
            "Microsoft.Network/virtualNetworks/write",
            "Microsoft.Network/virtualNetworks/delete",
            "Microsoft.Storage/storageAccounts/delete",
            "Microsoft.Storage/storageAccounts/read",
            "Microsoft.Storage/storageAccounts/write",
            "Microsoft.Storage/storageAccounts/blobServices/containers/blobs/read",
            "Microsoft.Storage/storageAccounts/blobServices/containers/blobs/write",
            "Microsoft.Storage/storageAccounts/blobServices/containers/blobs/delete",
            "Microsoft.Insights/Metrics/Read",
            "Microsoft.Insights/Metrics/Write",
        ];
        Assert.Equal(43,prior.Length);
        Assert.All(prior,id=>Assert.Contains(id,verified));
    }
}
