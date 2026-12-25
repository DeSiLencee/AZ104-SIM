using AzureScope.Core.Management;
using AzureScope.Infrastructure;
using AzureScope.Simulation.Iam;
using AzureScope.Simulation.Management;
using AzureScope.Simulation.Networking;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Xunit;
using Roles = AzureScope.Simulation.Iam.Catalog;

namespace AzureScope.Tests;

public sealed partial class GroupTests
{
    IamService Iam => new(new ManagementStore(db),new NetworkStore(db),new ComputeStore(db),
        new DirectoryStore(db),new GroupStore(db),groups,new AssignmentStore(db),clock);
    static Guid Reader => Guid.Parse("acdd72a7-3385-48ef-bd42-f606fba81ae7");
    async Task<AssignmentScope> SubscriptionScope() => await Iam.Scope((await db.Subscriptions.SingleAsync()).Id);
    Task Grant(AssignmentScope scope, params Guid[] ids) => Iam.Assign(scope.Id,scope.ArmId,Reader,ids,null,false);

    [Fact]
    public void EmbeddedCatalogHasDistinctReadOnlyAzureDefinitions()
    {
        Assert.Equal(17, Roles.Roles.Select(r=>r.Id).Distinct().Count());
        Assert.Throws<NotSupportedException>(()=>((IList<RoleDefinition>)Roles.Roles).Clear());
        foreach(var r in Roles.Roles)
        {
            Assert.Equal("BuiltInRole",r.Definition.GetProperty("roleType").GetString());
            Assert.EndsWith(r.Id.ToString(),r.Definition.GetProperty("id").GetString());
            var permissions=r.Definition.GetProperty("permissions");
            Assert.True(permissions.GetArrayLength()>0);
            foreach(var block in permissions.EnumerateArray())
                foreach(var key in new[]{"actions","notActions","dataActions","notDataActions"})
                    Assert.True(block.GetProperty(key).GetArrayLength()>=0);
        }
        Assert.Equal("*/read",Roles.Roles.Single(r=>r.Id==Reader).Definition.GetProperty("permissions")[0].GetProperty("actions")[0].GetString());
    }

    [Fact]
    public async Task DirectGrantsAreAtomicVersionedAndLogged()
    {
        var s=await SubscriptionScope();
        var user=await users.Save(Person());
        var guest=await users.Save(new(){ExternalEmail="external@example.com"},true);
        var group=await Create(new(){Name="Dynamic",Membership="Dynamic User",Rule="user.accountEnabled -eq true"});
        var team=await Create(new(){Name="Team",Type="Microsoft 365",Nickname="team"});
        await Apply(user,"Disable account");
        foreach(var id in new[]{team.Id,Guid.NewGuid()})
            await Assert.ThrowsAsync<IamError>(()=>Grant(s,user.Id,id));
        Assert.Empty(await Iam.Direct(s));
        Assert.False((await groups.Resolve(Guid.NewGuid(),user.Id)).SupportedAssignmentTarget);
        await Assert.ThrowsAsync<IamError>(()=>Iam.Scope(Guid.NewGuid()));
        await Assert.ThrowsAsync<IamError>(()=>Iam.Assign(s.Id,s.ArmId,Guid.NewGuid(),[user.Id],null,false));
        var owner=Roles.Roles.Single(r=>r.Name=="Owner").Id;
        await Assert.ThrowsAsync<IamError>(()=>Iam.Assign(s.Id,s.ArmId,owner,[user.Id],null,false));
        await Grant(s,user.Id,guest.Id,group.Id);
        await Assert.ThrowsAsync<IamError>(()=>Grant(s,user.Id));
        await Iam.Assign(s.Id,s.ArmId.ToUpperInvariant(),owner,[user.Id],"local",true);
        var rows=await Iam.Direct(s);
        Assert.Equal(4,rows.Count);
        var first=rows.First();
        await Assert.ThrowsAsync<IamError>(()=>Iam.Remove(s.Id,s.ArmId,new Dictionary<Guid,Guid>{{first.Id,Guid.NewGuid()}}));
        await Iam.Remove(s.Id,s.ArmId,new Dictionary<Guid,Guid>{{first.Id,first.Version}});
        Assert.Equal(3,(await Iam.Direct(s)).Count);
        Assert.Equal(4,await db.ManagementEvents.CountAsync(e=>e.Operation==IamService.Write));
        Assert.Equal(first.ResourceId,(await db.ManagementEvents.SingleAsync(e=>e.Operation==IamService.Delete)).ResourceId);
        await db.Database.ExecuteSqlRawAsync("CREATE TRIGGER reject_event BEFORE INSERT ON ManagementEvents BEGIN SELECT RAISE(ABORT,'test'); END");
        await Assert.ThrowsAsync<IamError>(()=>Iam.Assign(s.Id,s.ArmId,first.RoleId,[first.PrincipalId],null,true));
        Assert.Equal(3,(await Iam.Direct(s)).Count);
    }

    [Fact]
    public async Task IdentityChangesResolveOnlyByOriginalObjectId()
    {
        var s=await SubscriptionScope();
        var u=await users.Save(Person());
        var g=await Create(new(){Name="Original"});
        await Grant(s,u.Id,g.Id);
        await groups.Change(g.Id,await Revision(),"Properties",[],new(){Name="New"});
        var edit=Person();
        edit.LocalName="edited";
        await users.Save(edit,id:u.Id,version:u.Version);
        Assert.Contains("edited@",(await Iam.Candidates())[u.Id].Detail);
        Assert.Equal("New",(await Iam.Candidates())[g.Id].Name);
        await Apply(u,"Delete user");
        await Life(g,"Delete group");
        Assert.Empty(await Iam.Candidates());
        await Apply(u,"Restore user");
        await Life(g,"Restore group");
        Assert.Equal(2,(await Iam.Candidates()).Count);
        await Apply(u,"Delete user");
        await Apply(u,"Permanently delete");
        var replacement=await users.Save(edit);
        var rows=await Iam.Direct(s);
        Assert.Equal(2,rows.Count);
        Assert.DoesNotContain(rows,r=>r.PrincipalId==replacement.Id);
        Assert.Contains(rows,r=>r.PrincipalId==u.Id);
    }

    [Fact]
    public async Task SimilarScopesAndRecreatedResourcesStayIndependent()
    {
        var s=await SubscriptionScope();
        var u=await users.Save(Person());
        var store=new ManagementStore(db);
        async Task<AssignmentScope> Make(string name)=>await Iam.Scope((await new ResourceGroups(store).Create(new(s.Id,name,"eastus",[]))).GroupId!.Value);
        var a=await Make("lab");
        var b=await Make("lab2");
        var net=new Networks(new NetworkStore(db),store,new ComputeStore(db));
        var v=await net.Create(new(true,s.Id,a.Id,"vnet","eastus","10.0.0.0/16",[new("web","10.0.1.0/24")],[]));
        foreach(var target in new[]{s,a,b,await Iam.Scope(v.Id)}) await Grant(target,u.Id);
        await Assert.ThrowsAsync<IamError>(()=>Iam.Assign(a.Id,b.ArmId,Reader,[u.Id],null,false));
        var row=Assert.Single(await Iam.Direct(a));
        await Assert.ThrowsAsync<IamError>(()=>Iam.Remove(b.Id,b.ArmId,new Dictionary<Guid,Guid>{{row.Id,row.Version}}));
        await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM Networks WHERE Id={v.Id}");
        Assert.Equal(3,await db.Set<RoleAssignment>().CountAsync());
        await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM ResourceGroups WHERE Id={a.Id}");
        Assert.Single(await Iam.Direct(b));
        Assert.Single(await Iam.Direct(s));
        Assert.Empty(await Iam.Direct(await Make("lab")));
    }

    [Fact]
    public async Task DirectoryDataSurvivesIamMigration()
    {
        var u=await users.Save(Person());
        var g=await Create(new(){Name="Keep",Members=[u.Id]});
        await db.GetService<IMigrator>().MigrateAsync("20261222000300_DirectoryGroups");
        await using var upgraded=Open();
        DatabaseInitializer.Initialize(upgraded);
        Assert.Empty(await upgraded.Set<RoleAssignment>().ToListAsync());
        Assert.Equal(g.Id,Assert.Single(await new AzureScope.Simulation.Identity.GroupService(
            new DirectoryStore(upgraded),new GroupStore(upgraded),clock).GroupsForUser(u.Id)));
    }
}
