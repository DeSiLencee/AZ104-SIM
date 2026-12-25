using AzureScope.Core.Identity;
using AzureScope.Infrastructure;
using AzureScope.Simulation.Identity;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AzureScope.Tests;

public sealed partial class GroupTests
{
    async Task ConvertGroup(DirectoryGroup group,string? rule,bool confirm=true) =>
        await groups.Change(group.Id,await Revision(),"Change membership type",[],new(){
            Name=group.Name,Description=group.Description,Membership=rule==null?"Assigned":"Dynamic User",
            Rule=rule,ConfirmConversion=confirm});

    [Fact]
    public async Task DiamondSurvivesRemovalAndIntermediateDeletionWithoutDuplicates()
    {
        var u=await users.Save(Person());
        var a=await Create(new(){Name="A",Members=[u.Id]});
        var b=await Create(new(){Name="B",Members=[a.Id]});
        var c=await Create(new(){Name="C",Members=[b.Id,u.Id]});
        var other=await Create(new(){Name="Other",Members=[u.Id]});
        var t=u.TenantId;
        Assert.True((await groups.SecurityGroupsFor(t,u.Id,false)).SetEquals([a.Id,c.Id,other.Id]));
        Assert.True((await groups.SecurityGroupsFor(t,a.Id,true)).SetEquals([b.Id,c.Id]));
        Assert.Equal(b.Id,Assert.Single(await groups.SecurityGroupsFor(t,a.Id,false)));
        Assert.True((await groups.SecurityGroupsFor(t,u.Id,true)).SetEquals([a.Id,b.Id,c.Id,other.Id]));
        foreach(var target in new[]{b,c})
            await Assert.ThrowsAsync<DirectoryError>(()=>Change(a,"Add members",target.Id));
        await Change(c,"Remove members",u.Id);
        Assert.Contains(c.Id,await groups.SecurityGroupsFor(t,u.Id,true));
        await Life(b,"Delete group");
        Assert.True((await groups.SecurityGroupsFor(t,u.Id,true)).SetEquals([a.Id,other.Id]));
        await Assert.ThrowsAsync<DirectoryError>(()=>Change(a,"Add members",c.Id));
        await Life(b,"Restore group");
        Assert.Contains(c.Id,await groups.SecurityGroupsFor(t,u.Id,true));
        await Change(b,"Remove members",a.Id);
        Assert.True((await groups.SecurityGroupsFor(t,u.Id,true)).SetEquals([a.Id,other.Id]));
        await Life(b,"Delete group");
        await Life(b,"Delete permanently");
        Assert.Empty((await groups.Read()).Members(c));
        Assert.Equal(PrincipalState.Missing,(await groups.Resolve(t,b.Id)).State);
    }

    [Theory]
    [InlineData("Security")]
    [InlineData("Microsoft 365")]
    public async Task ConversionReplacesManualMembersAndFreezesResult(string type)
    {
        var user=await users.Save(Person());
        var owner=await users.Save(new(){ExternalEmail="owner@example.com"},true);
        var g=await Create(new(){Name="Source",Type=type,Nickname="source",Members=[owner.Id],Owners=[owner.Id]});
        const string rule="user.department -eq \"IT\"";
        await Assert.ThrowsAsync<DirectoryError>(()=>ConvertGroup(g,rule,false));
        await Assert.ThrowsAsync<DirectoryError>(()=>ConvertGroup(g,"invalid"));
        Assert.Equal(owner.Id,Assert.Single((await groups.Read()).Members(g)));
        await ConvertGroup(g,rule);
        Assert.Equal(user.Id,Assert.Single((await groups.Read()).Members(g)));
        await ConvertGroup(g,null);
        await users.Save(Person("Sales"),id:user.Id,version:user.Version);
        using var reopened=Open();
        var fresh=new GroupService(new DirectoryStore(reopened),new GroupStore(reopened),clock);
        var view=await fresh.Read();
        var saved=view.Find(g.Id);
        Assert.False(saved.Dynamic);
        Assert.Equal(user.Id,Assert.Single(view.Members(saved)));
        Assert.Equal(owner.Id,Assert.Single(view.Owners(saved)));
        Assert.Equal(2,(await users.Events(g.Id)).Count(e=>e.Activity=="Change membership type"));
    }

    [Fact]
    public async Task ConversionRollbackPreservesOwnerNestedLinkAndRuleState()
    {
        var u=await users.Save(Person());
        var child=await Create(new(){Name="Child",Members=[u.Id]});
        var g=await Create(new(){Name="Parent",Owners=[u.Id],Members=[child.Id]});
        var version=await Revision();
        await db.Database.ExecuteSqlRawAsync("CREATE TRIGGER reject_conversion BEFORE INSERT ON DirectoryEvents BEGIN SELECT RAISE(ABORT,'test'); END");
        await Assert.ThrowsAsync<DirectoryError>(()=>ConvertGroup(g,"user.accountEnabled -eq false"));
        var view=await groups.Read();
        Assert.False(view.Find(g.Id).Dynamic);
        Assert.Equal(child.Id,Assert.Single(view.Members(g)));
        Assert.Equal(u.Id,Assert.Single(view.Owners(g)));
        Assert.Equal(version,await Revision());
    }

    [Fact]
    public async Task DynamicChildTracksLifecycleAndPausedSnapshotAcrossRestart()
    {
        var g=await Create(new(){Name="Dynamic",Membership="Dynamic User",Rule="user.department -eq \"IT\" -and user.accountEnabled -eq true"});
        var parent=await Create(new(){Name="Assigned",Members=[g.Id]});
        var u=await users.Save(Person());
        async Task Verify(bool match)
        {
            var view=await groups.Read();
            Assert.Equal(match,view.Members(g).Contains(u.Id));
            Assert.Equal(match,view.Members(parent,true).Contains(u.Id));
        }
        await Verify(true);
        await users.Save(Person("Finance"),id:u.Id,version:u.Version);
        await Verify(false);
        await users.Save(Person(),id:u.Id,version:u.Version);
        await Apply(u,"Disable account");
        await Verify(false);
        await Apply(u,"Enable account");
        await Verify(true);
        await Change(g,"Pause");
        await Apply(u,"Delete user");
        await Verify(false);
        using(var fresh=Open())
        {
            var view=await new GroupService(new DirectoryStore(fresh),new GroupStore(fresh),clock).Read();
            Assert.True(view.Find(g.Id).Paused);
            Assert.Empty(view.Members(g));
        }
        await Apply(u,"Restore user");
        await Verify(true);
        await Apply(u,"Delete user");
        await Apply(u,"Permanently delete");
        await Verify(false);
        await Change(g,"Resume");
        await Verify(false);
    }

    [Fact]
    public async Task PrincipalClassificationIsIndependentOfMembershipAndOwnership()
    {
        var u=await users.Save(Person());
        var t=u.TenantId;
        var m=await Create(new(){Name="Mail",Type="Microsoft 365",Nickname="mail",Members=[u.Id]});
        var other=await Create(new(){Name="Mail 2",Type=m.Type,Nickname="mail2"});
        await Assert.ThrowsAsync<DirectoryError>(()=>Change(m,"Add members",other.Id));
        var owner=await Create(new(){Name="Owned",Owners=[u.Id]});
        Assert.True((await groups.Resolve(t,owner.Id)).SupportedAssignmentTarget);
        Assert.False((await groups.Resolve(t,m.Id)).SupportedAssignmentTarget);
        Assert.Equal(m.Id,Assert.Single(await groups.GroupsForUser(u.Id)));
        Assert.Empty(await groups.SecurityGroupsFor(t,u.Id,true));
        Assert.Equal(PrincipalState.TenantMismatch,(await groups.Resolve(Guid.NewGuid(),u.Id)).State);
        await Assert.ThrowsAsync<DirectoryError>(()=>groups.SecurityGroupsFor(Guid.NewGuid(),u.Id,true));
        var forged=new DirectoryGroup{TenantId=Guid.NewGuid(),Id=owner.Id,Rule="user.accountEnabled -eq true"};
        Assert.Empty((await groups.Read()).Members(forged));
        await Apply(u,"Disable account");
        Assert.Equal(PrincipalState.Disabled,(await groups.Resolve(t,u.Id)).State);
        await Change(owner,"Add members",u.Id);
        var rename=Person();
        rename.LocalName="renamed";
        await users.Save(rename,id:u.Id,version:u.Version);
        await groups.Change(owner.Id,await Revision(),"Properties",[],new(){Name="Renamed"});
        Assert.Equal(owner.Id,Assert.Single(await groups.SecurityGroupsFor(t,u.Id,true)));
        await Life(owner,"Delete group");
        Assert.Empty((await groups.Read()).Owners(owner));
        Assert.False((await groups.Resolve(t,owner.Id)).SupportedAssignmentTarget);
        await Life(owner,"Restore group");
        Assert.Equal(u.Id,Assert.Single((await groups.Read()).Owners(owner)));
        await Apply(u,"Delete user");
        Assert.Equal(PrincipalState.Deleted,(await groups.Resolve(t,u.Id)).State);
        await Apply(u,"Permanently delete");
        Assert.Equal(PrincipalState.Missing,(await groups.Resolve(t,u.Id)).State);
    }

    [Fact]
    public async Task RuleMappingsListsAndComplexity()
    {
        var p=Person();
        p.Profile=new(){Department="IT",JobTitle="System Administrator",GivenName="Alex",Surname="Morgan",City="York",
            State="NY",PostalCode="10001",Email="alex@example.com",EmployeeId="123",CompanyName="Lab",Country="US",UsageLocation="US"};
        var u=await users.Save(p);
        foreach(var clause in new[]{"department -eq \"IT\"","jobTitle -startsWith \"System\"","displayName -contains \"Alex\"",
            "givenName -in [\"alex\",\"Sam\"]","surname -eq \"Morgan\"","city -eq \"York\"","state -eq \"NY\"","employeeId -eq \"123\"",
            "mail -eq \"alex@example.com\"","mailNickname -eq \"alex\"","postalCode -eq \"10001\"","companyName -notIn [\"HR\",\"other\"]",
            "country -eq \"US\"","usageLocation -eq \"us\""})
            Assert.True(new MembershipRule("(user."+clause+")").Matches(u),clause);
        Assert.True(new MembershipRule("(user.department -eq \"IT\") -or (user.department -eq \"Finance\")").Matches(u));
        var guest=await users.Save(new(){ExternalEmail="guest@example.com"},true);
        Assert.True(new MembershipRule("(user.userType -eq \"Guest\")").Matches(guest));
        Assert.True(new MembershipRule("user.city -eq null").Matches(guest));
        Assert.False(new MembershipRule("user.city -eq \"\"").Matches(guest));
        foreach(var bad in new[]{"user.city -in []","user.city -in [true]","user.city -in [\"x\",]","user.city -in [\"x\" \"y\"]",
            "user.accountEnabled -in [\"true\"]","user.City -eq null",new string('x',3073),
            string.Concat(Enumerable.Repeat("-not ",21))+"user.city -eq null",
            string.Join(" -or ",Enumerable.Repeat("user.city -eq null",70))})
            Assert.Throws<DirectoryError>(()=>new MembershipRule(bad));
    }
}
