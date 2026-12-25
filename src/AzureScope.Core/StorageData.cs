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
    public int Days { get; set; }
    public bool Enabled { get; set; }
}

public sealed class StorageReplicationRule
{
    public Guid Id { get; set; } = Guid.NewGuid();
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
    public bool LegalHold { get; set; }
    public DateTime? RetainUntil { get; set; }
}
