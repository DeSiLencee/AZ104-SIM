using System.Text.RegularExpressions;
using System.Text.Json;

namespace AzureScope.Core.Compute;

public sealed class StorageServiceScope
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid AccountId { get; set; }
    public bool Files { get; set; }
}

public sealed class StorageCollection
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid AccountId { get; set; }
    public Guid ServiceId { get; set; }
    public string? HoldTag { get; set; }
    public DateTime? RestoreStart { get; set; }
    public string? RootSquash { get; set; }
    public string Protocol { get; set; } = "SMB";
    public bool Files { get; set; }
    public string Name { get; set; } = "";
    public string Metadata { get; set; } = "{}";
    public string Access { get; set; } = "Private";
    public long QuotaBytes { get; set; }
    public Guid Version { get; set; } = Guid.NewGuid();
    public DateTime Created { get; set; }
    public DateTime? Expires { get; set; }
}

// Payload identity is private and local to its collection.
public sealed class StoragePayload
{
    public Guid CollectionId { get; set; }
    public Guid Id { get; set; } = Guid.NewGuid();
    public byte[] Bytes { get; set; } = [];
    public long Length { get; set; }
}

public sealed class StorageView
{
    public Guid CollectionId { get; set; }
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Kind { get; set; } = "Live";
    public DateTime Created { get; set; }
}

public sealed class StorageEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ObjectId { get; set; } = Guid.NewGuid();
    public Guid CollectionId { get; set; }
    public Guid ViewId { get; set; }
    public Guid? PayloadId { get; set; }
    public string Path { get; set; } = "";
    public string PathKey { get; set; } = "";
    public string Metadata { get; set; } = "{}";
    public string ContentType { get; set; } = "application/octet-stream";
    public long Length { get; set; }
    public string? Tier { get; set; }
    public string? PendingTier { get; set; }
    public bool Versioned { get; set; }
    public DateTime Created { get; set; }
    public DateTime Modified { get; set; }
    public DateTime? Expires { get; set; }
    public Guid Version { get; set; } = Guid.NewGuid();

    public StorageEntry CopyTo(Guid view) => new()
    {
        CollectionId = CollectionId, ViewId = view, ObjectId = ObjectId, Path = Path, PathKey = PathKey,
        Created = Created, Versioned = Versioned, PayloadId = PayloadId, Length = Length, ContentType = ContentType, Metadata = Metadata, Tier = Tier, Modified = Modified
    };
}

public static class StorageNames
{
    public static string ParseMetadata(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return "{}";
        if (json.Length > 8192) throw new InvalidDataException("Metadata exceeds the local 8 KiB input limit.");
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Object) throw new InvalidDataException("Enter a JSON object of text values.");
            var result = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
            foreach (var field in doc.RootElement.EnumerateObject())
                if (!Regex.IsMatch(field.Name, @"\A[A-Za-z_][A-Za-z0-9_]*\z") || field.Value.ValueKind != JsonValueKind.String ||
                    field.Value.GetString() is not {} value || value.Any(c => c < 32 || c > 126) || !result.TryAdd(field.Name,value))
                    throw new InvalidDataException("Use unique ASCII metadata identifiers and printable text values.");
            return JsonSerializer.Serialize(result);
        }
        catch (JsonException) { throw new InvalidDataException("Enter valid metadata JSON."); }
    }

    public static void Collection(string name)
    {
        if (name.Length is < 3 or > 63 || name.Contains("--") ||
            !Regex.IsMatch(name, @"\A[a-z0-9][a-z0-9-]*[a-z0-9]\z"))
            throw new InvalidDataException("Use 3–63 lowercase letters, digits or single interior hyphens.");
    }

    public static string Key(string path, bool files)
    {
        if (string.IsNullOrEmpty(path) || path.Length > 1024 || path.Contains('\\') ||
            (path.Length >= 2 && char.IsAsciiLetter(path[0]) && path[1] == ':') ||
            path.Any(char.IsControl) || path.Split('/').Any(segment => segment is "" or "." or ".." ||
            files && (segment.Length > 255 || segment.EndsWith('.') || segment.EndsWith(' ') ||
            segment.IndexOfAny(['"', ':', '*', '?', '<', '>', '|']) >= 0 ||
            Regex.IsMatch(segment.Split('.')[0], @"\A(CON|PRN|AUX|NUL|CLOCK\$|COM[1-9]|LPT[1-9])\z",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))))
            throw new InvalidDataException("Enter a supported relative object path.");
        return files ? path.ToUpperInvariant() : path;
    }
}

public sealed class StorageLifecycleRule
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid AccountId { get; set; }
    public Guid Version { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public string Prefix { get; set; } = "";
    public string Scope { get; set; } = "Current";
    public string? TagKey { get; set; }
    public string? TagValue { get; set; }
    public string Action { get; set; } = "Cool";
    public bool CreationAge { get; set; }
    public int Days { get; set; }
    public bool Enabled { get; set; }
}

public sealed class StorageReplicationRule
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public long Cursor { get; set; }
    public Guid Revision { get; set; } = Guid.NewGuid();
    public Guid SourceId { get; set; }
    public Guid DestinationId { get; set; }
    public string Prefix { get; set; } = "";
    public DateTime Created { get; set; }
}


public sealed class StorageIndexTag
{
    public Guid EntryId { get; set; }
    public string Key { get; set; } = "";
    public string Value { get; set; } = "";

    public static void Validate(string key, string value)
    {
        static bool Allowed(char c) => char.IsAsciiLetterOrDigit(c) || " +-./:=_".Contains(c);
        if (key.Length is < 1 or > 128 || value.Length > 256 || !key.All(Allowed) || !value.All(Allowed))
            throw new InvalidDataException("Enter a supported blob index tag key and value.");
    }
}

public sealed class StorageVersionProtection
{
    public Guid EntryId { get; set; }
    public bool Locked { get; set; }
    public bool LegalHold { get; set; }
    public DateTime? RetainUntil { get; set; }
}

public sealed class StorageChange
{
    public bool Feed { get; set; }
    public long Sequence { get; set; }
    public Guid CollectionId { get; set; }
    public Guid ObjectId { get; set; }
    public Guid ViewId { get; set; }
    public Guid Version { get; set; }
    public Guid? PayloadId { get; set; }
    public string Path { get; set; } = "";
    public string Metadata { get; set; } = "";
    public string ContentType { get; set; } = "";
    public string? Tier { get; set; }
    public DateTime Recorded { get; set; }
    public string Operation { get; set; } = "";
}

public sealed class StorageReplica
{
    public Guid AccountId { get; set; }
    public Guid Revision { get; set; } = Guid.NewGuid();
    public DateTime Synced { get; set; }
    public long Cursor { get; set; }
}

public sealed class StorageReplicaItem
{
    public Guid AccountId { get; set; }
    public Guid CollectionId { get; set; }
    public Guid PayloadId { get; set; }
    public Guid Version { get; set; }
    public string Path { get; set; } = "";
}

public sealed class StorageRestore
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CollectionId { get; set; }
    public string Path { get; set; } = "";
    public DateTime Requested { get; set; }
    public long Boundary { get; set; }
    public Guid AccountVersion { get; set; }
    public string Caller { get; set; } = "";
    public string Effect { get; set; } = "";
    public DateTime? Completed { get; set; }
}

public sealed class StorageConversion
{
    public Guid AccountId { get; set; }
    public Guid Revision { get; set; } = Guid.NewGuid();
    public Guid AccountVersion { get; set; }
    public string Source { get; set; } = "";
    public string Destination { get; set; } = "";
    public string State { get; set; } = "Pending";
    public DateTime Requested { get; set; }
    public DateTime? Finished { get; set; }
}

public sealed class StorageImage
{
    public string? Digest { get; set; }
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid AccountId { get; set; }
    public bool Safeguard { get; set; }
    public string Manifest { get; set; } = "";
    public DateTime Created { get; set; }
}

public sealed class StoragePin
{
    public Guid ImageId { get; set; }
    public Guid CollectionId { get; set; }
    public Guid PayloadId { get; set; }
}

public sealed class StoragePromotion
{
    public string? Review { get; set; }
    public Guid AccountId { get; set; }
    public Guid Revision { get; set; } = Guid.NewGuid();
    public Guid AccountVersion { get; set; }
    public long ConfirmedSequence { get; set; }
    public Guid Checkpoint { get; set; }
    public string Mode { get; set; } = "";
    public string Origin { get; set; } = "";
    public string State { get; set; } = "Pending";
    public DateTime Requested { get; set; }
}

public sealed class StorageAttempt
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid RuleId { get; set; }
    public Guid ObjectId { get; set; }
    public Guid SourceVersion { get; set; }
    public Guid? DestinationEntry { get; set; }
    public long Sequence { get; set; }
    public long PriorCursor { get; set; }
    public DateTime Recorded { get; set; }
    public string Result { get; set; } = "";
}

public sealed class StorageRecoveryEvent
{
    public Guid? SourceGeneration { get; set; }
    public Guid? SourceEntry { get; set; }
    public Guid? CopyTarget { get; set; }
    public string? CopyPath { get; set; }
    public Guid? RetryOf { get; set; }
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid AccountId { get; set; }
    public Guid Correlation { get; set; }
    public Guid? ImageId { get; set; }
    public Guid? EntryId { get; set; }
    public string Caller { get; set; } = "";
    public string Action { get; set; } = "";
    public string Result { get; set; } = "";
    public string Origin { get; set; } = "";
    public string Region { get; set; } = "";
    public string Before { get; set; } = "";
    public string After { get; set; } = "";
    public DateTime Requested { get; set; }
    public DateTime Recorded { get; set; }
    public DateTime? Synced { get; set; }
}
