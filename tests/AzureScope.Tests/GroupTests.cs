using AzureScope.Core.Identity;
using AzureScope.Core.Management;
using AzureScope.Infrastructure;
using AzureScope.Simulation.Identity;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AzureScope.Tests;

public sealed partial class GroupTests : IDisposable
{
    sealed class Clock : TimeProvider
    {
        public int Days;
        public override DateTimeOffset GetUtcNow() => DateTimeOffset.UnixEpoch.AddDays(Days);
    }
    readonly Clock clock=new();
    readonly DirectoryInfo root=Directory.CreateTempSubdirectory("group-tests-");
    readonly AppDbContext db;
    readonly DirectoryService users;
    readonly GroupService groups;
    string databaseFile = "test.db";
    AppDbContext Open(string? file = null) => new(new DbContextOptionsBuilder<AppDbContext>()
        .UseSqlite($"Data Source={root.FullName}/{file ?? databaseFile};Pooling=False;Foreign Keys=True").Options);
    public GroupTests()
    {
        db=Open();
        DatabaseInitializer.Initialize(db);
        users=new(new DirectoryStore(db),clock);
        groups=new(new DirectoryStore(db),new GroupStore(db),clock);
    }
    public void Dispose(){db.Dispose();root.Delete(true);}
    async Task<Guid> Revision() => (await users.Tenant()).Version;
    async Task<DirectoryGroup> Create(GroupInput input) => await groups.Create(input,await Revision());
    async Task Change(DirectoryGroup g,string op,params Guid[] ids) => await groups.Change(g.Id,await Revision(),op,ids,new());
    async Task Life(DirectoryGroup g,string op) => await groups.Lifecycle(op,[g.Id],await Revision());
    Task Apply(DirectoryUser u,string op) => users.Apply(op,new Dictionary<Guid,Guid>{{u.Id,u.Version}});
    static UserInput Person(string department="IT") => new(){DisplayName="Alex",LocalName="alex",Domain="azurescopelab.onmicrosoft.com",Profile=new(){Department=department}};

    [Fact]
    public async Task AssignedOwnersNestingAndCycleChecks()
    {
        var u=await users.Save(Person());
        var guest=await users.Save(new(){ExternalEmail="consultant@example.com"},true);
        var g=await Create(new(){Name="A",Members=[u.Id],Owners=[guest.Id]});
        var b=await Create(new(){Name="B",Members=[g.Id]});
        var c=await Create(new(){Name="C"});
        await Change(c,"Add members",b.Id);
        Assert.Equal(3,(await groups.GroupsForUser(u.Id)).Count);
        Assert.Single(await groups.GroupsForUser(u.Id,false));
        Assert.Empty(await groups.GroupsForUser(guest.Id));
        foreach(var invalid in new[]{u.Id,g.Id,c.Id,Guid.NewGuid()})
            await Assert.ThrowsAsync<DirectoryError>(()=>Change(g,"Add members",invalid));
        await Change(g,"Add owners",u.Id);
        await Change(g,"Remove owners",guest.Id);
        await Change(c,"Remove members",b.Id);
        db.ChangeTracker.Clear();
        var view=await groups.Read();
        Assert.Equal(u.Id,Assert.Single(view.Owners(view.Find(g.Id))));
        Assert.Equal(2,(await groups.GroupsForUser(u.Id)).Count);
        var log=await users.Events(g.Id);
        Assert.All(log,e=>Assert.Equal("GroupManagement",e.Category));
        Assert.Contains(log,e=>e.Activity=="Remove owner");
        Assert.Contains(log,e=>e.Activity=="Add member" && e.CorrelationId==log.Single(x=>x.Activity=="Create group").CorrelationId);
    }

    [Fact]
    public async Task GroupValidationTypesAndStableRename()
    {
        foreach(var input in new GroupInput[]{new(),new(){Name="a",Membership="Dynamic Device"},new(){Name="a",Type="Distribution"},
            new(){Name="a",Type="Microsoft 365",Nickname="bad alias"},new(){Name="a",Membership="Dynamic User",Rule="bad"}})
            await Assert.ThrowsAsync<DirectoryError>(()=>Create(input));
        var security=await Create(new(){Name="same"});
        var m=await Create(new(){Name="same",Type="Microsoft 365",Nickname="sample"});
        await Assert.ThrowsAsync<DirectoryError>(()=>Change(security,"Add members",m.Id));
        await Assert.ThrowsAsync<DirectoryError>(()=>Change(m,"Add members",security.Id));
        await Assert.ThrowsAsync<DirectoryError>(()=>Change(m,"Add owners",security.Id));
        await Assert.ThrowsAsync<DirectoryError>(()=>Create(new(){Name="other",Type=m.Type,Nickname="SAMPLE"}));
        var stale=await Revision();
        await groups.Change(m.Id,stale,"Properties",[],new(){Name="renamed"});
        await Assert.ThrowsAsync<DirectoryError>(()=>groups.Change(m.Id,stale,"Properties",[],new(){Name="lost"}));
        db.ChangeTracker.Clear();
        Assert.Equal("renamed",(await groups.Read()).Find(m.Id).Name);
    }

    [Fact]
    public async Task RulePrecedenceTypesAndBounds()
    {
        var u=await users.Save(Person());
        bool Match(string rule)=>new MembershipRule(rule).Matches(u);
        Assert.True(Match("user.department -eq \"it\" -or user.country -ne null -and user.accountEnabled -eq false"));
        Assert.False(Match("(user.department -eq \"IT\" -or user.country -ne null) -and user.accountEnabled -eq false"));
        Assert.True(Match("-not (user.jobTitle -ne null) -and user.displayName -startsWith \"AL\" -and user.userPrincipalName -endsWith \".com\""));
        Assert.True(Match("user.userType -contains \"emb\" -and user.department -notContains \"HR\""));
        foreach(var bad in new[]{"user.accountEnabled -eq \"true\"","user.name -eq null","user.jobTitle -contains null",
            "user.department -match \"IT\"","user.department -eq IT","(user.country -eq null","user.country -eq null garbage",new string('(',500)})
            Assert.Throws<DirectoryError>(()=>new MembershipRule(bad));
    }

    [Fact]
    public async Task DynamicProfilesPauseResumeAndUserLifecycle()
    {
        var group=await Create(new(){Name="Dynamic",Type="Microsoft 365",Nickname="dynamic",Membership="Dynamic User",
            Rule="user.department -eq \"IT\" -and user.accountEnabled -eq true"});
        var u=await users.Save(Person());
        var assigned=await Create(new(){Name="Assigned",Members=[u.Id]});
        Assert.Equal(2,(await groups.GroupsForUser(u.Id)).Count);
        await Assert.ThrowsAsync<DirectoryError>(()=>Change(group,"Add members",u.Id));
        await Assert.ThrowsAsync<DirectoryError>(()=>Change(group,"Remove members",u.Id));
        await Change(group,"Pause");
        await users.Save(Person("HR"),id:u.Id,version:u.Version);
        Assert.Equal(2,(await groups.GroupsForUser(u.Id)).Count);
        await Change(group,"Resume");
        Assert.Single(await groups.GroupsForUser(u.Id));
        await groups.Change(group.Id,await Revision(),"Rule",[],new(){Rule="user.accountEnabled -eq true"});
        Assert.Equal(2,(await groups.GroupsForUser(u.Id)).Count);
        await Apply(u,"Disable account");
        Assert.Equal(assigned.Id,Assert.Single(await groups.GroupsForUser(u.Id)));
        await Apply(u,"Delete user");
        Assert.Empty((await groups.Read()).Members(assigned));
        await Apply(u,"Restore user");
        Assert.Single(await groups.GroupsForUser(u.Id));
        await Apply(u,"Delete user");
        await Apply(u,"Permanently delete");
        Assert.Empty(await db.Set<GroupLink>().ToListAsync());
    }

    [Fact]
    public async Task RetentionConflictAndPurge()
    {
        var a=await Create(new(){Name="old",Type="Microsoft 365",Nickname="reused"});
        await Life(a,"Delete group");
        var b=await Create(new(){Name="new",Type=a.Type,Nickname="REUSED"});
        await Assert.ThrowsAsync<DirectoryError>(()=>Life(a,"Restore group"));
        await Life(b,"Delete group");
        clock.Days=29;
        await Life(a,"Restore group");
        Assert.Equal(a.Id,Assert.Single((await groups.Read()).Active).Id);
        clock.Days=30;
        await Assert.ThrowsAsync<DirectoryError>(()=>Life(b,"Restore group"));
        await Life(b,"Delete permanently");
        await Assert.ThrowsAsync<DirectoryError>(()=>Life(b,"Restore group"));
        Assert.Contains(await users.Events(b.Id),e=>e.Activity=="Permanently delete group");
    }

    [Fact]
    public async Task CrossTenantRejectionAndFailedCommit()
    {
        var other=new TrainingTenant{Name="Other"};
        db.Add(other);
        db.Add(new TenantProfile{Id=other.Id});
        var external=new DirectoryUser{TenantId=other.Id,DisplayName="Other",Nickname="other",Upn="other@example.com"};
        db.Add(external);
        await db.SaveChangesAsync();
        await Assert.ThrowsAsync<DirectoryError>(()=>Create(new(){Name="bad",Members=[external.Id]}));
        var user=await users.Save(Person());
        await db.Database.ExecuteSqlRawAsync("CREATE TRIGGER reject_group BEFORE INSERT ON DirectoryEvents BEGIN SELECT RAISE(ABORT,'test'); END");
        await Assert.ThrowsAsync<DirectoryError>(()=>Create(new(){Name="rollback",Owners=[user.Id]}));
        Assert.Empty((await groups.Read()).Groups);
        Assert.Empty(db.Set<GroupLink>());
        Assert.Single(await users.Events());
    }

    [Fact]
    public async Task PreviousDirectorySchemaPreservesEventsAndUsers()
    {
        using var old=new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite($"Data Source={root.FullName}/old.db;Pooling=False;Foreign Keys=True").Options);
        await old.Database.MigrateAsync("20261222000200_DirectoryAudit");
        await new ManagementStore(old).EnsureTrainingSubscription(false);
        await old.Database.ExecuteSqlRawAsync("INSERT INTO DirectoryTenants SELECT TenantId,'Training','azurescopelab.onmicrosoft.com',CreatedUtc,TenantId FROM Subscriptions");
        await old.Database.ExecuteSqlRawAsync("INSERT INTO DirectoryUsers(Id,TenantId,Upn,DisplayName,Nickname,Enabled,RequireChange,CreatedUtc,Profile,Version) SELECT Id,TenantId,'old@example.com','Old','old',1,1,CreatedUtc,json_object(),TenantId FROM Subscriptions");
        await old.Database.ExecuteSqlRawAsync("INSERT INTO DirectoryEvents(Id,TenantId,TargetId,CorrelationId,TimestampUtc,Activity) SELECT Id,TenantId,Id,Id,CreatedUtc,'Create user' FROM Subscriptions");
        DatabaseInitializer.Initialize(old);
        var directory=new DirectoryService(new DirectoryStore(old),clock);
        var original=Assert.Single(await directory.Users());
        Assert.Equal(original.Id,Assert.Single(await directory.Events()).TargetId);
        Assert.Empty(await new GroupStore(old).Groups(original.TenantId));
    }
}
