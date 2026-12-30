using System.Net;
using System.Text.RegularExpressions;
using AzureScope.Core.Compute;
using AzureScope.Core.Management;
using AzureScope.Core.Networking;
using AzureScope.Infrastructure;
using AzureScope.Simulation.Compute;
using AzureScope.Simulation.Iam;
using AzureScope.Simulation.Identity;
using AzureScope.Simulation.Management;
using AzureScope.Simulation.Networking;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AzureScope.Tests;

[Collection("Portal host")]
public sealed class EnforcementTests(PortalHost host) : IClassFixture<PortalHost>, IDisposable
{
    private readonly IServiceScope scope = host.Services.CreateScope();
    private readonly HttpClient browser = new(new HttpClientHandler { AllowAutoRedirect = false })
        { BaseAddress = host.Client.BaseAddress };
    private T Service<T>() where T : notnull => scope.ServiceProvider.GetRequiredService<T>();
    private AppDbContext Db => Service<AppDbContext>();
    private IamService Iam => Service<IamService>();
    public void Dispose() { browser.Dispose(); scope.Dispose(); }

    private async Task<string> Token()
    {
        var page = await browser.GetStringAsync("/resource-groups/create");
        var match = Regex.Match(page, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");
        Assert.True(match.Success);
        return match.Groups[1].Value;
    }

    private async Task<HttpResponseMessage> Post(string route, params (string Key, object Value)[] fields)
    {
        var values = fields.ToDictionary(f => f.Key, f => f.Value.ToString()!);
        values["__RequestVerificationToken"] = await Token();
        return await browser.PostAsync(route, new FormUrlEncodedContent(values));
    }

    private async Task<(Guid User, AssignmentScope Group)> Setup(string alias)
    {
        var sub = (await Service<IManagementStore>().Subscriptions()).First();
        var group = await Service<ResourceGroups>().Create(new(sub.Id, "rg-" + alias, "eastus", []));
        var person = await Service<DirectoryService>().Save(new(){ LocalName=alias, DisplayName=alias,
            Domain="azurescopelab.onmicrosoft.com" });
        using var selected = await Post("/training-identity", ("user",person.Id), ("operation","select"));
        Assert.Equal(HttpStatusCode.Redirect, selected.StatusCode);
        return (person.Id, await Iam.Scope(group.GroupId!.Value));
    }

    private async Task Grant(AssignmentScope target, Guid user, string name) =>
        await Iam.Assign(target.Id,target.ArmId,Catalog.Roles.Single(r=>r.Name==name).Id,[user],null,true);

    [Fact]
    public async Task GovernancePreviewCannotChangeHierarchyOrReadLicenseInventory()
    {
        var (_,group) = await Setup("governancepreview104");
        using var blocked = await Post("/Governance?section=Management%20groups", ("command","Create"),
            ("scope",group.Subscription.TenantId), ("name","Unauthorized"), ("revision",Guid.Empty));
        Assert.Equal(HttpStatusCode.Forbidden,blocked.StatusCode);
        using var inventory = await browser.GetAsync("/Governance?section=Licenses");
        Assert.Equal(HttpStatusCode.Forbidden,inventory.StatusCode);
    }

    [Fact]
    public async Task LicenseAndResetRegistrationSurviveNewRequests()
    {
        var alias = "registration104";
        var person = await Service<DirectoryService>().Save(new(){ LocalName=alias, DisplayName=alias,
            Domain="azurescopelab.onmicrosoft.com" });
        async Task Submit(string section,string action,params (string Key,object Value)[] fields)
        {
            var url = "/Governance?section=" + Uri.EscapeDataString(section);
            var html = await browser.GetStringAsync(url);
            var version = Regex.Match(html,"name=\"revision\" value=\"([^\"]+)\"");
            Assert.True(version.Success);
            using var response = await Post(url,[("command",action),("revision",version.Groups[1].Value),
                ("target",person.Id),..fields]);
            Assert.Equal(HttpStatusCode.Redirect,response.StatusCode);
        }
        await Submit("Licenses","Assign",("value",AzureScope.Web.Pages.GovernanceModel.Products[0]));
        await Submit("Password reset","Save",("name","All"),("count",1),("methods","Email"));
        Assert.Contains("Registration required",await browser.GetStringAsync("/Governance?section=Password%20reset"));
        await Submit("Password reset","Register",("methods","Email"));
        var tenant = (await Service<IManagementStore>().Subscriptions()).First().TenantId;
        var saved = await Service<IAssignmentStore>().Governance(tenant);
        Assert.Equal(AzureScope.Web.Pages.GovernanceModel.Products[0],saved.Licenses[person.Id]);
        Assert.Empty((await Service<IAssignmentStore>().Governance(Guid.NewGuid())).Licenses);
        Assert.Equal("Email",Assert.Single(saved.Registered[person.Id]));
        Assert.Contains("Eligible",await browser.GetStringAsync("/Governance?section=Password%20reset"));
    }

    [Fact]
    public async Task ManagementGroupReaderFollowsSubscriptionAndPreservesDirectGrants()
    {
        var (user,group) = await Setup("mgreader104");
        var sub = group.Subscription;
        var root = sub.TenantId;
        var parent = Guid.NewGuid();
        var original = await Db.Set<GovernanceDocument>().SingleOrDefaultAsync(x => x.Id == root);
        var snapshot = original?.Payload;
        var state = original?.Read() ?? new GovernanceState();
        state.Names[parent] = "Training";
        state.Move(sub.Id,parent,root);
        Assert.Throws<NetworkError>(() => state.Move(parent,parent,root));
        state.Grants.Add(new AzureScope.Core.Management.Grant(parent,user,"User",Catalog.Roles.Single(r => r.Name=="Reader").Id));
        var row = original ?? new GovernanceDocument { Id=root };
        row.Payload = System.Text.Json.JsonSerializer.Serialize(state);
        if (original == null) Db.Add(row);
        await Db.SaveChangesAsync();
        try
        {
            var inherited = await Iam.Check(group.Id,user);
            Assert.Contains(inherited.Assignments,x => x.Source.Id == parent && x.Inherited);
            await Grant(group,user,"Reader");
            state.Move(sub.Id,root,root);
            row.Payload = System.Text.Json.JsonSerializer.Serialize(state);
            await Db.SaveChangesAsync();
            var remaining = await Iam.Check(group.Id,user);
            Assert.Contains(remaining.Assignments,x => !x.Inherited);
            Assert.DoesNotContain(remaining.Assignments,x => x.Source.Id == parent);
        }
        finally
        {
            if (original == null) Db.Remove(row);
            else row.Payload = snapshot!;
            await Db.SaveChangesAsync();
        }
    }

    [Fact]
    public async Task StorageCorrectableProtectionSaveRetainsProposedDays()
    {
        var (user,group) = await Setup("protectform104");
        await Grant(group,user,"Contributor");
        var account = await Service<ComputeService>().Create("storage-accounts",new()
        {
            Name="protectform104", Group=group.Id, Subscription=group.Subscription.Id
        });
        var url = account.Route + "?tab=Data%20protection";
        var html = await browser.GetStringAsync(url);
        var token = Regex.Match(html,"name=\"ProtectionToken\" value=\"([^\"]+)\"");
        Assert.True(token.Success);
        using var result = await Post(url, ("action","Protect"),("ProtectionToken",WebUtility.HtmlDecode(token.Groups[1].Value)),
            ("Input.Version",account.Version), ("Input.Account.BlobDays","15"), ("Input.Account.ContainerDays",""),
            ("Input.Account.ShareDays","366"), ("Input.Account.Versioning","false"), ("Input.Account.ChangeFeed","false"),
            ("Input.Account.ImmutableVersions","false"), ("Input.Account.RestoreDays",""), ("Input.Account.ChangeFeedDays",""));
        Assert.Equal(HttpStatusCode.OK,result.StatusCode);
        var rejected = await result.Content.ReadAsStringAsync();
        Assert.Contains("Soft delete retention",rejected);
        Assert.Matches("name=\"Input.Account.ShareDays\"[^>]*value=\"366\"",rejected);
        Assert.Matches("name=\"Input.Account.BlobDays\"[^>]*value=\"15\"",rejected);
        var saved = await Db.Set<StorageAccount>().AsNoTracking().SingleAsync(a => a.Id == account.Id);
        Assert.Null(saved.Settings.ShareDays);
        Assert.Equal(account.Version,saved.Version);
    }

    [Fact]
    public async Task StorageBrowserEnforcesScopedDownloadRevocationAndAntiforgery()
    {
        var (user, group) = await Setup("blobhttp104");
        await Grant(group,user,"Reader");
        var account = await Service<ComputeService>().Create("storage-accounts", new()
        {
            Name = "blobhttp104", Group = group.Id, Subscription = group.Subscription.Id,
            Account = new() { Versioning = true }
        });
        var storage = Assert.IsType<StorageAccount>(account);
        var store = Service<StorageObjects>();
        StorageCollection mine, sibling;
        await using (var tx = await Db.Database.BeginTransactionAsync())
        {
            mine = await store.Create(storage,false,"granted","Private",0);
            sibling = await store.Create(storage,false,"sibling","Private",0);
            await Db.SaveChangesAsync();
            await tx.CommitAsync();
        }
        var scope = await Iam.Scope(mine.Id);
        var url = account.Route + "/data/blobs?collection=" + mine.Id;
        Assert.Contains("/data/blobs",await browser.GetStringAsync(account.Route));
        using var denied = await browser.GetAsync(url);
        Assert.Equal(HttpStatusCode.Forbidden,denied.StatusCode);
        await Grant(scope,user,"Storage Blob Data Contributor");
        Assert.Contains("Upload",await browser.GetStringAsync(url));
        byte[] bytes = [0,255,17,0];
        async Task<HttpResponseMessage> Upload(bool token)
        {
            using var form = new MultipartFormDataContent();
            form.Add(new StringContent("upload"),"action");
            form.Add(new ByteArrayContent(bytes),"upload","handout.pdf");
            if (token) form.Add(new StringContent(await Token()),"__RequestVerificationToken");
            return await browser.PostAsync(url,form);
        }
        using var forged = await Upload(false);
        Assert.Equal(HttpStatusCode.BadRequest,forged.StatusCode);
        Assert.Empty(await Db.Set<StorageEntry>().Where(e => e.CollectionId == mine.Id).ToListAsync());
        using var accepted = await Upload(true);
        Assert.Equal(HttpStatusCode.Redirect,accepted.StatusCode);
        var row = await Db.Set<StorageEntry>().AsNoTracking().SingleAsync(e => e.CollectionId == mine.Id);
        Assert.Contains("handout.pdf",await browser.GetStringAsync(url));
        using var download = await browser.GetAsync(url + "&download=" + row.Id);
        Assert.Equal(HttpStatusCode.OK,download.StatusCode);
        Assert.Equal("attachment",download.Content.Headers.ContentDisposition?.DispositionType);
        Assert.Equal(bytes,await download.Content.ReadAsByteArrayAsync());
        using var wrong = await browser.GetAsync(account.Route + "/data/blobs?collection=" + sibling.Id + "&download=" + row.Id);
        Assert.Equal(HttpStatusCode.Forbidden,wrong.StatusCode);
        var assignment = Assert.Single(await Iam.Direct(scope));
        await Iam.Remove(scope.Id,scope.ArmId,new Dictionary<Guid,Guid> { [assignment.Id] = assignment.Version });
        using var revoked = await browser.GetAsync(url + "&download=" + row.Id);
        Assert.Equal(HttpStatusCode.Forbidden,revoked.StatusCode);
        Assert.DoesNotContain("handout",await revoked.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task StorageShareCommandsRecoverAndIsolateSnapshotContent()
    {
        var (user,group) = await Setup("smbhttp104");
        await Grant(group,user,"Contributor");
        await Grant(group,user,"Storage File Data Privileged Contributor");
        var account = await Service<ComputeService>().Create("storage-accounts",new()
        {
            Name="smbhttp104",Group=group.Id,Subscription=group.Subscription.Id,Account=new(){ShareDays=7}
        });
        var url = account.Route + "/data/files";
        Assert.Contains("Classic file shares",await browser.GetStringAsync(account.Route));
        using var create = await Post(url,("action","create"),("name","reports"),("option","Hot"),("quota",1));
        Assert.Equal(HttpStatusCode.Redirect,create.StatusCode);
        var share = await Db.Set<StorageCollection>().AsNoTracking().SingleAsync(c => c.AccountId == account.Id);
        var audit = await Db.ManagementEvents.AsNoTracking().SingleAsync(e => e.ResourceId == account.ArmId + "/fileServices/default/shares/reports");
        Assert.Equal("Microsoft.Storage/storageAccounts/fileServices/shares/write",audit.Operation);
        Assert.Contains(user.ToString(),audit.Caller);
        var browse = url + "?collection=" + share.Id;
        using var mkdir = await Post(browse,("action","mkdir"),("name","projects"));
        Assert.Equal(HttpStatusCode.Redirect,mkdir.StatusCode);
        using var content = new MultipartFormDataContent();
        content.Add(new StringContent(await Token()),"__RequestVerificationToken");
        content.Add(new StringContent("upload"),"action");
        content.Add(new ByteArrayContent([1,0,255]),"upload","a.txt");
        using var uploaded = await browser.PostAsync(browse + "&folder=projects",content);
        Assert.Equal(HttpStatusCode.Redirect,uploaded.StatusCode);
        var listing = await browser.GetStringAsync(browse + "&folder=projects");
        Assert.Contains("a.txt",listing);
        using var take = await Post(browse,("action","snapshot"));
        Assert.Equal(HttpStatusCode.Redirect,take.StatusCode);
        var snap = await Db.Set<StorageView>().SingleAsync(v => v.CollectionId == share.Id && v.Kind == "Share snapshot");
        var historical = await Db.Set<StorageEntry>().SingleAsync(e => e.ViewId == snap.Id && e.PayloadId != null);
        var download = browse + "&view=" + snap.Id + "&download=" + historical.Id;
        Assert.Equal(new byte[]{1,0,255},await browser.GetByteArrayAsync(download));
        using var removed = await Post(browse,("action","deleteCollection"),("version",share.Version),("confirm",true));
        Assert.Equal(HttpStatusCode.Redirect,removed.StatusCode);
        using var hidden = await browser.GetAsync(download);
        Assert.Equal(HttpStatusCode.NotFound,hidden.StatusCode);
        var deleted = await Db.Set<StorageCollection>().AsNoTracking().SingleAsync(c => c.Id == share.Id);
        Assert.NotNull(deleted.Expires);
        using var restore = await Post(browse,("action","recover"),("version",deleted.Version));
        Assert.Equal(HttpStatusCode.Redirect,restore.StatusCode);
        Assert.Equal(new byte[]{1,0,255},await browser.GetByteArrayAsync(download));
    }

    [Fact]
    public async Task StorageLifecyclePreviewRequiresFreshRuleAndBlobRevision()
    {
        var (user,group) = await Setup("lifehttp104");
        await Grant(group,user,"Contributor");
        await Grant(group,user,"Storage Blob Data Contributor");
        var account = Assert.IsType<StorageAccount>(await Service<ComputeService>().Create("storage-accounts",new()
        {
            Name="lifehttp104",Group=group.Id,Subscription=group.Subscription.Id
        }));
        var store = Service<StorageObjects>();
        StorageEntry entry;
        await using (var tx = await Db.Database.BeginTransactionAsync())
        {
            var c = await store.Create(account,false,"docs","Private",0);
            await Db.SaveChangesAsync();
            entry = await store.Put(account,c,"letters/a",[0,1],"text/plain",null,false);
            await tx.CommitAsync();
        }
        var url = account.Route + "/policies/lifecycle";
        using var created = await Post(url,("action","save"),("name","coolletters"),("scope","Current"),
            ("prefix","docs/letters/"),("effect","Cool"),("days",30),("enabled",true));
        Assert.Equal(HttpStatusCode.Redirect,created.StatusCode);
        var rule = await Db.Set<StorageLifecycleRule>().AsNoTracking().SingleAsync(r => r.AccountId == account.Id);
        Assert.DoesNotContain("docs/letters/a",await browser.GetStringAsync(url+"?rule="+rule.Id));
        Assert.Contains("docs/letters/a",await browser.GetStringAsync(url+"?rule="+rule.Id+"&advance=31"));
        (string Key, object Value)[] execution = [("action","execute"),("rule",rule.Id),("version",rule.Version),
            ("entry",entry.Id),("revision",entry.Version),("advance",31),("confirm",true)];
        using var applied = await Post(url,execution);
        Assert.Equal(HttpStatusCode.Redirect,applied.StatusCode);
        using var stale = await Post(url,execution);
        Assert.Equal(HttpStatusCode.Conflict,stale.StatusCode);
        Assert.Equal("Cool",(await Db.Set<StorageEntry>().AsNoTracking().SingleAsync(e => e.Id == entry.Id)).Tier);
    }

    [Fact]
    public async Task StorageReplicationChecksBothAccountsAndKeepsIndependentBytes()
    {
        var (user,group) = await Setup("replicahttp104");
        await Grant(group,user,"Contributor");
        var service = Service<ComputeService>();
        async Task<StorageAccount> Account(string name,bool feed) => Assert.IsType<StorageAccount>(
            await service.Create("storage-accounts",new(){ Name=name,Group=group.Id,Subscription=group.Subscription.Id,
                Account=new(){ Versioning=true, ChangeFeed=feed } }));
        var from = await Account("sourcehttp104",true);
        var to = await Account("targethttp104",false);
        var store = Service<StorageObjects>();
        StorageCollection left,right;
        await using (var setup = await Db.Database.BeginTransactionAsync())
        {
            left = await store.Create(from,false,"letters","Private",0);
            right = await store.Create(to,false,"copies","Private",0);
            await Db.SaveChangesAsync();
            await setup.CommitAsync();
        }
        var url = from.Route + "/policies/replication";
        using var joined = await Post(url,("action","save"),("source",left.Id),("destination",right.Id),("prefix","out/"));
        Assert.Equal(HttpStatusCode.Redirect,joined.StatusCode);
        var policy = await Db.Set<StorageReplicationRule>().SingleAsync(r => r.SourceId == left.Id);
        StorageEntry original;
        await using (var upload = await Db.Database.BeginTransactionAsync())
        {
            original = await store.Put(from,left,"out/a",[0,255],"text/plain",null,false);
            await upload.CommitAsync();
        }
        (string Key, object Value)[] request = [("action","copy"),("source",left.Id),("destination",right.Id),
            ("rule",policy.Id),("name",original.Path),("confirm",true)];
        using var denied = await Post(url,request);
        Assert.Equal(HttpStatusCode.Forbidden,denied.StatusCode);
        Assert.Empty(await store.Entries(right.Id,right.Id).ToListAsync());
        await Grant(await Iam.Scope(from.Id),user,"Storage Blob Data Reader");
        using var copied = await Post(url,request);
        Assert.Equal(HttpStatusCode.Redirect,copied.StatusCode);
        var replica = await store.Entries(right.Id,right.Id).SingleAsync();
        Assert.NotEqual(original.ObjectId,replica.ObjectId);
        Assert.NotEqual(original.PayloadId,replica.PayloadId);
        Assert.Equal(new byte[]{0,255},await store.Download(replica,default));
        using var conflict = await Post(url,request);
        Assert.Equal(HttpStatusCode.BadRequest,conflict.StatusCode);
    }

    [Theory]
    [InlineData("withdraw104")]
    [InlineData("return104")]
    [InlineData("correct104")]
    public async Task StorageReviewRequiresCurrentGrantAndSession(string name)
    {
        var (user, group) = await Setup(name);
        await Grant(await Iam.Scope(group.Subscription.Id), user, "Reader");
        await Grant(group, user, "Contributor");
        const string route = "/compute/create/storage-accounts";
        (string Key, object Value)[] input = [
            ("Input.Subscription", group.Subscription.Id), ("Input.Group", group.Id),
            ("Input.Location", "eastus"), ("Input.Name", name),
            ("Input.Account.PublicAccess", "Enabled"), ("Input.Account.Firewall.DefaultAction", "Allow")
        ];
        var target = group.ArmId + "/providers/Microsoft.Storage/storageAccounts/" + name;
        async Task CheckAbsent()
        {
            Assert.False(await Db.Set<StorageAccount>().AsNoTracking().AnyAsync(a => a.Name == name));
            Assert.False(await Db.ManagementEvents.AnyAsync(e => e.ResourceId == target && e.Status == "Succeeded"));
        }
        if (name == "correct104")
        {
            using var invalid = await Post(route, [.. input, ("Input.Account.Firewall.IpRules", "invalid"), ("action", "Review + create")]);
            Assert.Equal(HttpStatusCode.OK, invalid.StatusCode);
            var invalidPage = await invalid.Content.ReadAsStringAsync();
            Assert.Contains("dotted-decimal public IPv4", invalidPage);
            Assert.DoesNotContain("Validation passed.", invalidPage);
            using var back = await Post(route, [.. input, ("action", "Networking")]);
            Assert.Equal(HttpStatusCode.OK, back.StatusCode);
            Assert.Contains("value=\"Networking\" aria-current=\"step\"", await back.Content.ReadAsStringAsync());
            await CheckAbsent();
        }
        using var review = await Post(route, [.. input, ("action", "Review + create")]);
        Assert.Equal(HttpStatusCode.OK, review.StatusCode);
        Assert.Contains("Validation passed.", await review.Content.ReadAsStringAsync());
        await CheckAbsent();
        if (name == "withdraw104")
        {
            var grant = Assert.Single(await Iam.Direct(group));
            await Iam.Remove(group.Id, group.ArmId, new Dictionary<Guid, Guid> { [grant.Id] = grant.Version });
        }
        if (name == "return104")
        {
            var alternate = await Service<DirectoryService>().Save(new() { LocalName="reviewalt104",
                DisplayName="reviewalt104", Domain="azurescopelab.onmicrosoft.com" });
            foreach (var id in new[] { alternate.Id, user })
            {
                using var select = await Post("/training-identity", ("user", id), ("operation", "select"));
                Assert.Equal(HttpStatusCode.Redirect, select.StatusCode);
            }
        }
        using var submit = await Post(route, [.. input, ("action", "Create")]);
        if (name == "correct104")
        {
            Assert.Equal(HttpStatusCode.Redirect, submit.StatusCode);
            var saved = await Db.Set<StorageAccount>().AsNoTracking().Include(a => a.Group).SingleAsync(a => a.Name == name);
            Assert.Equal(target, saved.ArmId, StringComparer.OrdinalIgnoreCase);
            Assert.Equal("Allow", saved.Settings.Firewall.DefaultAction);
            Assert.True(string.IsNullOrEmpty(saved.Settings.Firewall.IpRules));
            var write = Assert.Single(await Db.ManagementEvents.Where(e => e.ResourceId == saved.ArmId &&
                e.Operation == "Microsoft.Storage/storageAccounts/write" && e.Status == "Succeeded").ToListAsync());
            Assert.Contains(user.ToString(), write.Caller, StringComparison.OrdinalIgnoreCase);
            Assert.NotEqual(Guid.Empty, write.CorrelationId);
            var deployment = await Db.Deployments.AsNoTracking().Include(d => d.Operations)
                .SingleAsync(d => d.CorrelationId == write.CorrelationId);
            Assert.Equal(group.ArmId, deployment.ScopeId);
            Assert.Equal("Succeeded", deployment.ProvisioningState);
            Assert.Contains(deployment.Operations, operation => operation.TargetId == saved.ArmId);
            return;
        }
        if (name == "return104")
        {
            Assert.Equal(HttpStatusCode.OK, submit.StatusCode);
            Assert.Contains("Review the account again", await submit.Content.ReadAsStringAsync());
        }
        else Assert.True(submit.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.OK);
        await CheckAbsent();
    }

    [Fact]
    public async Task StorageSecondaryRequiresManagementAndAntiforgeryAtSync()
    {
        var (user,group) = await Setup("synchttp104");
        var account = await Service<ComputeService>().Create("storage-accounts",new()
        {
            Name="synchttp104", Group=group.Id, Subscription=group.Subscription.Id,
            Account=new(){Redundancy="GRS",ReadAccess=true}
        });
        await Grant(group,user,"Reader");
        var url = account.Route + "/policies/secondary";
        Assert.Contains("Geo-replication",await browser.GetStringAsync(url));
        using var forged = await browser.PostAsync(url,new FormUrlEncodedContent(new Dictionary<string,string>{{"action","sync"}}));
        Assert.Equal(HttpStatusCode.BadRequest,forged.StatusCode);
        using var denied = await Post(url,("action","sync"),("version",account.Version),("confirm",true));
        Assert.Equal(HttpStatusCode.Forbidden,denied.StatusCode);
        Assert.False(await Db.Set<StorageReplica>().AnyAsync(r => r.AccountId == account.Id));
        await Grant(group,user,"Contributor");
        using var allowed = await Post(url,("action","sync"),("version",account.Version),("confirm",true));
        Assert.Equal(HttpStatusCode.Redirect,allowed.StatusCode);
        var saved = await Db.Set<StorageReplica>().AsNoTracking().SingleAsync(x => x.AccountId == account.Id);
        Assert.True(await Db.Set<StorageImage>().AnyAsync(x => x.AccountId == account.Id && !x.Safeguard));
        using var stale = await Post(url,("action","planned"),("checkpoint",Guid.NewGuid()),("version",account.Version),("confirm",true));
        Assert.Equal(HttpStatusCode.BadRequest,stale.StatusCode);
        Assert.Empty(await Db.Set<StoragePromotion>().Where(x => x.AccountId == account.Id).ToArrayAsync());
        using var pending = await Post(url,("action","planned"),("checkpoint",saved.Revision),("version",account.Version),("confirm",true));
        Assert.Equal(HttpStatusCode.Redirect,pending.StatusCode);
        var operation = await Db.Set<StoragePromotion>().AsNoTracking().SingleAsync(x => x.AccountId == account.Id);
        Assert.Equal("Pending",operation.State);
        using var complete = await Post(url,("action","complete"),("checkpoint",saved.Revision),("version",account.Version),
            ("revision",operation.Revision),("confirm",true),("acknowledgment","yes"));
        Assert.Equal(HttpStatusCode.Redirect,complete.StatusCode);
        Assert.Equal("westus",await Db.Set<StorageAccount>().AsNoTracking().Where(a => a.Id == account.Id).Select(a => a.Location).SingleAsync());
        using var replay = await Post(url,("action","sync"),("version",account.Version),("confirm",true));
        Assert.Equal(HttpStatusCode.BadRequest,replay.StatusCode);
    }

    [Fact]
    public async Task StoragePracticeRejectsDelegatedCredentialRequests()
    {
        var (user,group) = await Setup("examdeny104");
        await Grant(group,user,"Reader");
        var account = Assert.IsType<StorageAccount>(await Service<ComputeService>().Create("storage-accounts",new()
        {
            Name="examdeny104",Group=group.Id,Subscription=group.Subscription.Id
        }));
        var route = account.Route + "/practice/keys";
        using var read = await browser.GetAsync(route);
        Assert.Equal(HttpStatusCode.Forbidden,read.StatusCode);
        Assert.DoesNotContain("LOCAL-key",await read.Content.ReadAsStringAsync());
        using var rotate = await Post(route,("action","rotate"),("slot",1),("version",account.Version));
        Assert.Equal(HttpStatusCode.Forbidden,rotate.StatusCode);
        var saved = await Db.Set<StorageAccount>().AsNoTracking().SingleAsync(a => a.Id == account.Id);
        Assert.Equal(account.Version,saved.Version);
        Assert.Null(saved.Settings.PracticeState);
    }

    [Fact]
    public async Task StorageA2HttpRetentionDeniesDelegatedAndDisabledWriter()
    {
        var (user,group) = await Setup("a2auth104");
        await Grant(group,user,"Contributor");
        await Grant(group,user,"Storage Blob Data Contributor");
        var account = Assert.IsType<StorageAccount>(await Service<ComputeService>().Create("storage-accounts",new()
        {
            Name="a2auth104",Group=group.Id,Subscription=group.Subscription.Id,
            Account=new(){ChangeFeed=true,ChangeFeedDays=1}
        }));
        var route = account.Route + "/policies/secondary";
        var store = Service<StorageObjects>();
        await using (var writer = await Db.Database.BeginTransactionAsync())
        {
            var c = await store.Create(account,false,"private","Private",0);
            await Db.SaveChangesAsync();
            await store.Put(account,c,"privateentry",[1],"",null,false);
            await Db.Set<StorageChange>().Where(j => j.CollectionId == c.Id)
                .ExecuteUpdateAsync(s => s.SetProperty(j => j.Recorded,DateTime.UnixEpoch));
            await writer.CommitAsync();
        }
        var preview = await Service<StoragePolicies>().Evaluate(account,store);
        Assert.Equal(1,preview.Eligible);
        var page = await browser.GetStringAsync(route);
        Assert.DoesNotContain("retentionReview",page);
        using var denied = await Post(route,("action","expire"),("version",account.Version),("confirm",true),
            ("boundary",preview.Boundary),("expected",preview.Eligible),("evaluatedTicks",preview.At.Ticks),("retentionReview",preview.Review));
        Assert.Equal(HttpStatusCode.Forbidden,denied.StatusCode);
        var token = await Token();
        var person = await Db.Set<AzureScope.Core.Identity.DirectoryUser>().SingleAsync(u => u.Id == user);
        person.Enabled = false;
        person.Version = Guid.NewGuid();
        await Db.SaveChangesAsync();
        using var invalid = await browser.PostAsync(route,new FormUrlEncodedContent(new Dictionary<string,string>
        {
            ["__RequestVerificationToken"]=token,["action"]="sync",["version"]=account.Version.ToString(),["confirm"]="true"
        }));
        Assert.Equal(HttpStatusCode.BadRequest,invalid.StatusCode);
        Assert.Contains("Recovery required",await browser.GetStringAsync("/"));
        Assert.False(await Db.Set<StorageReplica>().AnyAsync(r => r.AccountId == account.Id));
        Assert.True(await Db.Set<StorageChange>().AnyAsync(j => j.Sequence == preview.Boundary && j.Feed));
    }

    [Fact]
    public async Task StorageRegionalHttpFailureHistoryAndExplicitRebuild()
    {
        var (user,group) = await Setup("syncrestart104");
        await Grant(group,user,"Contributor");
        var account = Assert.IsType<StorageAccount>(await Service<ComputeService>().Create("storage-accounts",new()
        {
            Name="syncrestart104", Group=group.Id, Subscription=group.Subscription.Id,
            Account=new(){Redundancy="GRS"}
        }));
        var route = account.Route + "/policies/secondary";
        var store = Service<StorageObjects>();
        var worker = Service<StoragePolicies>();
        StorageReplica prior;
        Guid image;
        await using (var writer = await Db.Database.BeginTransactionAsync())
        {
            var container = await store.Create(account,false,"events","Private",0);
            await Db.SaveChangesAsync();
            var item = await store.Put(account,container,"record",[1],"",null,false);
            await worker.Sync(account,null,store);
            prior = await Db.Set<StorageReplica>().AsNoTracking().SingleAsync(r => r.AccountId == account.Id);
            image = await Db.Set<StorageImage>().Where(i => i.AccountId == account.Id && !i.Safeguard).Select(i => i.Id).SingleAsync();
            await store.Put(account,container,"record",[2],"",item.Version,true);
            await Db.Set<StorageChange>().Where(j => j.CollectionId == container.Id && j.Sequence > prior.Cursor).ExecuteDeleteAsync();
            await writer.CommitAsync();
        }
        Task<HttpResponseMessage> Submit(string action) => Post(route,("action",action),("version",account.Version),("confirm",true),("checkpoint",prior.Revision));
        using var failed = await Submit("sync");
        Assert.Equal(HttpStatusCode.BadRequest,failed.StatusCode);
        using (var reopened = host.Services.CreateScope())
        {
            var fresh = reopened.ServiceProvider.GetRequiredService<AppDbContext>();
            var retained = await fresh.Set<StorageReplica>().SingleAsync(r => r.AccountId == account.Id);
            Assert.Equal(prior.Revision,retained.Revision);
            Assert.Equal(prior.Synced,retained.Synced);
            Assert.Equal(prior.Cursor,retained.Cursor);
            Assert.True(await fresh.Set<StorageImage>().AnyAsync(i => i.AccountId == account.Id && i.Id == image));
            Assert.True(await fresh.Set<StorageRecoveryEvent>().AnyAsync(e => e.AccountId == account.Id && e.Result == "History gap · rebuild required"));
        }
        using var rebuilt = await Submit("rebuild");
        Assert.Equal(HttpStatusCode.Redirect,rebuilt.StatusCode);
        using var replay = await Submit("rebuild");
        Assert.Equal(HttpStatusCode.BadRequest,replay.StatusCode);
        Assert.Equal(1,await Db.Set<StorageRecoveryEvent>().CountAsync(e => e.AccountId == account.Id && e.Action == "rebuild" && e.Result == "Rebuilt from current primary"));
    }

    [Fact]
    public async Task StorageRecoveryHttpRevokesDisplacedScopeAndRejectsForgedCopies()
    {
        var (user,group) = await Setup("drscoped104");
        await Grant(group,user,"Reader");
        var account = Assert.IsType<StorageAccount>(await Service<ComputeService>().Create("storage-accounts",new()
        {
            Name="drscoped104",Group=group.Id,Subscription=group.Subscription.Id,
            Account=new(){Redundancy="GRS",ReadAccess=true}
        }));
        var store = Service<StorageObjects>();
        var policies = Service<StoragePolicies>();
        Guid checkpoint;
        Guid collection;
        Guid entry;
        Guid replacement;
        Guid offlineEntry;
        await using (var tx = await Db.Database.BeginTransactionAsync())
        {
            var original = await store.Create(account,false,"restored","Private",0);
            collection = original.Id;
            await Db.SaveChangesAsync();
            entry = (await store.Put(account,original,"privateblob",[77],"text/plain",null,false)).Id;
            await policies.Sync(account,null,store);
            checkpoint = (await Db.Set<StorageReplica>().SingleAsync(r => r.AccountId == account.Id)).Revision;
            await Db.Set<StorageCollection>().Where(c => c.Id == collection).ExecuteDeleteAsync();
            Db.ChangeTracker.Clear();
            account = await Db.Set<StorageAccount>().Include(a => a.Group).SingleAsync(a => a.Id == account.Id);
            var later = await store.Create(account,false,"restored","Private",0);
            replacement = later.Id;
            await Db.SaveChangesAsync();
            offlineEntry = (await store.Put(account,later,"offlinecontent",[55],"",null,false)).Id;
            await tx.CommitAsync();
        }
        var regional = account.Route + "/data/blobs?secondary=" + checkpoint;
        using var management = await browser.GetAsync(regional + "&download=" + entry);
        Assert.Equal(HttpStatusCode.Forbidden,management.StatusCode);
        await Grant(await Iam.Scope(replacement),user,"Storage Blob Data Contributor");
        using var sibling = await browser.GetAsync(regional);
        Assert.Equal(HttpStatusCode.Forbidden,sibling.StatusCode);
        Assert.DoesNotContain("privateblob",await sibling.Content.ReadAsStringAsync());
        Assert.Contains("offlinecontent",await browser.GetStringAsync(account.Route + "/data/blobs?collection=" + replacement));
        var previousGrants = (await Iam.Direct(group)).Select(a => a.Id).ToHashSet();
        await Grant(group,user,"Storage Blob Data Reader");
        var index = await browser.GetStringAsync(regional);
        Assert.Contains("privateblob",index);
        Assert.DoesNotContain("offlinecontent",index);
        Assert.Equal(new byte[]{77},await browser.GetByteArrayAsync(regional + "&download=" + entry));
        var inherited = Assert.Single(await Iam.Direct(group),r => !previousGrants.Contains(r.Id));
        await Iam.Remove(group.Id,group.ArmId,new Dictionary<Guid,Guid> { [inherited.Id] = inherited.Version });
        using var withdrawn = await browser.GetAsync(regional + "&download=" + entry);
        Assert.Equal(HttpStatusCode.Forbidden,withdrawn.StatusCode);
        await using (var tx = await Db.Database.BeginTransactionAsync())
        {
            account = await Db.Set<StorageAccount>().AsTracking().Include(a => a.Group)
                .SingleAsync(a => a.Id == account.Id);
            await policies.Failover(account,checkpoint,null,"unplanned",store);
            await Db.SaveChangesAsync();
            var op = await Db.Set<StoragePromotion>().SingleAsync(x => x.AccountId == account.Id);
            await policies.Failover(account,checkpoint,op.Revision,"complete",store);
            await tx.CommitAsync();
        }
        Assert.False(await Db.Set<RoleAssignment>().AsNoTracking().AnyAsync(x => x.CollectionId == replacement || x.CollectionId == collection));
        var online = account.Route + "/data/blobs?collection=" + collection + "&download=" + entry;
        using var denied = await browser.GetAsync(online);
        Assert.Equal(HttpStatusCode.Forbidden,denied.StatusCode);
        Assert.DoesNotContain("privateblob",await denied.Content.ReadAsStringAsync());
        await Grant(group,user,"Contributor");
        var url = account.Route + "/policies/secondary";
        using var review = await browser.GetAsync(url + "?safeguards=true");
        Assert.Equal(HttpStatusCode.Forbidden,review.StatusCode);
        Assert.DoesNotContain("offlinecontent",await review.Content.ReadAsStringAsync());
        var image = await Db.Set<StorageImage>().AsNoTracking().SingleAsync(x => x.AccountId == account.Id && x.Safeguard);
        // Use a valid retained entry so only the operator gate prevents this forged copy.
        Assert.Single(await policies.Safeguards(account.Id),e => e.Image == image.Id && e.Entry == offlineEntry);
        using var fake = await Post(url,("action","copyProtected"),("checkpoint",image.Id),("entry",offlineEntry),
            ("version",account.Version),("name","unsafe"),("confirm",true),("acknowledgment","copy"));
        Assert.Equal(HttpStatusCode.Forbidden,fake.StatusCode);
        Assert.False(await Db.Set<StorageCollection>().AnyAsync(c => c.Name == "unsafe"));
        using var forgedDirectory = await Post(url,("action","reviewTree"),("checkpoint",image.Id),("entry",offlineEntry),
            ("version",account.Version),("targetShare",collection));
        Assert.Equal(HttpStatusCode.Forbidden,forgedDirectory.StatusCode);
        var summary = await browser.GetStringAsync(url);
        Assert.DoesNotContain("offlinecontent",summary);
        Assert.DoesNotContain("Journal since checkpoint",summary);
        var scope = await Iam.Scope(collection);
        await Grant(scope,user,"Storage Blob Data Reader");
        Assert.Equal(new byte[]{77},await browser.GetByteArrayAsync(online));
        var row = Assert.Single(await Iam.Direct(scope));
        await Iam.Remove(scope.Id,scope.ArmId,new Dictionary<Guid,Guid> { [row.Id] = row.Version });
        using var revoked = await browser.GetAsync(online);
        Assert.Equal(HttpStatusCode.Forbidden,revoked.StatusCode);
        using var operatorMode = await Post("/training-identity",("operation","recover"));
        Assert.Equal(HttpStatusCode.Redirect,operatorMode.StatusCode);
        using var invalidReview = await Post(url,("action","reviewPayload"),("checkpoint",image.Id),("entry",offlineEntry),
            ("version",account.Version),("name","Wrong_Name"),("directoryName","preserve-me"));
        Assert.Equal(HttpStatusCode.BadRequest,invalidReview.StatusCode);
        var rejectedHtml = await invalidReview.Content.ReadAsStringAsync();
        Assert.Contains("Wrong_Name",rejectedHtml);
        Assert.Single(Regex.Matches(rejectedHtml,"preserve-me"));
        Assert.DoesNotContain("name=\"treeToken\"",rejectedHtml);
        using var forgedRetry = await Post(url,("action","reviewPayload"),("checkpoint",image.Id),("entry",offlineEntry),
            ("version",account.Version),("name","authorizedcopy"),("retryOf",Guid.NewGuid()));
        Assert.Equal(HttpStatusCode.BadRequest,forgedRetry.StatusCode);
        var other = Assert.IsType<StorageAccount>(await Service<ComputeService>().Create("storage-accounts",new()
        {
            Name="a2other104",Group=group.Id,Subscription=group.Subscription.Id
        }));
        Guid foreign;
        await using (var writer = await Db.Database.BeginTransactionAsync())
        {
            foreign = (await store.Create(other,false,"foreignprivate","Private",0)).Id;
            await Db.SaveChangesAsync();
            await writer.CommitAsync();
        }
        using var foreignTarget = await Post(url,("action","reviewPayload"),("checkpoint",image.Id),("entry",offlineEntry),
            ("version",account.Version),("targetShare",foreign));
        Assert.Equal(HttpStatusCode.Forbidden,foreignTarget.StatusCode);
        Assert.DoesNotContain("foreignprivate",await foreignTarget.Content.ReadAsStringAsync());
        using var foreignSource = await Post(other.Route + "/policies/secondary",("action","reviewPayload"),
            ("checkpoint",image.Id),("entry",offlineEntry),("version",other.Version),("targetShare",foreign));
        Assert.Equal(HttpStatusCode.Forbidden,foreignSource.StatusCode);
        Assert.DoesNotContain("offlinecontent",await foreignSource.Content.ReadAsStringAsync());
        Assert.False(await Db.Set<StorageEntry>().AnyAsync(e => e.CollectionId == foreign));
        async Task<string> ReviewCopy()
        {
            using var response = await Post(url,("action","reviewPayload"),("checkpoint",image.Id),("entry",offlineEntry),
                ("version",account.Version),("name","authorizedcopy"));
            var html = await response.Content.ReadAsStringAsync();
            Assert.Equal(HttpStatusCode.OK,response.StatusCode);
            var token = Regex.Match(html,"name=\"treeToken\" value=\"([A-F0-9]+)\"");
            Assert.True(token.Success);
            return token.Groups[1].Value;
        }
        Task<HttpResponseMessage> Confirm(string token) => Post(url,("action","copyProtected"),("checkpoint",image.Id),
            ("entry",offlineEntry),("version",account.Version),("name","authorizedcopy"),("confirm",true),
            ("acknowledgment","copy"),("treeToken",token));
        var reviewed = await ReviewCopy();
        using var switched = await Post("/training-identity",("operation","select"),("user",user));
        using var blocked = await Confirm(reviewed);
        Assert.Equal(HttpStatusCode.Forbidden,blocked.StatusCode);
        using var restored = await Post("/training-identity",("operation","recover"));
        using var staleReview = await Confirm(reviewed);
        Assert.Equal(HttpStatusCode.Redirect,staleReview.StatusCode);
        Assert.False(await Db.Set<StorageCollection>().AnyAsync(c => c.AccountId == account.Id && c.Name == "authorizedcopy"));
        using var copied = await Confirm(await ReviewCopy());
        Assert.Equal(HttpStatusCode.Redirect,copied.StatusCode);
        var destination = await Db.Set<StorageCollection>().AsNoTracking().SingleAsync(c => c.AccountId == account.Id && c.Name == "authorizedcopy");
        Assert.Equal(new byte[]{55},await Db.Set<StoragePayload>().Where(p => p.CollectionId == destination.Id).Select(p => p.Bytes).SingleAsync());
    }

    [Fact]
    public async Task StorageNetworkingRequiresLinkedGrantAtPostAndRejectsReplay()
    {
        var (user, group) = await Setup("stlinkgrant");
        var subscription = group.Subscription.Id;
        var other = await Service<ResourceGroups>().Create(new(subscription, "rg-stlinktarget", "eastus", []));
        var network = await Service<Networks>().Create(new(true, subscription, other.GroupId!.Value,
            "linkednet", "eastus", "10.5.0.0/16", [new("data", "10.5.1.0/24")], []));
        var child = Assert.Single(network.Subnets);
        child.SetStorageEndpoint("Microsoft.Storage");
        await Db.SaveChangesAsync();
        var account = await Service<ComputeService>().Create("storage-accounts", new()
        {
            Subscription = subscription, Group = group.Id, Name = "grantcheck104"
        });
        await Grant(await Iam.Scope(account.Id), user, "Reader");
        var fields = new (string Key, object Value)[]
        {
            ("action", "Networking"), ("tab", "Networking"), ("Input.Version", account.Version),
            ("Input.Account.PublicAccess", "Enabled"), ("Input.Account.Routing", "Microsoft"),
            ("Input.Account.Firewall.DefaultAction", "Deny"), ("Input.Account.Firewall.IpRules", "8.8.8.8"),
            ("Input.Account.Firewall.AzureServices", "false"), ("Input.Account.Firewall.Logging", "false"),
            ("Input.Account.Firewall.Metrics", "false"), ("Input.Account.Firewall.PublishMicrosoft", "false"),
            ("Input.Account.Firewall.PublishInternet", "false"), ($"Input.SubnetParents[{child.Id}]", network.Id),
            ($"Input.SubnetSubscriptions[{child.Id}]", subscription), ("Input.AddSubnets", child.Id),
            ($"Input.SubnetVersions[{child.Id}]", network.Version)
        };
        var links = Db.Set<StorageSubnetRule>().AsNoTracking().Where(rule => rule.AccountId == account.Id);
        await Grant(await Iam.Scope(network.Id), user, "Network Contributor");
        using var noWrite = await Post(account.Route, fields);
        Assert.Equal(HttpStatusCode.Forbidden, noWrite.StatusCode);
        Assert.Empty(await links.ToListAsync());
        var networkScope = await Iam.Scope(network.Id);
        var networkGrant = Assert.Single(await Iam.Direct(networkScope));
        await Iam.Remove(network.Id, networkScope.ArmId, new Dictionary<Guid, Guid> { [networkGrant.Id] = networkGrant.Version });
        await Grant(await Iam.Scope(network.Id), user, "Reader");
        await Grant(group, user, "Contributor");
        using var denied = await Post(account.Route, fields);
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        Assert.Empty(await links.ToListAsync());
        Assert.Equal(account.Version, await Db.Set<StorageAccount>().AsNoTracking()
            .Where(a => a.Id == account.Id).Select(a => a.Version).SingleAsync());

        // Reader supplies discovery. This role grants service endpoint join without subnet write.
        await Grant(networkScope, user, "Storage Account Contributor");
        foreach (var index in new[] { fields.Length - 4, fields.Length - 3 })
        {
            var mismatch = fields.ToArray();
            mismatch[index] = (fields[index].Key, Guid.NewGuid());
            using var wrongParent = await Post(account.Route, mismatch);
            Assert.Equal(HttpStatusCode.BadRequest, wrongParent.StatusCode);
            Assert.Empty(await links.ToListAsync());
        }
        var forged = Guid.NewGuid();
        foreach (var (id, version) in new[] { (forged, network.Version), (child.Id, Guid.NewGuid()) })
        {
            using var invalid = await Post(account.Route,
                [.. fields[..^2], ("Input.AddSubnets", id), ($"Input.SubnetVersions[{id}]", version)]);
            Assert.NotEqual(HttpStatusCode.Redirect, invalid.StatusCode);
            Assert.NotEqual(HttpStatusCode.InternalServerError, invalid.StatusCode);
            Assert.Empty(await links.ToListAsync());
        }
        Assert.Equal(network.Version, await Db.Set<NetworkResource>().AsNoTracking()
            .Where(n => n.Id == network.Id).Select(n => n.Version).SingleAsync());
        Assert.Equal(account.Version, await Db.Set<StorageAccount>().AsNoTracking()
            .Where(a => a.Id == account.Id).Select(a => a.Version).SingleAsync());
        using var allowed = await Post(account.Route, fields);
        Assert.Equal(HttpStatusCode.Redirect, allowed.StatusCode);
        Assert.Equal(child.Id, Assert.Single(await links.ToListAsync()).SubnetId);
        Assert.Equal("Microsoft.Storage", await Db.Set<Subnet>().AsNoTracking()
            .Where(s => s.Id == child.Id).Select(s => s.StorageEndpoint).SingleAsync());
        using var replay = await Post(account.Route, fields);
        Assert.NotEqual(HttpStatusCode.Redirect, replay.StatusCode);
        Assert.Single(await links.ToListAsync());

        var blade = account.Route + "?tab=Networking";
        // Both direct grants allow discovery even without subscription metadata.
        var readable = await browser.GetStringAsync(blade);
        Assert.Contains(network.Name, readable);
        Assert.DoesNotContain("RemoveRule", readable);
        Assert.DoesNotContain(child.Id.ToString(), readable);
        var grants = await Iam.Direct(networkScope);
        Assert.Equal(2, grants.Count);
        await Iam.Remove(network.Id, networkScope.ArmId, grants.ToDictionary(g => g.Id, g => g.Version));
        var hidden = await browser.GetStringAsync(blade);
        Assert.DoesNotContain("RemoveRule", hidden);
        Assert.DoesNotContain(child.Id.ToString(), hidden);
        Assert.DoesNotContain(network.Name, hidden);
        Assert.DoesNotContain(network.Id.ToString(), hidden);
        await Grant(networkScope, user, "Network Contributor");
        await Grant(await Iam.Scope(subscription), user, "Reader");
        var page = await browser.GetStringAsync(blade);
        var match = Regex.Match(page, "name=\"RemoveRule\"[^>]*value=\"([^\"]+)\"");
        Assert.True(match.Success);
        var token = WebUtility.HtmlDecode(match.Groups[1].Value);
        var current = await Db.Set<StorageAccount>().AsNoTracking().SingleAsync(a => a.Id == account.Id);
        var removal = fields[..^4];
        removal[2] = ("Input.Version", current.Version);
        using var otherSession = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false })
            { BaseAddress = browser.BaseAddress };
        async Task<HttpResponseMessage> OtherSessionPost(string route, params (string Key, object Value)[] posted)
        {
            var html = await otherSession.GetStringAsync("/resource-groups/create");
            var verification = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");
            Assert.True(verification.Success);
            var values = posted.ToDictionary(f => f.Key, f => f.Value.ToString()!);
            values["__RequestVerificationToken"] = verification.Groups[1].Value;
            return await otherSession.PostAsync(route, new FormUrlEncodedContent(values));
        }
        using var sameUser = await OtherSessionPost("/training-identity", ("user",user), ("operation","select"));
        Assert.Equal(HttpStatusCode.Redirect, sameUser.StatusCode);
        using var transferred = await OtherSessionPost(account.Route, [.. removal, ("RemoveRule", token)]);
        Assert.Equal(HttpStatusCode.OK, transferred.StatusCode);
        Assert.Single(await links.ToListAsync());
        var successBefore = await Db.ManagementEvents.AsNoTracking().CountAsync(e => e.ResourceId == account.ArmId &&
            e.Operation == "Microsoft.Storage/storageAccounts/write" && e.Status == "Succeeded");
        var staleAccount = removal.ToArray();
        staleAccount[2] = ("Input.Version", account.Version);
        using var staleRemoval = await Post(account.Route, [.. staleAccount, ("RemoveRule", token)]);
        Assert.Equal(HttpStatusCode.OK, staleRemoval.StatusCode);
        Assert.Single(await links.ToListAsync());
        using var corrupt = await Post(account.Route, [.. removal, ("RemoveRule", token + "!")]);
        Assert.Equal(HttpStatusCode.OK, corrupt.StatusCode);
        Assert.Single(await links.ToListAsync());

        (string Key, object Value)[] forgedPerformance = [.. removal, ("Input.Account.Performance", "Unsupported")];
        using var hiddenChange = await Post(account.Route, forgedPerformance);
        Assert.Equal(HttpStatusCode.OK, hiddenChange.StatusCode);
        Assert.Equal(current.Version, (await Db.Set<StorageAccount>().AsNoTracking().SingleAsync(a => a.Id == account.Id)).Version);
        var assignment = Assert.Single(await Iam.Direct(group));
        await Iam.Remove(group.Id, group.ArmId, new Dictionary<Guid, Guid> { [assignment.Id] = assignment.Version });
        using var revoked = await Post(account.Route, [.. removal, ("RemoveRule", token)]);
        Assert.Equal(HttpStatusCode.Forbidden, revoked.StatusCode);
        Assert.Single(await links.ToListAsync());
        await Grant(group, user, "Contributor");
        var second = await Service<DirectoryService>().Save(new(){ LocalName="alternate104", DisplayName="alternate104",
            Domain="azurescopelab.onmicrosoft.com" });
        await Grant(group, second.Id, "Contributor");
        await Grant(await Iam.Scope(subscription), second.Id, "Reader");
        using var switched = await OtherSessionPost("/training-identity", ("user", second.Id), ("operation", "select"));
        Assert.Equal(HttpStatusCode.Redirect, switched.StatusCode);
        using var wrongIdentity = await OtherSessionPost(account.Route, [.. removal, ("RemoveRule", token)]);
        Assert.Equal(HttpStatusCode.OK, wrongIdentity.StatusCode);
        Assert.Single(await links.ToListAsync());
        var inherited = await otherSession.GetStringAsync(blade);
        Assert.Contains("RemoveRule", inherited);
        Assert.Contains(network.Name, inherited);
        var subScope = await Iam.Scope(subscription);
        var alternateReader = Assert.Single(await Iam.Direct(subScope), g => g.PrincipalId == second.Id);
        await Iam.Remove(subscription, subScope.ArmId,
            new Dictionary<Guid, Guid> { [alternateReader.Id] = alternateReader.Version });
        var restricted = await otherSession.GetStringAsync(blade);
        Assert.DoesNotContain("RemoveRule", restricted);
        Assert.DoesNotContain(network.Name, restricted);
        Assert.DoesNotContain(child.Id.ToString(), restricted);
        var direct = await Iam.Direct(networkScope);
        await Iam.Remove(network.Id, networkScope.ArmId, direct.ToDictionary(g => g.Id, g => g.Version));
        // Subscription Reader still permits discovery. Withdraw it too before testing loss of read.
        var reader = Assert.Single(await Iam.Direct(subScope), g => g.PrincipalId == user);
        await Iam.Remove(subscription, subScope.ArmId, new Dictionary<Guid, Guid> { [reader.Id] = reader.Version });
        using var lostRead = await Post(account.Route, [.. removal, ("RemoveRule", token)]);
        Assert.Equal(HttpStatusCode.OK, lostRead.StatusCode);
        Assert.DoesNotContain(child.Id.ToString(), await lostRead.Content.ReadAsStringAsync());
        Assert.Single(await links.ToListAsync());
        await Grant(networkScope, user, "Network Contributor");
        await Grant(subScope, user, "Reader");
        using var removed = await Post(account.Route, [.. removal, ("RemoveRule", token)]);
        Assert.Equal(HttpStatusCode.Redirect, removed.StatusCode);
        Assert.Empty(await links.ToListAsync());
        using var repeated = await Post(account.Route, [.. removal, ("RemoveRule", token)]);
        Assert.NotEqual(HttpStatusCode.Redirect, repeated.StatusCode);
        var successful = await Db.ManagementEvents.AsNoTracking().Where(e => e.ResourceId == account.ArmId &&
            e.Operation == "Microsoft.Storage/storageAccounts/write" && e.Status == "Succeeded").ToListAsync();
        Assert.Equal(successBefore + 1, successful.Count);
        Assert.Equal(2, successful.Count(e => e.Caller.Contains(user.ToString(), StringComparison.OrdinalIgnoreCase)));
        Assert.Equal(successful.Count, successful.Select(e => e.CorrelationId).Distinct().Count());
        Assert.Empty(await links.ToListAsync());
    }

    [Fact]
    public async Task MissingCommandMappingCannotProduceAnAtomicGrant()
    {
        var (_, group) = await Setup("missingcommand");
        var operation = ApplicationOperations.Primary("Compute", "Unregistered");
        Assert.Null(operation);
        var plan = await Service<IAuthorizationRequirementResolver>().Resolve(
            group.Subscription.TenantId, new(Workflow.Atomic, group.Id, operation));
        Assert.NotNull(plan.Invalid);
        Assert.Empty(plan.Requirements);
    }

    [Fact]
    public async Task OnlyReadableNetworksReachTheSecondInventoryPage()
    {
        var (user, group) = await Setup("pagedreader");
        var sibling = await Service<ResourceGroups>().Create(new(group.Subscription.Id, "rg-paged-hidden", "eastus", []));
        await Grant(group, user, "Reader");
        var networks = Service<Networks>();
        for (var i = 0; i < 52; i++)
        {
            var parent = i % 2 == 0 ? group.Id : sibling.GroupId!.Value;
            await networks.Create(new(false, group.Subscription.Id, parent, $"nsg-paged-{i:D2}", "eastus", "", [], []));
        }
        var html = await browser.GetStringAsync("/services/all-resources");
        Assert.Contains("data-page-size=\"25\"", html);
        var rows = Regex.Matches(html, "<tr data-resource-row[^>]*>").Select(m => m.Value).ToArray();
        Assert.Equal(26, rows.Length);
        for (var i = 0; i < rows.Length; i++)
            Assert.Contains($"nsg-paged-{2*i:D2}", rows[i]);
        Assert.DoesNotContain("rg-paged-hidden", html);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task InvalidatedNetworkAdministratorCannotSubmitOutstandingCreate(bool deleted)
    {
        var (user, group) = await Setup(deleted ? "deletedadmin" : "disabledadmin");
        await Grant(group, user, "Network Contributor");
        var token = await Token();
        var person = await Db.Set<AzureScope.Core.Identity.DirectoryUser>().SingleAsync(u => u.Id == user);
        if (deleted) person.DeletedUtc = DateTime.UtcNow;
        else person.Enabled = false;
        person.Version = Guid.NewGuid();
        await Db.SaveChangesAsync();

        using var response = await browser.PostAsync("/network/create/nsg", new FormUrlEncodedContent(
            new Dictionary<string,string> {
                ["__RequestVerificationToken"] = token, ["action"] = "Create",
                ["Name"] = "nsg-invalidated", ["Location"] = "eastus",
                ["GroupId"] = group.Id.ToString(), ["SubscriptionId"] = group.Subscription.Id.ToString()
            }));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Recovery required", await browser.GetStringAsync("/"));
        Assert.False(await Db.Set<NetworkResource>().AnyAsync(n => n.GroupId == group.Id));
    }

    [Theory]
    [InlineData("Reader")]
    [InlineData("Owner")]
    [InlineData("Contributor")]
    public async Task AzureRolesCannotDeleteDirectoryUsers(string role)
    {
        var (user, group) = await Setup("directory" + role.ToLowerInvariant());
        await Grant(await Iam.Scope(group.Subscription.Id), user, role);
        using var membership = await Post("/entra/groups", ("operation", "Remove members"), ("id", user));
        Assert.Equal(HttpStatusCode.Forbidden, membership.StatusCode);
        Assert.Contains("Training Operator required", await membership.Content.ReadAsStringAsync());
        using var result = await Post("/entra/users", ("operation", "Delete user"), ("id", user));
        Assert.Equal(HttpStatusCode.Forbidden, result.StatusCode);
        Assert.Contains("Training Operator required", await result.Content.ReadAsStringAsync());
    }

    [Theory]
    [InlineData("subscription")]
    [InlineData("group")]
    [InlineData("resource")]
    [InlineData("none")]
    public async Task ReaderInventoryFollowsScope(string level)
    {
        var (user, group) = await Setup("inventory" + level);
        var other = new Subscription { TenantId = group.Subscription.TenantId, Name = "Other " + level,
            TrainingKey = "other-" + level };
        Db.Add(other);
        await Db.SaveChangesAsync();
        var groups = Service<ResourceGroups>();
        var sibling = await groups.Create(new(group.Subscription.Id, "rg-sibling-" + level, "eastus", []));
        var foreign = await groups.Create(new(other.Id, "rg-foreign-" + level, "eastus", []));
        var networks = Service<Networks>();
        var ids = new[] { group.Id, group.Id, sibling.GroupId!.Value, foreign.GroupId!.Value };
        var expected = level switch { "subscription" => 3, "group" => 2, "resource" => 1, _ => 0 };
        var items = new List<NetworkResource>();
        for (var i = 0; i < ids.Length; i++)
        {
            var item = await networks.Create(new(false, i == 3 ? other.Id : group.Subscription.Id,
                ids[i], $"nsg-{level}-{i}", "eastus", "", [], []));
            items.Add(await Db.Set<NetworkResource>().AsNoTracking().SingleAsync(n => n.Id == item.Id));
        }
        if (level != "none")
        {
            var target = level switch
            {
                "subscription" => group.Subscription.Id,
                "group" => group.Id,
                _ => items[0].Id
            };
            await Grant(await Iam.Scope(target), user, "Reader");
        }
        var html = await browser.GetStringAsync("/services/all-resources");
        for (var i = 0; i < items.Count; i++)
        {
            Assert.Equal(i < expected, html.Contains(items[i].Name));
            using var detail = await browser.GetAsync((await Iam.Scope(items[i].Id)).Route);
            Assert.Equal(i < expected ? HttpStatusCode.OK : HttpStatusCode.NotFound, detail.StatusCode);
            if (i >= expected) Assert.DoesNotContain(items[i].Name, await detail.Content.ReadAsStringAsync());
        }
    }

    [Fact]
    public async Task SubscriptionContributorCannotCreateAcrossSubscriptions()
    {
        var (user, group) = await Setup("foreignwrite");
        var other = new Subscription { TenantId = group.Subscription.TenantId, Name = "Separate lab",
            TrainingKey = "foreignwrite" };
        Db.Add(other);
        await Db.SaveChangesAsync();
        var foreign = await Service<ResourceGroups>().Create(new(other.Id, "rg-foreignwrite", "eastus", []));
        await Grant(await Iam.Scope(group.Subscription.Id), user, "Network Contributor");
        var before = await Db.Deployments.CountAsync();
        using var denied = await Post("/network/create/nsg", ("Name", "nsg-foreignwrite"),
            ("GroupId", foreign.GroupId!.Value), ("SubscriptionId", other.Id), ("Location", "eastus"), ("action", "Create"));
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        Assert.Contains("AuthorizationFailed", await denied.Content.ReadAsStringAsync());
        Assert.False(await Db.Set<NetworkResource>().AnyAsync(n => n.GroupId == foreign.GroupId));
        Assert.Equal(before, await Db.Deployments.CountAsync());
        using var allowed = await Post("/network/create/nsg", ("Name", "nsg-localwrite"),
            ("GroupId", group.Id), ("SubscriptionId", group.Subscription.Id), ("Location", "eastus"), ("action", "Create"));
        Assert.Equal(HttpStatusCode.Redirect, allowed.StatusCode);
        Assert.True(await Db.Set<NetworkResource>().AnyAsync(n => n.GroupId == group.Id && n.Name == "nsg-localwrite"));
    }

    [Fact]
    public async Task NetworkCreationReviewDoesNotSurviveRevocationAndFailureIsAudited()
    {
        var (user, group) = await Setup("networkreview");
        await Grant(group,user,"Network Contributor");
        var fields = new (string,object)[] { ("Name","nsg-before-revoke"), ("GroupId",group.Id),
            ("Location","eastus"), ("SubscriptionId",group.Subscription.Id) };
        using var review = await Post("/network/create/nsg", [..fields,("action","Review + create")]);
        Assert.Contains("Validation passed", await review.Content.ReadAsStringAsync());
        var assignment = Assert.Single(await Iam.Direct(group));
        await Iam.Remove(group.Id,group.ArmId,new Dictionary<Guid,Guid>{{assignment.Id,assignment.Version}});
        var deployments = await Db.Deployments.CountAsync();
        for (int attempt=0; attempt<2; attempt++)
        {
            using var result = await Post("/network/create/nsg", [..fields,("action","Create")]);
            Assert.Equal(HttpStatusCode.Forbidden,result.StatusCode);
            Assert.Contains("AuthorizationFailed",await result.Content.ReadAsStringAsync());
        }
        Assert.False(await Db.Set<NetworkResource>().AnyAsync(n=>n.GroupId==group.Id));
        Assert.Equal(deployments,await Db.Deployments.CountAsync());
        Assert.Equal(2,await Db.ManagementEvents.CountAsync(e=>e.GroupName==group.Name && e.Status=="Failed" && e.Caller.Contains(user.ToString())));
        await Grant(group,user,"Network Contributor");
        using var allowed = await Post("/network/create/nsg", [..fields,("action","Create")]);
        Assert.Equal(HttpStatusCode.Redirect,allowed.StatusCode);
        Assert.True(await Db.Set<NetworkResource>().AnyAsync(n=>n.GroupId==group.Id));
    }

    [Fact]
    public async Task VmResourceGrantControlsDiscoveryExecutionAndUnresolvedBranches()
    {
        var (user,group) = await Setup("vmexecution");
        var network = await Service<Networks>().Create(new(true,group.Subscription.Id,group.Id,"vnet-vm","eastus",
            "10.0.0.0/16",[new("training","10.0.1.0/24")],[]));
        var input = new ComputeInput{Group=group.Id,Subscription=group.Subscription.Id,Subnet=network.Subnets[0].Id,Name="vm-evidence"};
        var vm = await Service<ComputeService>().Create("virtual-machines",input);
        var vmScope=await Iam.Scope(vm.Id);
        var cs=Service<ComputeService>();
        await cs.Apply(vm.Id,"Stop",new(){Version=vm.Version});
        await Grant(vmScope,user,"Reader");
        var body=await browser.GetStringAsync("/services/all-resources");
        Assert.Contains("vm-evidence",body);
        Assert.DoesNotContain("vm-evidence-OS",body);
        Assert.DoesNotContain("vnet-vm",body);
        Assert.Equal(HttpStatusCode.NotFound,(await browser.GetAsync(network.Route)).StatusCode);
        var version = await Db.Set<VirtualMachine>().AsNoTracking().Where(v=>v.Id==vm.Id).Select(v=>v.Version).SingleAsync();
        using var spoofed = await Post(vm.Route, ("action", "Start"), ("Input.Version", version),
            ("user", Guid.NewGuid()), ("Mode", "TrainingOperator"), ("Caller", "Training Operator"));
        Assert.Equal(HttpStatusCode.Forbidden, spoofed.StatusCode);
        Assert.Contains("AuthorizationFailed", await spoofed.Content.ReadAsStringAsync());
        Assert.Equal(version, await Db.Set<VirtualMachine>().AsNoTracking()
            .Where(v => v.Id == vm.Id).Select(v => v.Version).SingleAsync());

        var privileged = await Service<DirectoryService>().Save(new(){ LocalName="vmprivileged",
            DisplayName="VM Privileged", Domain="azurescopelab.onmicrosoft.com" });
        await Grant(group, privileged.Id, "Owner");
        var deployments = await Db.Deployments.CountAsync();
        var disks = await Db.Set<ManagedDisk>().Where(d => d.ParentId == vm.Id).Select(d => d.Id).ToListAsync();
        Assert.NotEmpty(disks);
        foreach (var action in new[] { "Start", "Restart", "Stop", "Delete" })
        {
            using var forged = await Post(vm.Route, ("action", action), ("Input.Version", version),
                ("Input.Confirm", vm.Name), ("user", privileged.Id), ("Caller", privileged.Id));
            Assert.Equal(HttpStatusCode.Forbidden, forged.StatusCode);
            Assert.Contains("AuthorizationFailed", await forged.Content.ReadAsStringAsync());
            var saved = await Db.Set<VirtualMachine>().AsNoTracking().SingleAsync(v => v.Id == vm.Id);
            Assert.Equal(version, saved.Version);
            Assert.Equal("Stopped (deallocated)", saved.Power);
            Assert.Equal(deployments, await Db.Deployments.CountAsync());
            Assert.Equal(disks.Order(), (await Db.Set<ManagedDisk>().Where(d => d.ParentId == vm.Id)
                .Select(d => d.Id).ToListAsync()).Order());
        }

        using var denied = await Post(vm.Route,("action","Start"),("Input.Version",version));
        Assert.Equal(HttpStatusCode.Forbidden,denied.StatusCode);
        Assert.Contains("virtualMachines/start/action",await denied.Content.ReadAsStringAsync());
        await Grant(vmScope,user,"Contributor");
        using var allowed = await Post(vm.Route,("action","Start"),("Input.Version",version));
        Assert.Equal(HttpStatusCode.Redirect,allowed.StatusCode);
        var current = await Db.Set<VirtualMachine>().AsNoTracking().SingleAsync(v=>v.Id==vm.Id);
        Assert.Equal("Running",current.Power);
        Assert.True(await Db.ManagementEvents.AnyAsync(e=>e.ResourceId==vm.ArmId && e.Caller.Contains(user.ToString()) && e.Operation.EndsWith("start/action") && e.Status=="Succeeded"));
        using var stale = await Post(vm.Route,("action","Stop"),("Input.Version",version));
        Assert.Contains("Resource changed",await stale.Content.ReadAsStringAsync());
        Assert.Equal(current.Version,await Db.Set<VirtualMachine>().AsNoTracking().Where(v=>v.Id==vm.Id).Select(v=>v.Version).SingleAsync());
        await Grant(group,user,"Owner");
        using var blocked = await Post(vm.Route,("action","Delete"),("Input.Confirm",vm.Name),("Input.Version",current.Version));
        Assert.Equal(HttpStatusCode.Forbidden,blocked.StatusCode);
        Assert.Contains("Simulation limitation",await blocked.Content.ReadAsStringAsync());
        Assert.Equal(current.Version,await Db.Set<VirtualMachine>().AsNoTracking().Where(v=>v.Id==vm.Id).Select(v=>v.Version).SingleAsync());
        using var unknown = await Post(vm.Route,("action","UndefinedCommand"),("Input.Version",current.Version));
        Assert.Equal(HttpStatusCode.Forbidden,unknown.StatusCode);
        Assert.True(await Db.Set<ManagedDisk>().AnyAsync(d=>d.ParentId==vm.Id));
    }

    [Fact]
    public async Task LinkedPeeringRequiresBothNetworksAndPreservesVersionsOnDenial()
    {
        var (user,group) = await Setup("linkedexec");
        var service = Service<Networks>();
        var first = await service.Create(new(true,group.Subscription.Id,group.Id,"left","eastus","10.1.0.0/16",[new("s","10.1.0.0/24")],[]));
        var second = await service.Create(new(true,group.Subscription.Id,group.Id,"right","eastus","10.2.0.0/16",[new("s","10.2.0.0/24")],[]));
        await Grant(await Iam.Scope(first.Id),user,"Network Contributor");
        var fields = new (string,object)[]{("action","Peer"),("Input.Target",second.Id),("Input.Version",first.Version),
            ("Input.Name","to-right"),("Input.RemoteName","to-left")};
        using var denied = await Post(first.Route,fields);
        Assert.Contains("LinkedAuthorizationFailed",await denied.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.Forbidden,denied.StatusCode);
        var ids = new[]{first.Id,second.Id};
        Assert.Equal(0,await Db.Set<Peering>().CountAsync(p=>ids.Contains(p.RemoteId)));
        Assert.Equal(first.Version,await Db.Set<NetworkResource>().AsNoTracking().Where(n=>n.Id==first.Id).Select(n=>n.Version).SingleAsync());
        Assert.Equal(second.Version,await Db.Set<NetworkResource>().AsNoTracking().Where(n=>n.Id==second.Id).Select(n=>n.Version).SingleAsync());
        await Grant(await Iam.Scope(second.Id),user,"Network Contributor");
        using var allowed = await Post(first.Route,fields);
        Assert.Equal(HttpStatusCode.Redirect,allowed.StatusCode);
        Assert.Equal(2,await Db.Set<Peering>().CountAsync(p=>ids.Contains(p.RemoteId)));
    }

    [Fact]
    public async Task DynamicGroupCanDeleteWithUnreadChildrenAndStaleContentsAreRejected()
    {
        var (user, group) = await Setup("dynamicdelete");
        var directory = Service<DirectoryService>();
        var tenant = await directory.Tenant();
        var dynamic = await Service<GroupService>().Create(new(){Name="Deletion lab",Membership="Dynamic User",
            Rule="user.displayName -eq \"dynamicdelete\""},tenant.Version);
        var definition = new PortalRole(new("Scoped cleanup","Group confirmation and deletion",[group.ArmId],
            [new(["Microsoft.Resources/subscriptions/resourceGroups/read",ResourceGroups.DeleteOperation],[],[],[])]));
        var role = await Iam.SaveRole(group.Id,definition.Export());
        await Iam.Assign(group.Id,group.ArmId,role.Id,[dynamic.Id],null,false);
        var groupUrl=group.Route+"?section=delete";
        string Marker(string body) => Regex.Match(body,"name=\"marker\" value=\"([^\"]+)").Groups[1].Value;
        var first = await browser.GetStringAsync(groupUrl);
        var marker = Marker(first);
        Assert.NotEmpty(marker);
        await Service<Networks>().Create(new(false,group.Subscription.Id,group.Id,"restricted-child","eastus","",[],[]));
        var refreshed = await browser.GetStringAsync(groupUrl);
        Assert.DoesNotContain("restricted-child",refreshed);
        Assert.NotEqual(marker,Marker(refreshed));
        var url=group.Route+"?handler=Delete";
        var version=group.Group!.Version;
        using var unmapped = await Post(group.Route + "?handler=UnregisteredDelete",
            ("Version", version), ("confirmation", group.Name), ("marker", Marker(refreshed)));
        Assert.Equal(HttpStatusCode.Forbidden, unmapped.StatusCode);
        Assert.Contains("Training Operator required", await unmapped.Content.ReadAsStringAsync());
        Assert.True(await Db.Set<NetworkResource>().AnyAsync(n => n.GroupId == group.Id));

        using var stale=await Post(url,("Version",version),("confirmation",group.Name),("marker",marker));
        Assert.Contains("contents changed",await stale.Content.ReadAsStringAsync());
        Assert.True(await Db.Set<NetworkResource>().AnyAsync(n=>n.GroupId==group.Id));
        var revision=(await directory.Tenant()).Version;
        await Service<GroupService>().Change(dynamic.Id,revision,"Rule",[],new(){Name=dynamic.Name,
            Membership="Dynamic User",Rule="user.displayName -eq \"someone else\""});
        Assert.Equal(HttpStatusCode.NotFound,(await browser.GetAsync(groupUrl)).StatusCode);
        using var revoked=await Post(url,("Version",version),("confirmation",group.Name),("marker",Marker(refreshed)));
        Assert.Equal(HttpStatusCode.NotFound,revoked.StatusCode);
        await Iam.Assign(group.Id,group.ArmId,role.Id,[user],null,false);
        using var deleted=await Post(url,("Version",version),("confirmation",group.Name),("marker",Marker(refreshed)));
        Assert.Equal(HttpStatusCode.Redirect,deleted.StatusCode);
        Assert.False(await Db.Set<NetworkResource>().AnyAsync(n=>n.GroupId==group.Id));
    }

    [Fact]
    public async Task DefinitionManagementValidatesCallerScopesAndImmutableIds()
    {
        var (user,group)=await Setup("roleadmin");
        var route="/custom-roles/"+group.Id;
        var draft=new PortalRole(new("Local caretaker","Independent permission check",[group.ArmId],
            [new(["Microsoft.Network/networkSecurityGroups/read"],[],[],[])]));
        await Grant(group,user,"Reader");
        using var denied=await Post(route,("operation","save"),("document",draft.Export()));
        Assert.Equal(HttpStatusCode.Forbidden,denied.StatusCode);
        await Grant(group,user,"User Access Administrator");
        using var create=await Post(route,("operation","save"),("document",draft.Export()));
        Assert.Equal(HttpStatusCode.OK,create.StatusCode);
        var row=await Db.Set<CustomRole>().AsNoTracking().SingleAsync(r=>r.NameKey=="LOCAL CARETAKER");
        var target=route+"/"+row.Id;
        var expanded=new PortalRole(draft.Properties with {AssignableScopes=[group.ArmId,"/subscriptions/"+group.Subscription.Id]});
        using var blocked=await Post(target,("operation","save"),("document",expanded.Export()),("version",row.Version));
        Assert.Contains("Simulation limitation",await blocked.Content.ReadAsStringAsync());
        Assert.Equal(row.Version,await Db.Set<CustomRole>().AsNoTracking().Where(r=>r.Id==row.Id).Select(r=>r.Version).SingleAsync());
        using var immutable=await Post(route+"/"+Catalog.Roles[0].Id,("operation","save"),("document",draft.Export()),("version",row.Version));
        Assert.Equal(HttpStatusCode.BadRequest,immutable.StatusCode);
        var modified=new PortalRole(draft.Properties with {Description="Updated safely"});
        using var edit=await Post(target,("operation","save"),("document",modified.Export()),("version",row.Version));
        Assert.Equal(HttpStatusCode.OK,edit.StatusCode);
        var updated=await Db.Set<CustomRole>().AsNoTracking().SingleAsync(r=>r.Id==row.Id);
        Assert.Contains("Updated safely",updated.Json);
        using var delete=await Post(target,("operation","delete"),("version",updated.Version));
        Assert.Equal(HttpStatusCode.Redirect,delete.StatusCode);
        Assert.False(await Db.Set<CustomRole>().AnyAsync(r=>r.Id==row.Id));
    }

    [Theory]
    [InlineData("disks")]
    [InlineData("availability-sets")]
    [InlineData("public-ip-addresses")]
    [InlineData("network-interfaces")]
    public async Task CreateUpdateDeleteChecksTheActualResourceType(string service)
    {
        var (user,group)=await Setup("create"+service.Replace("-",""));
        await Grant(group,user,"Contributor");
        var vnet=await Service<Networks>().Create(new(true,group.Subscription.Id,group.Id,"local","eastus",
            "10.8.0.0/16",[new("web","10.8.1.0/24")],[]));
        var name="asset-"+service;
        using var create=await Post("/compute/create/"+service,("Input.Subscription",group.Subscription.Id),("Input.Group",group.Id),
            ("Input.Name",name),("Input.Subnet",vnet.Subnets[0].Id),("action","Create"));
        Assert.Equal(HttpStatusCode.Redirect,create.StatusCode);
        async Task<ComputeResource> Current() => await Db.Set<ComputeResource>().AsNoTracking().SingleAsync(r=>r.GroupId==group.Id && r.Name==name);
        var item=await Current();
        if (service=="disks")
        {
            using var expand=await Post(item.Route,("Input.Version",item.Version),("Input.GiB",160),("action","Expand"));
            Assert.Equal(HttpStatusCode.Redirect,expand.StatusCode);
            Assert.Equal(160,((ManagedDisk)await Current()).GiB);
        }
        if (service=="network-interfaces")
        {
            var security=await Service<Networks>().Create(new(false,group.Subscription.Id,group.Id,"nsg-local","eastus","",[],[]));
            using var join=await Post(item.Route,("Input.Version",item.Version),("Input.Nsg",security.Id),("action","Security"));
            Assert.Equal(HttpStatusCode.Redirect,join.StatusCode);
            Assert.Equal(security.Id,((Nic)await Current()).NsgId);
            var grant=Assert.Single(await Iam.Direct(group));
            await Iam.Remove(group.Id,group.ArmId,new Dictionary<Guid,Guid>{{grant.Id,grant.Version}});
            var before=(Nic)await Current();
            using var deny=await Post(item.Route,("Input.Version",before.Version),("action","Ip"),("Input.Subnet",before.SubnetId),
                ("Input.Static",true),("Input.Address","10.8.1.23"));
            Assert.Equal(HttpStatusCode.Forbidden,deny.StatusCode);
            var after=(Nic)await Current();
            Assert.Equal((before.Version,before.PrivateIp,before.NsgId),(after.Version,after.PrivateIp,after.NsgId));
            await Grant(group,user,"Contributor");
        }
        item=await Current();
        using var delete=await Post(item.Route,("Input.Version",item.Version),("action","Delete"),("Input.Confirm",name));
        Assert.Equal(HttpStatusCode.Redirect,delete.StatusCode);
        Assert.False(await Db.Set<ComputeResource>().AnyAsync(r=>r.Id==item.Id));
    }

    [Fact]
    public async Task MissingRoleDefinitionIsIndeterminateAndCannotExecute()
    {
        var (user,group)=await Setup("unresolvedgrant");
        await Grant(group,user,"Contributor");
        Db.Set<RoleAssignment>().Add(new(){TenantId=group.Subscription.TenantId,SubscriptionId=group.Subscription.Id,
            GroupId=group.Id,Scope=group.ArmId,ScopeType=group.Type,RoleId=Guid.NewGuid(),PrincipalId=user,PrincipalType="User"});
        await Db.SaveChangesAsync();
        using var result=await Post("/network/create/nsg",("Name","blocked"),("GroupId",group.Id),
            ("SubscriptionId",group.Subscription.Id),("Location","eastus"),("action","Create"));
        Assert.Equal(HttpStatusCode.Forbidden,result.StatusCode);
        Assert.Contains("Simulation limitation",await result.Content.ReadAsStringAsync());
        Assert.False(await Db.Set<NetworkResource>().AnyAsync(n=>n.GroupId==group.Id));
    }

    [Fact]
    public async Task ChildRuleGrantCannotDeleteParentOrWriteAnUnrelatedSubnet()
    {
        var (user,group)=await Setup("ruletarget");
        var networks=Service<Networks>();
        var sg=await networks.Create(new(false,group.Subscription.Id,group.Id,"security","eastus","",[],[]));
        var vnet=await networks.Create(new(true,group.Subscription.Id,group.Id,"vnet","eastus","10.4.0.0/16",[new("web","10.4.1.0/24")],[]));
        await Grant(group,user,"Reader");
        var rule=new (string,object)[]{("action","Rule"),("Source","Any"),("Destination","Any"),("Input.Version",sg.Version),
            ("Input.Rule.Name","AllowWeb"),("Input.Rule.Priority",250),("Input.Rule.DestinationPorts","443")};
        using var reader=await Post(sg.Route,rule);
        Assert.Equal(HttpStatusCode.Forbidden,reader.StatusCode);
        var draft=new PortalRole(new("Rule editor","Single NSG child action",[group.ArmId],
            [new(["Microsoft.Network/networkSecurityGroups/securityRules/write"],[],[],[])]));
        var definition=await Iam.SaveRole(group.Id,draft.Export());
        await Iam.Assign(sg.Id,sg.ArmId,definition.Id,[user],null,false);
        using var allowed=await Post(sg.Route,rule);
        Assert.Equal(HttpStatusCode.Redirect,allowed.StatusCode);
        Assert.True(await Db.Set<SecurityRule>().AnyAsync(r=>r.ParentId==sg.Id && r.Name=="AllowWeb"));
        using var parent=await Post(sg.Route,("action","Delete"),("Input.Confirm",sg.Name),("Input.Version",sg.Version));
        Assert.Equal(HttpStatusCode.Forbidden,parent.StatusCode);
        using var subnet=await Post(vnet.Route,("action","Subnet"),("Input.Version",vnet.Version),
            ("Input.Child",vnet.Subnets[0].Id),("Input.Prefix","10.4.1.0/25"));
        Assert.Equal(HttpStatusCode.Forbidden,subnet.StatusCode);
        Assert.Equal("10.4.1.0/24",await Db.Set<Subnet>().AsNoTracking().Where(s=>s.Id==vnet.Subnets[0].Id).Select(s=>s.Prefix).SingleAsync());
        var before=await Db.Deployments.CountAsync();
        using var forged=await Post("/compute/create/virtual-machines",("action","Create"),("Input.Group",group.Id),
            ("Input.Subscription",Guid.NewGuid()),("Input.Name","unexpected"),("Input.Subnet",vnet.Subnets[0].Id));
        Assert.Equal(HttpStatusCode.BadRequest,forged.StatusCode);
        Assert.False(await Db.Set<VirtualMachine>().AnyAsync(r=>r.GroupId==group.Id));
        Assert.Equal(before,await Db.Deployments.CountAsync());
    }

    [Fact]
    public async Task NetworkPracticeDnsMutationRejectsPreviewIdentity()
    {
        await Setup("networkdns104");
        using var response = await Post("/network-watcher?handler=Dns",("operation","Attach"),("integration","new"));
        Assert.Equal(HttpStatusCode.Forbidden,response.StatusCode);
    }

    [Fact]
    public async Task NetworkPracticeRejectsPreviewIdentityBeforeResourceLookup()
    {
        await Setup("networkexam104");
        using var read = await browser.GetAsync("/network-watcher");
        Assert.Equal(HttpStatusCode.Forbidden,read.StatusCode);
        using var write = await Post("/network-watcher",("action","ASG"),("label","blocked"));
        Assert.Equal(HttpStatusCode.Forbidden,write.StatusCode);
    }

    [Fact]
    public async Task ComputeEssentialsPreviewCannotCreateScaleSet()
    {
        await Setup("vmsetlab3a");
        using var response = await Post("/compute/create/scale-sets",("action","Create"),("Input.Name","denied"));
        Assert.Equal(HttpStatusCode.Forbidden,response.StatusCode);
    }

    [Fact]
    public async Task HostingPreviewCannotCreateRegistry()
    {
        await Setup("hostinglab3b");
        using var response = await Post("/compute/create/container-registries", ("action", "Create"), ("Input.Name", "denied"));
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
