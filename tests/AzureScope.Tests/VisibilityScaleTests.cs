using System.Diagnostics;
using AzureScope.Core.Management;
using AzureScope.Infrastructure;
using AzureScope.Simulation.Iam;
using AzureScope.Simulation.Identity;
using AzureScope.Simulation.Management;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Xunit;
using Xunit.Abstractions;

namespace AzureScope.Tests;

public sealed class VisibilityScaleTests(ITestOutputHelper output)
{
    private sealed record Actor(TrainingIdentity Current) : ICurrentIdentityContext;

    [Fact]
    public async Task CollectionQueriesStayBoundedAcrossMixedScopeAssignments()
    {
        var root = Directory.CreateTempSubdirectory("scope-batch-");
        try
        {
            var count = 0;
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite($"Data Source={root.FullName}/measure.db;Pooling=False;Foreign Keys=True")
                .LogTo(_ => count++, [RelationalEventId.CommandExecuted]).Options;
            await using var db = new AppDbContext(options);
            DatabaseInitializer.Initialize(db);
            var directory = new DirectoryStore(db);
            var management = new ManagementStore(db);
            var groupStore = new GroupStore(db);
            var groups = new GroupService(directory,groupStore,TimeProvider.System);
            var store = new AssignmentStore(db);
            var iam = new IamService(management,new NetworkStore(db),new ComputeStore(db),directory,groupStore,groups,store,TimeProvider.System);
            var users = new DirectoryService(directory,TimeProvider.System);
            var identities = new TrainingIdentityService(directory);
            var user = await users.Save(new(){LocalName="measured",DisplayName="Measured Reader",Domain="azurescopelab.onmicrosoft.com"});
            var principals = new List<Guid>{user.Id};
            var role = Catalog.Roles.Single(r=>r.Name=="Reader");
            var sub = (await management.Subscriptions()).Single();
            var planner = new ResourceVisibilityPlanner(new Actor(await identities.Resolve(IdentityMode.Preview,user.Id)),identities,iam);
            int? small = null;
            for (var i=1; i<=96; i++)
            {
                if (i%8==0)
                {
                    var other = await users.Save(new(){LocalName="scale"+i,DisplayName="Scale "+i,Domain="azurescopelab.onmicrosoft.com"});
                    principals.Add(other.Id);
                }
                var result = await new ResourceGroups(management).Create(new(sub.Id,"rg-scale-"+i,"eastus",[]));
                var target = await iam.Scope(result.GroupId!.Value);
                var principal = i%2==1 ? user.Id : principals[^1];
                await iam.Assign(target.Id,target.ArmId,role.Id,[principal],null,false);
                if (i is not (4 or 96)) continue;

                async Task<(int Queries,Guid[] Visible,long Time)> Measure()
                {
                    db.ChangeTracker.Clear();
                    count=0;
                    var watch=Stopwatch.StartNew();
                    var snapshot=await store.InReadSnapshot(planner.Inspect);
                    var visible=snapshot.Candidates.Where(c=>c.Decision.Result==Outcome.Granted).Select(c=>c.Scope.Id).ToArray();
                    return (count,visible,watch.ElapsedMilliseconds);
                }
                var first=await Measure();
                var second=await Measure();
                Assert.Equal(first.Visible,second.Visible);
                Assert.Equal(first.Queries,second.Queries);
                Assert.Equal(i==4 ? 4 : 51, first.Visible.Length);
                small ??= first.Queries;
                Assert.Equal(small.Value,first.Queries);
                output.WriteLine($"Groups={i} Users={principals.Count} Assignments={i} Visible={first.Visible.Length} SQL={first.Queries} ElapsedMs={first.Time},{second.Time}");
            }
        }
        finally { root.Delete(true); }
    }
}
