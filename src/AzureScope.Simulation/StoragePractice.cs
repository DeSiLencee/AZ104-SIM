using System.Text.Json;
using AzureScope.Core.Compute;

namespace AzureScope.Simulation.Compute;

// Identifiers have meaning only inside this local permission exercise.
public sealed class StoragePractice
{
    public record Grant(string Rights, DateTimeOffset Start, DateTimeOffset End);
    public record Ticket(Guid Id, string Kind, Guid? Scope, bool Files, string? Policy,
        Grant? Terms, int Slot, Guid Signer, bool Secure, string? Ip, DateTimeOffset Issued);
    public Guid First { get; set; }
    public Guid Second { get; set; }
    public Guid Delegation { get; set; }
    public Guid? Client { get; set; }
    public string? Directory { get; set; }
    public Dictionary<Guid,Dictionary<string,Grant>> Policies { get; set; } = [];
    public List<Ticket> Tickets { get; set; } = [];

    public static StoragePractice Load(StorageAccount account)
    {
        if (!string.IsNullOrEmpty(account.Settings.PracticeState))
            return JsonSerializer.Deserialize<StoragePractice>(account.Settings.PracticeState!) ?? throw new InvalidDataException();
        return new() { First = account.Id, Second = new Guid(account.Id.ToByteArray().Reverse().ToArray()), Delegation = account.Id };
    }

    public void Save(StorageAccount account)
    {
        account.Settings = account.Settings.WithPractice(JsonSerializer.Serialize(this));
        account.Version = Guid.NewGuid();
    }

    public Guid Slot(int slot) => slot switch
    {
        1 => First, 2 => Second, _ => throw new InvalidDataException("Select key1 or key2.")
    };

    public string Display(int slot) => $"LOCAL-key{slot}-{Slot(slot):N}";

    public void Rotate(int slot)
    {
        _ = Slot(slot);
        if (slot == 1) First = Guid.NewGuid();
        else Second = Guid.NewGuid();
    }

    public int ClientSlot { get; set; }
    public void Switch(int slot)
    {
        Client = Slot(slot);
        ClientSlot = slot;
    }

    public string ClientResult(bool shared) => !shared ? "Denied · Shared Key disabled" :
        Client == null ? "Choose a client key" : Client == Slot(ClientSlot) ?
        $"Allowed · client uses key{ClientSlot}" : "Denied · client still uses a regenerated key";

    private static void Validate(Grant grant)
    {
        if (grant.Rights is not ("read" or "write" or "both") || grant.End <= grant.Start)
            throw new InvalidDataException("Choose permissions and an expiry after the start.");
    }

    public void Edit(Guid scope, string name, Grant? grant)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length > 64 || name.Any(char.IsControl))
            throw new InvalidDataException("Enter a policy identifier of 1–64 characters.");
        if (!Policies.TryGetValue(scope,out var rows)) Policies[scope] = rows = [];
        if (grant == null)
        {
            if (!rows.Remove(name)) throw new InvalidDataException("Refresh the policy list.");
            return;
        }
        Validate(grant);
        if (rows.Count >= 5 && !rows.ContainsKey(name)) throw new InvalidDataException("Five policies already exist.");
        rows[name] = grant;
    }

    public Ticket Issue(string kind, StorageCollection resource, int slot, string? policy, Grant terms,
        bool secure, string? ip, DateTimeOffset now)
    {
        if (kind is not ("Account" or "Service" or "User delegation") || kind == "User delegation" && resource.Files)
            throw new InvalidDataException("Choose a supported type. This delegation exercise supports Blob only.");
        if (ip != null && (!System.Net.IPAddress.TryParse(ip,out var address) ||
            address.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork || address.ToString() != ip))
            throw new InvalidDataException("Use one IPv4 address.");
        if (policy != null)
        {
            if (kind != "Service" || Policies.GetValueOrDefault(resource.Id)?.ContainsKey(policy) != true)
                throw new InvalidDataException("Select a service SAS and a policy on this resource.");
        }
        else Validate(terms);
        if (kind == "User delegation" && (terms.End > now.AddDays(7) || terms.Start < now.AddMinutes(-5)))
            throw new InvalidDataException("Fit the SAS inside the simulated seven-day delegation key window with five minutes of simulated clock skew.");
        var ticket = new Ticket(Guid.NewGuid(),kind,kind == "Account" ? null : resource.Id,resource.Files,
            policy,policy == null ? terms : null,slot,kind == "User delegation" ? Delegation : Slot(slot),secure,ip,now);
        Tickets.Insert(0,ticket);
        if (Tickets.Count > 25) Tickets.RemoveAt(25);
        return ticket;
    }

    public string Check(Ticket token, StorageCollection target, string operation, DateTimeOffset at,
        bool https, string? address, bool shared)
    {
        if (token.Files != target.Files || token.Scope.HasValue && target.Id != token.Scope)
            return "Denied · wrong service or resource";
        if (token.Kind == "User delegation")
        {
            if (token.Signer != Delegation) return "Denied · delegation revoked";
        }
        else if (!shared || token.Signer != Slot(token.Slot))
            return "Denied · Shared Key disabled or signing key rotated";
        var grant = token.Policy == null ? token.Terms : Policies.GetValueOrDefault(target.Id)?.GetValueOrDefault(token.Policy);
        if (grant == null) return "Denied · policy revoked";
        if (at < grant.Start) return "Denied · before start";
        if (at >= grant.End) return "Denied · expired";
        if (token.Secure && !https) return "Denied · HTTPS required";
        if (token.Ip != null && token.Ip != address) return "Denied · IP mismatch";
        return operation is "read" or "write" && (grant.Rights == "both" || grant.Rights == operation)
            ? "Allowed · simulated " + operation : "Denied · insufficient permissions";
    }
}
