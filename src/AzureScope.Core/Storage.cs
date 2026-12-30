using AzureScope.Core.Networking;

namespace AzureScope.Core.Compute;

// Uses the shared versioned ARM resource hierarchy and its IAM foreign key.
public sealed class StorageAccount : ComputeResource
{
    public StorageAccount() : base("account") { }
    public const string ResourceType = "Microsoft.Storage/storageAccounts";
    public override string Provider => ResourceType;
    public override string Service => "storage-accounts";
    public override string Type => "Storage account";
    public List<StorageSubnetRule> NetworkRules { get; } = [];
    public StorageSettings Settings { get; set; } = new();

    public static void ValidateAccountName(string name)
    {
        if (name is not { Length: >= 3 and <= 24 } || name.Any(c => !char.IsAsciiLetterLower(c) && !char.IsAsciiDigit(c)))
            throw new NetworkError("Storage account name must contain 3–24 lowercase letters or digits.");
    }
}

public sealed class StorageSubnetRule
{
    public Guid AccountId { get; init; }
    public Guid SubnetId { get; init; }
    public string Action => "Allow";
}

public sealed record StorageSettings
{
    [System.Text.Json.Serialization.JsonInclude]
    public string? PracticeState { get; private init; }
    public StorageSettings WithPractice(string? state) => this with { PracticeState = state };

    public string Preference { get; set; } = "Blobs";
    public string Performance { get; set; } = "Standard";
    public string Kind { get; set; } = "StorageV2";
    public string Redundancy { get; set; } = "GRS";
    public bool ReadAccess { get; set; } = true;
    public string? Tier { get; set; } = "Hot";
    public bool Secure { get; set; } = true;
    public bool Anonymous { get; set; }
    public bool SharedKey { get; set; } = true;
    public bool Entra { get; set; }
    public string Tls { get; set; } = "1.2";
    public string PublicAccess { get; set; } = "Enabled";
    public StorageFirewall Firewall { get; set; } = new();
    public string Routing { get; set; } = "Microsoft";
    public int? ContainerDays { get; set; }
    public int? ShareDays { get; set; }
    public bool Versioning { get; set; }
    public bool ChangeFeed { get; set; }
    public int? ChangeFeedDays { get; set; }
    public int? RestoreDays { get; set; }
    public bool ImmutableVersions { get; set; }
    [System.Text.Json.Serialization.JsonIgnore]
    public bool NeedsBlobWrite => BlobDays.HasValue || ContainerDays.HasValue || Versioning || ChangeFeed || ChangeFeedDays.HasValue || RestoreDays.HasValue;
    public int? BlobDays { get; set; }
    public string Keys { get; set; } = "Microsoft";
    public bool Infrastructure { get; set; }
    // Missing properties in earlier Settings JSON opt in to no additional features.
    public bool Hns { get; set; }
    public bool Sftp { get; set; }
    public bool Nfs { get; set; }
    public bool CrossTenant { get; set; }
    public string CopyScope { get; set; } = "All";
    public string Sku => Performance + "_" + (ReadAccess ? "RA" : "") + Redundancy;
}

// The settings JSON predating firewall support has no rules or explicit bypass.
public sealed record StorageFirewall
{
    public string DefaultAction { get; set; } = "Allow";
    public string? IpRules { get; set; }
    public bool AzureServices { get; set; }
    public bool Logging { get; set; }
    public bool Metrics { get; set; }
    public bool PublishMicrosoft { get; set; }
    public bool PublishInternet { get; set; }
}
