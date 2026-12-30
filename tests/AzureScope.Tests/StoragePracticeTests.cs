using AzureScope.Core.Compute;
using AzureScope.Simulation.Compute;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AzureScope.Tests;

public sealed partial class GroupTests
{
    [Fact]
    public async Task StoragePracticeRotationSurvivesReload()
    {
        var account = await DataAccount("examkeys104");
        var lab = StoragePractice.Load(account);
        lab.Switch(1);
        lab.Rotate(1);
        Assert.StartsWith("Denied",lab.ClientResult(true));
        lab.Switch(2);
        lab.Rotate(1);
        lab.Save(account);
        await db.SaveChangesAsync();
        await using var other = Open();
        var saved = StoragePractice.Load(await other.Set<StorageAccount>().SingleAsync(a => a.Id == account.Id));
        Assert.StartsWith("Allowed",saved.ClientResult(true));
        Assert.StartsWith("Denied",saved.ClientResult(false));
        Assert.Equal(lab.Display(1),saved.Display(1));
    }

    [Fact]
    public void StoragePracticePolicyRevocationAndSigningBoundaries()
    {
        var lab = StoragePractice.Load(new StorageAccount());
        var source = new StorageCollection();
        var other = new StorageCollection();
        var now = DateTimeOffset.UnixEpoch;
        var terms = new StoragePractice.Grant("read",now,now.AddHours(1));
        lab.Edit(source.Id,"reader",terms);
        StoragePractice.Ticket Issue(string kind,string? policy = null) =>
            lab.Issue(kind,source,1,policy,terms,true,null,now);
        string Read(StoragePractice.Ticket token) => lab.Check(token,source,"read",now,true,null,true);
        var linked = Issue("Service","reader");
        Assert.StartsWith("Allowed",Read(linked));
        Assert.Contains("wrong service",lab.Check(linked,other,"read",now,true,null,true));
        Assert.Contains("expired",lab.Check(linked,source,"read",terms.End,true,null,true));
        lab.Edit(source.Id,"reader",terms with { Rights="write" });
        Assert.Contains("insufficient",Read(linked));
        lab.Edit(source.Id,"reader",null);
        Assert.Contains("revoked",Read(linked));
        Assert.Throws<InvalidDataException>(() => Issue("Account","reader"));
        Assert.Throws<InvalidDataException>(() => Issue("User delegation","reader"));
        var account = Issue("Account");
        var delegated = Issue("User delegation");
        lab.Rotate(1);
        Assert.StartsWith("Denied",Read(account));
        Assert.StartsWith("Allowed",lab.Check(delegated,source,"read",now,true,null,false));
    }
}
