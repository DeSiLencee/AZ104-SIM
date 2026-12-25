using AzureScope.Core.Compute;
using AzureScope.Core.Identity;
using AzureScope.Core.Management;
using AzureScope.Infrastructure;
using AzureScope.Simulation.Compute;
using AzureScope.Simulation.Identity;
using AzureScope.Simulation.Iam;
using Microsoft.EntityFrameworkCore;
using Xunit;
using Outcome = AzureScope.Simulation.Iam.Outcome;

namespace AzureScope.Tests;

public sealed partial class GroupTests
{
    private sealed record ActiveIdentity(TrainingIdentity Current) : ICurrentIdentityContext;
    private TrainingIdentityService Accounts => new(new DirectoryStore(db));
    private RequirementResolver Planner => new(Iam, new ComputeStore(db), new NetworkStore(db), groups);
    private async Task<AuthorizationDecisionService> DecideFor(Guid user)
        => new(new ActiveIdentity(await Accounts.Resolve(IdentityMode.Preview, user)), Accounts, Planner, Iam);

    [Fact]
    public async Task IdentityEligibilityAndLifecycleFollowObjectId()
    {
        var person = await users.Save(Person());
        var team = await Create(new(){Name="Group", Owners=[person.Id]});
        var visitor = await users.Save(new(){ExternalEmail="guest@example.com"}, true);
        Assert.Equal(IdentityMode.TrainingOperator, (await Accounts.Resolve(IdentityMode.TrainingOperator, null)).Mode);
        Assert.Equal(IdentityMode.Preview,(await Accounts.Resolve(IdentityMode.Preview,person.Id)).Mode);
        Assert.Equal(AccountState.InvitationPending,(await Accounts.Resolve(IdentityMode.Preview,visitor.Id)).State);
        await Apply(visitor,"Simulate redemption");
        Assert.Equal(IdentityMode.Preview,(await Accounts.Resolve(IdentityMode.Preview,visitor.Id)).Mode);
        foreach(var id in new[]{team.Id,Guid.NewGuid()})
            Assert.Equal(AccountState.Missing,(await Accounts.Resolve(IdentityMode.Preview,id)).State);
        var other = new TrainingTenant{Name="External"};
        db.Add(other);
        db.Add(new TenantProfile{Id=other.Id});
        var external = new DirectoryUser{TenantId=other.Id,Enabled=true,DisplayName="Other",Upn="other@example.com",Nickname="other"};
        db.Add(external);
        await db.SaveChangesAsync();
        Assert.Equal(AccountState.Missing,(await Accounts.Resolve(IdentityMode.Preview,external.Id)).State);
        var input = Person();
        input.DisplayName = "Renamed";
        input.LocalName = "another";
        await users.Save(input,id:person.Id,version:person.Version);
        var renamed = (await Accounts.Resolve(IdentityMode.Preview,person.Id)).User!;
        Assert.Equal(person.Id, renamed.Id);
        Assert.Equal("Renamed", renamed.DisplayName);
        Assert.StartsWith("another@", renamed.Upn);
        await Apply(person,"Disable account");
        Assert.Equal(AccountState.Disabled,(await Accounts.Resolve(IdentityMode.Preview,person.Id)).State);
        await Apply(person,"Enable account");
        await Apply(person,"Delete user");
        Assert.Equal(AccountState.Deleted,(await Accounts.Resolve(IdentityMode.Preview,person.Id)).State);
        await Apply(person,"Restore user");
        Assert.Equal(IdentityMode.Preview,(await Accounts.Resolve(IdentityMode.Preview,person.Id)).Mode);
        await Apply(person,"Delete user");
        await Apply(person,"Permanently delete");
        var replacement = await users.Save(input);
        Assert.NotEqual(person.Id,replacement.Id);
        Assert.Equal(AccountState.Missing,(await Accounts.Resolve(IdentityMode.Preview,person.Id)).State);
    }

    [Fact]
    public async Task LinkedResourcesKeepTheirOwnScopes()
    {
        var subscription=await SubscriptionScope();
        var prod=await NewGroup(subscription,"RG-Prod");
        var dev=await NewGroup(subscription,"RG-Production");
        var first=await NewNet(prod,"net");
        var second=await Iam.Scope((await new AzureScope.Simulation.Networking.Networks(new NetworkStore(db),
            new ManagementStore(db),new ComputeStore(db)).Create(new(true,subscription.Id,dev.Id,"net","eastus",
            "10.9.0.0/16",[new("web","10.9.1.0/24")],[]))).Id);
        var user=await users.Save(Person());
        var team=await Create(new(){Name="Network team",Members=[user.Id]});
        var decision=await DecideFor(user.Id);
        var request=new OperationRequest(Workflow.PeerNetworks,first.Id,Related:second.Id,
            Name:"local",ReverseName:"remote",Reciprocal:true);
        var zero=await decision.Decide(request);
        Assert.Equal(Outcome.NotGranted,zero.Entitlement);
        Assert.Equal(4,zero.Results.Count);
        Assert.Equal(2,zero.Results.Count(r=>r.Group.Alternatives.Single().Target.Scope.ArmId.Contains("/virtualNetworkPeerings/")));
        await AddRole(first,"Network Contributor",user.Id);
        var one=await decision.Decide(request);
        Assert.Equal(Outcome.NotGranted,one.Entitlement);
        Assert.Equal(2,one.Results.Count(r=>r.Alternatives.Single().Result==Outcome.Granted));
        await AddRole(second,"Network Contributor",team.Id);
        var both=await decision.Decide(request);
        Assert.Equal(Outcome.Granted,both.Entitlement);
        Assert.Equal(ExecutionStatus.PreviewOnly,both.Execution);
        Assert.Equal(Outcome.Indeterminate,(await decision.Decide(request,true)).Entitlement);
        await Change(team,"Remove members",user.Id);
        Assert.Equal(Outcome.NotGranted,(await decision.Decide(request)).Entitlement);
        await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM Networks WHERE Id={second.Id}");
        Assert.Equal(Outcome.InvalidRequest,(await decision.Decide(request)).Entitlement);
    }

    [Fact]
    public async Task ProposedTargetsUseParentEntitlementsWithoutSiblingLeakage()
    {
        var subscription=await SubscriptionScope();
        var group=await NewGroup(subscription,"Production");
        var sibling=await NewNet(group,"actual");
        var user=await users.Save(Person());
        var decision=await DecideFor(user.Id);
        var subnet=(await new NetworkStore(db).Load()).Single().Subnets.Single();
        var config=new ComputeInput{Subscription=subscription.Id,Group=group.Id,Name="VM-Test",Subnet=subnet.Id};
        var create=new OperationRequest(Workflow.CreateVm,group.Id,Vm:config);
        await AddRole(sibling,"Contributor",user.Id);
        var individual=await decision.Decide(create);
        Assert.Equal(Outcome.NotGranted,individual.Entitlement);
        Assert.Contains(individual.Results,r=>r.Group.Alternatives.Any(a=>a.Target.Scope.ArmId.EndsWith("/VM-Test")) &&
            r.Alternatives.All(a=>a.Result==Outcome.NotGranted));
        await AddRole(group,"Contributor",user.Id);
        var inherited=await decision.Decide(create);
        Assert.All(inherited.Results,r=>Assert.Equal(Outcome.Granted,r.Alternatives.Single().Result));
        Assert.Equal(Outcome.Indeterminate,inherited.Entitlement);
        Assert.NotEmpty(inherited.Plan.Unresolved);
        Assert.Equal(Outcome.Granted,(await decision.Decide(new(Workflow.DeleteGroup,group.Id))).Entitlement);
        config.CreateVnet=true;
        config.NewPublic=true;
        config.NetworkName="proposed-net";
        var inline=await decision.Decide(create);
        Assert.Contains(inline.Results,r=>r.Group.Alternatives.Any(a=>a.Operation=="Microsoft.Network/publicIPAddresses/write"));
        config.Name="../VM";
        Assert.Equal(Outcome.InvalidRequest,(await decision.Decide(create)).Entitlement);
        await Apply(user,"Disable account");
        Assert.Equal(ExecutionStatus.IdentityUnavailable,(await decision.Decide(create)).Execution);
    }

    [Fact]
    public async Task AuthorizationPlansProtectDefinitionScopeAndResourceIdentity()
    {
        var subscription=await SubscriptionScope();
        var prod=await NewGroup(subscription,"Production");
        var dev=await NewGroup(subscription,"Development");
        var vnet=await NewNet(prod,"network");
        var user=await users.Save(Person());
        var authorization=await DecideFor(user.Id);
        var role=await Save(prod,Draft(prod,"Custom helpdesk","Microsoft.Compute/virtualMachines/read"));
        await AddRole(prod,"User Access Administrator",user.Id);
        Assert.Equal(Outcome.Granted,(await authorization.Decide(new(Workflow.AssignRole,prod.Id,Role:role.Id,Principal:user.Id))).Entitlement);
        Assert.Equal(Outcome.InvalidRequest,(await authorization.Decide(new(Workflow.AssignRole,dev.Id,Role:role.Id,Principal:user.Id))).Entitlement);
        var updated=Draft(dev,"Moved","*/read").Properties;
        var plan=await authorization.Decide(new(Workflow.SaveRole,subscription.Id,Role:role.Id,Definition:updated));
        Assert.Equal(2,plan.Results.Count);
        Assert.Equal(Outcome.NotGranted,plan.Entitlement);
        Assert.Equal(Outcome.Indeterminate,(await authorization.Decide(new(Workflow.Atomic,prod.Id,"Microsoft.Unknown/type/read"))).Entitlement);
        Assert.Equal(Outcome.InvalidRequest,(await authorization.Decide(new(Workflow.Atomic,Guid.NewGuid(),Auth+"read"))).Entitlement);
        var rejected=await Planner.Resolve(Guid.NewGuid(),new(Workflow.DeleteGroup,prod.Id));
        Assert.NotNull(rejected.Invalid);
        Assert.NotNull((await Planner.Resolve(subscription.Subscription.TenantId,new(Workflow.ResizeVm,vnet.Id))).Invalid);
    }

    [Fact]
    public async Task DiskNsgResizeAndDeletionPlansExposeKnownAndUnknownRequirements()
    {
        var sub=await SubscriptionScope();
        var group=await NewGroup(sub,"Lab");
        var network=await NewNet(group,"mainnet");
        var store=new NetworkStore(db);
        var subnet=(await store.Load()).Single().Subnets.Single();
        var networkService=new AzureScope.Simulation.Networking.Networks(store,new ManagementStore(db),new ComputeStore(db));
        var security=await networkService.Create(new(false,sub.Id,group.Id,"test-nsg","eastus","",[],[]));
        var compute=new ComputeService(new ComputeStore(db),store,new ManagementStore(db));
        var configuration=new ComputeInput{Subscription=sub.Id,Group=group.Id,Name="VM-Test",Subnet=subnet.Id,DeleteOs=true};
        var vm=await compute.Create("virtual-machines",configuration);
        var assets=await new ComputeStore(db).Load();
        var nic=assets.OfType<Nic>().Single();
        var disk=await compute.Create("disks",new(){Subscription=sub.Id,Group=group.Id,Name="data"});
        var user=await users.Save(Person());
        var decision=await DecideFor(user.Id);
        await AddRole(await Iam.Scope(vm.Id),"Contributor",user.Id);
        Assert.Equal(Outcome.Granted,(await decision.Decide(new(Workflow.ResizeVm,vm.Id))).Entitlement);
        var link=await decision.Decide(new(Workflow.AssociateNsg,nic.Id,Related:security.Id));
        Assert.All(link.Results,row=>Assert.Equal(Outcome.NotGranted,row.Alternatives.Single().Result));
        Assert.Contains(link.Results,r=>r.Group.Alternatives.Any(x=>x.Operation.EndsWith("/join/action") && x.Target.Scope.Id==security.Id));
        await AddRole(await Iam.Scope(nic.Id),"Network Contributor",user.Id);
        await AddRole(await Iam.Scope(security.Id),"Network Contributor",user.Id);
        Assert.Equal(Outcome.Granted,(await decision.Decide(new(Workflow.AssociateNsg,nic.Id,Related:security.Id))).Entitlement);
        var subnetJoin=await decision.Decide(new(Workflow.AssociateNsg,network.Id,Related:security.Id,Child:subnet.Id));
        Assert.Equal(Outcome.NotGranted,subnetJoin.Entitlement);
        Assert.Contains(subnetJoin.Results,r=>r.Group.Alternatives.Any(x=>x.Target.Scope.ArmId.Contains("/subnets/")));
        Assert.Equal(Outcome.NotGranted,(await decision.Decide(new(Workflow.AttachDisk,vm.Id,Related:disk.Id))).Entitlement);
        await Grant(await Iam.Scope(disk.Id),user.Id);
        Assert.Equal(Outcome.Indeterminate,(await decision.Decide(new(Workflow.AttachDisk,vm.Id,Related:disk.Id))).Entitlement);
        Assert.Equal(Outcome.InvalidRequest,(await decision.Decide(new(Workflow.DetachDisk,vm.Id,Related:disk.Id))).Entitlement);
        var delete=await decision.Decide(new(Workflow.DeleteVm,vm.Id));
        Assert.Equal(Outcome.NotGranted,delete.Entitlement);
        Assert.Contains(delete.Results,r=>r.Group.Alternatives.Any(x=>x.Operation=="Microsoft.Compute/disks/delete"));
        Assert.DoesNotContain(delete.Results,r=>r.Group.Alternatives.Any(x=>x.Operation=="Microsoft.Network/networkInterfaces/delete"));
        Assert.NotEmpty(delete.Plan.Unresolved);
    }

    [Fact]
    public async Task VisibilitySnapshotDoesNotConflateParentListingWithDescendantReads()
    {
        var s=await SubscriptionScope();
        var group=await NewGroup(s,"Scope");
        var net=await NewNet(group,"Target");
        var person=await users.Save(Person());
        await Grant(net,person.Id);
        var identity=new ActiveIdentity(await Accounts.Resolve(IdentityMode.Preview,person.Id));
        var snapshot=await new ResourceVisibilityPlanner(identity,Accounts,Iam).Inspect();
        Assert.Equal(3,snapshot.Candidates.Count);
        Assert.Equal(Outcome.Granted,snapshot.Candidates.Single(x=>x.Scope.Id==net.Id).Decision.Result);
        Assert.All(snapshot.Candidates.Where(x=>x.Scope.Id!=net.Id),x=>Assert.Equal(Outcome.NotGranted,x.Decision.Result));
    }

    private sealed class DuringPlan(IAuthorizationRequirementResolver inner, Func<Task> callback)
        : IAuthorizationRequirementResolver
    {
        public async Task<AuthorizationPlan> Resolve(Guid tenant, OperationRequest request)
        {
            var plan = await inner.Resolve(tenant, request);
            await callback();
            return plan;
        }
    }

    [Fact]
    public async Task ConcurrentMembershipRevocationDoesNotMixReadSnapshots()
    {
        await db.Database.ExecuteSqlRawAsync("PRAGMA journal_mode=WAL");
        var subscription = await SubscriptionScope();
        var group = await NewGroup(subscription, "Independent");
        var user = await users.Save(Person());
        var team = await Create(new(){Name="Writers", Members=[user.Id]});
        await AddRole(group, "Contributor", team.Id);
        await using var writer = Open();
        var writerDirectory = new DirectoryStore(writer);
        var writerGroups = new GroupService(writerDirectory, new GroupStore(writer), clock);
        var planned = new DuringPlan(Planner, async () =>
        {
            var tenant = await writerDirectory.Tenant();
            await writerGroups.Change(team.Id, tenant.Version, "Remove members", [user.Id], new());
        });
        var current = new ActiveIdentity(await Accounts.Resolve(IdentityMode.Preview, user.Id));
        var service = new AuthorizationDecisionService(current, Accounts, planned, Iam);
        var request = new OperationRequest(Workflow.Atomic, group.Id, "Microsoft.Resources/subscriptions/resourceGroups/write");
        var before = await service.Decide(request);
        Assert.Equal(Outcome.Granted, before.Entitlement);
        Assert.Equal(ExecutionStatus.PreviewOnly, before.Execution);
        var after = await (await DecideFor(user.Id)).Decide(request);
        Assert.Equal(Outcome.NotGranted, after.Entitlement);
    }

    [Fact]
    public async Task CrossSubscriptionRoleExpansionRequiresOldAndNewGrants()
    {
        var primary = await SubscriptionScope();
        await new ManagementStore(db).EnsureTrainingSubscription(true);
        var secondary = await Iam.Scope((await new ManagementStore(db).Subscriptions()).Single(s => s.Id != primary.Id).Id);
        var external = await NewGroup(secondary, "Secondary");
        var user = await users.Save(Person());
        var team = await Create(new(){Name="Secondary access", Members=[user.Id]});
        var draft = Draft(primary, "Multi subscription", "*/read");
        var role = await Save(primary, draft);
        var updated = draft.Properties with {AssignableScopes = [external.ArmId]};
        var authorization = await DecideFor(user.Id);
        var request = new OperationRequest(Workflow.SaveRole, primary.Id, Role: role.Id, Definition: updated);
        await AddRole(primary, "User Access Administrator", user.Id);
        Assert.Equal(Outcome.NotGranted, (await authorization.Decide(request)).Entitlement);
        await AddRole(external, "User Access Administrator", team.Id);
        Assert.Equal(Outcome.Granted, (await authorization.Decide(request)).Entitlement);
        await Change(team, "Remove members", user.Id);
        Assert.Equal(Outcome.NotGranted, (await authorization.Decide(request)).Entitlement);
        await AssignCustom(primary, role, user.Id);
        Assert.Equal(Outcome.InvalidRequest, (await authorization.Decide(request)).Entitlement);
    }

    [Fact]
    public async Task ExplicitDeploymentAndGeneratedDiskAreDistinctRequirements()
    {
        var sub = await SubscriptionScope();
        var target = await NewGroup(sub, "VM");
        var linked = await NewGroup(sub, "Network");
        var network = await NewNet(linked, "linkednet");
        var subnet = (await new NetworkStore(db).Load()).Single().Subnets.Single();
        var user = await users.Save(Person());
        var team = await Create(new(){Name="Network operators", Members=[user.Id]});
        var operations = await Save(target, Draft(target, "VM and NIC write only", Vm+"write",
            "Microsoft.Network/networkInterfaces/write"));
        await AssignCustom(target, operations, user.Id);
        var authorization = await DecideFor(user.Id);
        var config = new ComputeInput{Subscription=sub.Id, Group=target.Id, Name="VM-Plan", Subnet=subnet.Id};
        var request = new OperationRequest(Workflow.CreateVm, target.Id, Vm:config);
        var computeOnly = await authorization.Decide(request);
        Assert.Equal(Outcome.NotGranted, computeOnly.Entitlement);
        Assert.Contains(computeOnly.Results, r => r.Alternatives.Single().Result == Outcome.NotGranted &&
            r.Group.Alternatives.Single().Target.Anchor == network.Id);
        await AddRole(network, "Network Contributor", team.Id);
        var wizard = await authorization.Decide(request);
        Assert.All(wizard.Results, r => Assert.Equal(Outcome.Granted,r.Alternatives.Single().Result));
        Assert.Equal(Outcome.Indeterminate, wizard.Entitlement);
        Assert.DoesNotContain(wizard.Results, r => r.Group.Alternatives.Any(x => x.Operation.Contains("disks/write")));
        var explicitArm = await authorization.Decide(request with {ExplicitArmTemplate=true});
        Assert.Equal(Outcome.NotGranted,explicitArm.Entitlement);
        Assert.Contains(explicitArm.Results, r => r.Alternatives.Single().Result == Outcome.NotGranted &&
            r.Group.Alternatives.Single().Operation == "Microsoft.Resources/deployments/write");
        Assert.Empty(await new ComputeStore(db).Load());
    }

    [Fact]
    public async Task RetainedVmDependenciesAreNotIndependentDeletes()
    {
        var sub = await SubscriptionScope();
        var group = await NewGroup(sub, "Retention");
        await NewNet(group, "retention-net");
        var networks = new NetworkStore(db);
        var subnet = (await networks.Load()).Single().Subnets.Single();
        var store = new ComputeStore(db);
        var vm = await new ComputeService(store, networks, new ManagementStore(db)).Create("virtual-machines",
            new(){Subscription=sub.Id, Group=group.Id, Name="VM-Keep", Subnet=subnet.Id,
                NewPublic=true, Data="New", DiskName="data-keep", DeleteData=false, DeleteOs=false, DeleteNic=false});
        var user = await users.Save(Person());
        var vmScope = await Iam.Scope(vm.Id);
        await AddRole(vmScope, "Contributor", user.Id);
        var service = await DecideFor(user.Id);
        var request = new OperationRequest(Workflow.DeleteVm, vm.Id);
        var retain = await service.Decide(request);
        Assert.Equal(Outcome.Indeterminate, retain.Entitlement);
        Assert.Equal(Vm+"delete", Assert.Single(Assert.Single(retain.Results).Group.Alternatives).Operation);
        var detached = (await store.Load()).OfType<ManagedDisk>().Single(d => d.Name == "data-keep");
        var detach = await service.Decide(new(Workflow.DetachDisk,vm.Id,Related:detached.Id));
        Assert.Single(detach.Results);
        Assert.Equal(Outcome.Indeterminate, detach.Entitlement);
        Assert.DoesNotContain(detach.Results, r => r.Group.Alternatives.Any(x => x.Operation.EndsWith("/delete")));
        var resources = await store.Load();
        foreach (var item in resources.Where(r => r.Id != vm.Id)) item.DeleteWithVm = true;
        await db.SaveChangesAsync();
        var delete = await service.Decide(request);
        Assert.Equal(Outcome.NotGranted, delete.Entitlement);
        Assert.Equal(5, delete.Results.Count);
        Assert.Contains(delete.Results, r => r.Group.Alternatives.Any(a => a.Operation == "Microsoft.Network/publicIPAddresses/delete"));
        Assert.Equal(resources.Count, (await store.Load()).Count);
    }
}
