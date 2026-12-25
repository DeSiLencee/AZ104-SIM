using System.Net;
using System.Text.RegularExpressions;
using AzureScope.Simulation.Identity;
using AzureScope.Simulation.Iam;
using AzureScope.Core.Management;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AzureScope.Tests;

[Collection("Portal host")]

public sealed class IdentitySessionTests(PortalHost host) : IClassFixture<PortalHost>
{
    static readonly Regex Token = new("name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");
    private HttpClient Browser(CookieContainer cookies) =>
        new(new HttpClientHandler { CookieContainer = cookies, AllowAutoRedirect = false })
        { BaseAddress = host.Client.BaseAddress };
    private static Task<HttpResponseMessage> Post(HttpClient client, string url, params (string Key,string Value)[] values) =>
        client.PostAsync(url,new FormUrlEncodedContent(values.ToDictionary(x=>x.Key,x=>x.Value)));
    private static async Task<string> Form(HttpClient client,string url)
    {
        var html=await client.GetStringAsync(url);
        var token=Token.Match(html);
        Assert.True(token.Success,url);
        return WebUtility.HtmlDecode(token.Groups[1].Value);
    }

    [Fact]
    public async Task SwitchingRecoveryAndMutationBoundaryUseServerState()
    {
        using var a = Browser(new());
        using var b = Browser(new());
        using var scope = host.Services.CreateScope();
        var directory = scope.ServiceProvider.GetRequiredService<DirectoryService>();
        var user=await directory.Save(new(){LocalName="previewtest",Domain="azurescopelab.onmicrosoft.com",DisplayName="Preview User"});
        var iam=scope.ServiceProvider.GetRequiredService<IamService>();
        var management=scope.ServiceProvider.GetRequiredService<IManagementStore>();
        var subscription=await iam.Scope((await management.Subscriptions()).Single().Id);
        var owner=Catalog.Roles.Single(role=>role.Name=="Owner");
        await iam.Assign(subscription.Id,subscription.ArmId,owner.Id,[user.Id],null,true);
        var aStart=await Form(a,"/resource-groups/create");
        Assert.Contains("Training Operator",await b.GetStringAsync("/"));
        using var noToken=await Post(a,"/training-identity",("operation","select"),("user",user.Id.ToString()));
        Assert.Equal(HttpStatusCode.BadRequest,noToken.StatusCode);
        using var noRecovery=await Post(a,"/training-identity",("operation","recover"));
        Assert.Equal(HttpStatusCode.BadRequest,noRecovery.StatusCode);
        var token=await Form(a,"/training-identity?user="+user.Id);
        using var bad=await Post(a,"/training-identity",("operation","select"),("user",Guid.NewGuid().ToString()),("__RequestVerificationToken",token));
        Assert.Contains("unavailable for selection",await bad.Content.ReadAsStringAsync());
        using var switched=await Post(a,"/training-identity",("operation","select"),("user",user.Id.ToString()),("__RequestVerificationToken",token));
        Assert.Equal(HttpStatusCode.Redirect,switched.StatusCode);
        Assert.Contains("data-identity-mode=\"Preview\"",await a.GetStringAsync("/"));
        Assert.Contains("data-identity-mode=\"TrainingOperator\"",await b.GetStringAsync("/entra/overview"));
        Assert.Contains("Owner",await a.GetStringAsync(subscription.IamUrl+"&view=check&my=true"));
        using var repeated=await Post(a,"/training-identity",("operation","recover"),("__RequestVerificationToken",token));
        Assert.Equal(HttpStatusCode.BadRequest,repeated.StatusCode);

        var createToken = await Form(a, "/resource-groups/create");
        using var created = await Post(a, "/resource-groups/create", ("action","Create"), ("SubscriptionId",subscription.Id.ToString()),
            ("Name","rg-authorized-owner"), ("Location","eastus"), ("__RequestVerificationToken",createToken));
        Assert.Equal(HttpStatusCode.Redirect, created.StatusCode);
        Assert.Contains(await management.Groups(), g => g.Name == "rg-authorized-owner");
        foreach(var path in new[]{"/entra/users","/entra/groups","/services/subscriptions?handler=AddSecondary"})
        {
            var previewToken=await Form(a,"/training-identity");
            using var blocked=await Post(a,path,("__RequestVerificationToken",previewToken));
            Assert.Equal(HttpStatusCode.Forbidden,blocked.StatusCode);
            Assert.Contains("Training Operator required",await blocked.Content.ReadAsStringAsync());
        }
        await directory.Apply("Disable account",new Dictionary<Guid,Guid>{{user.Id,user.Version}});
        Assert.Contains("This user is disabled",await a.GetStringAsync("/"));
        token=await Form(a,"/training-identity");
        await directory.Apply("Enable account",new Dictionary<Guid,Guid>{{user.Id,user.Version}});
        Assert.Contains("Recovery required",await a.GetStringAsync("/"));
        using var recovered=await Post(a,"/training-identity",("operation","recover"),("__RequestVerificationToken",token),("returnTo","//external.invalid"));
        Assert.Equal("/",recovered.Headers.Location!.OriginalString);
        using var stale=await Post(a,"/resource-groups/create",("__RequestVerificationToken",aStart));
        Assert.Equal(HttpStatusCode.BadRequest,stale.StatusCode);
        Assert.Contains("data-identity-mode=\"TrainingOperator\"",await a.GetStringAsync("/"));
    }

    [Fact]
    public async Task InvalidOrMissingTicketCannotReuseOperatorForm()
    {
        var cookies=new CookieContainer();
        using var client=Browser(cookies);
        var stale=await Form(client,"/resource-groups/create");
        cookies.Add(host.Client.BaseAddress!,new Cookie("AzureScope.Training","invalid","/"));
        using var denied=await Post(client,"/resource-groups/create",("__RequestVerificationToken",stale));
        Assert.Equal(HttpStatusCode.BadRequest,denied.StatusCode);
        Assert.Contains("data-identity-mode=\"RecoveryRequired\"",await client.GetStringAsync("/"));
        var fresh=await Form(client,"/training-identity");
        using var recovered=await Post(client,"/training-identity",("__RequestVerificationToken",fresh),("operation","recover"));
        Assert.Equal(HttpStatusCode.Redirect,recovered.StatusCode);
        Assert.Contains("data-identity-mode=\"TrainingOperator\"",await client.GetStringAsync("/"));
    }
}
