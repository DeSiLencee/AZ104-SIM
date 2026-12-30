using AzureScope.Core.Compute;
using AzureScope.Simulation.Compute;

namespace AzureScope.Web.Portal;

public static class StorageNavigation
{
    public static List<BladeGroup> Menu(StorageAccount account, string active)
    {
        BladeLink Tab(string label) => new(label, account.Route + "?tab=" + Uri.EscapeDataString(label), label == active);
        BladeLink Page(string label, string path) => new(label, account.Route + path, label == active);
        List<BladeGroup> groups = [new("General", [Tab("Overview"), Tab("Activity log"), Tab("Access control (IAM)"), Tab("Tags")])];
        List<BladeLink> data = [];
        if (StoragePolicy.Capabilities(account.Settings).Blobs)
            data.Add(Page("Containers","/data/blobs"));
        if (account.Settings is { Performance: "Standard", Kind: "StorageV2" } or { Performance: "Premium", Kind: "FileStorage" })
            data.Add(Page("Classic file shares","/data/files"));
        if (data.Count > 0) groups.Add(new("Data storage",data));
        groups.Add(new("Security + networking",[Tab("Networking"),Page("Access keys","/practice/keys"),Page("Shared access signature","/practice/sas"),Tab("Encryption")]));
        groups.Add(new("Training exercises",[Page("Storage Explorer and AzCopy","/practice/transfer"),
            Page("Identity-based access","/practice/files"),Page("Customer-managed keys","/practice/encryption")]));
        List<BladeLink> management = [Tab("Redundancy"),Tab("Data protection")];
        if (account.Settings is { Kind: "StorageV2", Performance: "Standard", Hns: false })
        {
            management.Add(Page("Lifecycle management","/policies/lifecycle"));
            management.Add(Page("Object replication","/policies/replication"));
        }
        groups.Add(new("Data management",management));
        groups.Add(new("Settings",[Tab("Configuration"),Tab("Properties"),Tab("Deployments")]));
        return groups;
    }
}
