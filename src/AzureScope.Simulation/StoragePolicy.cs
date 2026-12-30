using AzureScope.Core.Compute;
using AzureScope.Core.Networking;

namespace AzureScope.Simulation.Compute;

public static class StoragePolicy
{
    public sealed record Profile(string Performance, string Kind, string Label, string Services,
        string[] Redundancies, bool Lake, bool BlobPolicy, string[] Tiers);

    public static readonly Profile[] Profiles =
    [
        new("Standard", "StorageV2", "General-purpose v2", "Blob, File, Queue, Table",
            ["LRS", "ZRS", "GRS", "GZRS"], true, true, ["Hot", "Cool", "Cold"]),
        new("Premium", "BlockBlobStorage", "Block blobs", "Block and append blobs",
            ["LRS", "ZRS"], true, true, []),
        new("Premium", "FileStorage", "File shares", "Azure Files", ["LRS", "ZRS"], false, false, []),
        new("Premium", "StorageV2", "Page blobs", "Page blobs", ["LRS"], false, false, [])
    ];

    public static Profile? Find(StorageSettings settings) =>
        Profiles.SingleOrDefault(p => p.Performance == settings.Performance && p.Kind == settings.Kind);

    public static Profile Resolve(StorageSettings settings) => Find(settings)
        ?? throw new NetworkError("Choose a supported account type for the selected performance.");

    public static readonly string[] Geographic = ["GRS", "GZRS"];
    public static readonly string[] NfsRedundancies = ["LRS", "ZRS"];

    public static StorageSettings GeographicChange(StorageSettings current, string redundancy, bool readAccess, string region)
    {
        var zonal = current.Redundancy is "ZRS" or "GZRS";
        if (current.Performance != "Standard" || current.Kind != "StorageV2" || current.Nfs ||
            (zonal ? redundancy is not ("ZRS" or "GZRS") : redundancy is not ("LRS" or "GRS")))
            throw new NetworkError("Choose a supported geo-replication change within the same zone configuration.");
        var proposed = current with { Redundancy = redundancy, ReadAccess = readAccess };
        Validate(proposed, region);
        if (proposed == current) throw new NetworkError("Select a different redundancy setting.");
        return proposed;
    }

    public static StorageSettings SecondaryRead(StorageSettings current, bool enabled, string region)
    {
        if (!Geographic.Contains(current.Redundancy))
            throw new NetworkError("Secondary read access requires GRS or GZRS.");
        if (current.ReadAccess == enabled)
            throw new NetworkError("Select a different secondary read access setting.");
        var proposed = current with { ReadAccess = enabled };
        Validate(proposed, region);
        return proposed;
    }

    public static void Validate(StorageSettings settings, string region)
    {
        if (region is not ("eastus" or "westeurope" or "westus" or "northeurope"))
            throw new NetworkError("Choose East US or West Europe for this offline profile.");
        if (settings.Preference is not ("Blobs" or "Files" or "Tables" or "Queues"))
            throw new NetworkError("Select a preferred storage type.");
        if (region == "westus" && settings.Redundancy is ("ZRS" or "GZRS"))
            throw new NetworkError("The local West US recovery profile supports LRS and GRS only.");
        var profile = Resolve(settings);
        if (!profile.Redundancies.Contains(settings.Redundancy) ||
            settings.ReadAccess && !Geographic.Contains(settings.Redundancy))
            throw new NetworkError("Check redundancy and secondary read access on Basics.");
        if (profile.Tiers.Length == 0 ? settings.Tier != null : !profile.Tiers.Contains(settings.Tier))
            throw new NetworkError("Select a supported default access tier only for Standard general-purpose v2.");
        if (!profile.Lake && settings.Hns)
            throw new NetworkError("Hierarchical namespace requires Standard general-purpose v2 or Premium block blobs.");
        if ((settings.Sftp || settings.Nfs) && !settings.Hns)
            throw new NetworkError("Enable hierarchical namespace before selecting SFTP or NFS v3.");
        if (settings.Nfs && !NfsRedundancies.Contains(settings.Redundancy))
            throw new NetworkError("This offline NFS v3 profile requires LRS or ZRS on Basics.");
        if (!profile.BlobPolicy && (settings.Anonymous || settings.BlobDays.HasValue))
            throw new NetworkError("This lab models anonymous access and blob retention for general-purpose v2 and block blobs only.");
        if (settings.CopyScope is not ("All" or "AAD" or "PrivateLink") ||
            !profile.BlobPolicy && settings.CopyScope != "All")
            throw new NetworkError("Select a supported permitted scope for copy operations.");
        if (settings.CrossTenant && (!profile.BlobPolicy || settings.Hns))
            throw new NetworkError("This lab models cross-tenant object replication preferences only for flat blob namespaces.");
        ValidateProtection(settings);
        if (settings.Tls != "1.2" || settings.Keys != "Microsoft")
            throw new NetworkError("This profile supports TLS 1.2 and Microsoft-managed keys.");
        settings.Firewall = StorageNetworkPolicy.Normalize(settings);
    }

    public sealed record ProtectionCapabilities(bool Blobs, bool Files, bool Tracking, bool Restore);

    public static ProtectionCapabilities Capabilities(StorageSettings settings) =>
        Capabilities(Resolve(settings), settings.Hns);

    public static ProtectionCapabilities Capabilities(Profile profile, bool hierarchical)
    {
        var tracking = profile.BlobPolicy && !hierarchical;
        return new(profile.BlobPolicy, profile.Performance == "Standard" || profile.Kind == "FileStorage",
            tracking, tracking && profile.Performance == "Standard");
    }

    public static void ValidateProtection(StorageSettings settings)
    {
        var support = Capabilities(settings);
        if ((settings.NeedsBlobWrite || settings.ImmutableVersions) && !support.Blobs)
            throw new NetworkError("Select general-purpose v2 or block blobs for blob protection.");
        if (settings.BlobDays is < 1 or > 365 || settings.ContainerDays is < 1 or > 365 ||
            settings.ShareDays is < 1 or > 365)
            throw new NetworkError("Soft delete retention must be 1–365 days.");
        if (settings.ShareDays.HasValue && !support.Files)
            throw new NetworkError("Choose general-purpose v2 or file shares for share retention.");
        if (!support.Tracking && (settings.Versioning || settings.ChangeFeed || settings.ImmutableVersions))
            throw new NetworkError("This lab requires a flat namespace for versioning, change feed and version-level immutability.");
        if (settings.ImmutableVersions && !settings.Versioning)
            throw new NetworkError("Version-level immutability requires blob versioning.");
        if (settings.ChangeFeedDays.HasValue && !settings.ChangeFeed)
            throw new NetworkError("Enable blob change feed or clear its retention period.");
        if (settings.ChangeFeedDays is < 1 or > 146000)
            throw new NetworkError("Change feed retention must be 1–146000 days or blank for indefinite retention.");
        if (settings.RestoreDays.HasValue && settings.ImmutableVersions)
            throw new NetworkError("Point-in-time restore is unavailable with version-level immutability support.");
        if (settings.RestoreDays is int days &&
            (!support.Restore || !settings.Versioning || !settings.ChangeFeed ||
             days is < 1 or > 360 || settings.BlobDays is not int retention || days >= retention))
            throw new NetworkError("Point-in-time restore requires Standard GPv2, versioning, change feed and a shorter window than blob soft delete (1–360 days).");
    }

    public static StorageSettings MergeProtection(StorageSettings current, StorageSettings input, ProtectionScope scope) =>
        scope switch
        {
            ProtectionScope.Both => input,
            ProtectionScope.Files => current with { ShareDays = input.ShareDays },
            ProtectionScope.Blobs => input with { ShareDays = current.ShareDays },
            _ => throw new NetworkError("Select a supported protection service.")
        };

    public static StorageSettings Protection(StorageSettings current, StorageSettings input)
    {
        var next = current with
        {
            BlobDays = input.BlobDays, ContainerDays = input.ContainerDays, ShareDays = input.ShareDays,
            Versioning = input.Versioning, ChangeFeed = input.ChangeFeed,
            ChangeFeedDays = input.ChangeFeedDays, RestoreDays = input.RestoreDays
        };
        if (input.ImmutableVersions != current.ImmutableVersions)
            throw new NetworkError("Version-level immutability support is creation only.");
        ValidateProtection(next);
        if (next == current) throw new NetworkError("No data protection changes to save.");
        return next;
    }

    public static void Configure(StorageAccount account, StorageSettings input)
    {
        var old = account.Settings;
        // The general configuration form omits firewall fields. A full DTO may echo them unchanged.
        if (input.Firewall != new StorageFirewall() && input.Firewall != old.Firewall)
            throw new NetworkError("Use Networking to change firewall settings.");
        if (input.BlobDays.HasValue && input.BlobDays != old.BlobDays)
            throw new NetworkError("Use Data protection to change retention.");
        input = input with { Firewall = old.Firewall, BlobDays = old.BlobDays, ContainerDays = old.ContainerDays,
            ShareDays = old.ShareDays, Versioning = old.Versioning, ChangeFeed = old.ChangeFeed,
            ChangeFeedDays = old.ChangeFeedDays,
            RestoreDays = old.RestoreDays, ImmutableVersions = old.ImmutableVersions };
        var next = old with
        {
            Secure = input.Secure, Anonymous = input.Anonymous,
            SharedKey = input.SharedKey, Entra = input.Entra, Tier = input.Tier,
            Sftp = input.Sftp,
            CopyScope = input.CopyScope, CrossTenant = input.CrossTenant
        };
        if (next != input.WithPractice(old.PracticeState)) throw new NetworkError("Only the displayed mutable account settings can be changed.");
        Validate(next, account.Location);
        account.Settings = next;
    }
}
